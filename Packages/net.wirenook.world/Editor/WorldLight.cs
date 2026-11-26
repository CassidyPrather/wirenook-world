using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>
        /// Where light is measured for things that move (avatars above all): a coarse grid over the
        /// whole world, and a finer one inside each light room, where it changes within a step.
        /// Nothing is measured until WorldLight.Bake has run.
        /// </summary>
        private static void Probes(WorldKit kit, GameObject world, Vector3[] rooms)
        {
            var positions = new List<Vector3>();
            for (float x = -44f; x <= 34f; x += 13f)
            {
                for (float z = -28f; z <= 50f; z += 13f)
                {
                    positions.Add(new Vector3(x, 0.4f, z));
                    positions.Add(new Vector3(x, 3.4f, z));
                }
            }

            foreach (Vector3 room in rooms)
            {
                for (int ix = -1; ix <= 1; ix++)
                {
                    for (int iz = -1; iz <= 1; iz++)
                    {
                        positions.Add(room + new Vector3(ix * 1.9f, 0.3f, iz * 1.9f));
                        positions.Add(room + new Vector3(ix * 1.9f, 1.5f, iz * 1.9f));
                        positions.Add(room + new Vector3(ix * 1.9f, 2.9f, iz * 1.9f));
                    }
                }
            }

            GameObject holder = kit.Node(world, "Light Probes");
            kit.Get<LightProbeGroup>(holder).probePositions = positions.ToArray();
        }
    }

    /// <summary>
    /// Bakes the light of the light rooms: lightmaps for their walls, light probes everywhere, and
    /// the reflection probes of the studio and the darkroom.
    ///
    ///     scripts/unity-batch.sh --timeout 3600 Wirenook.World.Editor.WorldLight.Bake
    ///
    /// Separate from Rebuild on purpose: it takes minutes, and its output (Assets/Scenes/Wirenook/)
    /// is not the same bytes twice. Run it after the rooms' walls or lamps change, and commit what
    /// it writes. Only the rooms are static and lit by baked lamps; the rest of the world is lit
    /// in real time and gets from the bake only its probes.
    /// </summary>
    public static class WorldLight
    {
        private const string SettingsPath = WorldArt.Root + "/Lighting/Wirenook.lighting";

        public static string Bake()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);

            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
            if (settings == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                settings = new LightingSettings { name = "Wirenook" };
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.mixedBakeMode = MixedLightingMode.Subtractive;
            settings.directSampleCount = 24;
            settings.indirectSampleCount = 128;
            settings.environmentSampleCount = 64;
            settings.maxBounces = 2;
            settings.lightmapResolution = 10f;
            settings.lightmapPadding = 4;
            settings.lightmapMaxSize = 1024;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.ao = false;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;

            DateTime started = DateTime.Now;
            if (!Lightmapping.Bake()) throw new InvalidOperationException("the bake did not finish; see the log");
            double seconds = (DateTime.Now - started).TotalSeconds;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, WorldBuild.ScenePath))
                throw new InvalidOperationException("could not save " + WorldBuild.ScenePath);
            AssetDatabase.SaveAssets();

            int probes = LightmapSettings.lightProbes == null ? 0 : LightmapSettings.lightProbes.count;
            return $"bake: {LightmapSettings.lightmaps.Length} lightmaps, {probes} light probes, in {seconds:0} s";
        }
    }
}

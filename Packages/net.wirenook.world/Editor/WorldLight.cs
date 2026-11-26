using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRCLightVolumes;
using VRCLightVolumes.Editor;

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
    /// Bakes the light of the light rooms: lightmaps for their walls, light probes everywhere, the
    /// reflection probes, and the light volumes of the rooms that have one.
    ///
    ///     scripts/unity-batch.sh --async --timeout 3600 Wirenook.World.Editor.WorldLight.Bake
    ///
    /// Separate from Rebuild on purpose: it takes minutes, and its output (Assets/Scenes/Wirenook/)
    /// is not the same bytes twice. Run it after the rooms' walls or lamps change, and commit what
    /// it writes. Only the rooms are static and lit by baked lamps; the rest of the world is lit
    /// in real time and gets from the bake only its probes.
    ///
    /// It has to be an asynchronous run. VRC Light Volumes hangs its own work on Unity's bake:
    /// when the bake starts it asks the lightmapper for a probe at every sample of every volume,
    /// when the bake ends it turns the answers into textures, and a moment later, from the
    /// editor's update loop, it packs those into one atlas and saves it. A run that returned as
    /// the bake did would leave before the last two steps. This one waits for the atlas.
    /// </summary>
    public static class WorldLight
    {
        private const string SettingsPath = WorldArt.Root + "/Lighting/Wirenook.lighting";

        public static async Task<string> Bake()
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
            // The CPU lightmapper: light volumes are baked only by the progressive ones, and the GPU
            // one has been seen to hang and to skip the stage that measures them (the apartment world).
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

            LightVolumeManager manager = Manager(scene);
            Texture3D atlasBefore = manager == null ? null : manager.LightVolumeAtlasBase;

            DateTime started = DateTime.Now;
            if (!Lightmapping.BakeAsync()) throw new InvalidOperationException("the bake did not start; see the log");
            while (Lightmapping.isRunning) await Task.Delay(500);
            double seconds = (DateTime.Now - started).TotalSeconds;

            string volumes = "no light volumes";
            if (manager != null && manager.LightVolumeInstances.Length > 0)
            {
                // The package packs its atlas by itself a few editor ticks after the bake. If it has
                // not by then (it has been seen not to), ask it to, once.
                bool asked = false;
                DateTime waiting = DateTime.Now;
                while (!Packed(manager, atlasBefore))
                {
                    double waited = (DateTime.Now - waiting).TotalSeconds;
                    if (waited > 180) throw new InvalidOperationException("the light volumes were baked but their atlas was never packed and saved");
                    if (waited > 20 && !asked)
                    {
                        asked = true;
                        manager.Editor.GenerateAtlas();
                    }
                    await Task.Delay(250);
                }

                foreach (LightVolumeInstance volume in manager.LightVolumeInstances)
                {
                    if (volume.Texture0 == null || !AssetDatabase.Contains(volume.Texture0))
                        throw new InvalidOperationException($"{volume.name} was not baked");
                }

                Texture3D atlas = manager.LightVolumeAtlasBase;
                volumes = $"{manager.LightVolumeInstances.Length} light volumes in an atlas of {atlas.width} x {atlas.height} x {atlas.depth}" +
                          (asked ? " (packed on request)" : "");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, WorldBuild.ScenePath))
                throw new InvalidOperationException("could not save " + WorldBuild.ScenePath);
            AssetDatabase.SaveAssets();

            int probes = LightmapSettings.lightProbes == null ? 0 : LightmapSettings.lightProbes.count;
            return $"bake: {LightmapSettings.lightmaps.Length} lightmaps, {probes} light probes, {volumes}, in {seconds:0} s";
        }

        /// <summary>The scene's light volume manager, or null.</summary>
        public static LightVolumeManager Manager(Scene scene)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<LightVolumeManager>(true))
                .FirstOrDefault();
        }

        /// <summary>The manager has an atlas that is not the one from before the bake, and it is a saved asset.</summary>
        private static bool Packed(LightVolumeManager manager, Texture3D before)
        {
            Texture3D atlas = manager.LightVolumeAtlasBase;
            return atlas != null && atlas != before && AssetDatabase.Contains(atlas);
        }
    }
}

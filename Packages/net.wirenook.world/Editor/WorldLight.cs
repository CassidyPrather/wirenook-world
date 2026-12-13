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
        /// Where light is measured for things that move (avatars above all): a coarse grid over
        /// each room that never moves, at foot and head height, and a finer one inside each light
        /// room, where it changes within a step. Between islands there is only sky, which the
        /// ambient light already is. Nothing is measured until WorldLight.Bake has run.
        /// </summary>
        private static void Probes(WorldKit kit, GameObject world, Vector3[] rooms)
        {
            var positions = new List<Vector3>();
            // Only the rooms that never move can be measured: a probe stays where it was baked.
            (Vector3 at, float halfX, float halfZ)[] islands = _rooms.Where(room => room.Anchor.HasValue)
                .Select(room => (room.Node.transform.position, room.Size.x * 0.5f - 1f, room.Size.y * 0.5f - 1f)).ToArray();
            foreach ((Vector3 at, float halfX, float halfZ) in islands)
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt(halfX * 2f / 10f)), nz = Mathf.Max(1, Mathf.CeilToInt(halfZ * 2f / 10f));
                for (int ix = 0; ix <= nx; ix++)
                {
                    for (int iz = 0; iz <= nz; iz++)
                    {
                        var spot = at + new Vector3(-halfX + ix * halfX * 2f / nx, 0f, -halfZ + iz * halfZ * 2f / nz);
                        positions.Add(spot + Vector3.up * 0.4f);
                        positions.Add(spot + Vector3.up * 3.4f);
                    }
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
            // The bake works out each point light's range and marks that done; a rebuild marks it undone again.
            // The world works it out as it starts either way, so the scene always says undone, and stays the same file.
            if (manager != null)
                foreach (PointLightVolumeInstance light in manager.PointLightVolumeInstances)
                {
                    light.IsRangeDirty = true;
                    UdonSharpEditor.UdonSharpEditorUtility.CopyProxyToUdon(light);
                    EditorUtility.SetDirty(light);
                }

            if (!EditorSceneManager.SaveScene(scene, WorldBuild.ScenePath))
                throw new InvalidOperationException("could not save " + WorldBuild.ScenePath);
            AssetDatabase.SaveAssets();

            int probes = LightmapSettings.lightProbes == null ? 0 : LightmapSettings.lightProbes.count;
            return $"bake: {LightmapSettings.lightmaps.Length} lightmaps, {probes} light probes, {volumes}, in {seconds:0} s";
        }

        /// <summary>
        /// What each reflection probe in the scene holds and which renderers named "Chrome Ball"
        /// take it: the probe's baked texture, how bright each of its six faces is on average,
        /// and for each ball the probes Unity gives it with their weights. A face is looked at by
        /// drawing the cubemap as a camera's sky.
        ///
        ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldLight.Reflections
        /// </summary>
        public static string Reflections()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            var report = new List<string>();
            report.Add($"environment: mode {RenderSettings.defaultReflectionMode}, intensity {RenderSettings.reflectionIntensity}, " +
                       $"lighting data {Name(Lightmapping.lightingDataAsset)}");

            foreach (ReflectionProbe probe in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ReflectionProbe>(true)))
            {
                report.Add($"probe {probe.transform.parent.name}/{probe.name}: mode {probe.mode}, importance {probe.importance}, " +
                           $"baked {Name(probe.bakedTexture)} at '{AssetDatabase.GetAssetPath(probe.bakedTexture)}', used {Name(probe.texture)}, " +
                           $"faces {Faces(probe.texture)}");
            }

            var closest = new List<UnityEngine.Rendering.ReflectionProbeBlendInfo>();
            foreach (Renderer ball in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).Where(shown => shown.name == "Chrome Ball"))
            {
                ball.GetClosestReflectionProbes(closest);
                report.Add($"{ball.transform.parent.name}/{ball.name}: usage {ball.reflectionProbeUsage}, " +
                           (closest.Count == 0 ? "no probe" : string.Join(", ", closest.Select(info => $"{info.probe.transform.parent.name} x{info.weight:0.00}"))));
            }
            return string.Join("\n", report);
        }

        private static string Name(UnityEngine.Object thing)
        {
            return thing == null ? "none" : thing.name;
        }

        /// <summary>The mean brightness of each face of a cubemap, +X -X +Y -Y +Z -Z.</summary>
        private static string Faces(Texture cube)
        {
            if (cube == null) return "none";
            var holder = new GameObject("Probe Look") { hideFlags = HideFlags.HideAndDontSave };
            var material = new Material(Shader.Find("Skybox/Cubemap"));
            var target = new RenderTexture(32, 32, 16, RenderTextureFormat.ARGBFloat);
            var picture = new Texture2D(32, 32, TextureFormat.RGBAFloat, false);
            try
            {
                material.SetTexture("_Tex", cube);
                var camera = holder.AddComponent<Camera>();
                camera.enabled = false;
                camera.fieldOfView = 90f;
                camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.allowHDR = true;
                camera.targetTexture = target;
                holder.AddComponent<Skybox>().material = material;

                var means = new List<string>();
                foreach (Vector3 way in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
                {
                    holder.transform.rotation = Quaternion.LookRotation(way, way == Vector3.up || way == Vector3.down ? Vector3.forward : Vector3.up);
                    camera.Render();
                    RenderTexture.active = target;
                    picture.ReadPixels(new Rect(0, 0, 32, 32), 0, 0);
                    RenderTexture.active = null;
                    Color sum = Color.black;
                    foreach (Color pixel in picture.GetPixels()) sum += pixel;
                    sum /= 32f * 32f;
                    means.Add(((sum.r + sum.g + sum.b) / 3f).ToString("0.000"));
                }
                return string.Join(" ", means);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder);
                UnityEngine.Object.DestroyImmediate(material);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(picture);
            }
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

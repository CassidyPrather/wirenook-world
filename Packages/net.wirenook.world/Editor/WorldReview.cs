using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>
        /// Cameras for looking the world over without walking through it. They are switched off and
        /// tagged EditorOnly, so neither a build nor ClientSim keeps them; WorldReview.Render takes a
        /// still from each.
        /// </summary>
        private static void Review(WorldKit kit, GameObject world)
        {
            GameObject review = kit.Node(world, "Review");
            review.tag = "EditorOnly";

            // The rooms kept from the town stand where they stood round its plaza, which is now at
            // the Tests island's origin (WorldBuild.Tests).
            Vector3 t = TestsAt + new Vector3(2f, 0f, 1.5f);

            Still(kit, review, "01 overview", new Vector3(0f, 70f, -80f), new Vector3(0f, 0f, 8f), 60f);
            Still(kit, review, "02 arriving", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 3f, 0f), 70f);
            Still(kit, review, "03 pylon", new Vector3(5f, 2f, -8f), new Vector3(0f, 3.5f, 0f), 75f);
            Still(kit, review, "04 sky window", new Vector3(2f, 1.7f, -6.5f), new Vector3(0f, -2f, -1f), 75f);
            Still(kit, review, "05 seats", new Vector3(-12f, 2.2f, -12f), new Vector3(0f, 0.5f, 6f), 75f);
            Still(kit, review, "06 camp", new Vector3(1f, 2.3f, 4f), new Vector3(6f, 0.5f, 10.4f), 70f);
            Still(kit, review, "07 logo", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 12f, 30f), 60f);
            Still(kit, review, "08 to vrchat", new Vector3(-17f, 1.7f, 0f), new Vector3(-40f, 1.5f, 0f), 75f);
            Still(kit, review, "09 stalls", new Vector3(-36f, 1.9f, 0f), new Vector3(-60f, 1.6f, 0f), 75f);
            Still(kit, review, "10 to tests", new Vector3(17f, 1.8f, 0f), new Vector3(50f, 1f, -5f), 75f);
            Still(kit, review, "11 lab", t + new Vector3(10.2f, 2.4f, -0.4f), t + new Vector3(21f, 0.9f, 2.5f));
            Still(kit, review, "12 light rooms", t + new Vector3(-11f, 2.2f, -9.5f), t + new Vector3(-18f, 1.8f, -14.5f));
            Still(kit, review, "13 gallery", t + new Vector3(13.5f, 2f, -10.5f), t + new Vector3(17.5f, 1.2f, -17f));
            Still(kit, review, "14 stones", new Vector3(-12f, 2.5f, 12f), GrillAt, 70f);
            Still(kit, review, "15 grill", GrillAt + new Vector3(4f, 2f, -4f), GrillAt + new Vector3(0f, 0.8f, 0f), 70f);
            Still(kit, review, "16 underneath", new Vector3(30f, -14f, -34f), new Vector3(0f, -8f, 0f), 70f);
            Still(kit, review, "17 bunny drifting", new Vector3(-126f, 27f, 50f), new Vector3(-140f, 25f, 60f), 60f);
            Still(kit, review, "18 cabbage", new Vector3(-80f, 40f, -62f), new Vector3(-90f, 38f, -70f), 60f);
            Still(kit, review, "19 over the edge", new Vector3(0f, 1.7f, -17f), new Vector3(30f, -12f, -60f), 75f);
            Still(kit, review, "20 night arriving", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 3f, 0f), 70f);
            Still(kit, review, "21 night overview", new Vector3(0f, 70f, -80f), new Vector3(0f, 0f, 8f), 60f);
            Still(kit, review, "22 night sky window", new Vector3(2f, 1.7f, -6.5f), new Vector3(0f, -2f, -1f), 75f);
            Still(kit, review, "23 night camp", new Vector3(1f, 2.3f, 4f), new Vector3(6f, 0.5f, 10.4f), 70f);
            Still(kit, review, "24 night cabbage", new Vector3(-80f, 40f, -62f), new Vector3(-90f, 38f, -70f), 60f);
            Still(kit, review, "26 volume room", t + new Vector3(-30.75f, 1.6f, -15f), t + new Vector3(-30.75f, 1.3f, -19.3f), 70f);
            Still(kit, review, "29 chrome", t + new Vector3(-30.3f, 1.35f, -17.0f), t + new Vector3(-31.55f, 1.2f, -18.2f), 50f);
            Still(kit, review, "30 panes", t + new Vector3(12.8f, 1.5f, -14f), t + new Vector3(12.8f, 1.2f, -17f));

            // Views for the flicker finder only (WorldFlicker), never taken as stills: from near,
            // middling and far, where floors meet floors and signs stand on them.
            GameObject flicker = kit.Node(world, "Flicker");
            flicker.tag = "EditorOnly";
            Still(kit, flicker, "f index 5m", new Vector3(-1.5f, 1.7f, -9f), new Vector3(0f, 0.3f, -3f));
            Still(kit, flicker, "f index 15m", new Vector3(3f, 2.4f, -24f), new Vector3(0f, 0.3f, 2f));
            Still(kit, flicker, "f index 40m", new Vector3(8f, 9f, -50f), new Vector3(0f, 0.3f, 2f));
            Still(kit, flicker, "f bridge west", new Vector3(-19f, 1.7f, 2f), new Vector3(-30f, 0f, 0f));
            Still(kit, flicker, "f street 15m", new Vector3(-36f, 2.5f, 0f), new Vector3(-60f, 1f, 0f));
            Still(kit, flicker, "f lab floor", t + new Vector3(12f, 1.7f, 4f), t + new Vector3(20f, 0f, -3f));
            Still(kit, flicker, "f lab 25m", t + new Vector3(-2f, 5f, -18f), t + new Vector3(19f, 0.5f, 0f));
            Still(kit, flicker, "f grill", GrillAt + new Vector3(3f, 1.7f, -3f), GrillAt + new Vector3(0f, 0.6f, 0f), 70f);
            Still(kit, flicker, "f sky", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 30f, 60f), 90f);
        }

        private static void Still(WorldKit kit, GameObject review, string name, Vector3 from, Vector3 at, float fieldOfView = 60f)
        {
            GameObject holder = kit.Node(review, name, from);
            holder.transform.rotation = Quaternion.LookRotation(at - from, (at - from).normalized == Vector3.down ? Vector3.forward : Vector3.up);
            var camera = kit.Get<Camera>(holder);
            camera.enabled = false;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = false;
        }
    }

    /// <summary>
    /// Stills of the generated world, for looking at it critically without opening the editor.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldReview.Render
    ///
    /// Writes dist/world-review/&lt;name&gt;.png, one per camera under World/Review. These are editor
    /// renders: no avatars, no ClientSim, checks at rest, and the mirror off. Light volumes are on.
    /// </summary>
    public static class WorldReview
    {
        public const string Folder = "dist/world-review";

        public static string Render()
        {
            return Render("");
        }

        /// <summary>Only the stills whose name contains that text.</summary>
        public static string Render(string only)
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);

            Camera[] cameras = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                // The flicker views are taken as stills too when asked for by their names ("f ").
                .Where(camera => camera.transform.parent != null && camera.name.Contains(only) &&
                                 (camera.transform.parent.name == "Review" || (camera.transform.parent.name == "Flicker" && only.StartsWith("f ", System.StringComparison.Ordinal))))
                .OrderBy(camera => camera.name, System.StringComparer.Ordinal)
                .ToArray();

            // Light volumes reach shaders through global properties that their manager sets as it
            // starts, which in the editor it does from the update loop a batch run never reaches.
            VRCLightVolumes.LightVolumeManager volumes = WorldLight.Manager(scene);
            if (volumes != null) volumes.UpdateVolumes();

            // Likewise reflection probes: the editor tells the renderer which probes there are from
            // its frame loop. Without this every renderer is drawn with no probe at all, and
            // anything that is all reflection (the chrome balls) comes out black.
            ReflectionProbe.UpdateCachedState();

            // Night stills ("night" in the name) are taken as a visitor who switched to night sees
            // the world: the global the shaders read, the sun and the ambient light, as DayNight sets them.
            DayNight dayNight = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DayNight>(true)).FirstOrDefault();
            Color ambient = RenderSettings.ambientLight;

            const int width = 1600, height = 900;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var written = new List<string>();
            foreach (Camera camera in cameras)
            {
                bool night = camera.name.Contains("night") && dayNight != null;
                Light sun = dayNight != null ? dayNight.sun : null;
                Color sunColour = sun != null ? sun.color : Color.white;
                float sunIntensity = sun != null ? sun.intensity : 1f;
                Quaternion sunTurn = sun != null ? sun.transform.rotation : Quaternion.identity;
                Shader.SetGlobalFloat("_UdonNight", night ? 1f : 0f);
                if (night)
                {
                    RenderSettings.ambientLight = dayNight.nightAmbient;
                    if (sun != null)
                    {
                        sun.color = dayNight.nightSun;
                        sun.intensity = dayNight.nightSunIntensity;
                        sun.transform.rotation = Quaternion.Euler(dayNight.nightSunAngles);
                    }
                    foreach (GameObject shown in dayNight.nightOnly) if (shown != null) shown.SetActive(true);
                    foreach (GameObject shown in dayNight.dayOnly) if (shown != null) shown.SetActive(false);
                }

                camera.targetTexture = target;
                // Twice: the first render of a view is what makes Unity put its letters in the font's texture.
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                camera.targetTexture = null;
                if (night)
                {
                    RenderSettings.ambientLight = ambient;
                    if (sun != null)
                    {
                        sun.color = sunColour;
                        sun.intensity = sunIntensity;
                        sun.transform.rotation = sunTurn;
                    }
                    foreach (GameObject shown in dayNight.nightOnly) if (shown != null) shown.SetActive(false);
                    foreach (GameObject shown in dayNight.dayOnly) if (shown != null) shown.SetActive(true);
                }
                Shader.SetGlobalFloat("_UdonNight", 0f);

                string path = Folder + "/" + camera.name.Replace(' ', '-') + ".png";
                File.WriteAllBytes(path, picture.EncodeToPNG());
                written.Add(path);
            }

            Object.DestroyImmediate(picture);
            target.Release();
            Object.DestroyImmediate(target);
            return $"review: {written.Count} stills in {Folder}\n  " + string.Join("\n  ", written);
        }
    }
}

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

            Still(kit, review, "01 overview", new Vector3(0f, 62f, -46f), new Vector3(0f, 0f, 6f), 50f);
            Still(kit, review, "02 arriving", new Vector3(0f, 1.7f, -8.5f), new Vector3(0f, 2.2f, 0f));
            Still(kit, review, "03 welcome", new Vector3(0f, 1.8f, -6.4f), new Vector3(0f, 2.1f, -12.5f));
            Still(kit, review, "04 bunny", new Vector3(1.8f, 1.8f, -5.6f), new Vector3(0f, 1.8f, 0f), 70f);
            Still(kit, review, "05 packages", new Vector3(-11f, 1.9f, 0f), new Vector3(-30f, 1.6f, 0f));
            Still(kit, review, "06 stall", new Vector3(-14.2f, 1.6f, 0.9f), new Vector3(-14.2f, 1.75f, 4.3f));
            Still(kit, review, "07 listing", new Vector3(-40f, 1.7f, -1.5f), new Vector3(-43f, 1.9f, 3.9f));
            Still(kit, review, "08 lab", new Vector3(10.2f, 2.4f, -0.4f), new Vector3(21f, 0.9f, 2.5f));
            Still(kit, review, "09 emitters", new Vector3(13.4f, 1.6f, 2.6f), new Vector3(13.4f, 1f, 5.6f));
            Still(kit, review, "10 board", new Vector3(15.8f, 1.65f, -2.4f), new Vector3(15.8f, 1.6f, -6.2f));
            Still(kit, review, "11 range", new Vector3(23.4f, 1.6f, -1.6f), new Vector3(23.2f, 1.2f, -5.8f));
            Still(kit, review, "12 kiosk", new Vector3(10.6f, 1.6f, -1.6f), new Vector3(12.4f, 1.35f, -3.6f));
            Still(kit, review, "25 shape course", new Vector3(24f, 3.4f, 5.6f), new Vector3(24f, 0.9f, 10.8f), 80f);
            Still(kit, review, "13 workshop", new Vector3(7f, 1.7f, 6.4f), new Vector3(7f, 1.1f, 12f), 75f);
            Still(kit, review, "14 grill", new Vector3(58.2f, 1.7f, -54.6f), new Vector3(62f, 0.8f, -58f), 70f);
            Still(kit, review, "15 dungeon door", new Vector3(0f, 1.7f, 7f), new Vector3(0f, 1.9f, 13f));
            Still(kit, review, "16 dungeon plan", new Vector3(0f, 44f, 26.5f), new Vector3(0f, 0f, 27f), 50f);
            Still(kit, review, "32 dungeon front", new Vector3(7.5f, 2.4f, 3.2f), new Vector3(-1f, 2.3f, 13f), 70f);
            Still(kit, review, "33 dungeon garden", new Vector3(-9.6f, 2.5f, 18.2f), new Vector3(-13.4f, 1.3f, 21.2f), 80f);
            Still(kit, review, "34 dungeon lanterns", new Vector3(9.6f, 2.5f, 18.2f), new Vector3(13.9f, 1.2f, 21.2f), 80f);
            Still(kit, review, "35 dungeon hoard", new Vector3(-4.9f, 2.5f, 36.1f), new Vector3(-7.8f, 0.7f, 39.4f), 85f);
            Still(kit, review, "36 dungeon vault", new Vector3(3.2f, 2.4f, 36.4f), new Vector3(-4.2f, 1.6f, 39f), 80f);
            Still(kit, review, "37 horizon", new Vector3(3f, 2.2f, -9.5f), new Vector3(-40f, 9f, 50f), 70f);
            Still(kit, review, "39 camp", new Vector3(-14.6f, 2.3f, 15.2f), new Vector3(-21.5f, 0.5f, 13.5f), 70f);
            Still(kit, review, "40 camp seat", new Vector3(-24.2f, 1.25f, 14.9f), new Vector3(-21.5f, 0.7f, 13.5f), 80f);
            Still(kit, review, "41 hall tragedian bay", new Vector3(-60f, 1.8f, 1f), new Vector3(-60f, 1.8f, 12f), 80f);
            Still(kit, review, "42 hall mirror", new Vector3(-70f, 1.7f, 0f), new Vector3(-90f, 1.6f, 0f), 75f);
            Still(kit, review, "50 hall gateway", new Vector3(-38f, 1.7f, 0f), new Vector3(-52f, 2f, 0f), 75f);
            Still(kit, review, "51 feature table", new Vector3(-45.2f, 2.7f, 0f), new Vector3(-50.6f, 2.75f, 0f), 75f);
            Still(kit, review, "52 hall boards", new Vector3(-62.1f, 1.8f, 8.4f), new Vector3(-62.1f, 1.8f, 13.8f), 75f);
            Still(kit, review, "53 hall south bays", new Vector3(-62f, 2.2f, 2f), new Vector3(-70f, 1.4f, -10f), 80f);
            Still(kit, review, "54 hall north bays", new Vector3(-70f, 2.2f, -2f), new Vector3(-76f, 1.4f, 10f), 80f);
            Still(kit, review, "55 hall from above", new Vector3(-68f, 40f, -26f), new Vector3(-68f, 0f, 2f), 60f);
            Still(kit, review, "56 long walk", new Vector3(-50f, 2f, 21f), new Vector3(-92f, 3f, 17.5f), 70f);
            Still(kit, review, "57 garden", new Vector3(-20.5f, 2.4f, -8.2f), new Vector3(-30f, 0.8f, -9.2f), 75f);
            Still(kit, review, "58 ice cart", new Vector3(-8.6f, 1.7f, -6.4f), new Vector3(-12f, 0.9f, -9.4f), 70f);
            Still(kit, review, "59 stage path", new Vector3(-57f, 2.6f, 15.5f), new Vector3(-36f, 0.5f, 27f), 75f);
            Still(kit, review, "60 grill from the stones", new Vector3(44f, 3f, -38f), new Vector3(62f, 3f, -58f), 70f);
            Still(kit, review, "61 camp torch", new Vector3(-19f, 1.7f, 15.6f), new Vector3(-21.5f, 1.1f, 17.8f), 70f);
            Still(kit, review, "43 yard", new Vector3(-15.5f, 11f, 16.5f), new Vector3(-27.5f, 0f, 31f), 70f);
            Still(kit, review, "44 yard lane", new Vector3(-19.5f, 1.7f, 27.2f), new Vector3(-19.5f, 1.7f, 36f), 80f);
            Still(kit, review, "45 yard bay", new Vector3(-32.6f, 1.7f, 30.5f), new Vector3(-33.05f, 1.4f, 37f), 80f);
            Still(kit, review, "46 yard table", new Vector3(-28.5f, 2.2f, 20.9f), new Vector3(-32.5f, 0.7f, 24.6f), 80f);
            Still(kit, review, "47 yard floor", new Vector3(-20f, 2.6f, 21f), new Vector3(-25.5f, 0.6f, 26f), 80f);
            Still(kit, review, "48 dungeon crack", new Vector3(4.5f, 2.2f, 26.4f), new Vector3(9f, 1.5f, 28f), 75f);
            Still(kit, review, "49 yard walls", new Vector3(-29.5f, 1.8f, 23.5f), new Vector3(-24f, 2f, 33f), 85f);
            Still(kit, review, "38 wilds", new Vector3(0f, 30f, -70f), new Vector3(0f, 0f, 20f), 60f);
            Still(kit, review, "17 dungeon room a", new Vector3(7.6f, 3.8f, 13.8f), new Vector3(-4f, 0.8f, 21f), 80f);
            Still(kit, review, "18 dungeon room b", new Vector3(7.8f, 3.8f, 24.2f), new Vector3(-3f, 0.8f, 32.5f), 80f);
            Still(kit, review, "19 light rooms", new Vector3(-11f, 2.2f, -9.5f), new Vector3(-18f, 1.8f, -14.5f));
            Still(kit, review, "26 volume room", new Vector3(-30.75f, 1.6f, -15f), new Vector3(-30.75f, 1.3f, -19.3f), 70f);
            Still(kit, review, "27 volume note", new Vector3(-28.75f, 1.55f, -16.3f), new Vector3(-33.2f, 1.4f, -16.6f), 70f);
            Still(kit, review, "28 studio note", new Vector3(-23.25f, 1.55f, -16.3f), new Vector3(-27.7f, 1.4f, -16.6f), 70f);
            Still(kit, review, "29 chrome", new Vector3(-30.3f, 1.35f, -17.0f), new Vector3(-31.55f, 1.2f, -18.2f), 50f);
            Still(kit, review, "30 stall party tricks", new Vector3(-26.5f, 1.7f, 0.9f), new Vector3(-26.5f, 1.85f, 5.2f), 70f);
            Still(kit, review, "31 stall contacts", new Vector3(-26.5f, 1.7f, -0.9f), new Vector3(-26.5f, 1.85f, -5.2f), 70f);
            Still(kit, review, "20 studio", new Vector3(-25.25f, 1.6f, -15f), new Vector3(-25.25f, 1.3f, -19.3f), 70f);
            Still(kit, review, "21 darkroom", new Vector3(-19.75f, 1.6f, -15f), new Vector3(-19.75f, 1.2f, -19.3f), 70f);
            Still(kit, review, "22 colour room", new Vector3(-14.25f, 1.6f, -15f), new Vector3(-14.25f, 1.2f, -19.3f), 70f);
            Still(kit, review, "23 gallery", new Vector3(13.5f, 2f, -10.5f), new Vector3(17.5f, 1.2f, -17f));
            Still(kit, review, "24 panes", new Vector3(12.8f, 1.5f, -14f), new Vector3(12.8f, 1.2f, -17f));

            // Views for the flicker finder only (WorldFlicker), never taken as stills: the places a
            // client showed flicker or seams, from near, middling and far, and from behind.
            GameObject flicker = kit.Node(world, "Flicker");
            flicker.tag = "EditorOnly";
            Still(kit, flicker, "f bunny 5m", new Vector3(-1.5f, 1.7f, -5.5f), new Vector3(0f, 0.6f, 0f));
            Still(kit, flicker, "f bunny 15m", new Vector3(3f, 2.4f, -14f), new Vector3(0f, 0.3f, 2f));
            Still(kit, flicker, "f plaza 40m", new Vector3(8f, 9f, -38f), new Vector3(0f, 0.3f, 2f));
            Still(kit, flicker, "f pedestal backs", new Vector3(-60f, 1.6f, 8.5f), new Vector3(-60f, 0.4f, 4f));
            Still(kit, flicker, "f pedestal backs 15m", new Vector3(-70f, 3f, -12f), new Vector3(-72f, 0.3f, 4.9f));
            Still(kit, flicker, "f hall boards", new Vector3(-75f, 1.7f, 7.5f), new Vector3(-75f, 1.6f, 13.8f), 70f);
            Still(kit, flicker, "f hall 25m", new Vector3(-30f, 6f, -20f), new Vector3(-60f, 0.5f, 0f));
            Still(kit, flicker, "f hall floor", new Vector3(-52f, 1.7f, 0f), new Vector3(-80f, 0f, 0f));
            Still(kit, flicker, "f workshop", new Vector3(4f, 1.7f, 7f), new Vector3(8f, 0.8f, 12f), 70f);
            Still(kit, flicker, "f garden", new Vector3(-20.5f, 2f, -7.5f), new Vector3(-30f, 0.2f, -9f), 70f);
            Still(kit, flicker, "f grill", new Vector3(59f, 1.7f, -55f), new Vector3(62f, 0.6f, -58f), 70f);
            Still(kit, flicker, "f booth backs north", new Vector3(-20f, 1.7f, 11f), new Vector3(-20f, 1.6f, 5.3f), 70f);
            Still(kit, flicker, "f booth backs north 25m", new Vector3(-24f, 6f, 30f), new Vector3(-24f, 1.5f, 5f));
            Still(kit, flicker, "f booth backs south", new Vector3(-20f, 1.7f, -8.4f), new Vector3(-20f, 1.6f, -5.3f), 75f);
            Still(kit, flicker, "f street 15m", new Vector3(-6f, 2.5f, 0f), new Vector3(-30f, 1f, 0f));
            Still(kit, flicker, "f range 5m", new Vector3(23f, 1.6f, -0.5f), new Vector3(23.2f, 1.1f, -5.8f));
            Still(kit, flicker, "f range 15m", new Vector3(21f, 3f, 9f), new Vector3(23f, 0.8f, -5f));
            Still(kit, flicker, "f lab 25m", new Vector3(-2f, 5f, -18f), new Vector3(19f, 0.5f, 0f));
            Still(kit, flicker, "f lab floor", new Vector3(12f, 1.7f, 4f), new Vector3(20f, 0f, -3f));
            Still(kit, flicker, "f plaza floor 40m", new Vector3(0f, 6f, -45f), new Vector3(0f, 0f, 0f));
            Still(kit, flicker, "f sign back close", new Vector3(-5.6f, 1.25f, -6.7f), new Vector3(-3.7f, 0.55f, -4.4f), 50f);
            Still(kit, flicker, "f stall sign back", new Vector3(-14.2f, 1.7f, 4.2f), new Vector3(-14.2f, 2.45f, 2.88f), 70f);
            Still(kit, flicker, "f sky", new Vector3(0f, 1.7f, -8.5f), new Vector3(0f, 30f, 60f), 90f);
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

            const int width = 1600, height = 900;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var written = new List<string>();
            foreach (Camera camera in cameras)
            {
                camera.targetTexture = target;
                // Twice: the first render of a view is what makes Unity put its letters in the font's texture.
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                camera.targetTexture = null;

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

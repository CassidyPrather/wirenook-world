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
        /// still from each, drawing what a visitor standing there would be shown.
        /// </summary>
        private static void Review(WorldKit kit, GameObject world, Islands islands)
        {
            GameObject review = kit.Node(world, "Review");
            review.tag = "EditorOnly";
            GameObject to = review;
            void At(string name, string room, Vector3 from, Vector3 at, float fieldOfView = 70f)
            {
                Vector3 origin = Named(room).Node.transform.position;
                Still(kit, to, name, origin + from, origin + at, fieldOfView);
            }

            At("01 arriving", "Index", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 3f, 0f));
            At("02 index wide", "Index", new Vector3(15f, 7f, -15f), new Vector3(0f, 0f, 2f), 75f);
            At("03 pylon", "Index", new Vector3(5f, 2f, -8f), new Vector3(0f, 3.5f, 0f), 75f);
            At("04 sky window", "Index", new Vector3(2f, 1.7f, -6.5f), new Vector3(0f, -2f, -1f), 75f);
            At("05 seats", "Index", new Vector3(-12f, 2.2f, -12f), new Vector3(0f, 0.5f, 6f), 75f);
            At("05b sofa", "Index", Edge(Vector3.zero, 7.6f, 66f) + Vector3.up * 1.5f, Edge(Vector3.zero, 10.5f, 60f) + Vector3.up * 0.45f, 55f);
            At("05c sofa behind", "Index", Edge(Vector3.zero, 13f, 70f) + Vector3.up * 1.6f, Edge(Vector3.zero, 10.5f, 60f) + Vector3.up * 0.45f, 55f);
            At("06 camp", "Index", new Vector3(1f, 2.3f, 4f), new Vector3(6f, 0.5f, 10.4f));
            At("07 logo", "Index", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 12f, 30f), 60f);
            At("08 gates north", "Index", new Vector3(-3f, 1.7f, 9f), new Vector3(0f, 2.6f, 20f), 80f);
            At("09 gate near", "Index", new Vector3(1.5f, 1.7f, 14f), new Vector3(0f, 2.6f, 20f));
            At("09b gate detail", "Index", new Vector3(0.4f, 1.6f, 17f), new Vector3(2.6f, 3.4f, 19.6f), 80f);
            At("10 gate shut", "Index", new Vector3(14f, 1.7f, 3f), new Vector3(20f, 2.2f, -8f));
            At("11 clouds", "Index", new Vector3(0f, 1.7f, -17f), new Vector3(30f, 14f, -60f), 75f);
            At("12 over the edge", "Index", new Vector3(0f, 1.7f, -18f), new Vector3(20f, -14f, -60f), 75f);
            At("13 underneath", "Index", new Vector3(24f, -14f, -24f), new Vector3(0f, -8f, 0f));
            At("14 webring", "Index", new Vector3(-7f, 1.8f, -7f), new Vector3(-11.9f, 1.8f, -11.9f));
            At("15 ozymandias", "Index", Edge(Vector3.zero, 13.5f, 315f) + Vector3.up * 1.7f, Edge(Vector3.zero, 17f, 315f) + Vector3.up * 1.5f, 65f);
            At("16 quantum bunny", "Index", new Vector3(-4.5f, 1.3f, 3.5f), new Vector3(-7.5f, 0.3f, 6.5f), 55f);
            At("17 attendee guide", "Index", new Vector3(-1.6f, 1.65f, -15.2f), new Vector3(-3.4f, 1.4f, -12.2f), 60f);
            At("18 floor", "Index", new Vector3(11f, 2.2f, 0f), new Vector3(6f, 0f, 3f), 75f);
            At("20 night arriving", "Index", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 3f, 0f));
            At("21 night wide", "Index", new Vector3(15f, 7f, -15f), new Vector3(0f, 0f, 2f), 75f);
            At("22 night camp", "Index", new Vector3(1f, 2.3f, 4f), new Vector3(6f, 0.5f, 10.4f));
            At("23 night clouds", "Index", new Vector3(0f, 1.7f, -17f), new Vector3(30f, 14f, -60f), 75f);

            // A way, from the gate on: its bridge, the house at the end of it, the hall.
            void Way(string name, string room, int side, int slot)
            {
                int gate = GateOf(room, side, slot);
                Vector3 Tile(int n) => islands.TileAt(islands.OutX(gate, n), islands.OutZ(gate, n));
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                Vector3 up = Vector3.up * 1.65f;
                Still(kit, review, name + " a bridge", Tile(1) + turn * new Vector3(-1f, 1.65f, -5.5f), Tile(2) + up, 75f);
                Still(kit, review, name + " b vestibule", Tile(2) + turn * new Vector3(1.2f, 1.65f, -3f), Tile(2) + turn * new Vector3(-1.6f, 1.5f, 0f), 80f);
                Still(kit, review, name + " c passage", Tile(2) + turn * new Vector3(-0.6f, 1.65f, 0f), Tile(2) + turn * new Vector3(3f, 1.5f, 0f), 80f);
                Still(kit, review, name + " d way out", Tile(2) + turn * new Vector3(2.4f, 1.65f, 1.2f), Tile(2) + turn * new Vector3(0f, 1.5f, 4f), 80f);
                if (islands.turns[(islands.began[gate] ? gate : islands.other[gate]) * Islands.Longest] == 0) return;
                int out_ = islands.began[gate] ? islands.turns[gate * Islands.Longest] - 1 : side;
                Still(kit, review, name + " e hall", Tile(3) + turn * new Vector3(0.8f, 1.65f, -3.2f), Tile(3) + turn * new Vector3(0f, 1.6f, 4f), 80f);
                Still(kit, review, name + " f hall back", Tile(3) + Quaternion.Euler(0f, out_ * 90f, 0f) * new Vector3(0.8f, 1.65f, 3.2f), Tile(3) + turn * new Vector3(0f, 1.9f, 0f), 80f);
            }
            Way("30 to blog", "Index", N, 2);
            Way("31 to tests", "Index", E, 2);
            Way("32 to moloch", "Blog", N, 2);
            Way("33 to vrchat", "Index", W, 2);
            Way("34 to steam", "Blog", E, 3);
            // A panel of each style, shut.
            foreach (Style style in Styles)
            {
                Room room = _rooms.First(each => each.Style == style.Name);
                Transform panel = room.Node.GetComponentsInChildren<Transform>(true).First(each => each.name == "Panel");
                Vector3 front = panel.TransformPoint(new Vector3(-0.35f, 0.35f, -1.2f));
                Still(kit, review, "78 panel " + style.Name, front, panel.position, 55f);
            }
            Still(kit, review, "39 backstage", new Vector3(90f, -60f, -170f), new Vector3(0f, -20f, 60f), 75f);

            At("40 blog", "Blog", new Vector3(0f, 1.7f, -13f), new Vector3(0f, 1.6f, 6f), 80f);
            At("41 blog case", "Blog", new Vector3(4f, 1.7f, 7f), new Vector3(8.4f, 1.8f, 12.4f), 75f);
            At("42 blog wide", "Blog", new Vector3(-13f, 7f, -11f), new Vector3(2f, 0f, 3f), 80f);
            At("43 board games", "Board Games", new Vector3(6f, 1.7f, -1.5f), new Vector3(-6f, 1.2f, 2f), 80f);
            At("44 board games wide", "Board Games", new Vector3(15f, 6f, -10f), new Vector3(0f, 0f, 2f), 75f);
            At("45 steam", "Steam", new Vector3(13.4f, 2f, -3f), new Vector3(0f, 1f, 1f), 80f);
            At("46 goodreads", "Goodreads", new Vector3(0f, 1.8f, -9.5f), new Vector3(0f, 1f, 4f), 80f);
            At("47 vndb", "Vndb", new Vector3(2f, 1.7f, -2f), new Vector3(-2.6f, 1.2f, 2.6f));
            At("48 moloch", "Moloch", new Vector3(-0.6f, 1.75f, -3.8f), new Vector3(0.6f, 1.1f, 2f), 75f);
            At("49 moloch paper", "Moloch", new Vector3(0.4f, 1.75f, -0.55f), new Vector3(0.4f, 0.8f, 0.2f), 60f);
            At("50 moloch country", "Moloch", new Vector3(-10f, 1.8f, -9f), new Vector3(2f, 2f, 2f), 80f);
            At("51 moloch hills", "Moloch", new Vector3(3.9f, 1.75f, 3.9f), new Vector3(12f, 2.4f, 14f), 75f);
            At("52 seized", "Notice of Seizure", new Vector3(1.5f, 1.7f, -9f), new Vector3(0f, 2.2f, 5f), 75f);
            At("53b goat", "Cohost", new Vector3(3.2f, 1.7f, 5.6f), new Vector3(5f, 1.6f, 9f), 55f);
            At("53 cohost", "Cohost", new Vector3(-4f, 1.8f, -9.5f), new Vector3(0f, 1.8f, 0f), 80f);
            At("54 style", "Style", new Vector3(-9f, 2.6f, 4.4f), new Vector3(0f, 1.2f, 0f), 80f);
            At("55 games", "Games", new Vector3(-6f, 1.9f, -7f), new Vector3(0.5f, 1.4f, 2f), 80f);
            At("55b cabinet", "Games", new Vector3(0.7f, 1.6f, 3.4f), new Vector3(1.2f, 1.3f, 6f), 70f);
            At("55c claw", "Games", new Vector3(-7f, 1.7f, 2.6f), new Vector3(-9.8f, 1.3f, 3.4f), 60f);
            At("54b style bench", "Style", new Vector3(0f, 1.75f, -2.9f), new Vector3(0f, 1.1f, 0.5f), 75f);
            At("54c style brief", "Style", new Vector3(3.6f, 1.7f, 2.6f), new Vector3(7.4f, 1.8f, 7.4f), 75f);
            At("54d style palettes", "Style", new Vector3(3.6f, 1.7f, -2.6f), new Vector3(7.4f, 1.8f, -7.4f), 75f);
            At("56 guestbook", "Guestbook", new Vector3(-8f, 2.4f, -6f), new Vector3(0f, 1f, 1f), 80f);
            At("56b guestbook behind", "Guestbook", new Vector3(0f, 1.9f, 0.4f), new Vector3(6f, 1f, 4f), 80f);
            At("56c guestbook paver", "Guestbook", new Vector3(-1.5f, 1.9f, 0.4f), new Vector3(-6f, 0.8f, 4f), 80f);
            At("57 licenses", "Licenses", new Vector3(1f, 1.8f, -5f), new Vector3(0f, 1.7f, 6f), 80f);
            At("58 theater", "Theater", new Vector3(0f, 2.5f, 9f), new Vector3(0f, 2.5f, -8f), 75f);
            At("59 stalls", "VRChat", new Vector3(16f, 1.9f, 0f), new Vector3(-8f, 1.6f, 0f), 75f);
            At("60 apartment gate", "VRChat", new Vector3(-6f, 1.8f, 5f), new Vector3(-8f, 2.4f, 12f), 75f);
            At("61 avatars", "Avatars", new Vector3(15f, 2.2f, -3f), new Vector3(0f, 1.5f, 0f), 80f);
            At("62 avatars ring", "Avatars", new Vector3(-4f, 2f, 4f), new Vector3(4f, 1.2f, 14f), 80f);
            At("63 range", "Range", new Vector3(0f, 2.4f, -7.5f), new Vector3(0f, 1.2f, 3f), 80f);
            At("64 utopiya", "Utopiya", new Vector3(1.5f, 1.7f, 4.5f), new Vector3(0f, 3.2f, -5.4f), 65f);
            At("65 lazuli", "Lazuli", new Vector3(-0.6f, 1.6f, -2.4f), new Vector3(0f, 1.2f, 0.6f));
            At("66 yard", "Yard", new Vector3(8f, 4f, -9f), new Vector3(0f, 0.5f, 0f), 80f);
            At("67 power", "Power", new Vector3(-8f, 3f, -6f), new Vector3(0f, 1.5f, 1f), 80f);
            At("68 water", "Water", new Vector3(-8f, 3f, -6f), new Vector3(0f, 1.5f, 1f), 80f);
            At("69 translation", "Translation", new Vector3(-8f, 3f, -6f), new Vector3(0f, 1.5f, 1f), 80f);
            At("70 coherence", "Coherence", new Vector3(-9f, 3f, -9f), new Vector3(0f, 1.5f, 1f), 80f);
            At("71 attention", "Attention", new Vector3(-9f, 3f, -9f), new Vector3(0f, 1.5f, 1f), 80f);
            At("73 power board", "Power", new Vector3(-4.6f, 1.7f, -1.6f), new Vector3(-6.4f, 1.1f, -4.4f), 70f);
            At("74 attention table", "Attention", new Vector3(2.5f, 2.2f, -4f), new Vector3(0f, 0.9f, 0f), 70f);
            At("75 coherence near", "Coherence", new Vector3(3.6f, 1.7f, -5.5f), new Vector3(-0.5f, 1.8f, 0f), 80f);
            At("76 index without power", "Index", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 3f, 0f));
            At("76 index without water", "Index", new Vector3(5f, 2f, -8f), new Vector3(0f, 0.5f, 2f), 75f);
            At("76 index without coherence", "Index", new Vector3(5f, 2f, -13f), new Vector3(0f, 1.5f, 2f), 75f);
            At("77 blog without translation", "Blog", new Vector3(4f, 1.7f, 7f), new Vector3(8.4f, 1.8f, 12.4f), 75f);
            At("77 coherence without coherence", "Coherence", new Vector3(3.6f, 1.7f, -5.5f), new Vector3(-0.5f, 1.8f, 0f), 80f);
            At("77 attention without attention", "Attention", new Vector3(2.5f, 2.2f, -4f), new Vector3(0f, 0.9f, 0f), 70f);
            At("76 index without attention", "Index", new Vector3(0f, 1.7f, 6f), new Vector3(-14f, 6f, 24f), 85f);
            At("79 cabbages without coherence", "Index", new Vector3(0f, 1.7f, 0f), new Vector3(4f, 7f, 9f), 80f);
            At("79 large", "Index", new Vector3(8f, 1.7f, 8f), new Vector3(8f + 6.2f, 3.4f, 8f + 7.9f), 50f);
            At("04 tool bench", "Index", new Vector3(9.9f, 1.75f, 11.5f), new Vector3(11.4f, 0.95f, 13.2f), 65f);
            At("45b engine", "Steam", new Vector3(2.6f, 1.8f, -4.6f), new Vector3(5f, 1.2f, 0f), 65f);
            At("46b heaps", "Goodreads", new Vector3(3.6f, 1.8f, -9f), new Vector3(-1f, 0.8f, 1f), 75f);
            At("47b word box", "Vndb", new Vector3(6f, 1.7f, -2.2f), new Vector3(6f, 1.1f, 2.6f), 75f);
            At("72 night stalls", "VRChat", new Vector3(16f, 1.9f, 0f), new Vector3(-8f, 1.6f, 0f), 75f);

            // The light rooms and the lab stand where they stood round the town's plaza, which is
            // now at this spot in the Tests (WorldBuild.Tests).
            Vector3 t = new Vector3(2f, 0f, 1.5f);
            At("80 lab", "Tests", t + new Vector3(10.2f, 2.4f, -0.4f), t + new Vector3(21f, 0.9f, 2.5f), 60f);
            At("81 light rooms", "Tests", t + new Vector3(-11f, 2.2f, -9.5f), t + new Vector3(-18f, 1.8f, -14.5f), 60f);
            At("82 gallery", "Tests", t + new Vector3(13.5f, 2f, -10.5f), t + new Vector3(17.5f, 1.2f, -17f), 60f);
            At("83 volume room", "Tests", t + new Vector3(-30.75f, 1.6f, -15f), t + new Vector3(-30.75f, 1.3f, -19.3f));
            At("84 chrome", "Tests", t + new Vector3(-30.3f, 1.35f, -17.0f), t + new Vector3(-31.55f, 1.2f, -18.2f), 50f);
            At("85 panes", "Tests", t + new Vector3(12.8f, 1.5f, -14f), t + new Vector3(12.8f, 1.2f, -17f), 60f);

            // Views for the flicker finder only (WorldFlicker), never taken as stills unless asked
            // for: from near and middling, where floors meet floors and signs stand on them.
            to = kit.Node(world, "Flicker");
            to.tag = "EditorOnly";
            At("f index 5m", "Index", new Vector3(-1.5f, 1.7f, -9f), new Vector3(0f, 0.3f, -3f), 60f);
            At("f index 30m", "Index", new Vector3(3f, 2.4f, -18f), new Vector3(0f, 0.3f, 12f), 60f);
            At("f blog", "Blog", new Vector3(0f, 1.7f, -12f), new Vector3(0f, 0.5f, 2f), 60f);
            At("f street 15m", "VRChat", new Vector3(16f, 2.5f, 0f), new Vector3(-8f, 1f, 0f), 60f);
            At("f lab floor", "Tests", t + new Vector3(12f, 1.7f, 4f), t + new Vector3(20f, 0f, -3f), 60f);
            At("f lab 25m", "Tests", t + new Vector3(-2f, 5f, -18f), t + new Vector3(19f, 0.5f, 0f), 60f);
            At("f moloch", "Moloch", new Vector3(-9f, 1.7f, -9f), new Vector3(0f, 0.6f, 0f), 60f);
            At("f sky", "Index", new Vector3(0f, 1.7f, -14f), new Vector3(0f, 30f, 60f), 90f);
        }

        private static void Still(WorldKit kit, GameObject review, string name, Vector3 from, Vector3 at, float fieldOfView = 60f)
        {
            GameObject holder = kit.Node(review, name, from);
            holder.transform.rotation = Quaternion.LookRotation(at - from, (at - from).normalized == Vector3.down ? Vector3.forward : Vector3.up);
            var camera = kit.Get<Camera>(holder);
            camera.enabled = false;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1000f;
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

            // The rooms, ways, sky and light a visitor standing at each camera would have: the
            // world's own code works that out here too. "night" in a name is after dark.
            DayNight dayNight = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<DayNight>(true)).First();
            Islands islands = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Islands>(true)).First();
            islands.Apply();
            Mains mains = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Mains>(true)).First();

            const int width = 1600, height = 900;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var written = new List<string>();
            foreach (Camera camera in cameras)
            {
                islands.Look(camera.transform.position);
                int sky = islands.here >= 0 ? islands.skyOf[islands.here] : 0;
                dayNight.Pose(sky == 0 ? camera.name.Contains("night") ? 1 : 0 : sky + 1);

                // "without power" in a name: with that main cut off.
                int cut = System.Array.FindIndex(WorldBuild.Supplies, supply => camera.name.Contains("without " + supply.name.ToLowerInvariant()));
                mains.Pose(cut);
                Shader.SetGlobalVector("_UdonFaults", new Vector4(cut == Mains.Power ? 1f : 0f, cut == Mains.Water ? 1f : 0f, cut == Mains.Translation ? 1f : 0f, cut == Mains.Attention ? 1f : 0f));
                Shader.SetGlobalFloat("_UdonIncoherence", cut == Mains.Coherence ? 1f : 0f);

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

            mains.Pose(-1);
            Shader.SetGlobalVector("_UdonFaults", Vector4.zero);
            Shader.SetGlobalFloat("_UdonIncoherence", 0f);
            dayNight.Pose(0);
            Object.DestroyImmediate(picture);
            target.Release();
            Object.DestroyImmediate(target);
            return $"review: {written.Count} stills in {Folder}\n  " + string.Join("\n  ", written);
        }
    }
}

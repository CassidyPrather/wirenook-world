using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Finds flicker by looking at what is drawn, not at the geometry.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldFlicker.Find
    ///
    /// Every view (the review stills and the flicker views, World/Review and World/Flicker) is drawn
    /// into an id picture: each renderer in a flat colour of its own, with the cull, depth write and
    /// lift its material draws with. It is drawn three times with near planes a percent or so apart.
    /// Where two faces are told apart by depth with room to spare, the same renderer wins a pixel
    /// every time. Where they are not (two faces in one plane, a lift that only just wins, a gap
    /// smaller than the depth buffer can see at that distance), which one wins depends on rounding,
    /// and moving the near plane changes the rounding. Moving the near plane moves nothing on the
    /// screen, so an edge never counts. Each view is drawn so at the two near planes a client may
    /// use, 0.01 m (VRChat's own camera) and 0.05 m (the world's reference camera).
    ///
    /// Ids are draws (a renderer's submesh), so a pair of faces of one material that looks the same
    /// in one plane whichever wins can be told from a fight that shows; those are listed, not failed.
    ///
    /// A pair of renderers whose faces cross each other (a rock in the ground) changes a line of
    /// pixels where they meet, and that is not flicker. A fight is a patch: what counts is the
    /// pixels that change with at least three changed neighbours. A pair with more than
    /// <see cref="Allowed"/> of those, in any view, fails the run.
    ///
    /// Writes dist/world-review/flicker/report.txt, and for each view with any change a picture of
    /// where (red on the id picture, darkened).
    /// </summary>
    public static class WorldFlicker
    {
        public const string Folder = WorldReview.Folder + "/flicker";

        /// <summary>Patch pixels a pair may change in one view before it counts as a fight.</summary>
        public const int Allowed = 12;

        private const int Width = 1280, Height = 720;
        private static readonly float[] Nears = { 0.01f, 0.05f };
        private static readonly float[] Nudges = { 1f, 1.0137f, 0.9871f };

        private sealed class Draw
        {
            public Renderer Renderer;
            public int Submesh;
            public Material Id;
            public Texture Mask;
            public Vector4 MaskScale;
            public float Cutoff;
            public bool WritesDepth;
            public int Queue;
            public int Index;
            public Material Material;
        }

        public static string Find()
        {
            return Find("");
        }

        /// <summary>Only the views whose name contains that text.</summary>
        public static string Find(string only)
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            foreach (string old in Directory.GetFiles(Folder, "*.png")) File.Delete(old);

            Camera[] views = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Where(camera => camera.transform.parent != null &&
                                 (camera.transform.parent.name == "Review" || camera.transform.parent.name == "Flicker") &&
                                 camera.name.Contains(only))
                .OrderBy(camera => camera.name, StringComparer.Ordinal)
                .ToArray();

            var materials = new Dictionary<string, Material>();
            List<Draw> draws = Draws(scene, materials);

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { antiAliasing = 1, filterMode = FilterMode.Point };
            target.Create();
            var picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var holder = new GameObject("Flicker Camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.renderingPath = RenderingPath.Forward;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.targetTexture = target;
            var commands = new CommandBuffer { name = "flicker ids" };
            Record(commands, draws);
            camera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, commands);

            var report = new StringBuilder();
            var worst = new Dictionary<string, int>();
            var alikeWorst = new Dictionary<string, int>();
            int failing = 0;
            try
            {
                foreach (Camera view in views)
                {
                    foreach (float near in Nears)
                    {
                        camera.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
                        camera.fieldOfView = view.fieldOfView;
                        camera.aspect = (float)Width / Height;
                        camera.farClipPlane = 600f;

                        var shots = new List<int[]>();
                        foreach (float nudge in Nudges)
                        {
                            camera.nearClipPlane = near * nudge;
                            camera.Render();
                            RenderTexture.active = target;
                            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                            picture.Apply();
                            RenderTexture.active = null;
                            shots.Add(picture.GetPixels32().Select(Id).ToArray());
                        }

                        int[] reference = shots[0];
                        var changed = new bool[reference.Length];
                        var other = new int[reference.Length];
                        for (int s = 1; s < shots.Count; s++)
                        {
                            int[] shot = shots[s];
                            for (int p = 0; p < reference.Length; p++)
                            {
                                if (shot[p] == reference[p] || changed[p]) continue;
                                changed[p] = true;
                                other[p] = shot[p];
                            }
                        }

                        var pairs = new Dictionary<string, int[]>();
                        int total = 0, patches = 0;
                        for (int y = 0; y < Height; y++)
                        {
                            for (int x = 0; x < Width; x++)
                            {
                                int p = y * Width + x;
                                if (!changed[p]) continue;
                                total++;
                                int neighbours = 0;
                                for (int dy = -1; dy <= 1; dy++)
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    if (dx == 0 && dy == 0) continue;
                                    int nx = x + dx, ny = y + dy;
                                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                                    if (changed[ny * Width + nx]) neighbours++;
                                }

                                string key = Pair(draws, reference[p], other[p], out bool alike);
                                if (!pairs.TryGetValue(key, out int[] count)) pairs[key] = count = new int[3];
                                count[2] = alike ? 1 : 0;
                                count[0]++;
                                if (neighbours >= 3)
                                {
                                    count[1]++;
                                    patches++;
                                }
                            }
                        }

                        string label = $"{view.name} @ near {near:0.00}";
                        report.Append($"{label}: {total} pixels change, {patches} in patches\n");
                        foreach (KeyValuePair<string, int[]> pair in pairs.OrderByDescending(entry => entry.Value[1]).ThenByDescending(entry => entry.Value[0]).Take(12))
                        {
                            // Two faces of one material that lays its texture by where it is in the
                            // world (or has none), in one plane: whichever wins, the pixel is the same.
                            bool unseen = pair.Value[2] == 1;
                            bool fight = pair.Value[1] > Allowed && !unseen;
                            report.Append($"  {(fight ? "FIGHT" : unseen && pair.Value[1] > Allowed ? "alike" : "     ")} {pair.Value[1],6} patch / {pair.Value[0],6}  {pair.Key}\n");
                            if (unseen && pair.Value[1] > Allowed)
                                alikeWorst[pair.Key] = Math.Max(alikeWorst.TryGetValue(pair.Key, out int seen) ? seen : 0, pair.Value[1]);
                            if (fight)
                            {
                                failing++;
                                worst[pair.Key] = Math.Max(worst.TryGetValue(pair.Key, out int known) ? known : 0, pair.Value[1]);
                            }
                        }

                        if (total > 0) Picture(reference, changed, Folder + "/" + view.name.Replace(' ', '-') + $"-near{near * 100f:00}.png");
                    }
                }
            }
            finally
            {
                camera.RemoveAllCommandBuffers();
                commands.Release();
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(picture);
                target.Release();
                Object.DestroyImmediate(target);
                foreach (Material material in materials.Values) Object.DestroyImmediate(material);
            }

            var summary = new StringBuilder();
            summary.Append($"flicker: {views.Length} views at near planes {string.Join(" and ", Nears.Select(n => n.ToString("0.00")))} m, {draws.Count} draws; ");
            summary.Append(failing == 0 ? "no fights\n" : $"{failing} fights between {worst.Count} pairs:\n");
            foreach (KeyValuePair<string, int> pair in worst.OrderByDescending(entry => entry.Value))
                summary.Append($"  {pair.Value,6}  {pair.Key}\n");
            if (alikeWorst.Count > 0)
            {
                summary.Append($"  and {alikeWorst.Count} pairs that change pixels between faces drawn alike, which shows nothing:\n");
                foreach (KeyValuePair<string, int> pair in alikeWorst.OrderByDescending(entry => entry.Value))
                    summary.Append($"  {pair.Value,6}  {pair.Key}\n");
            }
            File.WriteAllText(Folder + "/report.txt", summary + "\n" + report, new UTF8Encoding(false));
            string result = summary + $"  (each view in {Folder}/report.txt)";
            if (failing > 0 && Environment.GetEnvironmentVariable("WIRENOOK_FLICKER_REPORT_ONLY") != "1")
                throw new InvalidOperationException(result);
            return result;
        }

        /// <summary>Which draw wins one pixel of one view at each near plane tried: for looking into a fight the finder reports.</summary>
        public static string Probe(string view, string x, string y)
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            Camera found = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)).First(camera => camera.name == view);
            var materials = new Dictionary<string, Material>();
            List<Draw> draws = Draws(scene, materials);
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var holder = new GameObject("Probe") { hideFlags = HideFlags.HideAndDontSave };
            var camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowMSAA = false;
            camera.targetTexture = target;
            var commands = new CommandBuffer();
            Record(commands, draws);
            camera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, commands);
            camera.transform.SetPositionAndRotation(found.transform.position, found.transform.rotation);
            camera.fieldOfView = found.fieldOfView;
            camera.farClipPlane = 600f;
            var lines = new StringBuilder();
            int px = int.Parse(x), py = int.Parse(y);
            foreach (float near in Nears)
            foreach (float nudge in Nudges)
            {
                camera.nearClipPlane = near * nudge;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                int id = Id(picture.GetPixel(px, py));
                lines.Append($"near {near * nudge:0.0000}: {id} {Name(id == 0 ? null : draws[id - 1])} ({(id == 0 ? "" : draws[id - 1].Material.name)})\n");
            }

            Object.DestroyImmediate(holder);
            commands.Release();
            target.Release();
            return lines.ToString();
        }

        private static int Id(Color colour)
        {
            return Id((Color32)colour);
        }

        private static int Id(Color32 colour)
        {
            return colour.r | (colour.g << 8) | (colour.b << 16);
        }

        private static string Pair(List<Draw> draws, int a, int b, out bool alike)
        {
            Draw first = a == 0 ? null : draws[a - 1], second = b == 0 ? null : draws[b - 1];
            alike = first != null && second != null && first.Material == second.Material && DrawnByPlace(first.Material);
            string one = Name(first), two = Name(second);
            return string.CompareOrdinal(one, two) <= 0 ? one + " <> " + two : two + " <> " + one;
        }

        private static string Name(Draw draw)
        {
            if (draw == null) return "(sky)";
            string path = WorldKit.Path(draw.Renderer.gameObject);
            return draw.Renderer.sharedMaterials.Length > 1 ? path + "#" + draw.Submesh : path;
        }

        /// <summary>Whether a material looks the same on any two faces in one plane: no texture, or one laid by where it is in the world.</summary>
        private static bool DrawnByPlace(Material material)
        {
            string shader = material.shader != null ? material.shader.name : "";
            if (shader == "Wirenook/World/Stone") return true;
            return !material.HasProperty("_MainTex") || material.mainTexture == null;
        }

        /// <summary>Every renderer the world draws, as the draws the id picture is made of: opaque first, then what writes no depth.</summary>
        private static List<Draw> Draws(Scene scene, Dictionary<string, Material> materials)
        {
            Shader shader = Shader.Find("Hidden/Wirenook/World/FlickerId");
            if (shader == null) throw new InvalidOperationException("the flicker id shader is missing");

            var renderers = new List<Renderer>();
            var draws = new List<Draw>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (WorldKit.IsFar(renderer)) continue;
                    if (!renderer.enabled || renderer is ParticleSystemRenderer || EditorOnly(renderer.transform)) continue;
                    if (renderer.GetComponent<VRC.SDK3.Components.VRCMirrorReflection>() != null) continue;
                    renderers.Add(renderer);
                    int index = renderers.Count;
                    Material[] shared = renderer.sharedMaterials;
                    for (int submesh = 0; submesh < shared.Length; submesh++)
                    {
                        Material material = shared[submesh];
                        if (material == null) continue;
                        draws.Add(Describe(renderer, submesh, material, index, shader, materials));
                    }
                }
            }

            // Each draw's id is its place in the order it is drawn in.
            List<Draw> ordered = draws.OrderBy(draw => draw.WritesDepth ? 0 : 1).ThenBy(draw => draw.Queue).ThenBy(draw => draw.Index).ThenBy(draw => draw.Submesh).ToList();
            for (int i = 0; i < ordered.Count; i++) ordered[i].Index = i + 1;
            return ordered;
        }

        private static bool EditorOnly(Transform transform)
        {
            for (Transform at = transform; at != null; at = at.parent)
                if (at.CompareTag("EditorOnly")) return true;
            return false;
        }

        private static Draw Describe(Renderer renderer, int submesh, Material material, int index, Shader shader, Dictionary<string, Material> materials)
        {
            string name = material.shader != null ? material.shader.name : "";
            bool text = name == "Wirenook/World/Text";
            int queue = material.renderQueue;
            bool writes = material.HasProperty("_ZWrite") ? material.GetFloat("_ZWrite") > 0.5f : queue < (int)RenderQueue.GeometryLast + 1 && !text;
            float cull = material.HasProperty("_Cull") ? material.GetFloat("_Cull") : (float)CullMode.Back;
            float factor = 0f, units = 0f;
            if (text)
            {
                factor = -1f;
                units = WorldKit.LiftWords;
            }
            else if (material.HasProperty("_Lift"))
            {
                factor = material.HasProperty("_LiftSlope") ? material.GetFloat("_LiftSlope") : 0f;
                units = material.GetFloat("_Lift");
            }

            float cutoff = 0f;
            if (text) cutoff = 0.5f;
            else if (material.HasProperty("_Cutoff") && material.mainTexture != null) cutoff = material.GetFloat("_Cutoff");

            string key = $"{cull}/{(writes ? 1 : 0)}/{factor}/{units}";
            if (!materials.TryGetValue(key, out Material id))
            {
                id = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                id.SetFloat("_Cull", cull);
                id.SetFloat("_ZWrite", writes ? 1f : 0f);
                id.SetFloat("_OffsetFactor", factor);
                id.SetFloat("_OffsetUnits", units);
                materials[key] = id;
            }

            Vector2 scale = material.HasProperty("_MainTex") ? material.mainTextureScale : Vector2.one;
            Vector2 offset = material.HasProperty("_MainTex") ? material.mainTextureOffset : Vector2.zero;
            return new Draw
            {
                Renderer = renderer,
                Submesh = submesh,
                Id = id,
                Mask = cutoff > 0f ? material.mainTexture : null,
                MaskScale = new Vector4(scale.x, scale.y, offset.x, offset.y),
                Cutoff = cutoff,
                WritesDepth = writes,
                Queue = queue,
                Index = index,
                Material = material,
            };
        }

        private static void Record(CommandBuffer commands, List<Draw> draws)
        {
            commands.ClearRenderTarget(true, true, Color.clear);
            foreach (Draw draw in draws)
            {
                // A vector, not a colour: a colour would be taken from gamma to linear on the way.
                commands.SetGlobalVector("_WnId", new Vector4((draw.Index & 255) / 255f, ((draw.Index >> 8) & 255) / 255f, ((draw.Index >> 16) & 255) / 255f, 1f));
                commands.SetGlobalFloat("_WnCutoff", draw.Cutoff);
                if (draw.Mask != null) commands.SetGlobalTexture("_WnMask", draw.Mask);
                commands.SetGlobalVector("_WnMask_ST", draw.MaskScale);
                commands.DrawRenderer(draw.Renderer, draw.Id, draw.Submesh, 0);
            }
        }

        /// <summary>The id picture darkened, with every pixel that changed in red.</summary>
        private static void Picture(int[] ids, bool[] changed, string path)
        {
            var colours = new Color32[ids.Length];
            for (int p = 0; p < ids.Length; p++)
            {
                if (changed[p])
                {
                    colours[p] = new Color32(255, 30, 30, 255);
                    continue;
                }

                uint hash = (uint)ids[p] * 2654435761u;
                byte shade = (byte)(ids[p] == 0 ? 0 : 40 + (hash >> 24) % 90);
                colours[p] = new Color32(shade, (byte)(shade * 0.9f), (byte)(shade * 1.1f > 255 ? 255 : shade * 1.1f), 255);
            }

            var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            image.SetPixels32(colours);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Wirenook.Coherence.Editor;

namespace Wirenook.World.Editor
{
    /// <summary>The press kit: the bench, the brief, the palettes and the mark.</summary>
    public static partial class WorldBuild
    {
        private static readonly string[] BenchSurfaces =
        {
            "marble", "marble-lilac", "marble-rose", "marble-navy", "marble-amber", "marble-green", "onyx-teal", "terrazzo", "terrazzo-night", "plaster",
            "checker", "mosaic", "parquet", "carpet", "plate", "concrete", "asphalt", "tactile",
        };

        /// <summary>
        /// /style/: a bench with one thing on it, and everything the world is made of to make it out
        /// of (StyleBench.cs). Round it the designer's brief, the palettes and the mark, as the page has them.
        /// </summary>
        private static void StyleKit(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "terrazzo"));
            SiteSpec site = ReadSite();
            Bench(kit, page, site);
            Brief(kit, page, site);
            Palettes(kit, page, site);

            // The mark, as it is on the home page's pylon, on its own dark ground.
            GameObject board = kit.Node(page, "Mark", new Vector3(-7.4f, 0f, -7.4f), new Vector3(0f, 225f, 0f));
            BoardFrame(kit, board, "style-mark-board", new Vector2(3.6f, 3.2f), "night-0");
            kit.Card(board, "Logo", kit.Pane("site-logo", Color.white, "site/logo", (int)RenderQueue.Transparent, BlendMode.One, BlendMode.One, false, 0f, true),
                new Vector3(0f, 2.15f, -0.06f), new Vector2(2.9f, 2.9f));

            // And slabs of the surfaces to walk round and look along.
            string[] samples = { "marble", "marble-rose", "marble-navy", "marble-amber", "marble-green", "onyx-teal", "mosaic", "plate" };
            for (int i = 0; i < samples.Length; i++)
            {
                float bearing = 23f + i / 2 * 90f + i % 2 * 44f;
                GameObject stand = kit.Node(page, "Sample " + samples[i], Round(bearing / 360f) * 9.7f, new Vector3(0f, bearing, 0f));
                kit.Box(stand, "Foot", kit.Grain("night-1"), new Vector3(0f, 0.15f, 0f), new Vector3(1.2f, 0.3f, 0.7f));
                kit.Box(stand, "Slab", kit.Surface(samples[i]), new Vector3(0f, 1.15f, 0f), new Vector3(1f, 1.7f, 0.16f));
            }
        }

        private static void Bench(WorldKit kit, GameObject page, SiteSpec site)
        {
            GameObject bench = kit.Node(page, "Bench");
            var plinth = new Shape();
            plinth.Prism(24, new Vector3(0f, 0f, 1.6f), 1.7f, 1.7f, 0.1f, "night-1");
            plinth.Prism(24, new Vector3(0f, 0.1f, 1.6f), 1.45f, 1.4f, 0.64f, "lilac-4");
            plinth.Prism(24, new Vector3(0f, 0.74f, 1.6f), 1.41f, 1.41f, 0.03f, "orange", 0.6f);
            // The desk: a foot, and a board that leans towards whoever stands at it.
            var lean = new Vector3(48f, 0f, 0f);
            var deskAt = new Vector3(0f, 0.95f, -1.8f);
            plinth.Box(new Vector3(0f, 0.36f, -1.72f), new Vector3(2.6f, 0.72f, 0.34f), "night-1", 0f, 0.92f);
            plinth.At(deskAt, lean);
            plinth.Box(new Vector3(0f, 0f, 0.05f), new Vector3(3.7f, 1.02f, 0.08f), "brass");
            plinth.Box(new Vector3(0f, 0f, 0.005f), new Vector3(3.58f, 0.9f, 0.03f), "night-4");
            plinth.Home();
            Stands(kit, bench, "Drawn", plinth, "style-bench");
            Solid(kit, bench, "Plinth Wall", new Vector3(0f, 0.38f, 1.6f), new Vector3(2.4f, 0.76f, 2.4f));
            Solid(kit, bench, "Desk Wall", new Vector3(0f, 0.4f, -1.6f), new Vector3(3.4f, 0.8f, 0.3f));

            GameObject holder = kit.Node(bench, "Shown", new Vector3(0f, 0.77f, 1.6f));
            GameObject shown = kit.Drawn(holder, "Thing", WorldProps.Get("stanford-bunny"), kit.Mat(kit.Surface("marble")), Vector3.up * 1.15f);
            shown.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var made = kit.Udon<StyleBench>(bench);
            made.shown = shown.GetComponent<MeshFilter>();
            made.skin = shown.GetComponent<MeshRenderer>();

            Material[] skins = BenchSurfaces.Select(name => kit.Mat(kit.Surface(name))).ToArray();
            made.pictures = skins.Select(skin => skin.GetTexture("_MainTex")).ToArray();
            made.maps = skins.Select(skin => skin.GetTexture("_Map")).ToArray();
            made.densities = skins.Select(skin => skin.GetFloat("_Density")).ToArray();
            made.loose = skins.Select(skin => skin.GetFloat("_Loose") > 0.5f).ToArray();

            // The things that are not worked out, each brought to the size of the ones that are.
            Mesh[] models = { WorldProps.Get("stanford-bunny"), Still(5), Still(3), Ball(), Solid20(), Cube() };
            made.models = models;
            made.modelScale = models.Select(mesh => 1.9f / Longest(mesh)).ToArray();
            made.modelFoot = models.Select((mesh, i) => 1.15f - mesh.bounds.center.y * made.modelScale[i]).ToArray();

            GameObject desk = kit.Node(bench, "Desk", deskAt, lean);
            void Press(GameObject on, int knob, int value, int step, string says)
            {
                var press = kit.Udon<StylePress>(on);
                press.bench = made;
                press.knob = knob;
                press.value = value;
                press.step = step;
                kit.Done(press, says);
            }
            GameObject Button(string name, Vector3 at, Vector3 size)
            {
                GameObject button = kit.Node(desk, name, at);
                kit.Get<BoxCollider>(button).size = size;
                return button;
            }

            for (int i = 0; i < BenchSurfaces.Length; i++)
            {
                var at = new Vector3(-1.66f + i % 6 * 0.19f, 0.2f - i / 6 * 0.2f, -0.03f);
                GameObject chip = kit.Box(desk, "Surface " + BenchSurfaces[i], kit.Surface(BenchSurfaces[i]), at, new Vector3(0.165f, 0.175f, 0.05f));
                Press(chip, StyleBench.Surface, i, 0, "Surface");
            }

            // White leaves a surface as it is; then the site's own colours, then the art's.
            var tints = new List<Color> { Color.white };
            foreach (string name in new[] { "sky", "ice", "cyan", "blue", "violet", "lavender", "pink", "magenta", "ink", "banana", "orange" }) tints.Add(WorldArt.Colour(name));
            foreach (string hex in site.palettes.SelectMany(row => row.colors))
                if (tints.All(tint => "#" + ColorUtility.ToHtmlStringRGB(tint).ToLowerInvariant() != hex)) tints.Add(Hex(hex));
            made.tints = tints.ToArray();
            var keys = new Shape();
            for (int i = 0; i < tints.Count; i++)
            {
                var at = new Vector3(-0.42f + i % 8 * 0.125f, 0.225f - i / 8 * 0.15f, -0.025f);
                keys.Box(at, new Vector3(0.105f, 0.125f, 0.04f), tints[i]);
                Press(Button("Tint " + i, at, new Vector3(0.115f, 0.14f, 0.05f)), StyleBench.Tint, i, 0, "Colour");
            }

            // What has a number: less, a track with a mark on it, more.
            (int knob, string says, string colour)[] numbers =
            {
                (StyleBench.Lobes, "Lobes", "glow-cyan"), (StyleBench.Round, "Thickness", "glow-cyan"), (StyleBench.Gloss, "Gloss", "glow-lavender"),
                (StyleBench.Relief, "Relief", "glow-lavender"), (StyleBench.Scale, "Scale", "glow-warm"), (StyleBench.Metal, "Metal", "glow-warm"),
            };
            made.marks = new Transform[StyleBench.Knobs];
            made.markLow = new Vector3(-0.26f, 0f, -0.055f);
            made.markHigh = new Vector3(0.26f, 0f, -0.055f);
            made.set = new[] { 1, 0, 0, 4, 4, 6, 3, 4, 0 };
            var mark = new Shape();
            mark.Box(Vector3.zero, new Vector3(0.035f, 0.1f, 0.05f), "orange", 0.8f);
            Mesh markMesh = mark.Save("style-mark");
            for (int i = 0; i < numbers.Length; i++)
            {
                (int knob, string says, string colour) = numbers[i];
                var at = new Vector3(1.23f, 0.34f - i * 0.135f, 0f);
                keys.Box(at + new Vector3(0f, 0f, -0.022f), new Vector3(0.56f, 0.022f, 0.02f), colour, 0.8f);
                foreach (int way in new[] { -1, 1 })
                {
                    Vector3 to = at + new Vector3(way * 0.4f, 0f, -0.03f);
                    keys.Box(to, new Vector3(0.11f, 0.11f, 0.05f), "lilac-4");
                    keys.Box(to + Vector3.back * 0.03f, new Vector3(0.07f, 0.018f, 0.02f), "ink");
                    if (way > 0)
                        foreach (int half in new[] { -1, 1 }) keys.Box(to + new Vector3(0f, half * 0.022f, -0.03f), new Vector3(0.018f, 0.026f, 0.02f), "ink");
                    Press(Button(says + (way < 0 ? " Less" : " More"), to, new Vector3(0.12f, 0.12f, 0.08f)), knob, 0, way, says + (way < 0 ? " -" : " +"));
                }
                GameObject row = kit.Node(desk, "Track " + says, at);
                made.marks[knob] = kit.Drawn(row, "Mark", markMesh, kit.PropMaterial(), Vector3.Lerp(made.markLow, made.markHigh, made.set[knob] / (StyleBench.Levels - 1f))).transform;
            }
            kit.Drawn(desk, "Keys", keys.Save("style-keys"), kit.PropMaterial(), Vector3.zero);

            // The shapes themselves, small, over the desk's far edge.
            var all = new List<Mesh> { Reckoned(made, 0), Reckoned(made, 1) };
            all.AddRange(models);
            for (int i = 0; i < all.Count; i++)
            {
                float small = 0.2f / Longest(all[i]);
                GameObject spot = kit.Node(bench, "Shape " + i, new Vector3(-1.4f + i * 0.4f, 1.42f, -1.44f));
                kit.Get<BoxCollider>(spot).size = Vector3.one * 0.22f;
                kit.Drawn(spot, "Little", all[i], kit.Mat(kit.Surface("marble-lilac")), -all[i].bounds.center * small, default, Vector3.one * small);
                Press(spot, StyleBench.Shape, i, 0, "Shape");
            }
            made.shown.sharedMesh = all[made.set[StyleBench.Shape]];
            kit.Done(made);
        }

        private static float Longest(Mesh mesh)
        {
            Vector3 size = mesh.bounds.size;
            return Mathf.Max(size.x, size.y, size.z);
        }

        /// <summary>A board on two legs, its face towards -Z: the frame, and the ground that things are put on at z -0.05.</summary>
        private static void BoardFrame(WorldKit kit, GameObject board, string mesh, Vector2 size, string ground)
        {
            var frame = new Shape();
            float middle = 0.55f + size.y * 0.5f;
            frame.Box(new Vector3(0f, middle, 0.06f), new Vector3(size.x + 0.16f, size.y + 0.16f, 0.12f), "brass");
            frame.Box(new Vector3(0f, middle, 0f), new Vector3(size.x, size.y, 0.06f), ground);
            foreach (int side in new[] { -1, 1 })
            {
                frame.Box(new Vector3(side * (size.x * 0.5f - 0.2f), 0.26f, 0.06f), new Vector3(0.12f, 0.5f, 0.1f), "brass");
                frame.Box(new Vector3(side * (size.x * 0.5f - 0.2f), 0.03f, 0.06f), new Vector3(0.3f, 0.06f, 0.8f), "brass");
            }
            Stands(kit, board, "Frame", frame, mesh);
            Solid(kit, board, "Wall", new Vector3(0f, middle, 0.05f), new Vector3(size.x + 0.16f, size.y + 1.1f, 0.2f));
        }

        private static void Brief(WorldKit kit, GameObject page, SiteSpec site)
        {
            GameObject board = kit.Node(page, "Brief", new Vector3(7.4f, 0f, 7.4f), new Vector3(0f, 45f, 0f));
            BoardFrame(kit, board, "style-brief-board", new Vector2(4.2f, 2.5f), "orange");
            float y = 2.85f;
            for (int i = 0; i < site.brief.points.Length; i++)
            {
                GameObject words = kit.Words(board, "Point " + i, "* " + site.brief.points[i], new Vector3(-1.95f, y, -0.05f), 0.16f, "night-0", default, TextAnchor.UpperLeft, 46);
                y -= words.GetComponent<TextMesh>().text.Split('\n').Length * 0.16f * 1.15f + 0.12f;
            }
            kit.Words(board, "By", site.brief.by, new Vector3(1.95f, 0.7f, -0.05f), 0.11f, "ink", default, TextAnchor.MiddleRight);
        }

        private static void Palettes(WorldKit kit, GameObject page, SiteSpec site)
        {
            GameObject board = kit.Node(page, "Palettes", new Vector3(7.4f, 0f, -7.4f), new Vector3(0f, 135f, 0f));
            BoardFrame(kit, board, "style-palette-board", new Vector2(4.2f, 3f), "panel");
            var chips = new Shape();
            for (int row = 0; row < site.palettes.Length; row++)
            {
                string[] colours = site.palettes[row].colors;
                float y = 3.1f - row * 0.72f, wide = 3.9f / colours.Length;
                for (int i = 0; i < colours.Length; i++)
                {
                    float x = -1.95f + wide * (i + 0.5f);
                    chips.Box(new Vector3(x, y, -0.05f), new Vector3(wide - 0.06f, 0.4f, 0.05f), Hex(colours[i]));
                    kit.Words(board, $"Hex {row} {i}", colours[i], new Vector3(x, y - 0.27f, -0.05f), 0.085f, "ink");
                }
                kit.Words(board, "Row " + row, site.palettes[row].title, new Vector3(-1.95f, y + 0.27f, -0.05f), 0.085f, "ink", default, TextAnchor.MiddleLeft);
            }
            kit.Drawn(board, "Chips", chips.Save("style-palette-chips"), kit.PropMaterial(), Vector3.zero);
        }

        // ---- the bench's meshes: plain surfaces, for a material that lights them ----

        private static Mesh Kept(string name, Action<Mesh> fill)
        {
            string path = $"{WorldArt.Root}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = name };
            mesh.Clear();
            fill(mesh);
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>One of the shapes the bench works out, as it stands when nobody has touched it.</summary>
        private static Mesh Reckoned(StyleBench bench, int kind)
        {
            return Kept("bench-reckoned-" + kind, mesh => bench.Make(mesh, kind, bench.set[StyleBench.Lobes], bench.set[StyleBench.Round]));
        }

        /// <summary>The manifold standing still, its up half way between its two imaginary parts, with an inside to it.</summary>
        private static Mesh Still(int degree)
        {
            Mesh turning = CoherenceKit.Mesh("manifold-" + degree);
            return Kept("bench-manifold-" + degree, mesh =>
            {
                var hidden = new List<Vector2>();
                turning.GetUVs(1, hidden);
                Vector3[] points = turning.vertices;
                for (int i = 0; i < points.Length; i++) points[i].y = (hidden[i].x + hidden[i].y) * 0.70711f;
                int[] front = turning.triangles;
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = points;
                mesh.triangles = front;
                mesh.RecalculateNormals();
                Vector3[] normals = mesh.normals;
                int n = points.Length;
                mesh.vertices = points.Concat(points).ToArray();
                mesh.normals = normals.Concat(normals.Select(normal => -normal)).ToArray();
                mesh.triangles = front.Concat(Enumerable.Range(0, front.Length).Select(i => front[i / 3 * 3 + 2 - i % 3] + n)).ToArray();
            });
        }

        private static Mesh Ball()
        {
            return Kept("bench-ball", mesh =>
            {
                const int around = 32, up = 16;
                var points = new List<Vector3>();
                var faces = new List<int>();
                for (int j = 0; j <= up; j++)
                    for (int i = 0; i <= around; i++)
                    {
                        float a = i * Mathf.PI * 2f / around, b = (j / (float)up - 0.5f) * Mathf.PI;
                        points.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)));
                        if (i == around || j == up) continue;
                        int at = j * (around + 1) + i, over = at + around + 1;
                        faces.AddRange(new[] { at, over, at + 1, at + 1, over, over + 1 });
                    }
                mesh.SetVertices(points);
                mesh.SetNormals(points);
                mesh.SetTriangles(faces, 0);
            });
        }

        private static Mesh Solid20()
        {
            var made = new Shape();
            made.Blob(Vector3.zero, Vector3.one * 2f, "white", 1u, 0.0001f);
            return Untinted("bench-icosahedron", made);
        }

        /// <summary>A cube with its edges and corners cut, so that there is something for the light to catch.</summary>
        private static Mesh Cube()
        {
            var made = new Shape();
            const float o = 0.8f, n = 0.71f;
            for (int axis = 0; axis < 3; axis++)
            {
                int turn = axis;
                // The same pieces three times, with the axes passed round.
                Vector3 P(float x, float y, float z) => turn == 0 ? new Vector3(x, y, z) : turn == 1 ? new Vector3(z, x, y) : new Vector3(y, z, x);
                foreach (int s in new[] { -1, 1 })
                {
                    made.Face(new[] { P(s * o, -n, -n), P(s * o, n, -n), P(s * o, n, n), P(s * o, -n, n) }, Vector3.zero, "white");
                    foreach (int t in new[] { -1, 1 })
                        made.Face(new[] { P(-n, s * n, t * o), P(n, s * n, t * o), P(n, s * o, t * n), P(-n, s * o, t * n) }, Vector3.zero, "white");
                }
            }
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                    foreach (int z in new[] { -1, 1 })
                        made.Face(new[] { new Vector3(x * o, y * n, z * n), new Vector3(x * n, y * o, z * n), new Vector3(x * n, y * n, z * o) }, Vector3.zero, "white");
            return Untinted("bench-cube", made);
        }

        /// <summary>A shape without the light that is painted into a prop's colours, for a surface that has its own.</summary>
        private static Mesh Untinted(string name, Shape shape)
        {
            Mesh mesh = shape.Save(name);
            mesh.colors = null;
            mesh.uv = null;
            return mesh;
        }
    }
}

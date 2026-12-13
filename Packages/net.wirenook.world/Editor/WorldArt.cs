using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The world's pictures, sounds and odd meshes, all made by arithmetic: the palette, the
    /// patterns of the wirenook.net style (checkers, grids, dot matrices, contour lines, target
    /// rings, the rabbit), the night sky, and a handful of beeps. Each is written to the package
    /// only when its bytes differ from what is there, so a rebuild that changes nothing touches
    /// nothing.
    /// </summary>
    internal static class WorldArt
    {
        public const string Root = "Packages/net.wirenook.world";

        /// <summary>The wirenook.net palette (Spec/wirenook-palette.toml), by name.</summary>
        public static readonly Dictionary<string, string> Palette = new Dictionary<string, string>
        {
            { "sky", "#5aa8dc" }, { "ice", "#d7fbff" }, { "cyan", "#73f4ff" }, { "blue", "#365fc6" },
            { "violet", "#6d2c95" }, { "lavender", "#b9a8ff" }, { "pink", "#ffd6f5" }, { "magenta", "#ff00e6" },
            { "ink", "#271452" }, { "banana", "#fff9b1" }, { "panel", "#d8f7ff" }, { "panel-strong", "#e7fcff" },
            { "orange", "#ff6600" }, { "signal-blue", "#0693fa" }, { "paper", "#f7f7f7" }, { "silver", "#c0c0c0" },
            { "night-0", "#0b0c25" }, { "night-1", "#13153f" }, { "night-2", "#15086a" }, { "night-3", "#645e77" },
            { "night-4", "#242949" }, { "soot", "#1a1a1a" }, { "cream", "#f3ecd5" }, { "teal", "#50afc8" },
            { "lilac-0", "#b0aed5" }, { "lilac-1", "#898db8" }, { "lilac-2", "#a88bbc" }, { "lilac-3", "#7179a5" },
            { "lilac-4", "#d7dae6" }, { "mint", "#95fae6" }, { "indigo", "#5f37be" }, { "harbour", "#3288be" },
            { "grey-dark", "#3b3550" }, { "grey-mid", "#7d7892" }, { "grey-light", "#b8b4c8" }, { "white", "#ffffff" },
            { "wood", "#a9774d" }, { "wood-dark", "#6f4a34" }, { "brass", "#e0b65a" }, { "leaf", "#6fcf8f" },
            { "glow-warm", "#ffd27a" }, { "glow-cyan", "#73f4ff" }, { "glow-magenta", "#ff00e6" }, { "glow-white", "#ffffff" },
            { "glow-red", "#ff3b3b" }, { "glow-green", "#4dff7a" }, { "glow-orange", "#ff8a3d" }, { "glow-lavender", "#b9a8ff" },
            { "newsprint", "#f4efe3" }, { "newsprint-shade", "#e6dcc7" }, { "newsprint-ink", "#16120d" }, { "newsprint-hot", "#8f1d12" },
            // Утопия (/arms-derby/, /omninet-elegy/): COMP/CON's colours, as the pages copy them.
            { "utopiya", "#991e2a" }, { "utopiya-block", "#c8c8c8" }, { "utopiya-black", "#0b0b0c" }, { "utopiya-line", "#2c2c31" }, { "utopiya-ink", "#000000" },
            // The hill country west of Austin, for Moloch's morning room.
            { "wood-light", "#c79a6b" }, { "tin", "#b9c4cf" }, { "porch-ceiling", "#a9dfe2" }, { "toast", "#c98f4e" }, { "butter", "#ffe08a" },
            { "peach", "#ffa875" }, { "scrub", "#a8a56b" }, { "scrub-dark", "#7c8a4c" }, { "straw", "#d8c07a" }, { "limestone", "#e6dcc3" },
            { "cedar", "#44603f" }, { "oak", "#4f6b3a" }, { "oak-light", "#6b8547" }, { "bark", "#6a5a4c" }, { "hill-near", "#75895f" },
            { "hill-mid", "#8fa39a" }, { "hill-far", "#b3c2d1" },
            // cohost (assets/cohost.css), for the posts the site prints in cohost's colours.
            { "cohost-white", "#fff9f2" }, { "cohost-cherry", "#83254f" }, { "cohost-strawberry", "#e56b6f" }, { "cohost-mango", "#ffab5c" },
            { "cohost-plum", "#3b0f2b" },
        };

        public static Color Colour(string name)
        {
            if (!Palette.TryGetValue(name, out string hex)) throw new ArgumentException("not a palette colour: " + name);
            ColorUtility.TryParseHtmlString(hex, out Color colour);
            return colour;
        }

        // ---- the rabbit ----

        /// <summary>
        /// Whether a point lies in the rabbit mark: a head and two long ears leaning outward, the
        /// same construction as the avatar packages' badge. The mark fits x in -1.6..1.6 and y in
        /// -0.9..2.7 with the head centred on the origin.
        /// </summary>
        public static bool InRabbit(float x, float y)
        {
            if (x * x + y * y / 0.81f <= 1f) return true;
            for (int side = -1; side <= 1; side += 2)
            {
                // The ear's axis leans 20 degrees out from vertical; its root sits up and to the side.
                float lean = 20f * Mathf.Deg2Rad * side;
                float ax = Mathf.Sin(lean), ay = Mathf.Cos(lean);
                float cx = 0.5f * side + ax, cy = 0.5f + ay;
                float along = (x - cx) * ax + (y - cy) * ay;
                float across = (x - cx) * ay - (y - cy) * ax;
                if (along * along / 1.21f + across * across / 0.16f <= 1f) return true;
            }
            return false;
        }

        // ---- textures ----

        private delegate Color Painter(int x, int y, int width, int height);

        public static void Textures()
        {
            Color ice = Colour("ice"), ink = Colour("ink"), violet = Colour("violet"), lavender = Colour("lavender");
            Color clear = new Color(0f, 0f, 0f, 0f);

            Texture("checker", 2, 2, true, (x, y, w, h) => (x + y) % 2 == 0 ? Colour("lilac-4") : Colour("paper"));
            // The ground: the night checker, a metre to a square, with the pixel speckle of turf in it.
            Texture("checker-night", 64, 64, true, (x, y, w, h) =>
            {
                bool first = (x / 32 + y / 32) % 2 == 0;
                float speck = Noise(x, y, 31u);
                if (speck > 0.95f) return Colour(first ? "night-4" : "night-1");
                if (speck < 0.035f) return Colour("night-2");
                if (speck > 0.5f && speck < 0.506f) return Colour("harbour");
                return Colour(first ? "night-1" : "night-4");
            }, true, true);
            Texture("checker-warm", 2, 2, true, (x, y, w, h) => (x + y) % 2 == 0 ? Colour("orange") : Colour("banana"));
            Texture("grid", 16, 16, true, (x, y, w, h) => x == 0 || y == 0 ? Colour("sky") : Colour("night-1"));
            Texture("dots", 8, 8, true, (x, y, w, h) => (x == 3 || x == 4) && (y == 3 || y == 4) ? lavender : ink);
            Texture("dither", 4, 4, true, (x, y, w, h) => (x + y * 2) % 4 < 2 ? ice : lavender);
            Texture("stripes", 8, 8, true, (x, y, w, h) => (x + y) % 8 < 4 ? Colour("orange") : ink);
            Texture("planks", 32, 32, true, (x, y, w, h) =>
            {
                int plank = x / 8, along = (y + plank * 11) % 32;
                if (x % 8 == 0 || along == 0) return Colour("wood-dark");
                if (along == 2 && (x % 8 == 2 || x % 8 == 6)) return Colour("brass");
                // The grain runs along the plank: streaks three pixels long.
                return Noise(x, y / 3, 41u + (uint)plank) > 0.88f ? Colour("wood-dark") : Colour("wood");
            }, true, true);

            // Dungeon walls: courses of brick in three stones, a lit top edge here, moss and a crack there.
            Texture("bricks", 64, 64, true, (x, y, w, h) =>
            {
                int row = y / 8, shift = row % 2 * 8;
                int bx = (x + shift) % 16, by = y % 8;
                uint brick = (uint)((x + shift) / 16 % 4 + row * 4);
                if (bx == 0 || by == 0) return Colour("grey-dark");
                float kind = Shape.Hash(brick, 1u), speck = Noise(x, y, 2u);
                string stone = kind < 0.5f ? "grey-mid" : kind < 0.8f ? "night-3" : "lilac-3";
                if (by == 7 && bx > 1 && bx < 15 && Shape.Hash(brick, 3u) > 0.45f) return Colour("grey-light");
                if (by <= 2 && speck > 0.5f && Shape.Hash(brick, 4u) > 0.9f) return Colour("leaf");
                if (bx == by + 4 && Shape.Hash(brick, 5u) > 0.88f) return Colour("grey-dark");
                if (speck > 0.95f) return Colour(stone == "night-3" ? "grey-dark" : "night-3");
                return Colour(stone);
            }, true, true);

            // Dungeon floors: flagstones of two sizes, darker than the walls.
            Texture("flags", 64, 64, true, (x, y, w, h) =>
            {
                int row = y / 16, by = y % 16;
                int[] edges = row % 2 == 0 ? new[] { 0, 32 } : new[] { 0, 16, 48 };
                int slab = 0, bx = x;
                for (int i = 0; i < edges.Length; i++)
                {
                    if (x < edges[i]) continue;
                    slab = i;
                    bx = x - edges[i];
                }

                uint id = (uint)(row * 4 + slab);
                if (bx == 0 || by == 0) return Colour("night-0");
                float speck = Noise(x, y, 12u);
                if (speck > 0.965f) return Colour("night-3");
                if (speck < 0.03f) return Colour("night-1");
                if (by > 3 && bx == 19 - by && Shape.Hash(id, 13u) > 0.7f) return Colour("night-0");
                return Colour(Shape.Hash(id, 11u) < 0.55f ? "grey-dark" : "night-4");
            }, true, true);

            // A runner two metres wide, laid by the stone shader with the world's x across it: the
            // texture's seam is the carpet's middle, so its borders are in the middle of the texture.
            Texture("carpet", 32, 32, true, (x, y, w, h) =>
            {
                int across = (x + 16) % 32;
                if (across < 3 || across > 28) return Colour("orange");
                if (across == 3 || across == 28) return Colour("ink");
                if ((across + y) % 8 == 0 || (across - y + 32) % 8 == 0) return Colour("indigo");
                return Noise(x, y, 61u) > 0.93f ? Colour("indigo") : Colour("violet");
            }, true, true);

            // The plaza: pale paving, a metre to a slab.
            Texture("paving", 64, 64, true, (x, y, w, h) =>
            {
                if (x % 32 == 0 || y % 32 == 0) return Colour("lilac-0");
                float speck = Noise(x, y, 51u);
                if (speck > 0.94f) return Colour("paper");
                if (speck < 0.03f) return Colour("lilac-0");
                return Colour("lilac-4");
            }, true, true);

            // Light with nothing to cast it: a round glow in four steps, dithered between them, to be
            // added to whatever is behind it. White, so the material chooses the colour.
            Texture("halo", 48, 48, false, (x, y, w, h) =>
            {
                float px = (x + 0.5f) / w * 2f - 1f, py = (y + 0.5f) / h * 2f - 1f;
                float light = Mathf.Clamp01(1f - Mathf.Sqrt(px * px + py * py));
                light = light * light * 4f;
                // Ordered dither between one step and the next.
                float[] order = { 0f, 0.5f, 0.75f, 0.25f };
                float step = Mathf.Floor(light + order[x % 2 + y % 2 * 2] * 0.999f);
                float value = Mathf.Clamp01(step / 4f);
                return new Color(value, value, value, 1f);
            });

            // What the prop shader lays over the colours of a prop: mostly nothing, a darker pixel here and there.
            Texture("grain", 16, 16, true, (x, y, w, h) =>
            {
                float speck = Noise(x, y, 21u);
                float value = speck < 0.1f ? 0.82f : speck > 0.88f ? 1f : 0.93f;
                return new Color(value, value, value, 1f);
            }, true, true);

            // A broadsheet's page, too far down to read: eight columns of set type with rules
            // between them, a heading now and then, paragraphs that end short, and a halftone
            // plate. One tile is one island's floor, so it never shows a repeat.
            // Утопия's grid: the pages' black, a faint line every quarter and a crimson one at the edge.
            Texture("utopiya-grid", 64, 64, true, (x, y, w, h) =>
                x == 0 || y == 0 ? Colour("utopiya") : x % 16 == 0 || y % 16 == 0 ? Colour("utopiya-line") : Colour("utopiya-black"),
                false, true);

            Texture("newsprint", 256, 256, true, (x, y, w, h) =>
            {
                int column = x / 32, across = x % 32, row = (h - 1 - y) / 3, inRow = (h - 1 - y) % 3;
                if (across == 31) return new Color(0.82f, 0.82f, 0.82f, 1f);
                if (across >= 29) return Color.white;
                bool plate = (column == 2 || column == 3) && row >= 30 && row < 46 || column == 6 && row >= 60 && row < 72;
                if (plate) return (x + y) % 2 == 0 ? new Color(0.62f, 0.62f, 0.62f, 1f) : new Color(0.8f, 0.8f, 0.8f, 1f);
                bool heading = row % 29 == 0 || row % 29 == 1;
                if (heading) return inRow < 2 && (across + row) % 9 < 7 ? new Color(0.52f, 0.52f, 0.52f, 1f) : Color.white;
                if (inRow != 0) return Color.white;
                float end = Noise(column, row, 9u) < 0.14f ? 6f + Noise(column, row, 10u) * 18f : 29f;
                if (across >= end) return Color.white;
                int shifted = across + (int)(Noise(column, row, 5u) * 7f);
                return shifted % 7 < 5 ? new Color(0.72f, 0.72f, 0.72f, 1f) : Color.white;
            }, false, true);

            // Contour lines: the level sets of a few overlapping bumps.
            Texture("contour", 64, 64, true, (x, y, w, h) =>
            {
                float u = (float)x / w * Mathf.PI * 2f, v = (float)y / h * Mathf.PI * 2f;
                float height = Mathf.Sin(u) * Mathf.Cos(v) + 0.5f * Mathf.Sin(2f * u + v) + 0.25f * Mathf.Cos(3f * v - u);
                float level = Mathf.Repeat(height * 3f, 1f);
                return level < 0.12f ? violet : Colour("night-2");
            });

            // A cutout checker: every other square is a hole. For the gallery's alpha-tested pane.
            Texture("holes", 4, 4, true, (x, y, w, h) => (x / 2 + y / 2) % 2 == 0 ? Color.white : clear);

            // Target rings with the rabbit in the bullseye.
            Texture("target", 128, 128, false, (x, y, w, h) =>
            {
                float px = (x + 0.5f) / w * 2f - 1f, py = (y + 0.5f) / h * 2f - 1f;
                float radius = Mathf.Sqrt(px * px + py * py);
                if (radius > 1f) return clear;
                if (radius > 0.94f) return ink;
                if (InRabbit(px * 7f, py * 7f - 0.9f + 0.0f)) return ink;
                int ring = (int)(radius * 5f);
                return ring % 2 == 0 ? Colour("paper") : Colour("orange");
            });

            // The rabbit as a sticker: ice face, ink edge, a hard violet shadow down and to the right.
            Texture("rabbit", 128, 128, false, (x, y, w, h) =>
            {
                float px = ((x + 0.5f) / w - 0.5f) * 4.4f, py = ((y + 0.5f) / h - 0.36f) * 4.4f;
                if (InRabbit(px * 1.12f, py * 1.12f + 0.02f)) return ice;
                if (InRabbit(px, py)) return ink;
                if (InRabbit(px - 0.28f, py + 0.28f)) return violet;
                return clear;
            });

            // Moon: a pale disc with the rabbit in it, a ring round it.
            Texture("moon", 128, 128, false, (x, y, w, h) =>
            {
                float px = (x + 0.5f) / w * 2f - 1f, py = (y + 0.5f) / h * 2f - 1f;
                float radius = Mathf.Sqrt(px * px + py * py);
                if (radius > 0.98f) return clear;
                if (radius > 0.9f) return Colour("panel-strong");
                if (radius > 0.82f) return clear;
                if (InRabbit(px * 4.2f, py * 4.2f - 0.8f)) return Colour("lilac-0");
                return Colour("banana");
            });

            // ---- the site's own surfaces ----

            // A page's floor: the panel's pale blue with the press kit's lavender dot grid, a dot every
            // half metre at two metres to the tile.
            Texture("site-dots", 32, 32, true, (x, y, w, h) =>
            {
                bool dot = x % 8 >= 3 && x % 8 <= 4 && y % 8 >= 3 && y % 8 <= 4;
                if (dot) return lavender;
                return Noise(x, y, 71u) > 0.97f ? Colour("panel-strong") : Colour("panel");
            }, true, true);
            // The night's version is drawn by the same material darkened; this one is for the edges of
            // a page: the site's diagonal stripes of its panels, blue on sky.
            Texture("site-stripes", 16, 16, true, (x, y, w, h) => (x + y) % 16 < 7 ? Colour("blue") : Colour("sky"), true, true);
            // Paths between pages: the site's checker in ice and lavender.
            Texture("site-checker", 2, 2, true, (x, y, w, h) => (x + y) % 2 == 0 ? Colour("panel-strong") : Colour("lavender"));

            // Noise that tiles, smooth, for the clouds of the sky shaders: four octaves of value noise
            // on lattices that divide the picture evenly, so its edges meet.
            Texture("cloud-noise", 128, 128, true, (x, y, w, h) =>
            {
                float sum = 0f, weight = 0f, amplitude = 1f;
                for (int octave = 0; octave < 4; octave++)
                {
                    int cells = 4 << octave;
                    float fx = (float)x / w * cells, fy = (float)y / h * cells;
                    int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
                    float tx = fx - ix, ty = fy - iy;
                    tx = tx * tx * (3f - 2f * tx);
                    ty = ty * ty * (3f - 2f * ty);
                    float Corner(int cx, int cy) => Shape.Hash((uint)(((cx % cells) + cells) % cells * 131 + ((cy % cells) + cells) % cells), 900u + (uint)octave);
                    float value = Mathf.Lerp(Mathf.Lerp(Corner(ix, iy), Corner(ix + 1, iy), tx), Mathf.Lerp(Corner(ix, iy + 1), Corner(ix + 1, iy + 1), tx), ty);
                    sum += value * amplitude;
                    weight += amplitude;
                    amplitude *= 0.5f;
                }
                float v = sum / weight;
                return new Color(v, v, v, 1f);
            }, false, false);
        }

        // ---- the winter cabbages ----

        /// <summary>
        /// The picture of a Calabi–Yau manifold (the surface z1^n + z2^n = 1, drawn as Andrew Hanson
        /// drew it; the arithmetic is net.wirenook.assets' CalabiYauCurve), a metre across, for
        /// Shaders/WirenookDither.shader with _Manifold on. The real parts of z1 and z2 lie flat;
        /// the imaginary parts go in the second texture coordinate, and the shader mixes them at an
        /// angle that turns, so the surface folds through itself as it drifts. One side only: the
        /// material draws both.
        /// </summary>
        public static Mesh Manifold(int degree, int across, int along)
        {
            string path = $"{Root}/Meshes/manifold-{degree}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "manifold-" + degree };

            var vertices = new List<Vector3>();
            var imaginary = new List<Vector2>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            string[] swatches = { "lavender", "sky", "pink", "cyan", "ice" };
            const float rim = 1.1f;
            float scale = 0.5f / 1.6f;
            for (int k1 = 0; k1 < degree; k1++)
            {
                for (int k2 = 0; k2 < degree; k2++)
                {
                    int start = vertices.Count;
                    Color colour = Colour(swatches[(k1 * degree + k2) % swatches.Length]);
                    for (int j = 0; j <= along; j++)
                    {
                        for (int i = 0; i <= across; i++)
                        {
                            double x = Math.PI / 2.0 * i / across;
                            double y = -rim + 2.0 * rim * j / along;
                            (double r1, double i1, double r2, double i2) = ManifoldPoint(degree, k1, k2, x, y);
                            vertices.Add(new Vector3((float)r1, 0f, (float)r2) * scale);
                            imaginary.Add(new Vector2((float)i1, (float)i2) * scale);
                            colours.Add(colour);
                        }
                    }
                    for (int j = 0; j < along; j++)
                    {
                        for (int i = 0; i < across; i++)
                        {
                            int a = start + j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                            triangles.AddRange(new[] { a, c, b, b, c, d });
                        }
                    }
                }
            }

            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(1, imaginary);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // The shader moves every point up and down by as much as the surface reaches either way.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1.4f);
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>z1 = e^(2 pi i k1/n) cos(x+iy)^(2/n), z2 = e^(2 pi i k2/n) sin(x+iy)^(2/n): their real and imaginary parts.</summary>
        private static (double, double, double, double) ManifoldPoint(int n, int k1, int k2, double x, double y)
        {
            // cos(x+iy) = cos x cosh y - i sin x sinh y; sin(x+iy) = sin x cosh y + i cos x sinh y.
            double cr = Math.Cos(x) * Math.Cosh(y), ci = -Math.Sin(x) * Math.Sinh(y);
            double sr = Math.Sin(x) * Math.Cosh(y), si = Math.Cos(x) * Math.Sinh(y);
            (double, double) Root(double re, double im, int k)
            {
                double length = Math.Pow(Math.Sqrt(re * re + im * im), 2.0 / n);
                double phase = Math.Atan2(im, re) * 2.0 / n + 2.0 * Math.PI * k / n;
                return (length * Math.Cos(phase), length * Math.Sin(phase));
            }
            (double r1, double i1) = Root(cr, ci, k1);
            (double r2, double i2) = Root(sr, si, k2);
            return (r1, i1, r2, i2);
        }

        /// <summary>
        /// The tone a telephone line makes when it is powered and nothing is dialled: 350 Hz and
        /// 440 Hz together (the North American dial tone), two seconds that loop without a seam
        /// (700 and 880 whole cycles). Made by arithmetic, so it is nobody's recording.
        /// </summary>
        public static AudioClip DialTone()
        {
            const int rate = 22050, seconds = 2;
            var values = new double[rate * seconds];
            for (int i = 0; i < values.Length; i++)
            {
                double t = (double)i / rate;
                values[i] = 0.22 * (Math.Sin(2 * Math.PI * 350 * t) + Math.Sin(2 * Math.PI * 440 * t));
            }
            return Wave("dial-tone", rate, values, true);
        }

        /// <summary>
        /// Sounds/wind.wav: twenty-four seconds of wind high up, for the whole sky to be heard in.
        /// Noise, low-passed twice, in gusts that rise and fall a whole number of times in the loop;
        /// its last two seconds are faded into its first, so it loops with no seam.
        /// </summary>
        public static AudioClip Wind()
        {
            const int rate = 22050, seconds = 24, fade = 2;
            int length = rate * seconds, extra = rate * fade;
            var raw = new double[length + extra];
            var random = new System.Random(1337);
            double low = 0, lower = 0, hiss = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                double white = random.NextDouble() * 2 - 1;
                low += (white - low) * 0.06;
                lower += (low - lower) * 0.08;
                hiss += (white - hiss) * 0.35;
                double t = (double)(i % length) / length * 2 * Math.PI;
                double gust = 0.55 + 0.25 * Math.Sin(t * 2 + 0.7) + 0.15 * Math.Sin(t * 5 + 2.1) + 0.05 * Math.Sin(t * 11);
                raw[i] = (lower * 3.2 + (hiss - low) * 0.05 * gust) * gust;
            }
            var values = new double[length];
            for (int i = 0; i < length; i++) values[i] = raw[i];
            for (int i = 0; i < extra; i++)
            {
                double k = (double)i / extra;
                values[i] = raw[i] * Math.Sqrt(k) + raw[length + i] * Math.Sqrt(1 - k);
            }
            double peak = 0;
            foreach (double value in values) peak = Math.Max(peak, Math.Abs(value));
            for (int i = 0; i < length; i++) values[i] *= 0.6 / Math.Max(peak, 1e-6);
            return Wave("wind", rate, values, false);
        }

        /// <summary>Writes Sounds/&lt;name&gt;.wav, mono 16-bit, from values between -1 and 1, and imports it mono and compressed.</summary>
        private static AudioClip Wave(string name, int rate, double[] values, bool decompress)
        {
            int samples = values.Length;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(samples * 2);
                for (int i = 0; i < samples; i++)
                    writer.Write((short)Math.Round(Math.Max(-1.0, Math.Min(1.0, values[i])) * 32767));
                writer.Flush();
                string path = $"{Root}/Sounds/{name}.wav";
                if (WriteIfChanged(path, stream.ToArray())) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType load = decompress ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
                if (!importer.forceToMono || settings.loadType != load || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    importer.forceToMono = true;
                    settings.loadType = load;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.4f;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }

        /// <summary>
        /// A picture drawn outside Unity (scripts/hall-pictures.py: the feature table, the menu boards,
        /// the presence diagram, the bunny's plaque), imported to be read at a distance: smoothed,
        /// with smaller copies of itself, compressed, no larger than <paramref name="largest"/>.
        /// </summary>
        public static Texture2D Composed(string name, int largest = 2048)
        {
            string path = $"{Root}/Textures/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new ArgumentException("no picture at " + path + "; run scripts/world.sh features");
            if (importer.filterMode != FilterMode.Trilinear || !importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp ||
                importer.textureCompression != TextureImporterCompression.Compressed || importer.maxTextureSize != largest ||
                importer.npotScale != TextureImporterNPOTScale.None || !importer.sRGBTexture || importer.alphaIsTransparency)
            {
                importer.filterMode = FilterMode.Trilinear;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.maxTextureSize = largest;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }
            return Load(name);
        }

        /// <summary>A small picture whose pixels are meant to be seen: every one of them kept, with hard edges.</summary>
        public static Texture2D Pixels(string name)
        {
            string path = $"{Root}/Textures/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new ArgumentException("no picture at " + path);
            if (importer.filterMode != FilterMode.Point || importer.npotScale != TextureImporterNPOTScale.None || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return Load(name);
        }

        /// <summary>A surface's picture, or its map (scripts/import-surfaces.py), imported to tile over a floor seen from any angle.</summary>
        public static Texture2D Surface(string name, bool map)
        {
            string path = $"{Root}/Textures/surface/{name}{(map ? "-map" : "")}.jpg";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new ArgumentException("no surface at " + path + "; run scripts/import-surfaces.py");
            if (importer.filterMode != FilterMode.Trilinear || importer.wrapMode != TextureWrapMode.Repeat || importer.anisoLevel != 8 ||
                importer.sRGBTexture == map || !importer.streamingMipmaps || importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.sRGBTexture = !map;
                importer.mipmapEnabled = true;
                importer.streamingMipmaps = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Texture2D Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{name}.png");
        }

        /// <summary>A number from 0 to 1 for a pixel, the same every time.</summary>
        private static float Noise(int x, int y, uint seed)
        {
            return Shape.Hash((uint)(x * 7919 + y * 104729), seed);
        }

        /// <summary>
        /// Writes a picture and sets how it is imported. <paramref name="mips"/> gives a point-filtered
        /// texture smaller copies of itself as well: a pattern that tiles away into the distance
        /// then settles to its average colour there instead of shimmering.
        /// </summary>
        private static void Texture(string name, int width, int height, bool tiles, Painter paint, bool point = true, bool mips = false)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) pixels[y * width + x] = paint(x, y, width, height);
            }
            texture.SetPixels32(pixels);
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);

            string path = $"{Root}/Textures/{name}.png";
            bool fresh = WriteIfChanged(path, png);
            if (fresh) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureWrapMode wrap = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            FilterMode filter = point ? FilterMode.Point : FilterMode.Bilinear;
            bool smaller = !point || mips;
            if (importer.wrapMode != wrap || importer.filterMode != filter || importer.mipmapEnabled != smaller ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency ||
                importer.npotScale != TextureImporterNPOTScale.None || importer.streamingMipmaps != smaller)
            {
                importer.wrapMode = wrap;
                importer.filterMode = filter;
                importer.mipmapEnabled = smaller;
                importer.streamingMipmaps = smaller;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
        }

        // ---- sounds ----

        /// <summary>
        /// One of the sounds every check makes (advance, regress, complete, undone, knock): short cuts
        /// of CC0 recordings (scripts/make-recorded-sounds.py), like the world's other sounds.
        /// </summary>
        public static AudioClip Clip(string name)
        {
            return Recorded(name);
        }

        /// <summary>
        /// A recording, as opposed to a sound made here: Sounds/recorded/&lt;name&gt;.ogg, each with its
        /// line in CREDITS.md. A long one that loops stays compressed in memory; a short one is
        /// unpacked when the world loads.
        /// </summary>
        public static AudioClip Recorded(string name, bool longLoop = false)
        {
            string path = $"{Root}/Sounds/recorded/{name}.ogg";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new ArgumentException("no recording at " + path);

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            AudioClipLoadType load = longLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (!importer.forceToMono || !importer.loadInBackground || settings.loadType != load ||
                settings.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(settings.quality - 0.5f) > 0.01f)
            {
                importer.forceToMono = true;
                importer.loadInBackground = true;
                settings.loadType = load;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.5f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ---- meshes ----

        /// <summary>
        /// A twenty-sided ball with flat faces: the low-poly look in one mesh. Stretched, it is the
        /// mascot's head, body and ears.
        /// </summary>
        public static Mesh Facets()
        {
            string path = $"{Root}/Meshes/facets.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "facets" };

            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var corners = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            var vertices = new Vector3[faces.Length];
            var normals = new Vector3[faces.Length];
            var uvs = new Vector2[faces.Length];
            var triangles = new int[faces.Length];
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = corners[faces[i]].normalized * 0.5f, b = corners[faces[i + 1]].normalized * 0.5f, c = corners[faces[i + 2]].normalized * 0.5f;
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                vertices[i] = a;
                vertices[i + 1] = b;
                vertices[i + 2] = c;
                normals[i] = normals[i + 1] = normals[i + 2] = normal;
                uvs[i] = new Vector2(0f, 0f);
                uvs[i + 1] = new Vector2(3f, 0f);
                uvs[i + 2] = new Vector2(1.5f, 3f);
                triangles[i] = i;
                triangles[i + 1] = i + 1;
                triangles[i + 2] = i + 2;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static bool WriteIfChanged(string path, byte[] bytes)
        {
            if (File.Exists(path))
            {
                byte[] old = File.ReadAllBytes(path);
                if (old.Length == bytes.Length)
                {
                    bool same = true;
                    for (int i = 0; i < old.Length && same; i++) same = old[i] == bytes[i];
                    if (same) return false;
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
            return true;
        }
    }
}

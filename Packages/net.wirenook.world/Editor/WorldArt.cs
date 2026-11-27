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

            Sky();
        }

        /// <summary>The night sky as a panorama: a gradient up from the horizon, stars, and the rabbit's moon in the north.</summary>
        private static void Sky()
        {
            const int width = 1024, height = 512;
            Color low = Colour("indigo"), middle = Colour("night-2"), high = Colour("night-0");
            var stars = new Dictionary<int, float>();
            uint seed = 20261125u;
            for (int i = 0; i < 700; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                int sx = (int)(seed >> 8) % width;
                seed = seed * 1664525u + 1013904223u;
                int sy = height / 2 + (int)((seed >> 8) % (uint)(height / 2 - 4));
                seed = seed * 1664525u + 1013904223u;
                stars[sy * width + sx] = 0.4f + ((seed >> 8) % 100u) / 160f;
            }

            Texture("sky", width, height, false, (x, y, w, h) =>
            {
                float up = (float)y / (h - 1) * 2f - 1f; // -1 straight down, 0 horizon, 1 straight up
                Color colour = up < 0f
                    ? Color.Lerp(low, Colour("night-1"), Mathf.Clamp01(-up * 3f))
                    : up < 0.35f ? Color.Lerp(low, middle, up / 0.35f) : Color.Lerp(middle, high, (up - 0.35f) / 0.65f);
                if (stars.TryGetValue(y * w + x, out float star)) colour = Color.Lerp(colour, Colour("panel-strong"), star);

                // The moon: north is the middle of the panorama; 28 degrees up.
                float mx = (x - w * 0.5f) / (w / 360f), my = (y - h * 0.5f) / (h / 180f) - 28f;
                float moon = Mathf.Sqrt(mx * mx + my * my) / 9f;
                if (moon < 1.25f && moon > 1.15f) colour = Color.Lerp(colour, Colour("panel-strong"), 0.8f);
                if (moon < 1f)
                    colour = InRabbit(mx / 9f * 4.2f, my / 9f * 4.2f - 0.8f) ? Colour("lilac-0") : Colour("banana");
                return colour;
            }, false);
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

        public static void Sounds()
        {
            // A loop that reads as "working": a fifth with a slow wobble.
            Sound("advance", 1f, t => 0.25f * (Mathf.Sin(t * 2f * Mathf.PI * 330f) + 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 495f)) *
                                      (0.7f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 4f)));
            // Lower and duller: "undoing".
            Sound("regress", 1f, t => 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 165f) * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 6f)));
            // Two rising notes.
            Sound("complete", 0.6f, t => 0.4f * Mathf.Sin(t * 2f * Mathf.PI * (t < 0.2f ? 660f : 990f)) * Mathf.Clamp01((0.6f - t) * 4f));
            // One falling note.
            Sound("undone", 0.4f, t => 0.4f * Mathf.Sin(t * 2f * Mathf.PI * (440f - 500f * t)) * Mathf.Clamp01((0.4f - t) * 5f));
            // A knock.
            Sound("knock", 0.15f, t => 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 140f) * Mathf.Clamp01((0.15f - t) * 12f));
        }

        public static AudioClip Clip(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Sounds/{name}.wav");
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

        private static void Sound(string name, float seconds, Func<float, float> wave)
        {
            const int rate = 22050;
            int samples = (int)(seconds * rate);
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + samples * 2);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(samples * 2);
                for (int i = 0; i < samples; i++)
                {
                    float value = Mathf.Clamp(wave((float)i / rate), -1f, 1f);
                    writer.Write((short)Mathf.RoundToInt(value * 32000f));
                }
                writer.Flush();

                string path = $"{Root}/Sounds/{name}.wav";
                if (WriteIfChanged(path, stream.ToArray())) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                if (!importer.loadInBackground || !importer.forceToMono)
                {
                    importer.loadInBackground = true;
                    importer.forceToMono = true;
                    importer.SaveAndReimport();
                }
            }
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

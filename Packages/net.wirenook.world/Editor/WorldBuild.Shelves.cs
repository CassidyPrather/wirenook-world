using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The rooms that hold many of something: the blog's library, with every post, and a room of
    /// racks for each kind of review. What is in them is read from Spec/site.json as the world is
    /// built, and each lays itself out for however many there are.
    /// </summary>
    public static partial class WorldBuild
    {
        private static readonly string[] Covers = { "violet", "blue", "cohost-cherry", "teal", "brass", "ink", "lilac-2", "leaf", "orange", "wood-dark", "signal-blue", "magenta" };

        /// <summary>A book standing up, its rounded spine towards -Z; what a shelf hides of it (foot and back) is not there.</summary>
        private static void Book(Shape shape, Vector3 foot, float wide, float tall, string cover, float kind)
        {
            float half = wide * 0.5f;
            Vector3 heart = foot + new Vector3(0f, tall * 0.5f, 0.05f);
            var plan = new[] { new Vector3(-half, 0f, 0.1f), new Vector3(-half, 0f, -0.082f), new Vector3(-half * 0.5f, 0f, -0.097f), new Vector3(half * 0.5f, 0f, -0.097f), new Vector3(half, 0f, -0.082f), new Vector3(half, 0f, 0.1f) };
            Vector3 up = Vector3.up * tall;
            shape.Smooth(() =>
            {
                for (int i = 0; i + 1 < plan.Length; i++) shape.Face(new[] { foot + plan[i], foot + plan[i + 1], foot + plan[i + 1] + up, foot + plan[i] + up }, heart, cover);
            });
            // The boards stand a little over the pages.
            shape.Face(plan.Select(p => foot + p + up).ToArray(), heart, kind > 0.5f ? cover : "paper");
            if (kind < 0.55f) return;
            foreach (float at in new[] { 0.16f, 0.8f })
            {
                var low = foot + new Vector3(0f, tall * at, -0.0015f);
                shape.Face(new[] { low + plan[2], low + plan[3], low + plan[3] + Vector3.up * 0.012f, low + plan[2] + Vector3.up * 0.012f }, heart, kind > 0.8f ? "brass" : "cream");
            }
        }

        /// <summary>A row of books standing on a shelf, spines towards -Z, between two x's, a few of them missing.</summary>
        private static void Books(Shape shape, float from, float to, float y, float z, uint seed)
        {
            float x = from;
            for (uint book = 0; x < to - 0.03f; book++)
            {
                float wide = 0.035f + 0.055f * Shape.Hash(book, seed), tall = 0.22f + 0.13f * Shape.Hash(book, seed + 90u);
                if (x + wide > to) break;
                if (Shape.Hash(book, seed + 40u) > 0.1f)
                    Book(shape, new Vector3(x + wide * 0.5f, y, z), wide * 0.94f, tall, Covers[(int)(Shape.Hash(book, seed + 70u) * Covers.Length) % Covers.Length], Shape.Hash(book, seed + 110u));
                x += wide;
            }
        }

        /// <summary>
        /// /blog/: a round library. Four curved bookcases stand between the gates; their inner
        /// sides hold the posts, newest first from the north-east and round with the sun, and
        /// their backs hold books. The colour behind a post drifts from wirenook's into cohost's
        /// and back, as the cards on the site's feed do. There is room for 160 posts.
        /// </summary>
        private static void Blog(WorldKit kit, GameObject page)
        {
            string wood = Floor(kit, "parquet"), green = Floor(kit, "marble-green"), white = Floor(kit, "marble"), amber = Floor(kit, "marble-amber");
            Island(kit, page, new[]
            {
                new Band(3.2f, green), new Band(3.5f, amber), new Band(6.4f, green, white, 12), new Band(6.8f, amber), new Band(13.6f, wood), new Band(13.9f, amber),
                new Band(16.9f, green), new Band(17.2f, amber), new Band(19f, wood), new Band(20f, green),
            });

            SiteSpec site = ReadSite();
            AtlasSpec atlas = ReadAtlas();
            Material cardSkin = AtlasMaterial(kit, "posts", "site/posts", 2048);
            int[] order = Enumerable.Range(0, site.posts.Length).OrderByDescending(i => Day(site.posts[i].date)).ThenBy(i => i).ToArray();
            float[] drift = Drift(order.Select(i => site.posts[i].section == "cohost").ToArray(), ArchiveFade);

            const int columns = 5;
            const float radius = 15f, step = 8.2f;
            float[] middles = { 34f, 146f, 214f, 326f };
            int rows = Mathf.Max(4, Mathf.CeilToInt(order.Length / (float)(columns * middles.Length)));
            int perCase = columns * rows, filled = Mathf.CeilToInt(order.Length / (float)middles.Length);
            var cards = new Cards();
            var frame = new Shape();
            GameObject rack = kit.Node(page, "Library");
            float high = 0.62f + rows * 0.72f;
            for (int c = 0; c < middles.Length; c++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float bearing = middles[c] + (column - (columns - 1) * 0.5f) * step;
                    Quaternion turn = Quaternion.Euler(0f, bearing, 0f);
                    Vector3 foot = turn * Vector3.forward * (radius + 0.3f);
                    const float wide = 2.16f;
                    // One bay of the case: -Z looks at the middle of the room.
                    frame.At(foot, new Vector3(0f, bearing, 0f));
                    frame.Box(new Vector3(0f, high * 0.5f, 0f), new Vector3(wide, high, 0.06f), "wood");
                    frame.Box(new Vector3(0f, 0.2f, 0f), new Vector3(wide + 0.06f, 0.4f, 0.62f), "wood-dark");
                    frame.Box(new Vector3(0f, high + 0.08f, 0f), new Vector3(wide + 0.16f, 0.16f, 0.72f), "wood-dark");
                    frame.Box(new Vector3(0f, high + 0.2f, 0f), new Vector3(wide + 0.1f, 0.08f, 0.5f), "brass");
                    foreach (int side in new[] { -1, 1 })
                        frame.Box(new Vector3(side * wide * 0.5f, high * 0.5f + 0.2f, 0f), new Vector3(0.1f, high - 0.4f, 0.58f), "wood-dark");
                    // A brass lamp over each bay, lighting the posts under it.
                    frame.Box(new Vector3(0f, high + 0.02f, -0.5f), new Vector3(1.3f, 0.05f, 0.1f), "brass");
                    frame.Box(new Vector3(0f, high - 0.015f, -0.5f), new Vector3(1.2f, 0.02f, 0.06f), "glow-warm", 1f);
                    frame.Box(new Vector3(0f, high + 0.06f, -0.4f), new Vector3(0.05f, 0.05f, 0.24f), "brass");
                    for (int row = 0; row < rows; row++)
                    {
                        float y = 0.4f + (rows - 1 - row) * 0.72f;
                        frame.Box(new Vector3(0f, y + 0.7f, 0.15f), new Vector3(wide - 0.1f, 0.04f, 0.26f), "wood-dark");
                        Books(frame, -wide * 0.5f + 0.07f, wide * 0.5f - 0.07f, y + (row == rows - 1 ? 0f : 0.02f), -0.2f + 0.38f, (uint)(c * 100 + column * 10 + row));
                        int k = c * filled + row * columns + column;
                        if (row * columns + column >= filled || k >= order.Length)
                        {
                            // Nothing written yet: a shelf of books on this side too.
                            frame.Box(new Vector3(0f, y + 0.7f, -0.15f), new Vector3(wide - 0.1f, 0.04f, 0.26f), "wood-dark");
                            Books(frame, -wide * 0.5f + 0.07f, wide * 0.5f - 0.07f, y + 0.02f, -0.16f, (uint)(c * 100 + column * 10 + row + 5000));
                            continue;
                        }
                        Color plate = Color.Lerp(WorldArt.Colour("violet"), WorldArt.Colour("cohost-cherry"), drift[k]);
                        frame.Box(new Vector3(0f, y + 0.36f, -0.1f), new Vector3(2.02f, 0.67f, 0.06f), plate);
                        cards.Add(foot + turn * new Vector3(0f, y + 0.36f, -0.135f), turn, new Vector2(1.94f, 0.606f), Cell(atlas.posts, order[k]));
                    }
                    frame.Home();
                    Solid(kit, kit.Node(rack, "Bay " + (c * columns + column), foot, new Vector3(0f, bearing, 0f)), "Wall", new Vector3(0f, high * 0.5f, 0f), new Vector3(wide + 0.1f, high, 0.62f));
                }
                if (perCase < filled) throw new InvalidOperationException("the library is full");
            }
            kit.Drawn(rack, "Cases", frame.Save("library-cases"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            kit.Drawn(rack, "Cards", cards.Save("library-cards"), cardSkin, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // The middle: a round rug, sofas about it, reading tables further out, and a globe.
            kit.Tube(page, "Rug", kit.Grain("lilac-1", WorldKit.LiftRaised), new Vector3(0f, 0.012f, 0f), new Vector3(2.9f, 0.024f, 2.9f));
            foreach (float bearing in new[] { 45f, 135f, 225f, 315f })
                Sofa(kit, page, "Sofa " + bearing, Round(bearing / 360f) * 4.9f, new Vector3(0f, bearing, 0f));
            Orrery(kit, page, new Vector3(0f, 0f, 0f));
            foreach (float bearing in new[] { 34f, 146f, 214f, 326f }) ReadingTable(kit, page, "Reading Table " + bearing, Round(bearing / 360f) * 10.4f, bearing + 90f, (uint)bearing);
        }

        /// <summary>A long table with a lamp at each end, books left open on it, and benches.</summary>
        private static void ReadingTable(WorldKit kit, GameObject page, string name, Vector3 at, float bearing, uint seed)
        {
            GameObject table = kit.Node(page, name, at, new Vector3(0f, bearing, 0f));
            var shape = new Shape();
            shape.Box(new Vector3(0f, 0.74f, 0f), new Vector3(1f, 0.07f, 3f), "wood-dark");
            shape.Box(new Vector3(0f, 0.785f, 0f), new Vector3(0.8f, 0.02f, 2.8f), "leaf");
            foreach (float z in new[] { -1.2f, 1.2f })
            {
                shape.Box(new Vector3(0f, 0.36f, z), new Vector3(0.7f, 0.7f, 0.1f), "wood");
                shape.Box(new Vector3(0f, 0.05f, z), new Vector3(0.9f, 0.1f, 0.18f), "wood-dark");
                // A banker's lamp: a weighted foot, a stem, and a long green glass shade with a chain.
                var lamp = new Vector3(0f, 0.795f, z * 0.8f);
                shape.Lathe(lamp, Profile((0.1f, 0f), (0.1f, 0.012f), Cyma(V(0.1f, 0.012f), V(0.022f, 0.05f), true, 4), Torus(V(0.02f, 0.05f), V(0.02f, 0.075f), 1f, 4), (0.011f, 0.085f), (0.011f, 0.36f), (0f, 0.36f)), "brass", 0f, 20);
                Vector2[] glass = Enumerable.Range(0, 11).Select(k => Mathf.PI * k / 10f).Select(s => V(Mathf.Cos(s) * 0.11f, Mathf.Sin(s) * 0.095f)).ToArray();
                shape.At(lamp + Vector3.up * 0.31f);
                shape.Loaf(glass, V(0f, 0.035f), -0.17f, 0.17f, 0.04f, 0f, "leaf", 4, 1, 50f);
                shape.Box(new Vector3(0f, -0.003f, 0f), new Vector3(0.17f, 0.012f, 0.27f), "glow-warm", 1f, 1f, 0f);
                shape.Home();
                shape.Ball(lamp + new Vector3(0f, 0.415f, 0f), Vector3.one * 0.026f, "brass", 0f, 10);
                shape.Tube(new[] { lamp + new Vector3(0.05f, 0.3f, 0.06f), lamp + new Vector3(0.05f, 0.2f, 0.06f) }, 0.0025f, "brass", 0f, false, 5);
                shape.Ball(lamp + new Vector3(0.05f, 0.195f, 0.06f), Vector3.one * 0.014f, "brass", 0f, 8);
            }
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                shape.Box(new Vector3(x, 0.44f, 0f), new Vector3(0.34f, 0.06f, 2.6f), "wood");
                foreach (float z in new[] { -1.1f, 1.1f }) shape.Box(new Vector3(x, 0.21f, z), new Vector3(0.28f, 0.42f, 0.08f), "wood-dark");
            }
            for (uint i = 0; i < 4; i++)
            {
                float z = -0.75f + i * 0.5f, x = Shape.Hash(i, seed) > 0.5f ? 0.2f : -0.2f;
                shape.At(new Vector3(x, 0.8f, z), new Vector3(0f, 90f + Shape.Hash(i, seed + 3u) * 40f - 20f, 0f));
                if (Shape.Hash(i, seed + 8u) > 0.45f)
                {
                    // Open, its leaves standing a little.
                    Vector2[] leaf = Enumerable.Range(0, 9).Select(k => k / 8f).Select(s => V(0.004f + s * 0.196f, 0.014f + 0.034f * Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.6f)) + 0.008f * (1f - s))).ToArray();
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector2[] block = leaf.Select(p => V(p.x * side, p.y)).Concat(new[] { V(0.2f * side, 0.01f), V(0.004f * side, 0.01f) }).ToArray();
                        shape.Loaf(side > 0 ? block.Reverse().ToArray() : block, V(0.07f * side, 0.018f), -0.13f, 0.13f, 0.001f, 0f, "paper", 1, 1, 30f);
                        // Lines of print.
                        for (int line = 0; line < 9; line++)
                        {
                            float down = 0.1f - line * 0.024f, to = line == 8 ? 0.6f : 0.9f;
                            for (int k = 1; k < (int)(to * 8f); k++)
                                shape.Face(new[] { new Vector3(leaf[k].x * side, leaf[k].y + 0.0012f, down - 0.003f), new Vector3(leaf[k + 1].x * side, leaf[k + 1].y + 0.0012f, down - 0.003f), new Vector3(leaf[k + 1].x * side, leaf[k + 1].y + 0.0012f, down + 0.003f), new Vector3(leaf[k].x * side, leaf[k].y + 0.0012f, down + 0.003f) }, new Vector3(0.1f * side, -1f, down), "grey-mid");
                        }
                    }
                    shape.Box(new Vector3(0f, 0.006f, 0f), new Vector3(0.42f, 0.012f, 0.28f), Covers[(int)(Shape.Hash(i, seed + 1u) * Covers.Length) % Covers.Length]);
                }
                else
                    for (int n = 0; n < 3; n++)
                        shape.Box(new Vector3(0f, 0.02f + n * 0.042f, 0f), new Vector3(0.2f - n * 0.01f, 0.04f, 0.28f), Covers[(int)(Shape.Hash(i * 5u + (uint)n, seed + 1u) * Covers.Length) % Covers.Length]);
                shape.Home();
            }
            kit.Drawn(table, "Table", shape.Save("reading-table-" + seed), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Solid(kit, table, "Solid", new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.8f, 3f));
        }

        /// <summary>In the middle of the library: the site's icosahedron and its rings, turning slowly about each other.</summary>
        private static void Orrery(WorldKit kit, GameObject page, Vector3 at)
        {
            GameObject stand = kit.Node(page, "Orrery", at);
            var foot = new Shape();
            foot.Prism(12, Vector3.zero, 0.8f, 0.7f, 0.16f, "wood-dark");
            foot.Prism(12, Vector3.up * 0.16f, 0.5f, 0.2f, 0.3f, "brass");
            foot.Prism(8, Vector3.up * 0.46f, 0.06f, 0.05f, 0.9f, "brass");
            kit.Drawn(stand, "Foot", foot.Save("orrery-foot"), kit.PropMaterial(), Vector3.zero);
            Solid(kit, stand, "Solid", Vector3.up * 0.6f, new Vector3(1.1f, 1.2f, 1.1f));
            GameObject within = stand;
            for (int ring = 0; ring < 3; ring++)
            {
                GameObject turning = kit.Node(stand, "Ring " + ring, Vector3.up * 2.1f, new Vector3(ring * 37f, ring * 61f, 0f));
                var shape = new Shape();
                float r = 0.95f - ring * 0.17f;
                for (int i = 0; i < 40; i++) Strut(shape, Round(i / 40f) * r, Round((i + 1) / 40f) * r, 0.035f, "brass", 0f);
                shape.Blob(Round(ring * 0.3f) * r, Vector3.one * (0.2f - ring * 0.03f), ring == 1 ? "orange" : "glow-lavender", (uint)ring + 3u, 0f, 0.5f);
                kit.Drawn(turning, "Band", shape.Save("orrery-ring-" + ring), kit.PropMaterial(), Vector3.zero);
                var spin = kit.Udon<Spin>(turning);
                spin.degrees = new Vector3(0f, 14f - ring * 9f, 0f);
                kit.Done(spin);
            }
            GameObject heart = kit.Drawn(stand, "Heart", Icosahedron(), kit.PropMaterial(), Vector3.up * 2.1f, default, Vector3.one * 0.3f);
            var turn = kit.Udon<Spin>(heart);
            turn.degrees = new Vector3(5f, 22f, 0f);
            kit.Done(turn);
        }

        // ---- the reviews, by what they are of ----

        /// <summary>
        /// Every review from one place, newest first, on racks read from both sides. Each entry of
        /// <paramref name="racks"/> is a rack's middle and which way it runs (0: along Z). Cards fill each
        /// rack's sides in the order given, and share out evenly, so no rack stands empty.
        /// </summary>
        private static void Racks(WorldKit kit, GameObject page, string from, (Vector3 at, float bearing)[] racks, int columns, int rows, string board, string post)
        {
            SiteSpec site = ReadSite();
            AtlasSpec atlas = ReadAtlas();
            Material cardSkin = AtlasMaterial(kit, "reviews", "site/reviews", 4096);
            int[] order = Enumerable.Range(0, site.reviews.Length).Where(i => site.reviews[i].site == from).OrderByDescending(i => Day(site.reviews[i].date))
                .ThenBy(i => site.reviews[i].title, StringComparer.Ordinal).ToArray();
            int sides = racks.Length * 2, perSide = Mathf.CeilToInt(order.Length / (float)sides);
            if (perSide > columns * rows) throw new InvalidOperationException($"{from}'s {order.Length} reviews need more racks");
            const float wide = 1.5f, tall = 0.7f, foot = 0.5f;
            int used = Mathf.Max(1, Mathf.CeilToInt(perSide / (float)columns));
            float length = columns * wide, high = foot + used * tall;
            var frame = new Shape();
            var cards = new Cards();
            GameObject holder = kit.Node(page, "Racks");
            for (int r = 0; r < racks.Length; r++)
            {
                (Vector3 at, float bearing) = racks[r];
                var angles = new Vector3(0f, bearing + 90f, 0f);
                Quaternion turn = Quaternion.Euler(angles);
                frame.At(at, angles);
                frame.Box(new Vector3(0f, foot + used * tall * 0.5f, 0f), new Vector3(length + 0.1f, used * tall + 0.08f, 0.07f), board);
                frame.Box(new Vector3(0f, high + 0.1f, 0f), new Vector3(length + 0.4f, 0.1f, 0.34f), post);
                frame.Box(new Vector3(0f, 0.09f, 0f), new Vector3(length + 0.4f, 0.18f, 0.5f), post);
                foreach (int side in new[] { -1, 1 })
                {
                    frame.Box(new Vector3(side * (length * 0.5f + 0.1f), high * 0.5f, 0f), new Vector3(0.14f, high, 0.26f), post);
                    frame.Prism(8, new Vector3(side * (length * 0.5f + 0.1f), high + 0.15f, 0f), 0.1f, 0.14f, 0.2f, "glow-warm", 1f);
                    frame.Box(new Vector3(0f, high + 0.04f, side * 0.13f), new Vector3(length, 0.02f, 0.05f), "glow-warm", 1f);
                }
                frame.Home();
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i < perSide; i++)
                    {
                        int k = (r * 2 + side) * perSide + i;
                        if (k >= order.Length) break;
                        Quaternion facing = turn * Quaternion.Euler(0f, side * 180f, 0f);
                        var place = new Vector3((i % columns - (columns - 1) * 0.5f) * wide, high - tall * (i / columns + 0.5f), -0.042f);
                        cards.Add(at + facing * place, facing, new Vector2(1.4f, 0.6125f), Cell(atlas.reviews, order[k]));
                    }
                Solid(kit, kit.Node(holder, "Rack " + r, at, angles), "Wall", new Vector3(0f, high * 0.5f, 0f), new Vector3(length + 0.3f, high, 0.35f));
            }
            string key = Key(page.name);
            kit.Drawn(holder, "Frames", frame.Save("racks-" + key), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            kit.Drawn(holder, "Cards", cards.Save("racks-" + key + "-cards"), cardSkin, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static (Vector3, float)[] Standing(params (float x, float z)[] places)
        {
            return places.Select(place => (new Vector3(place.x, 0f, place.z), 0f)).ToArray();
        }

        /// <summary>/blog/board-games/: racks, and a table big enough to stand on with the sort of pieces that get lost under sofas.</summary>
        private static void BoardGames(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "parquet"), Floor(kit, "marble-green"));
            Racks(kit, page, "blog", Standing((-12f, 6.6f), (2f, 6.6f), (8f, 6.6f), (-12f, -6.6f), (2f, -6.6f), (8f, -6.6f)), 4, 3, "leaf", "wood-dark");

            // Hexagonal tiles let into the middle of the floor, and the pieces on them.
            var board = new Shape();
            string[] lands = { "leaf", "lilac-1", "brass", "teal", "grey-mid", "orange", "leaf" };
            for (int i = 0; i < 7; i++)
            {
                Vector3 at = i == 0 ? Vector3.zero : Round((i - 1) / 6f + 1f / 12f) * 1.82f;
                board.At(new Vector3(11.8f, 0f, 0f) + at);
                board.Prism(6, Vector3.zero, 1f, 0.96f, 0.1f, lands[i], 0f, 0f);
                board.Home();
            }
            Pawn(board, new Vector3(11.8f, 0.1f, 0.2f), 1.3f, "signal-blue");
            Pawn(board, new Vector3(10.2f, 0.1f, 0.9f), 1f, "glow-red");
            Pawn(board, new Vector3(13.2f, 0.1f, -1.1f), 1.15f, "brass");
            Die(board, new Vector3(11.6f, 0.45f, -1.7f), 0.7f, 25f);
            Die(board, new Vector3(13.3f, 0.35f, 0.9f), 0.5f, 60f);
            kit.Drawn(page, "Board", board.Save("board-games-board"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Solid(kit, page, "Board Solid", new Vector3(11.8f, 0.5f, 0f), new Vector3(3.4f, 1f, 3.4f));
            GameObject d20 = kit.Drawn(page, "Twenty", Icosahedron(), kit.PropMaterial(), new Vector3(-12.5f, 1.5f, 0f), new Vector3(20f, 0f, 10f), Vector3.one * 0.9f);
            var spin = kit.Udon<Spin>(d20);
            spin.degrees = new Vector3(7f, 24f, 0f);
            spin.bob = 0.12f;
            kit.Done(spin);
        }

        /// <summary>A turned pawn, as tall as that.</summary>
        private static void Pawn(Shape shape, Vector3 at, float tall, string colour)
        {
            shape.At(at, default, Vector3.one * tall);
            shape.Prism(14, Vector3.zero, 0.3f, 0.3f, 0.08f, colour);
            shape.Prism(14, Vector3.up * 0.08f, 0.26f, 0.12f, 0.16f, colour);
            shape.Prism(14, Vector3.up * 0.24f, 0.12f, 0.09f, 0.36f, colour);
            shape.Prism(14, Vector3.up * 0.6f, 0.18f, 0.18f, 0.05f, colour);
            shape.Blob(Vector3.up * 0.8f, Vector3.one * 0.36f, colour, 1u, 0f);
            shape.Home();
        }

        /// <summary>A die with its spots, opposite sides adding up to seven.</summary>
        private static void Die(Shape shape, Vector3 at, float size, float turn)
        {
            shape.At(at, new Vector3(0f, turn, 0f), Vector3.one * size);
            shape.Box(Vector3.zero, Vector3.one, "paper");
            Vector2[][] spots =
            {
                new[] { Vector2.zero },
                new[] { new Vector2(-1f, 1f), new Vector2(1f, -1f) },
                new[] { new Vector2(-1f, 1f), Vector2.zero, new Vector2(1f, -1f) },
                new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) },
                new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f), Vector2.zero },
                new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 0f), new Vector2(1f, 0f) },
            };
            (Vector3 out_, Vector3 right)[] sides = { (Vector3.up, Vector3.right), (Vector3.forward, Vector3.right), (Vector3.right, Vector3.forward), (Vector3.left, Vector3.forward), (Vector3.back, Vector3.right), (Vector3.down, Vector3.right) };
            for (int i = 0; i < 6; i++)
            {
                Vector3 up = Vector3.Cross(sides[i].out_, sides[i].right);
                foreach (Vector2 spot in spots[i])
                    shape.Box(sides[i].out_ * 0.5f + (sides[i].right * spot.x + up * spot.y) * 0.26f, new Vector3(0.13f, 0.13f, 0.13f), "ink");
            }
            shape.Home();
        }

        /// <summary>/blog/reviews/steam/: racks, and pipework, because of the name.</summary>
        private static void Steam(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "terrazzo-night"), Floor(kit, "plate"));
            Racks(kit, page, "steam", Standing((-8f, 6.6f), (-2f, 6.6f), (12f, 6.6f), (-8f, -6.6f), (-2f, -6.6f), (12f, -6.6f)), 4, 3, "night-3", "grey-dark");
            Engine(kit, page, new Vector3(5f, 0f, 0f), 18f);
            var pipes = new Shape();
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * 11.1f;
                // A boiler in each west corner, and a run of pipe from it along the wall, up and over.
                pipes.Prism(14, new Vector3(-14f, 0f, side * 9.6f), 1.1f, 1.1f, 0.2f, "grey-dark");
                pipes.Prism(14, new Vector3(-14f, 0.2f, side * 9.6f), 0.95f, 0.95f, 1.9f, "brass");
                pipes.Prism(14, new Vector3(-14f, 2.1f, side * 9.6f), 0.95f, 0.35f, 0.4f, "brass");
                pipes.Prism(14, new Vector3(-14f, 1.2f, side * 9.6f), 1f, 1f, 0.1f, "grey-dark");
                Pipe(pipes, new Vector3(-14f, 2.4f, side * 9.6f), new Vector3(-14f, 3.4f, side * 9.6f), 0.16f, "brass");
                Pipe(pipes, new Vector3(-14f, 3.3f, side * 9.6f), new Vector3(-14f, 3.3f, z), 0.16f, "brass");
                Pipe(pipes, new Vector3(-14f, 3.3f, z), new Vector3(0f, 3.3f, z), 0.16f, "brass");
                Pipe(pipes, new Vector3(0f, 3.3f, z), new Vector3(0f, 0.3f, z), 0.16f, "brass");
                for (int i = 0; i < 4; i++)
                {
                    float x = -13f + i * 3.4f;
                    pipes.Box(new Vector3(x, 1.6f, z + side * 0.25f), new Vector3(0.1f, 3.3f, 0.1f), "grey-dark");
                    pipes.Box(new Vector3(x, 3.3f, z), new Vector3(0.14f, 0.42f, 0.42f), "grey-dark");
                }
                Solid(kit, page, side < 0 ? "Boiler South" : "Boiler North", new Vector3(-14f, 1.2f, side * 9.6f), new Vector3(1.9f, 2.4f, 1.9f));
                kit.Motes(page, side < 0 ? "Steam South" : "Steam North", "ice", new Vector3(-8f, 3.5f, z), true, new Vector3(10f, 0.12f, 0f), 2.4f, 0.8f, 0.35f, 14, 4f, 0.2f);
            }
            kit.Drawn(page, "Pipework", pipes.Save("steam-pipework"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>/blog/reviews/goodreads/: racks, and somewhere to read what they are about.</summary>
        private static void Goodreads(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "carpet", "lilac-2"), Floor(kit, "parquet"));
            Racks(kit, page, "goodreads", Standing((-5f, 6.6f), (5f, 6.6f), (-5f, -6.6f), (5f, -6.6f)), 4, 3, "wood", "wood-dark");
            ReadingTable(kit, page, "Table", new Vector3(0f, 0f, 0f), 90f, 77u);
            Heap(kit, page, "Heap North", new Vector3(-0.2f, 0f, 4.6f), 5u, 9, 1.15f);
            Heap(kit, page, "Heap West", new Vector3(-5.4f, 0f, 1.1f), 8u, 3, 1.2f);
            Heap(kit, page, "Heap South", new Vector3(0.6f, 0f, -4.4f), 12u, 6, 1f);
            Heap(kit, page, "Heap East", new Vector3(5.2f, 0f, -1.6f), 15u, 3, 1.25f);
            foreach (float x in new[] { -9.6f, 9.6f })
                foreach (float z in new[] { -7f, 7f })
                    Sofa(kit, page, $"Sofa {x} {z}", new Vector3(x, 0f, z), new Vector3(0f, x < 0f ? 270f : 90f, 0f));
        }

        /// <summary>/blog/reviews/vndb/: three reviews, and the box the words would be in.</summary>
        private static void Vndb(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "marble-rose"), Floor(kit, "marble-navy"));
            Racks(kit, page, "vndb", new[] { (new Vector3(0f, 0f, 2.4f), 90f) }, 3, 1, "violet", "lilac-1");
            WordBox(kit, page, new Vector3(6f, 0f, 2.6f));
        }
    }
}

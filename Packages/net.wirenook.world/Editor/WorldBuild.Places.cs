using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>The pages that are places of their own: the morning in Austin, the seized room, cohost, the press kit, the games.</summary>
    public static partial class WorldBuild
    {
        // ---- Moloch ----

        /// <summary>
        /// /blog/moloch/: a morning room in the hill country, west of Austin: a porch with breakfast
        /// laid on it, live oaks and cedar round it, hills after that, and the paper on the table. The
        /// post is printed as a broadsheet on the site; the paper's front page is its own words.
        /// </summary>
        private static void Moloch(WorldKit kit, GameObject page)
        {
            SiteEntry post = ReadSite().posts.First(each => each.path == "/blog/moloch/");
            Slab(kit, page, kit.Grain("scrub", WorldKit.LiftPaving), kit.Grain("limestone", WorldKit.LiftPaving), false);

            var wood = new Shape();
            // The porch: a deck, posts, a rail with the way in left open at the south and the west, a roof.
            const float deck = 4.6f, up = 0.12f, eave = 3.1f;
            for (int i = 0; i < 23; i++)
            {
                float x = -deck + (i + 0.5f) * deck * 2f / 23f;
                wood.Box(new Vector3(x, up * 0.5f, 0f), new Vector3(deck * 2f / 23f - 0.02f, up, deck * 2f), i % 3 == 1 ? "wood" : "wood-light");
            }
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    var corner = new Vector3(sx * (deck - 0.15f), up, sz * (deck - 0.15f));
                    wood.Box(corner + Vector3.up * (eave - up) * 0.5f, new Vector3(0.2f, eave - up, 0.2f), "paper");
                    wood.Box(corner + Vector3.up * 0.15f, new Vector3(0.3f, 0.3f, 0.3f), "paper");
                    foreach (Vector3 to in new[] { Vector3.left * sx, Vector3.back * sz }) // a brace each way
                        Strut(wood, corner + Vector3.up * (eave - up - 0.75f), corner + Vector3.up * (eave - up - 0.05f) + to * 0.7f, 0.1f, "paper", 0f);
                }
            void Rail(Vector3 from, Vector3 to)
            {
                Vector3 along = to - from;
                float bearing = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, length = along.magnitude;
                wood.At((from + to) * 0.5f, new Vector3(0f, bearing, 0f));
                wood.Box(new Vector3(0f, up + 0.9f, 0f), new Vector3(0.14f, 0.06f, length), "paper");
                wood.Box(new Vector3(0f, up + 0.14f, 0f), new Vector3(0.08f, 0.06f, length), "paper");
                for (float z = -length * 0.5f + 0.1f; z < length * 0.5f; z += 0.2f) wood.Box(new Vector3(0f, up + 0.52f, z), new Vector3(0.04f, 0.72f, 0.04f), "paper");
                wood.Home();
                Solid(kit, kit.Node(page, "Rail " + from.x + " " + from.z + " to " + to.x + " " + to.z, (from + to) * 0.5f, new Vector3(0f, bearing, 0f)), "Wall", Vector3.up * 0.6f, new Vector3(0.14f, 1.2f, length));
            }
            float edge = deck - 0.15f;
            Rail(new Vector3(-edge, 0f, edge), new Vector3(edge, 0f, edge));
            Rail(new Vector3(edge, 0f, edge), new Vector3(edge, 0f, -edge));
            Rail(new Vector3(-edge, 0f, -edge), new Vector3(-1.3f, 0f, -edge));
            Rail(new Vector3(1.3f, 0f, -edge), new Vector3(edge, 0f, -edge));
            Rail(new Vector3(-edge, 0f, -edge), new Vector3(-edge, 0f, -1.3f));
            Rail(new Vector3(-edge, 0f, 1.3f), new Vector3(-edge, 0f, edge));
            // The roof: standing-seam tin outside, boards painted the sky's blue underneath, as porches there are.
            Vector3 peak = new Vector3(0f, eave + 1.5f, 0f);
            const float over = deck + 0.5f;
            Vector3[] foot = { new Vector3(-over, eave, -over), new Vector3(-over, eave, over), new Vector3(over, eave, over), new Vector3(over, eave, -over) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = foot[i], b = foot[(i + 1) % 4];
                wood.Face(new[] { a, b, peak }, Vector3.zero, "tin");
                wood.Face(new[] { a + Vector3.down * 0.04f, b + Vector3.down * 0.04f, peak + Vector3.down * 0.04f }, peak * 3f, "porch-ceiling");
                for (int s = 1; s < 10; s++) Strut(wood, Vector3.Lerp(a, b, s / 10f) + Vector3.up * 0.02f, Vector3.Lerp(Vector3.Lerp(a, b, s / 10f), peak, 1f - Mathf.Abs(s / 5f - 1f)) + Vector3.up * 0.02f, 0.04f, "tin", 0f);
                Strut(wood, a, b, 0.14f, "paper", 0f);
                Strut(wood, a, peak, 0.08f, "tin", 0f);
            }
            kit.Drawn(page, "Porch", wood.Save("moloch-porch"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Solid(kit, page, "Deck", new Vector3(0f, up * 0.5f, 0f), new Vector3(deck * 2f, up, deck * 2f));
            foreach (Vector3 step in new[] { new Vector3(0f, 0f, -deck), new Vector3(-deck, 0f, 0f) })
            {
                GameObject ramp = kit.Node(page, step.x == 0f ? "Step South" : "Step West", step * 1.04f, new Vector3(0f, step.x == 0f ? 0f : 90f, 0f));
                kit.Box(ramp, "Board", kit.Grain("wood"), new Vector3(0f, 0.03f, 0f), new Vector3(2.6f, 0.06f, 0.5f));
            }

            Breakfast(kit, page, new Vector3(0.4f, up, 0.6f), post.newsprint);
            Country(kit, page);
        }

        /// <summary>Breakfast for two, one chair pushed back, and the paper open on the table.</summary>
        private static void Breakfast(WorldKit kit, GameObject page, Vector3 at, Newsprint head)
        {
            GameObject table = kit.Node(page, "Breakfast", at);
            var shape = new Shape();
            shape.Prism(24, new Vector3(0f, 0.72f, 0f), 1.3f, 1.3f, 0.05f, "paper", 0f, 0f);
            shape.Prism(10, Vector3.zero, 0.5f, 0.12f, 0.16f, "wood-dark");
            shape.Prism(10, Vector3.up * 0.16f, 0.1f, 0.1f, 0.56f, "wood-dark");
            foreach ((Vector3 place, float turn) in new[] { (new Vector3(-1.55f, 0f, 0.5f), 105f), (new Vector3(1.75f, 0f, 0.9f), 230f) })
            {
                shape.At(place, new Vector3(0f, turn, 0f));
                shape.Box(new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.05f, 0.46f), "teal");
                foreach (int x in new[] { -1, 1 })
                {
                    shape.Box(new Vector3(x * 0.2f, 0.22f, 0.2f), new Vector3(0.05f, 0.45f, 0.05f), "wood");
                    shape.Box(new Vector3(x * 0.2f, 0.5f, -0.2f), new Vector3(0.05f, 1f, 0.05f), "wood");
                }
                for (int i = 0; i < 3; i++) shape.Box(new Vector3(0f, 0.62f + i * 0.15f, -0.2f), new Vector3(0.36f, 0.07f, 0.03f), "wood");
                shape.Home();
            }
            const float top = 0.77f;
            foreach ((float x, float z) in new[] { (-0.85f, 0.35f), (0.85f, 0.55f) })
            {
                shape.Prism(16, new Vector3(x, top, z), 0.1f, 0.15f, 0.02f, "ice");
                shape.Box(new Vector3(x - 0.02f, top + 0.04f, z), new Vector3(0.12f, 0.025f, 0.12f), "toast");
                shape.Box(new Vector3(x - 0.02f, top + 0.058f, z + 0.01f), new Vector3(0.05f, 0.016f, 0.05f), "butter");
                shape.Prism(12, new Vector3(x + 0.18f, top, z + 0.14f), 0.04f, 0.045f, 0.1f, "orange");
                shape.Prism(12, new Vector3(x + 0.18f, top + 0.085f, z + 0.14f), 0.036f, 0.036f, 0.006f, "wood-dark");
                shape.Box(new Vector3(x + 0.235f, top + 0.05f, z + 0.14f), new Vector3(0.03f, 0.05f, 0.012f), "orange");
            }
            // A pitcher of something orange, a bowl of peaches: the Hill Country's are good.
            shape.Prism(14, new Vector3(0.25f, top, 0.75f), 0.08f, 0.1f, 0.22f, "ice");
            shape.Prism(14, new Vector3(0.25f, top + 0.2f, 0.75f), 0.085f, 0.085f, 0.025f, "orange");
            shape.Prism(14, new Vector3(-0.2f, top, 0.8f), 0.09f, 0.2f, 0.09f, "teal");
            for (uint i = 0; i < 5; i++) shape.Blob(new Vector3(-0.2f, top + 0.1f, 0.8f) + Round(i / 5f) * 0.09f, Vector3.one * 0.12f, "peach", i, 0.04f);
            shape.Blob(new Vector3(-0.2f, top + 0.18f, 0.8f), Vector3.one * 0.12f, "peach", 9u, 0.04f);
            kit.Drawn(table, "Table", shape.Save("moloch-breakfast"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Solid(kit, table, "Solid", Vector3.up * 0.38f, new Vector3(1.9f, 0.77f, 1.9f));

            // The paper, folded open to its front page, read from the south side of the table.
            GameObject words = kit.Node(table, "Front Page", new Vector3(0f, top + 0.085f, -0.42f), new Vector3(90f, 4f, 0f));
            kit.Box(words, "Face", "newsprint", Vector3.zero, new Vector3(1.2f, 1.36f, 0.012f), default, false);
            for (int i = 1; i < 3; i++) // the rest of it, underneath
                kit.Box(words, "Section " + i, kit.Grain(i % 2 == 0 ? "newsprint" : "newsprint-shade"), new Vector3(0.02f * i, -0.015f * i, 0.024f * i), new Vector3(1.2f, 1.36f, 0.014f), new Vector3(0f, 0f, i * 1.3f), false);
            kit.Words(words, "Nameplate", head.paper, new Vector3(0f, 0.53f, -0.03f), 0.11f, "newsprint-ink");
            kit.Words(words, "Motto", head.motto, new Vector3(0f, 0.43f, -0.03f), 0.034f, "newsprint-ink");
            kit.Words(words, "Folio", head.edition + "   " + head.place + "   " + head.date + "   " + head.price, new Vector3(0f, 0.375f, -0.03f), 0.025f, "newsprint-ink");
            kit.Box(words, "Rule", kit.Grain("newsprint-ink", WorldKit.LiftPicture), new Vector3(0f, 0.345f, -0.027f), new Vector3(1.12f, 0.008f, 0.004f), default, false);
            kit.Words(words, "Headline", head.headline, new Vector3(0f, 0.25f, -0.03f), 0.115f, "newsprint-ink");
            kit.Words(words, "Deck", head.deck, new Vector3(0f, 0.11f, -0.03f), 0.042f, "newsprint-ink", default, TextAnchor.MiddleCenter, 44);
            kit.Box(words, "Lead Art", kit.Grain("newsprint-shade", WorldKit.LiftPicture), new Vector3(0f, -0.24f, -0.027f), new Vector3(1.05f, 0.5f, 0.004f), default, false);
            kit.Words(words, "Byline", head.byline, new Vector3(-0.52f, -0.55f, -0.03f), 0.03f, "newsprint-hot", default, TextAnchor.MiddleLeft);

            // Loose pages, lifted off the table and over the rail every couple of minutes: two
            // cards back to back, so a page that turns over is still a page.
            Material loosePaper = kit.Lit("newsprint-sheet", WorldArt.Colour("newsprint"), "newsprint", 0f, new Vector2(0.25f, 0.25f));
            for (int i = 0; i < 3; i++)
            {
                GameObject loose = kit.Node(page, "Loose Page " + i);
                Vector3 from = new Vector3(-9f, 0.7f + i * 0.4f, -3f + i), to = new Vector3(10f, 2f + i * 0.3f, 4f - i * 1.5f);
                GameObject body = kit.Node(loose, "Page", from);
                foreach (float side in new[] { 0f, 180f })
                    kit.Card(body, side == 0f ? "Front" : "Back", loosePaper, new Vector3(0f, 0f, side == 0f ? -0.001f : 0.001f), new Vector2(0.55f, 0.75f), new Vector3(0f, side, 0f))
                        .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Drift(kit, loose, body.transform, from, to, 140f + i * 23f, 9f + i * 2f, i * 41f, new Vector3(180f + i * 60f, 90f, 240f - i * 50f));
            }
        }

        /// <summary>What is round the porch: grass in tufts, limestone, oaks and cedars, a wire fence, a wind pump, and hills.</summary>
        private static void Country(WorldKit kit, GameObject page)
        {
            var near = new Shape();
            for (uint i = 0; i < 150; i++)
            {
                var at = new Vector3(Mathf.Lerp(-11.6f, 11.6f, Shape.Hash(i, 1u)), 0f, Mathf.Lerp(-11.6f, 11.6f, Shape.Hash(i, 2u)));
                if (Mathf.Abs(at.x) < 5.4f && Mathf.Abs(at.z) < 5.4f) continue;
                if (Mathf.Abs(at.x) < 1.6f && at.z < 0f || Mathf.Abs(at.z) < 1.6f && at.x < 0f) continue;
                if (i % 12 == 0)
                {
                    near.Blob(at + Vector3.up * 0.1f, new Vector3(0.9f, 0.4f, 0.7f) * (0.5f + Shape.Hash(i, 3u)), "limestone", i, 0.18f);
                    continue;
                }
                for (uint blade = 0; blade < 6; blade++)
                {
                    float a = blade * 1.1f + i, lean = 0.06f + 0.16f * Shape.Hash(blade, i), tall = 0.18f + 0.3f * Shape.Hash(blade, i + 7u);
                    Vector3 tip = at + new Vector3(Mathf.Sin(a) * lean, tall, Mathf.Cos(a) * lean), side = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * 0.025f;
                    near.Face(new[] { at - side, tip, at + side }, at + Vector3.down, i % 3 == 0 ? "straw" : "scrub-dark", 0f, true);
                }
            }
            // Stepping stones to the two gates.
            for (uint i = 0; i < 7; i++)
            {
                float far = 5.6f + i * 0.95f, aside = (Shape.Hash(i, 60u) - 0.5f) * 0.5f;
                near.Prism(7, new Vector3(aside, 0f, -far), 0.46f, 0.42f, 0.035f, "limestone", 0f, i * 23f, 0.1f, i);
                near.Prism(7, new Vector3(-far, 0f, aside), 0.46f, 0.42f, 0.035f, "limestone", 0f, i * 31f, 0.1f, i + 20u);
            }
            // The fence: cedar posts and three wires, all the way round but for the gates.
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                for (int i = 0; i <= 8; i++)
                {
                    Vector3 a = turn * new Vector3(-11.6f + i * 2.9f, 0f, 11.6f);
                    bool gap = (side == 2 || side == 3) && i == 4;
                    if (gap) continue;
                    near.Prism(6, a, 0.08f, 0.07f, 1.15f + 0.12f * Shape.Hash((uint)i, (uint)side), "wood-dark");
                    if (i == 8 || ((side == 2 || side == 3) && (i == 3 || i == 4))) continue;
                    Vector3 b = turn * new Vector3(-11.6f + (i + 1) * 2.9f, 0f, 11.6f);
                    foreach (float y in new[] { 0.4f, 0.7f, 1f }) Strut(near, a + Vector3.up * y, b + Vector3.up * y, 0.012f, "grey-mid", 0f);
                }
            }
            Oak(near, new Vector3(8.2f, 0f, 7.6f), 1.15f, 4u);
            Oak(near, new Vector3(-8.4f, 0f, 8.2f), 0.95f, 9u);
            Oak(near, new Vector3(8.8f, 0f, -8f), 0.85f, 15u);
            foreach ((float x, float z, float s) in new[] { (-9.8f, -7f, 1f), (-7.8f, -9.8f, 0.8f), (3.4f, 10.2f, 0.9f), (10.3f, 1f, 1.1f), (-10.4f, 4f, 0.85f) })
                for (int tier = 0; tier < 5; tier++)
                    near.Prism(9, new Vector3(x, (0.15f + tier * 0.42f) * s, z), (0.85f - tier * 0.15f) * s, (0.4f - tier * 0.08f) * s, 0.62f * s, tier % 2 == 0 ? "cedar" : "scrub-dark", 0f, tier * 23f, 0.14f, (uint)(x * 10f + 200f) + (uint)tier);
            kit.Drawn(page, "Country", near.Save("moloch-country"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            foreach (Vector3 trunk in new[] { new Vector3(8.2f, 1f, 7.6f), new Vector3(-8.4f, 1f, 8.2f), new Vector3(8.8f, 1f, -8f) })
                Solid(kit, page, "Trunk " + trunk.x + " " + trunk.z, trunk, new Vector3(0.7f, 2f, 0.7f));

            // The wind pump, by the north fence.
            GameObject pump = kit.Node(page, "Wind Pump", new Vector3(-3.4f, 0f, 9.8f));
            var tower = new Shape();
            const float high = 6.4f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = Round(i / 4f + 0.125f) * 1f, b = Round(i / 4f + 0.125f) * 0.16f + Vector3.up * high, c = Round((i + 1) / 4f + 0.125f) * 1f, d = Round((i + 1) / 4f + 0.125f) * 0.16f + Vector3.up * high;
                Strut(tower, a, b, 0.07f, "grey-mid", 0f);
                for (int s = 1; s < 5; s++)
                {
                    Strut(tower, Vector3.Lerp(a, b, s / 5f), Vector3.Lerp(c, d, s / 5f), 0.04f, "grey-mid", 0f);
                    Strut(tower, Vector3.Lerp(a, b, (s - 1) / 5f), Vector3.Lerp(c, d, s / 5f), 0.025f, "grey-mid", 0f);
                }
            }
            tower.Face(new[] { new Vector3(0f, high + 0.05f, 0.2f), new Vector3(0f, high + 0.5f, 1.6f), new Vector3(0f, high - 0.3f, 1.6f) }, Vector3.right * 9f, "orange", 0f, true);
            tower.Prism(12, new Vector3(1.9f, 0f, 0f), 0.75f, 0.75f, 0.55f, "tin");
            tower.Prism(12, new Vector3(1.9f, 0.5f, 0f), 0.68f, 0.68f, 0.055f, "signal-blue");
            kit.Drawn(pump, "Tower", tower.Save("moloch-pump"), kit.PropMaterial(), Vector3.zero);
            Solid(kit, pump, "Solid", new Vector3(0f, 1.2f, 0f), new Vector3(1.5f, 2.4f, 1.5f));
            Solid(kit, pump, "Tank", new Vector3(1.9f, 0.3f, 0f), new Vector3(1.4f, 0.6f, 1.4f));
            var fan = new Shape();
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI / 7f, b = a + 0.3f;
                Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), Mathf.Sin(b));
                fan.Face(new[] { p * 0.3f, p * 1.15f, q * 1.15f + Vector3.forward * 0.14f, q * 0.3f + Vector3.forward * 0.05f }, Vector3.forward * 9f, "tin", 0f, true);
            }
            fan.Prism(8, new Vector3(0f, -0.06f, 0f), 0.1f, 0.1f, 0.12f, "grey-dark");
            GameObject wheel = kit.Drawn(pump, "Wheel", fan.Save("moloch-wheel"), kit.PropMaterial(), new Vector3(0f, high + 0.05f, -0.3f));
            var spin = kit.Udon<Spin>(wheel);
            spin.degrees = new Vector3(0f, 0f, 38f);
            kit.Done(spin);

            // The hills: three ridges, each paler than the one before, standing just inside the
            // shell (docs/GATES.md), so that they are the country's edge from anywhere in the room.
            var hills = new Shape();
            string[] ridges = { "hill-near", "hill-mid", "hill-far" };
            for (int ridge = 0; ridge < 3; ridge++)
            {
                float r = 17.4f + ridge * 0.35f;
                const int steps = 120;
                float Height(int i)
                {
                    float a = (i % steps) / (float)steps * Mathf.PI * 2f, seed = ridge * 2.1f;
                    return 1.1f + ridge * 0.75f + 0.55f * Mathf.Sin(a * 3f + seed) + 0.35f * Mathf.Sin(a * 7f + seed * 3f) + 0.12f * Mathf.Sin(a * 19f + seed) + (ridge == 0 ? 0.14f * Shape.Hash((uint)(i % steps), 44u) : 0f);
                }
                for (int i = 0; i < steps; i++)
                {
                    Vector3 a = Round(i / (float)steps) * r, b = Round((i + 1) / (float)steps) * r;
                    hills.Face(new[] { a + Vector3.down * 7f, a + Vector3.up * Height(i), b + Vector3.up * Height(i + 1), b + Vector3.down * 7f }, (a + b) * 2f, ridges[ridge], 0.55f + ridge * 0.15f);
                }
            }
            MeshRenderer shown = kit.Drawn(page, "Hills", hills.Save("moloch-hills"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>();
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
        }

        /// <summary>A live oak: a short trunk, long low limbs, and a wide flat crown in several masses.</summary>
        private static void Oak(Shape shape, Vector3 at, float size, uint seed)
        {
            Vector3 fork = at + Vector3.up * 1.5f * size;
            shape.Prism(8, at, 0.34f * size, 0.24f * size, 1.5f * size, "bark", 0f, 0f, 0.08f, seed);
            for (uint i = 0; i < 7; i++)
            {
                float a = i * 0.898f + seed, reach = (1.4f + 0.8f * Shape.Hash(i, seed)) * size;
                Vector3 end = fork + new Vector3(Mathf.Sin(a) * reach, (0.5f + 0.5f * Shape.Hash(i, seed + 4u)) * size, Mathf.Cos(a) * reach);
                Vector3 bend = Vector3.Lerp(fork, end, 0.5f) + Vector3.down * 0.12f * size;
                Strut(shape, fork + Vector3.down * 0.1f, bend, 0.2f * size, "bark", 0f);
                Strut(shape, bend, end, 0.13f * size, "bark", 0f);
                for (uint c = 0; c < 5; c++)
                {
                    var off = new Vector3(Shape.Hash(c, seed + i) - 0.5f, (Shape.Hash(c, seed + i + 30u) - 0.3f) * 0.6f, Shape.Hash(c, seed + i + 60u) - 0.5f) * 1.5f * size;
                    shape.Blob(end + off + Vector3.up * 0.3f * size, new Vector3(1.15f, 0.8f, 1.1f) * size * (0.7f + 0.5f * Shape.Hash(c, i)), (c + i) % 2 == 0 ? "oak" : "oak-light", seed + i * 7u + c, 0.12f);
                }
            }
            for (uint c = 0; c < 9; c++)
                shape.Blob(fork + (Vector3.up * (1f + 0.4f * Shape.Hash(c, seed)) + Round(c / 9f) * (0.9f * Shape.Hash(c, seed + 2u))) * size, new Vector3(1.3f, 0.9f, 1.3f) * size, c % 3 == 0 ? "oak" : "oak-light", seed + 90u + c, 0.12f);
        }

        // ---- the notice of seizure ----

        /// <summary>
        /// /adam-carpenter/, the page MERX seized: a vault in the notice's own dark, its band and
        /// title the page's words, cordoned in tape, with what was taken crated up round it. Nothing
        /// in the world says it is here; the article at /blog/moloch/ links to it.
        /// </summary>
        private static void Seized(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "marble", "lilac-3"), Floor(kit, "marble-green"));
            GameObject notice = kit.Sign(page, "Notice", new Vector3(0f, 2.6f, 5.5f), new Vector2(6.4f, 2.6f), default, "soot");
            kit.Words(notice, "Band", "This domain name has been seized", new Vector3(0f, 0.55f, -0.06f), 0.32f, "brass");
            kit.Words(notice, "Title", "Notice of seizure", new Vector3(0f, -0.3f, -0.06f), 0.5f, "paper");

            var shape = new Shape();
            // The notice hangs between two columns, on a block.
            foreach (int side in new[] { -1, 1 })
            {
                shape.Box(new Vector3(side * 3.8f, 0.2f, 5.6f), new Vector3(1f, 0.4f, 1f), "soot");
                shape.Prism(16, new Vector3(side * 3.8f, 0.4f, 5.6f), 0.36f, 0.3f, 3.9f, "soot");
                shape.Box(new Vector3(side * 3.8f, 4.4f, 5.6f), new Vector3(0.9f, 0.2f, 0.9f), "brass");
                shape.Prism(8, new Vector3(side * 3.8f, 4.5f, 5.6f), 0.18f, 0.3f, 0.4f, "glow-red", 1f);
                Strut(shape, new Vector3(side * 3.5f, 3.5f, 5.6f), new Vector3(side * 3.2f, 3.5f, 5.55f), 0.08f, "brass", 0f);
            }
            shape.Box(new Vector3(0f, 0.3f, 5.6f), new Vector3(6.4f, 0.6f, 0.8f), "soot");
            shape.Box(new Vector3(0f, 0.63f, 5.6f), new Vector3(6.6f, 0.06f, 1f), "brass");
            // Tape round the middle, on posts, sagging.
            const int posts = 9;
            for (int i = 0; i < posts; i++)
            {
                Vector3 p = Round(i / (float)posts) * 7.6f, q = Round((i + 1) / (float)posts) * 7.6f;
                shape.Prism(10, p, 0.2f, 0.17f, 0.05f, "soot");
                shape.Prism(8, p + Vector3.up * 0.05f, 0.035f, 0.035f, 0.95f, "brass");
                shape.Blob(p + Vector3.up * 1.03f, Vector3.one * 0.1f, "brass", 1u, 0f);
                if (i == 4) continue; // the way in, towards the south gate
                Vector3 along = (q - p).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, along) * 0.005f;
                const int cuts = 10;
                for (int c = 0; c < cuts; c++)
                {
                    float s = c / (float)cuts, t = (c + 1) / (float)cuts;
                    Vector3 a = Vector3.Lerp(p, q, s) + Vector3.up * (0.86f - 0.5f * s * (1f - s)) + side, b = Vector3.Lerp(p, q, t) + Vector3.up * (0.86f - 0.5f * t * (1f - t)) + side;
                    shape.Face(new[] { a, b, b + Vector3.up * 0.11f, a + Vector3.up * 0.11f }, a - side * 10f, c % 2 == 0 ? "brass" : "soot", 0f, true);
                }
            }
            kit.Drawn(page, "Vault", shape.Save("seized-vault"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Solid(kit, page, "Notice Solid", new Vector3(0f, 1.5f, 5.6f), new Vector3(8.4f, 3f, 1f));

            // Evidence: crates and chests in rows along the walls, tagged with tape and nothing else.
            for (uint i = 0; i < 18; i++)
            {
                float along = -8.6f + i % 9 * 2.15f, x = i < 9 ? -9.6f : 9.6f;
                if (Mathf.Abs(along) < 2.6f) continue;
                string kind = Shape.Hash(i, 8u) > 0.7f ? "barrel" : "crate";
                kit.Prop(page, "Evidence " + i, kind, new Vector3(x, 0f, along), new Vector3(0f, Shape.Hash(i, 3u) * 30f - 15f, 0f), 1.1f, true);
                if (Shape.Hash(i, 12u) > 0.5f) kit.Prop(page, "Evidence On " + i, "crate", new Vector3(x, 0.95f, along), new Vector3(0f, Shape.Hash(i, 5u) * 60f, 0f), 0.8f);
            }
            kit.Motes(page, "Dust", "brass", new Vector3(0f, 2.5f, 0f), false, new Vector3(20f, 4f, 20f), 0.05f, 9f, 0.025f, 40, 6f, 0f);
        }

        // ---- cohost ----

        /// <summary>
        /// /cohost/: everything from the cohost era, on two drums that turn, one over the other, one
        /// each way, as slowly as scrolling. The room is put together the way posts were there: out of
        /// plain boxes that should not be able to do that.
        /// </summary>
        private static void Cohost(WorldKit kit, GameObject page)
        {
            string white = kit.Grain("cohost-white", WorldKit.LiftPaving), cherry = FloorOf(kit, ("plaster", "cohost-cherry")), mango = kit.Grain("cohost-mango", WorldKit.LiftPaving), berry = kit.Grain("cohost-strawberry", WorldKit.LiftPaving);
            Island(kit, page, new[]
            {
                new Band(2.6f, cherry), new Band(2.9f, white), new Band(5.2f, berry, white, 8), new Band(5.5f, white), new Band(8.6f, mango, berry, 4), new Band(9f, white), new Band(11.4f, white, mango, 40), new Band(12f, cherry),
            });
            SiteSpec site = ReadSite();
            AtlasSpec atlas = ReadAtlas();
            Material cardSkin = AtlasMaterial(kit, "posts", "site/posts", 2048);
            int[] order = Enumerable.Range(0, site.posts.Length).Where(i => site.posts[i].section == "cohost").OrderByDescending(i => Day(site.posts[i].date)).ThenBy(i => i).ToArray();

            GameObject middle = kit.Node(page, "Feed");
            var axle = new Shape();
            axle.Prism(24, Vector3.zero, 2.2f, 2f, 0.35f, "cohost-cherry");
            axle.Prism(24, Vector3.up * 0.35f, 1f, 1f, 3.4f, "cohost-plum");
            axle.Prism(24, Vector3.up * 3.75f, 2f, 2.2f, 0.3f, "cohost-cherry");
            axle.Prism(24, Vector3.up * 2.03f, 2.05f, 2.05f, 0.08f, "cohost-white");
            kit.Drawn(middle, "Axle", axle.Save("cohost-axle"), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Solid(kit, middle, "Solid", Vector3.up * 2f, new Vector3(3.4f, 4f, 3.4f));
            const int drums = 2, rows = 2;
            int perDrum = Mathf.CeilToInt(order.Length / (float)drums), perRow = Mathf.Max(6, Mathf.CeilToInt(perDrum / (float)rows));
            float round = perRow * 2.15f / (Mathf.PI * 2f);
            for (int d = 0; d < drums; d++)
            {
                GameObject drum = kit.Node(middle, "Drum " + d, Vector3.up * (0.5f + (drums - 1 - d) * 1.65f));
                var frame = new Shape();
                var cards = new Cards();
                for (int i = 0; i < perRow * rows; i++)
                {
                    int k = d * perDrum + i;
                    float bearing = i % perRow * 360f / perRow, y = (rows - 1 - i / perRow) * 0.76f + 0.38f;
                    Quaternion turn = Quaternion.Euler(0f, bearing + 180f, 0f);
                    Vector3 at = Round(bearing / 360f) * round + Vector3.up * y;
                    frame.At(at, new Vector3(0f, bearing + 180f, 0f));
                    frame.Box(new Vector3(0f, 0f, 0.05f), new Vector3(2.08f, 0.71f, 0.08f), i % 2 == 0 ? "cohost-white" : "cohost-mango");
                    if (i < perDrum && k < order.Length) cards.Add(at + turn * new Vector3(0f, 0f, 0.004f), turn, new Vector2(1.94f, 0.606f), Cell(atlas.posts, order[k]));
                    frame.Home();
                    if (i < perRow) Strut(frame, Vector3.up * 0.78f + Round(bearing / 360f) * 1f, Vector3.up * 0.78f + Round(bearing / 360f) * (round - 0.1f), 0.06f, "cohost-cherry", 0f);
                }
                kit.Drawn(drum, "Frame", frame.Save("cohost-drum-" + d), kit.PropMaterial(), Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                kit.Drawn(drum, "Cards", cards.Save("cohost-cards-" + d), cardSkin, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var spin = kit.Udon<Spin>(drum);
                spin.degrees = new Vector3(0f, d == 0 ? 2.2f : -1.6f, 0f);
                kit.Done(spin);
            }

            // Cubes inside cubes, turning through each other: what CSS was never for.
            foreach ((Vector3 at, int n) in new[] { (new Vector3(-7.4f, 0f, -7.4f), 0), (new Vector3(7.4f, 0f, 7.4f), 1), (new Vector3(-7.4f, 0f, 7.4f), 2), (new Vector3(7.4f, 0f, -7.4f), 3) })
            {
                GameObject toy = kit.Node(page, "Crime " + n, at);
                kit.Tube(toy, "Foot", kit.Grain("cohost-plum"), Vector3.up * 0.2f, new Vector3(0.7f, 0.4f, 0.7f));
                Solid(kit, toy, "Solid", Vector3.up * 0.8f, new Vector3(1f, 1.6f, 1f));
                string[] colours = { "cohost-cherry", "cohost-mango", "cohost-strawberry", "cohost-white", "cohost-plum" };
                for (int layer = 0; layer < 5; layer++)
                {
                    var wire = new Shape();
                    float h = 0.62f - layer * 0.11f;
                    for (int i = 0; i < 8; i++)
                        for (int axis = 0; axis < 3; axis++)
                        {
                            if ((i & (1 << axis)) != 0) continue;
                            Vector3 Corner(int c) => new Vector3((c & 1) != 0 ? h : -h, (c & 2) != 0 ? h : -h, (c & 4) != 0 ? h : -h);
                            Strut(wire, Corner(i), Corner(i | 1 << axis), 0.05f, colours[(layer + n) % 5], 0.25f);
                        }
                    GameObject cube = kit.Drawn(toy, "Layer " + layer, wire.Save($"cohost-cube-{n}-{layer}"), kit.PropMaterial(), Vector3.up * 1.6f);
                    var spin = kit.Udon<Spin>(cube);
                    spin.degrees = new Vector3((n == 1 ? 12f : 0f) + layer * 3f, (n % 2 == 0 ? 1f : -1f) * (10f + layer * 9f), n == 2 ? layer * 8f : 0f);
                    kit.Done(spin);
                }
            }
        }

        // ---- the press kit, the games ----

        /// <summary>/style/: the site's materials, as slabs to walk round and look along.</summary>
        private static void StyleKit(WorldKit kit, GameObject page)
        {
            Slab(kit, page);
            string[] samples = { "marble", "marble-lilac", "marble-rose", "marble-navy", "marble-amber", "marble-green", "onyx-teal", "terrazzo", "terrazzo-night", "checker", "mosaic", "plate" };
            for (int i = 0; i < samples.Length; i++)
            {
                float bearing = 15f + i * 30f;
                Vector3 at = Round(bearing / 360f) * 8.4f;
                if (AtGate(Named(page.name), at * 1.4f, 0.3f)) continue;
                GameObject stand = kit.Node(page, "Sample " + samples[i], at, new Vector3(0f, bearing, 0f));
                kit.Box(stand, "Foot", kit.Grain("night-1"), new Vector3(0f, 0.15f, 0f), new Vector3(1.2f, 0.3f, 1.2f));
                kit.Box(stand, "Slab", kit.Surface(samples[i]), new Vector3(0f, 1.15f, 0f), new Vector3(1f, 1.7f, 0.16f));
            }
        }

        /// <summary>/games/: an arcade of them.</summary>
        private static void Games(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "carpet", "violet"), Floor(kit, "terrazzo-night"));
        }

        private static void Guestbook(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "asphalt"), Floor(kit, "concrete"));
        }

        // ---- the plant ----

        private static void Power(WorldKit kit, GameObject page)
        {
            Slab(kit, page);
        }

        private static void Water(WorldKit kit, GameObject page)
        {
            Slab(kit, page);
        }

        private static void Translation(WorldKit kit, GameObject page)
        {
            Slab(kit, page);
        }

        private static void Coherence(WorldKit kit, GameObject page)
        {
            Slab(kit, page);
        }

        private static void Attention(WorldKit kit, GameObject page)
        {
            Slab(kit, page);
        }
    }
}

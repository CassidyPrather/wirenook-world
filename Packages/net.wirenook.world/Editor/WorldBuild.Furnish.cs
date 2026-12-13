using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>What stands about in the rooms: plants (leaves, never flowers), an engine, books in heaps, a box for words to come in.</summary>
    public static partial class WorldBuild
    {
        /// <summary>The rooms with plants in them, what their pots are made of, and how many at most.</summary>
        private static readonly (string room, string pot, string trim, int most)[] Planted =
        {
            ("Index", "marble", "brass", 8), ("Blog", "marble-green", "brass", 8), ("Board Games", "marble-green", "wood-dark", 6), ("Goodreads", "marble-rose", "brass", 6),
            ("Vndb", "marble-navy", "brass", 4), ("Licenses", "marble", "brass", 4), ("Style", "marble-lilac", "brass", 4), ("Theater", "marble-amber", "brass", 4),
            ("VRChat", "marble-lilac", "brass", 6), ("Avatars", "marble-lilac", "brass", 8),
        };

        /// <summary>
        /// Puts plants round the edges of the rooms that have them, wherever nothing else stands: not
        /// before a gate, and not in a thing that is in the way already. Every place round the edge is tried, in
        /// an order that spreads them out, so a room that is changed finds new places for its plants by itself.
        /// </summary>
        private static void Plants(WorldKit kit)
        {
            foreach ((string name, string pot, string trim, int most) in Planted)
            {
                Room room = Named(name);
                Vector3 origin = room.Node.transform.position;
                // What is in the way: everything solid that is not the floor or the fence.
                var taken = new List<Bounds>();
                foreach (Collider each in room.Node.GetComponentsInChildren<Collider>(true))
                {
                    if (!kit.Keeps(each) || !(each is BoxCollider box)) continue;
                    var bounds = new Bounds(box.transform.TransformPoint(box.center) - origin, Vector3.zero);
                    for (int i = 0; i < 8; i++)
                        bounds.Encapsulate(box.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1f))) - origin);
                    if (bounds.max.y < 0.1f || bounds.min.y > 2.5f || each.transform.parent != null && each.transform.parent.name == "Fence") continue;
                    taken.Add(bounds);
                }

                float hx = room.Size.x * 0.5f, hz = room.Size.y * 0.5f;
                GameObject holder = kit.Node(room.Node, "Plants");
                int placed = 0;
                // A round floor's corners are sky: its plants go round it.
                bool round = room.Wide == room.Deep && room.Wide >= 5;
                for (int i = 0; i < 64 && placed < most; i++)
                {
                    float turn = i * 0.381966f % 1f;
                    Vector3 way = Round(turn);
                    Vector3 at = round ? way * (hx - 1.9f) : way * Mathf.Min((hx - 1.05f) / Mathf.Max(Mathf.Abs(way.x), 0.01f), (hz - 1.05f) / Mathf.Max(Mathf.Abs(way.z), 0.01f));
                    // Not where a gate opens, nor where whoever comes through it looks first.
                    if (AtGate(room, at, 0.9f)) continue;
                    var own = new Bounds(at + Vector3.up * 0.9f, new Vector3(1.3f, 1.8f, 1.3f));
                    if (taken.Any(each => each.Intersects(own))) continue;
                    own.Expand(2.6f);
                    taken.Add(own);
                    Planter(kit, holder, "Plant " + placed, at, i * 47f, pot, trim, placed % 3);
                    placed++;
                }
            }
        }

        /// <summary>A plant in a pot, of one of three kinds: broad leaves, blades, or a small tree clipped round.</summary>
        private static void Planter(WorldKit kit, GameObject parent, string name, Vector3 at, float turn, string pot, string trim, int kind)
        {
            GameObject plant = kit.Node(parent, name, at, new Vector3(0f, turn, 0f));
            var batch = new Batch();
            Shape stone = batch[kit.Surface(pot)], leaves = batch["prop"];
            stone.Lathe(Vector3.zero, Profile((0.2f, 0.06f), Cyma(V(0.2f, 0.06f), V(0.3f, 0.2f), false, 4), (0.33f, 0.34f), (0.345f, 0.42f)), "white", 0f, 28);
            leaves.Lathe(Vector3.zero, Profile((0.27f, 0f), Torus(V(0.27f, 0f), V(0.27f, 0.045f), 1f, 4), (0.21f, 0.07f)), trim, 0f, 28);
            leaves.Lathe(Vector3.zero, Profile((0.345f, 0.42f), Torus(V(0.37f, 0.42f), V(0.37f, 0.49f), 1f, 6), (0.32f, 0.49f), (0.31f, 0.46f)), trim, 0f, 28);
            leaves.Lathe(Vector3.zero, Profile((0.315f, 0.465f), (0.15f, 0.5f), (0f, 0.51f)), "bark", 0f, 20);
            if (kind == 2)
            {
                leaves.Tube(new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.02f, 0.75f, 0.012f), new Vector3(-0.015f, 1f, 0f), new Vector3(0f, 1.3f, 0f) }, 0.042f, "bark", 0f, false, 10, 0.75f);
                string[] greens = { "oak", "oak-light", "leaf" };
                leaves.Foliage(Vector3.up * 1.48f, new Vector3(0.86f, 0.8f, 0.86f), "oak", greens, 190, 0.15f, 11u);
                leaves.Foliage(Vector3.up * 2.0f, new Vector3(0.48f, 0.44f, 0.48f), "oak", greens, 80, 0.12f, 12u);
            }
            else
            {
                int count = kind == 0 ? 11 : 16;
                for (int i = 0; i < count; i++)
                {
                    // Each leaf in four pieces, bending over as it goes.
                    float a = i * 137.5f, share = i / (float)count;
                    float length = (kind == 0 ? 0.95f : 1.15f) * (0.75f + 0.35f * Shape.Hash((uint)i, 3u)), wide = kind == 0 ? 0.15f : 0.045f;
                    float pitch = Mathf.Lerp(4f, kind == 0 ? 52f : 34f, share), bend = kind == 0 ? 17f : 12f;
                    Quaternion way = Quaternion.Euler(0f, a, 0f);
                    Vector3 from = new Vector3(0f, 0.52f, 0f) + way * Vector3.forward * 0.07f;
                    string colour = i % 3 == 0 ? "leaf" : i % 3 == 1 ? "oak-light" : "cedar";
                    const int pieces = 4;
                    float[] widths = kind == 0 ? new[] { 0.12f, 0.8f, 1f, 0.7f, 0f } : new[] { 0.7f, 1f, 0.9f, 0.6f, 0f };
                    for (int k = 0; k < pieces; k++)
                    {
                        float lean = (pitch + bend * k) * Mathf.Deg2Rad;
                        Vector3 to = from + way * new Vector3(0f, Mathf.Cos(lean), Mathf.Sin(lean)) * (length / pieces);
                        Vector3 side = way * Vector3.right;
                        Vector3 rib = way * new Vector3(0f, Mathf.Sin(lean), -Mathf.Cos(lean)) * -0.02f;
                        foreach (int s in new[] { -1, 1 })
                        {
                            // Folded along the rib, so the two halves catch the light differently.
                            var corners = new List<Vector3> { from + rib, from + side * (s * wide * widths[k]) };
                            if (widths[k + 1] > 0f) corners.Add(to + side * (s * wide * widths[k + 1]));
                            corners.Add(to + rib);
                            leaves.Face(corners.ToArray(), from + way * new Vector3(0f, -1f, 1f), colour, 0f, true);
                        }
                        from = to;
                    }
                }
            }
            batch.Draw(kit, plant, "planter-" + pot + "-" + kind, true);
            var solid = kit.Get<CapsuleCollider>(kit.Node(plant, "Pot", Vector3.up * 0.5f));
            solid.radius = 0.36f;
            solid.height = 1f;
        }

        // ---- the steam room's engine ----

        /// <summary>
        /// A beam engine, as tall as a person and half again, going round: a flywheel, and the crank
        /// on it. It drives nothing. It is there because of the name on the gate.
        /// </summary>
        private static void Engine(WorldKit kit, GameObject page, Vector3 at, float bearing)
        {
            GameObject engine = kit.Node(page, "Engine", at, new Vector3(0f, bearing, 0f));
            var still = new Shape();
            still.Box(new Vector3(0f, 0.15f, 0f), new Vector3(4.4f, 0.3f, 1.9f), "grey-dark", 0f, 0.96f);
            still.Box(new Vector3(0f, 0.32f, 0f), new Vector3(4.1f, 0.04f, 1.6f), "brass");
            // The boiler, lying down, and its chimney.
            still.At(new Vector3(-0.95f, 1.05f, 0f), new Vector3(0f, 0f, 90f));
            still.Prism(20, Vector3.down * 0.95f, 0.6f, 0.6f, 1.9f, "signal-blue");
            foreach (float band in new[] { -0.9f, -0.35f, 0.2f, 0.75f }) still.Prism(20, Vector3.up * band, 0.625f, 0.625f, 0.09f, "brass");
            still.Prism(20, Vector3.up * 0.95f, 0.5f, 0.36f, 0.12f, "grey-dark");
            still.Home();
            foreach (float x in new[] { -1.6f, -0.3f }) still.Box(new Vector3(x, 0.45f, 0f), new Vector3(0.22f, 0.26f, 0.9f), "grey-dark");
            still.Prism(14, new Vector3(-1.5f, 1.55f, 0f), 0.15f, 0.13f, 1.25f, "grey-dark");
            still.Prism(14, new Vector3(-1.5f, 2.8f, 0f), 0.13f, 0.24f, 0.2f, "brass");
            still.Prism(14, new Vector3(-0.55f, 1.6f, 0f), 0.2f, 0.2f, 0.24f, "brass");
            still.Blob(new Vector3(-0.55f, 1.86f, 0f), new Vector3(0.4f, 0.34f, 0.4f), "brass", 3u, 0f);
            // The fire in it, and two dials.
            still.At(new Vector3(-1.92f, 1.0f, 0f), new Vector3(0f, 0f, 90f));
            still.Prism(16, Vector3.zero, 0.36f, 0.34f, 0.05f, "soot");
            still.Prism(16, Vector3.up * 0.05f, 0.2f, 0.18f, 0.03f, "glow-orange", 1f);
            still.Home();
            foreach (float x in new[] { -1.05f, -0.85f })
            {
                still.At(new Vector3(x - 0.02f, 1.42f, -0.5f), new Vector3(-60f, 0f, 0f));
                still.Prism(14, Vector3.zero, 0.08f, 0.08f, 0.05f, "brass");
                still.Prism(14, Vector3.up * 0.05f, 0.065f, 0.065f, 0.012f, "paper", 0.4f);
                still.Home();
            }
            // The cylinder, its pipe, and the wheel's bearings.
            still.At(new Vector3(0.42f, 0.95f, -0.42f), new Vector3(0f, 0f, 90f));
            still.Prism(16, Vector3.down * 0.3f, 0.24f, 0.24f, 0.6f, "brass");
            still.Home();
            Pipe(still, new Vector3(-0.55f, 1.85f, 0f), new Vector3(0.4f, 1.85f, -0.42f), 0.05f, "brass");
            Pipe(still, new Vector3(0.4f, 1.87f, -0.42f), new Vector3(0.4f, 1.1f, -0.42f), 0.05f, "brass");
            still.Box(new Vector3(0.42f, 0.5f, -0.42f), new Vector3(0.5f, 0.4f, 0.3f), "grey-dark");
            foreach (float z in new[] { -0.16f, 0.62f }) still.Box(new Vector3(1.5f, 0.85f, z), new Vector3(0.22f, 1.04f, 0.14f), "grey-dark", 0f, 0.7f);
            Stands(kit, engine, "Drawn", still, "steam-engine");
            Solid(kit, engine, "Wall", new Vector3(0f, 0.8f, 0f), new Vector3(4.4f, 1.6f, 1.9f));

            // The wheel turns about its own middle: rim, six spokes, hub, and the crank that stands off it.
            var wheel = new Shape();
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f, mid = (a + 7.5f) * Mathf.Deg2Rad;
                wheel.At(new Vector3(Mathf.Sin(mid) * 0.95f, Mathf.Cos(mid) * 0.95f, 0.22f), new Vector3(0f, 0f, -(a + 7.5f)));
                wheel.Box(Vector3.zero, new Vector3(0.262f, 0.13f, 0.2f), "glow-red", 0.04f);
                wheel.Home();
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Pipe(wheel, new Vector3(0f, 0f, 0.22f), new Vector3(Mathf.Sin(a) * 0.9f, Mathf.Cos(a) * 0.9f, 0.22f), 0.035f, "brass");
            }
            wheel.At(new Vector3(0f, 0f, -0.24f), new Vector3(90f, 0f, 0f));
            wheel.Prism(12, Vector3.zero, 0.06f, 0.06f, 0.98f, "silver");
            wheel.Prism(12, Vector3.up * 0.36f, 0.14f, 0.14f, 0.2f, "brass");
            wheel.Home();
            wheel.Box(new Vector3(0f, 0.13f, -0.28f), new Vector3(0.12f, 0.4f, 0.08f), "silver");
            wheel.At(new Vector3(0f, 0.28f, -0.46f), new Vector3(90f, 0f, 0f));
            wheel.Prism(10, Vector3.zero, 0.04f, 0.04f, 0.18f, "brass");
            wheel.Home();
            GameObject turning = Stands(kit, engine, "Wheel", wheel, "steam-wheel", new Vector3(1.5f, 1.37f, 0f));
            var spin = kit.Udon<Spin>(turning);
            spin.degrees = new Vector3(0f, 0f, -70f);
            kit.Done(spin);
            kit.Motes(engine, "Smoke", "ice", new Vector3(-1.5f, 3.05f, 0f), true, new Vector3(9f, 0.1f, 0f), 3.2f, 0.7f, 0.3f, 18, 4f, 0.25f);
        }

        // ---- books, in heaps ----

        /// <summary>A heap of very large books that has been there a while, with a few on top to sit on.</summary>
        private static void Heap(WorldKit kit, GameObject page, string name, Vector3 at, uint seed, int tall, float size)
        {
            GameObject heap = kit.Node(page, name, at);
            var made = new Shape();
            string[] covers = { "violet", "blue", "orange", "cedar", "cohost-cherry", "ink", "brass", "teal", "indigo" };
            float y = 0f;
            for (int i = 0; i < tall; i++)
            {
                uint n = seed * 31u + (uint)i;
                float wide = size * (0.75f + 0.35f * Shape.Hash(n, 1u)), deep = wide * 1.35f, thick = size * (0.11f + 0.13f * Shape.Hash(n, 2u));
                var turn = new Vector3(0f, (Shape.Hash(n, 3u) - 0.5f) * 46f, 0f);
                var off = new Vector3((Shape.Hash(n, 4u) - 0.5f) * 0.12f * size, y, (Shape.Hash(n, 5u) - 0.5f) * 0.12f * size);
                string cover = covers[(int)(Shape.Hash(n, 6u) * covers.Length)];
                made.At(off, turn);
                float board = Mathf.Max(0.026f, thick * 0.1f);
                made.Box(new Vector3(0f, board * 0.5f, 0f), new Vector3(wide, board, deep), cover);
                made.Box(new Vector3(0f, thick - board * 0.5f, 0f), new Vector3(wide, board, deep), cover);
                made.Box(new Vector3(0.01f * size, thick * 0.5f, 0f), new Vector3(wide * 0.94f, thick - board * 2f, deep * 0.95f), "cream");
                made.Box(new Vector3(-wide * 0.5f + board * 0.5f, thick * 0.5f, 0f), new Vector3(board, thick - board * 2f, deep), cover);
                foreach (float band in new[] { -0.36f, -0.3f, 0.33f }) made.Box(new Vector3(-wide * 0.5f, thick * 0.5f, deep * band), new Vector3(board * 0.5f, thick * 0.84f, deep * 0.022f), "brass");
                made.Home();
                y += thick + 0.001f;
            }
            Stands(kit, heap, "Drawn", made, "heap-" + Key(name));
            Solid(kit, heap, "Solid", new Vector3(0f, y * 0.5f, 0f), new Vector3(size * 0.95f, y, size * 1.2f));
            if (y < 0.75f) Sit(kit, heap, "Place", new Vector3(0f, y + 0.02f, 0f), new Vector3(0f, seed * 67f, 0f));
        }

        // ---- the box the words would be in ----

        /// <summary>A visual novel's box along the bottom of the view, as large as the room, with the mark that says there is more. There is not.</summary>
        private static void WordBox(WorldKit kit, GameObject page, Vector3 at)
        {
            GameObject box = kit.Node(page, "Word Box", at);
            var made = new Shape();
            made.Box(new Vector3(0f, 0.75f, 0.05f), new Vector3(6f, 1.3f, 0.1f), "brass");
            made.Box(new Vector3(0f, 0.75f, 0f), new Vector3(5.84f, 1.14f, 0.1f), "indigo", 0.25f);
            made.Box(new Vector3(-2.1f, 1.5f, 0.03f), new Vector3(1.6f, 0.36f, 0.14f), "brass");
            made.Box(new Vector3(-2.1f, 1.5f, -0.03f), new Vector3(1.46f, 0.24f, 0.1f), "night-2", 0.2f);
            foreach (int side in new[] { -1, 1 }) made.Box(new Vector3(side * 2.4f, 0.06f, 0.05f), new Vector3(0.3f, 0.12f, 0.9f), "brass");
            Stands(kit, box, "Drawn", made, "word-box");
            Solid(kit, box, "Wall", new Vector3(0f, 0.8f, 0.05f), new Vector3(6f, 1.6f, 0.2f));
            var mark = new Shape();
            mark.At(Vector3.zero, new Vector3(180f, 0f, 0f));
            mark.Prism(3, Vector3.zero, 0.11f, 0f, 0.17f, "glow-white", 1f);
            mark.Home();
            GameObject more = kit.Drawn(box, "More", mark.Save("word-box-mark"), kit.PropMaterial(), new Vector3(2.6f, 0.5f, -0.16f));
            var bobs = kit.Udon<Spin>(more);
            bobs.degrees = new Vector3(0f, 90f, 0f);
            bobs.bob = 0.05f;
            bobs.bobRate = 4f;
            kit.Done(bobs);
        }
    }
}

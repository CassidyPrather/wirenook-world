using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Wirenook.World.Editor.WorldBuild;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The world's props, each a mesh made by arithmetic from palette colours: what
    /// stands about in a dungeon (torches, pillars, barrels, a chest, crystals, mushrooms) and
    /// round the edge of the map (pines, rocks, mountains). What is turned, bent or stuffed is
    /// round; what is stone, ore or a far hill has its faces.
    /// </summary>
    internal static class WorldProps
    {
        private static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();

        private static readonly Dictionary<string, Action<Shape>> Builders = new Dictionary<string, Action<Shape>>
        {
            { "torch", Torch }, { "pillar", Pillar }, { "arch", Arch }, { "barrel", Barrel }, { "crate", Crate },
            { "chest-base", ChestBase }, { "chest-lid", ChestLid }, { "gold-pile", GoldPile }, { "crown", Crown },
            { "crystal-cyan", s => Crystal(s, "cyan", 3u) }, { "crystal-magenta", s => Crystal(s, "magenta", 11u) },
            { "crystal-lavender", s => Crystal(s, "lavender", 23u) },
            { "rock-a", s => Rock(s, 5u) }, { "rock-b", s => Rock(s, 19u) }, { "rock-c", s => Rock(s, 42u) },
            { "stalagmite", Stalagmite }, { "pine", Pine }, { "bush", Bush },
            { "mushroom-magenta", s => Mushroom(s, "magenta") }, { "mushroom-cyan", s => Mushroom(s, "cyan") },
            { "lantern-post", LanternPost }, { "lantern", Lantern }, { "lantern-light", LanternLight }, { "lantern-lit", LanternLit },
            { "planter", Planter }, { "vine", Vine }, { "bud", Bud }, { "banner", Banner }, { "mountain", Mountain },
            { "rubble", Rubble }, { "shelf", Shelf }, { "campfire", Campfire }, { "log", Log },
            { "table", Table }, { "stool", Stool },
            { "pedestal", s => Pedestal(s, "ice") }, { "pedestal-empty", s => Pedestal(s, "lilac-1") },
            { "plinth", Plinth }, { "disc", Disc },
            { "grill", Grill }, { "cooler", Cooler }, { "picnic-table", PicnicTable }, { "fan", PaperFan },
            { "watering-can", WateringCan }, { "basin", Basin }, { "bleacher", Bleacher }, { "torch-stand", TorchStand },
        };

        /// <summary>
        /// Props read from files in Meshes~ that scripts/import-props.py (the CC0 mirror's packs) and
        /// scripts/make-bunny.py (the Stanford bunny) write, each at the size it is drawn: faces with a
        /// palette colour each, nothing else. CREDITS.md says where each came from.
        /// </summary>
        private static readonly Dictionary<string, (string file, float scale)> Imported = new Dictionary<string, (string, float)>
        {
            { "stanford-bunny", ("stanford-bunny.obj", 2.6f) },
            { "torch-hand", ("cc0-torch.obj", 0.55f) }, { "lolly", ("cc0-popsicle.obj", 0.62f) },
            { "wrench", ("cc0-wrench.obj", 0.5f) }, { "mallet", ("cc0-mallet.obj", 0.5f) },
            { "workbench", ("cc0-workbench.obj", 3.1f) }, { "anvil", ("cc0-anvil.obj", 0.55f) },
            { "well", ("cc0-well.obj", 1.8f) }, { "cart", ("cc0-cart.obj", 2.2f) },
            { "patty-raw", ("cc0-patty-raw.obj", 0.21f) }, { "patty-cooked", ("cc0-patty-cooked.obj", 0.21f) },
            { "patty-burnt", ("cc0-patty-burnt.obj", 0.21f) }, { "gazebo", ("cc0-gazebo.obj", 2.4f) },
            { "hedge", ("cc0-hedge.obj", 4f) }, { "pot", ("cc0-pot.obj", 2.5f) },
            { "flower-purple", ("cc0-flower-purple.obj", 2f) }, { "flower-red", ("cc0-flower-red.obj", 2f) },
            { "log-stack", ("cc0-log-stack.obj", 2f) }, { "stump", ("cc0-stump.obj", 2.1f) },
            { "bucket", ("cc0-bucket.obj", 1.85f) }, { "tent", ("cc0-tent.obj", 3.6f) },
        };

        /// <summary>The prop of that name, built on first asking in a run.</summary>
        public static Mesh Get(string name)
        {
            if (Made.TryGetValue(name, out Mesh known) && known != null) return known;
            var shape = new Shape();
            if (Imported.TryGetValue(name, out (string file, float scale) imported)) Read(shape, imported.file, imported.scale);
            else if (Builders.TryGetValue(name, out Action<Shape> build)) build(shape);
            else throw new ArgumentException("not a prop: " + name);
            Mesh mesh = shape.Save("prop-" + name);
            Made[name] = mesh;
            return mesh;
        }

        public static void Forget()
        {
            Made.Clear();
        }

        /// <summary>
        /// The faces of one of the world's own OBJ files in Meshes~: `usemtl` names the palette colour
        /// of the faces after it, x is mirrored into Unity's left-handed space, and the winding (the
        /// OBJ's, anticlockwise outward) says which side of each face is out.
        /// </summary>
        private static void Read(Shape shape, string file, float scale)
        {
            string path = WorldArt.Root + "/Meshes~/" + file;
            var positions = new List<Vector3>();
            string colour = "grey-mid";
            foreach (string raw in File.ReadAllLines(path))
            {
                string[] parts = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (parts[0] == "usemtl") colour = parts[1];
                else if (parts[0] == "v")
                {
                    positions.Add(new Vector3(
                        -float.Parse(parts[1], CultureInfo.InvariantCulture),
                        float.Parse(parts[2], CultureInfo.InvariantCulture),
                        float.Parse(parts[3], CultureInfo.InvariantCulture)) * scale);
                }
                else if (parts[0] == "f")
                {
                    var corners = new Vector3[parts.Length - 1];
                    Vector3 centroid = Vector3.zero;
                    for (int c = 1; c < parts.Length; c++)
                    {
                        int index = int.Parse(parts[c].Split('/')[0], CultureInfo.InvariantCulture);
                        corners[c - 1] = positions[index > 0 ? index - 1 : positions.Count + index];
                        centroid += corners[c - 1];
                    }

                    centroid /= corners.Length;
                    // Newell's sum over every edge; mirrored on reading, the winding is turned round.
                    Vector3 normal = Vector3.zero;
                    for (int c = 0; c < corners.Length; c++)
                    {
                        Vector3 here = corners[c], next = corners[(c + 1) % corners.Length];
                        normal += new Vector3((here.y - next.y) * (here.z + next.z), (here.z - next.z) * (here.x + next.x), (here.x - next.x) * (here.y + next.y));
                    }
                    if (normal.sqrMagnitude < 1e-16f) continue;
                    normal = -normal.normalized;
                    shape.Face(corners, centroid - normal * 0.01f, colour);
                }
            }

            if (positions.Count == 0) throw new InvalidOperationException("no faces in " + path);
        }

        // A sconce: its back is on the wall at z = 0 and it reaches out towards -Z.
        private static void Torch(Shape s)
        {
            s.Box(new Vector3(0f, 0f, -0.02f), new Vector3(0.15f, 0.44f, 0.04f), "grey-dark", 0f, 1f, 0.012f);
            s.Finish(Shape.Metal);
            s.Tube(new[] { new Vector3(0f, -0.14f, -0.03f), new Vector3(0f, -0.17f, -0.12f), new Vector3(0f, -0.15f, -0.21f), new Vector3(0f, -0.08f, -0.26f), new Vector3(0f, -0.02f, -0.27f) }, 0.02f, "grey-mid");
            foreach (float y in new[] { -0.16f, 0.16f }) s.Ball(new Vector3(0f, y, -0.045f), new Vector3(0.03f, 0.03f, 0.018f), "grey-mid", 0f, 8);
            s.Finish();
            s.Lathe(new Vector3(0f, -0.05f, -0.27f), Profile((0.02f, 0f), Cyma(V(0.03f, 0.01f), V(0.1f, 0.13f), false), Torus(V(0.1f, 0.13f), V(0.1f, 0.165f), 1f, 4), (0.085f, 0.165f), (0.075f, 0.13f), (0f, 0.12f)), "brass", 0f, 16);
            s.Flame(new Vector3(0f, 0.07f, -0.27f), 0.085f, 0.4f, new Vector3(0.05f, 0f, -0.02f), "glow-orange");
            s.Flame(new Vector3(0.045f, 0.07f, -0.3f), 0.05f, 0.27f, new Vector3(0.05f, 0f, -0.04f), "glow-warm", 2f);
            s.Flame(new Vector3(-0.045f, 0.07f, -0.29f), 0.045f, 0.22f, new Vector3(-0.05f, 0f, -0.03f), "glow-warm", 4f);
        }

        // Stands on the floor, 4.2 m to its top like the dungeon's walls.
        private static void Pillar(Shape s)
        {
            s.Box(new Vector3(0f, 0.11f, 0f), new Vector3(0.74f, 0.22f, 0.74f), "grey-mid", 0f, 1f, 0.025f);
            s.Lathe(new Vector3(0f, 0.22f, 0f), Profile((0.33f, 0f), Torus(V(0.32f, 0f), V(0.32f, 0.1f), 1f, 6), (0.29f, 0.11f), Cyma(V(0.29f, 0.11f), V(0.27f, 0.17f), true, 3), Torus(V(0.27f, 0.17f), V(0.27f, 0.23f), 1f, 4), (0.25f, 0.24f)), "grey-light", 0f, 28);
            s.Lathe(new Vector3(0f, 0.45f, 0f), Profile((0.25f, 0f), (0.247f, 1.1f), (0.215f, 3.25f)), "lilac-0", 0f, 0, 14, 0.09f);
            s.Lathe(new Vector3(0f, 3.69f, 0f), Profile((0.23f, 0f), Torus(V(0.22f, 0f), V(0.22f, 0.05f), 1f, 4), (0.22f, 0.07f), Cyma(V(0.22f, 0.07f), V(0.33f, 0.19f), false, 5), (0.34f, 0.21f)), "grey-light", 0f, 28);
            s.Box(new Vector3(0f, 4.045f, 0f), new Vector3(0.8f, 0.31f, 0.8f), "grey-mid", 0f, 1f, 0.025f);
        }

        // A round arch for a doorway 2.4 m wide, standing on the floor across x.
        private static void Arch(Shape s)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(new Vector3(side * 1.42f, 0.2f, 0f), new Vector3(0.56f, 0.4f, 0.6f), "grey-mid");
                s.Box(new Vector3(side * 1.42f, 1.3f, 0f), new Vector3(0.44f, 1.8f, 0.5f), "lilac-0");
            }

            const int stones = 9;
            for (int i = 0; i < stones; i++)
            {
                float angle = 180f * (i + 0.5f) / stones;
                float radians = angle * Mathf.Deg2Rad;
                bool key = i == stones / 2;
                s.At(new Vector3(Mathf.Cos(radians) * 1.42f, 2.2f + Mathf.Sin(radians) * 1.42f, 0f), new Vector3(0f, 0f, angle - 90f));
                s.Box(Vector3.zero, new Vector3(0.52f, key ? 0.6f : 0.46f, key ? 0.62f : 0.5f), key ? "orange" : i % 2 == 0 ? "grey-light" : "lilac-0", 0f, 1.12f);
            }

            s.Home();
        }

        private static void Barrel(Shape s)
        {
            // Staves bellied out, hoops round them, a head let in at the top, a bung in the side.
            float Belly(float y) => 0.27f + 0.075f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(y / 0.9f));
            Vector2[] side = Enumerable.Range(0, 11).Select(i => V(Belly(i * 0.09f), i * 0.09f)).Concat(new[] { V(0.25f, 0.9f), V(0.25f, 0.855f) }).ToArray();
            s.Lathe(Vector3.zero, side, "wood", 0f, 0, 16, 0.035f, 24f);
            s.Lathe(Vector3.zero, Profile((0.252f, 0.858f), (0f, 0.858f)), "wood-dark", 0f, 24);
            foreach (float y in new[] { 0.06f, 0.27f, 0.57f, 0.78f })
                s.Lathe(Vector3.zero, Profile((Belly(y) - 0.02f, y), (Belly(y) + 0.008f, y), (Belly(y + 0.06f) + 0.008f, y + 0.06f), (Belly(y + 0.06f) - 0.02f, y + 0.06f), (Belly(y) - 0.02f, y)), "brass", 0f, 32);
            for (int i = -1; i <= 1; i++) s.Box(new Vector3(i * 0.15f, 0.86f, 0f), new Vector3(0.006f, 0.006f, 0.4f), "ink", 0f, 1f, 0f);
            s.Ball(new Vector3(0f, 0.45f, -0.345f), new Vector3(0.06f, 0.06f, 0.04f), "cream", 0f, 10);
        }

        private static void Crate(Shape s)
        {
            // Boards with gaps between them round a dark inside, held by battens, with nails in them.
            s.Box(new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 0.6f, 0.6f), "ink", 0f, 1f, 0f);
            for (int turn = 0; turn < 4; turn++)
            {
                s.At(Vector3.zero, new Vector3(0f, turn * 90f, 0f));
                for (int i = 0; i < 4; i++)
                    s.Box(new Vector3(0f, 0.1325f + i * 0.145f, -0.31f), new Vector3(0.62f, 0.134f, 0.03f), i % 2 == 0 ? "wood" : "bark", 0f, 1f, 0.006f);
                s.Box(new Vector3(-0.3f, 0.35f, -0.335f), new Vector3(0.095f, 0.7f, 0.03f), "wood-dark", 0f, 1f, 0.008f);
                s.Box(new Vector3(0.295f, 0.35f, -0.335f), new Vector3(0.085f, 0.7f, 0.03f), "wood-dark", 0f, 1f, 0.008f);
                foreach (float x in new[] { -0.3f, 0.295f })
                foreach (float y in new[] { 0.06f, 0.35f, 0.64f }) s.Ball(new Vector3(x, y, -0.351f), new Vector3(0.018f, 0.018f, 0.01f), "grey-mid", 0f, 6);
                s.At(Quaternion.Euler(0f, turn * 90f, 0f) * new Vector3(0f, 0.35f, -0.333f), new Vector3(0f, turn * 90f, 47f));
                s.Box(Vector3.zero, new Vector3(0.72f, 0.08f, 0.02f), "wood-dark", 0f, 1f, 0.006f);
            }
            s.Home();
            for (int i = 0; i < 4; i++)
                s.Box(new Vector3(0f, 0.665f, -0.2325f + i * 0.155f), new Vector3(0.64f, 0.03f, 0.144f), i % 2 == 0 ? "bark" : "wood", 0f, 1f, 0.006f);
            foreach (int x in new[] { -1, 1 }) s.Box(new Vector3(x * 0.2f, 0.69f, 0f), new Vector3(0.08f, 0.02f, 0.62f), "wood-dark", 0f, 1f, 0.006f);
        }

        // The chest's front is its -Z side.
        private static void ChestBase(Shape s)
        {
            for (int i = 0; i < 3; i++) s.Box(new Vector3(0f, 0.08f + i * 0.142f, 0f), new Vector3(0.88f - i * 0.004f, 0.137f, 0.54f), i % 2 == 0 ? "wood" : "bark", 0f, 1f, 0.01f);
            s.Box(new Vector3(0f, 0.022f, 0f), new Vector3(0.93f, 0.044f, 0.59f), "wood-dark", 0f, 1f, 0.01f);
            foreach (float x in new[] { -0.415f, -0.15f, 0.15f, 0.415f })
            {
                s.Box(new Vector3(x, 0.225f, 0f), new Vector3(0.07f, 0.43f, 0.575f), "brass", 0f, 1f, 0.01f);
                foreach (float y in new[] { 0.1f, 0.24f, 0.38f }) s.Ball(new Vector3(x, y, -0.288f), new Vector3(0.026f, 0.026f, 0.016f), "brass", 0f, 8);
            }
            s.Box(new Vector3(0f, 0.34f, -0.285f), new Vector3(0.15f, 0.17f, 0.035f), "brass", 0f, 1f, 0.014f);
            s.Ball(new Vector3(0f, 0.36f, -0.3f), new Vector3(0.034f, 0.034f, 0.014f), "ink", 0f, 10);
            s.Box(new Vector3(0f, 0.325f, -0.302f), new Vector3(0.014f, 0.05f, 0.01f), "ink", 0f, 1f, 0f);
            foreach (int x in new[] { -1, 1 })
                s.Tube(Enumerable.Range(0, 9).Select(i => i * Mathf.PI / 8f).Select(a => new Vector3(x * (0.455f + 0.05f * Mathf.Sin(a)), 0.3f - 0.07f * Mathf.Sin(a), Mathf.Cos(a) * 0.1f)).ToArray(), 0.012f, "brass");
        }

        // The lid, hinged along its back edge: the mesh's origin is the hinge.
        private static void ChestLid(Shape s)
        {
            // A barrel lid: half a round lying along x, bound like the base.
            Vector2[] Half(float more) => Enumerable.Range(0, 13).Select(i => Mathf.PI * i / 12f).Select(a => V(-0.28f + Mathf.Cos(a) * (0.27f + more), 0.02f + Mathf.Sin(a) * (0.2f + more))).ToArray();
            s.At(Vector3.zero, new Vector3(0f, -90f, 0f));
            s.Loaf(Half(0f), V(-0.28f, 0.08f), -0.44f, 0.44f, 0.01f, 0f, "wood-dark", 2, 1, 24f);
            foreach (float x in new[] { -0.415f, -0.15f, 0.15f, 0.415f }) s.Loaf(Half(0.016f), V(-0.28f, 0.08f), x - 0.035f, x + 0.035f, 0.008f, 0f, "brass", 2, 1, 24f);
            s.Home();
            s.Box(new Vector3(0f, 0.04f, -0.565f), new Vector3(0.1f, 0.1f, 0.03f), "brass", 0f, 1f, 0.012f);
        }

        private static void GoldPile(Shape s)
        {
            s.Lathe(Vector3.zero, Profile((0.55f, 0f), (0.5f, 0.05f), (0.36f, 0.15f), (0.2f, 0.24f), (0f, 0.29f)), "brass", 0f, 24);
            // Coins lying over the heap and round it, each with a rim.
            for (uint i = 0; i < 64u; i++)
            {
                float angle = i * 2.39996f, reach = 0.66f * Mathf.Sqrt((i + 0.5f) / 64f);
                float high = Mathf.Max(0.004f, 0.3f * (1f - reach / 0.55f) * (1f - 0.1f * Shape.Hash(i, 6u))), slope = reach < 0.55f ? 26f : 3f;
                s.At(new Vector3(Mathf.Sin(angle) * reach, high, Mathf.Cos(angle) * reach),
                    (Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f) * Quaternion.Euler(slope + (Shape.Hash(i, 8u) - 0.5f) * 30f, 0f, (Shape.Hash(i, 9u) - 0.5f) * 30f)).eulerAngles);
                s.Lathe(Vector3.zero, Profile((0.058f, 0f), (0.06f, 0.006f), (0.058f, 0.016f), (0.047f, 0.016f), (0.045f, 0.012f), (0f, 0.012f)), i % 3u == 0u ? "banana" : "brass", 0f, 12);
            }
            s.Home();
        }

        private static void Crown(Shape s)
        {
            s.Finish(Shape.Metal);
            s.Lathe(Vector3.zero, Profile((0.108f, 0f), Torus(V(0.115f, 0f), V(0.115f, 0.018f), 1f, 4), (0.116f, 0.05f), Torus(V(0.117f, 0.05f), V(0.118f, 0.065f), 1f, 4), (0.108f, 0.065f), (0.102f, 0f)), "brass", 0.15f, 28);
            for (int i = 0; i < 8; i++)
            {
                float angle = 45f * i, tall = i % 2 == 0 ? 0.085f : 0.05f;
                s.At(Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0.06f, -0.112f), new Vector3(0f, angle, 0f));
                s.Face(new[] { new Vector3(-0.04f, 0f, 0f), new Vector3(0.04f, 0f, 0f), new Vector3(0.012f, tall * 0.6f, -0.006f), new Vector3(0f, tall, -0.01f), new Vector3(-0.012f, tall * 0.6f, -0.006f) }, new Vector3(0f, 0f, 1f), "brass", 0.15f, true);
                s.Ball(new Vector3(0f, tall + 0.006f, -0.01f), Vector3.one * (i % 2 == 0 ? 0.024f : 0.017f), i % 2 == 0 ? "banana" : "ice", 0.2f, 10);
                s.Ball(new Vector3(0f, -0.026f, -0.005f), new Vector3(0.022f, 0.026f, 0.014f), i % 2 == 0 ? "glow-orange" : "violet", i % 2 == 0 ? 0.6f : 0.1f, 8);
            }
            s.Home();
            s.Finish();
            s.Lathe(Vector3.zero, Profile((0.104f, 0.02f), (0.1f, 0.06f), (0.07f, 0.085f), (0f, 0.094f)), "violet", 0f, 20);
        }

        private static void Crystal(Shape s, string colour, uint seed)
        {
            s.Blob(new Vector3(0f, 0.04f, 0f), new Vector3(0.7f, 0.2f, 0.6f), "grey-mid", seed, 0.3f, 0f, "night-3");
            for (uint i = 0; i < 5u; i++)
            {
                float lean = i == 0u ? 0f : 18f + Shape.Hash(seed, i) * 26f;
                float round = Shape.Hash(seed, i + 10u) * 360f;
                float tall = i == 0u ? 0.75f : 0.3f + Shape.Hash(seed, i + 20u) * 0.35f;
                float thick = i == 0u ? 0.13f : 0.07f + Shape.Hash(seed, i + 30u) * 0.04f;
                s.At(new Vector3(Mathf.Sin(round * Mathf.Deg2Rad) * 0.1f, 0f, Mathf.Cos(round * Mathf.Deg2Rad) * 0.1f), new Vector3(lean, round, 0f));
                s.Prism(6, Vector3.zero, thick, thick * 0.9f, tall, colour, 0.75f);
                s.Prism(6, new Vector3(0f, tall, 0f), thick * 0.9f, 0f, thick * 2f, colour, 0.9f);
            }

            s.Home();
        }

        private static void Rock(Shape s, uint seed)
        {
            s.Blob(new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.8f, 0.9f), "grey-mid", seed, 0.32f, 0f, "night-3");
            s.Blob(new Vector3(0.38f, 0.14f, 0.2f), new Vector3(0.5f, 0.36f, 0.5f), "night-3", seed + 1u, 0.3f, 0f, "grey-mid");
        }

        private static void Rubble(Shape s)
        {
            for (uint i = 0; i < 6u; i++)
            {
                float angle = Shape.Hash(i, 51u) * Mathf.PI * 2f, reach = Shape.Hash(i, 52u) * 0.5f, size = 0.14f + Shape.Hash(i, 53u) * 0.2f;
                s.At(new Vector3(Mathf.Cos(angle) * reach, size * 0.35f, Mathf.Sin(angle) * reach), new Vector3(Shape.Hash(i, 54u) * 40f, Shape.Hash(i, 55u) * 360f, 0f));
                s.Box(Vector3.zero, new Vector3(size * 1.6f, size * 0.8f, size), i % 2u == 0u ? "grey-mid" : "night-3");
            }

            s.Home();
        }

        private static void Stalagmite(Shape s)
        {
            s.Prism(6, Vector3.zero, 0.3f, 0.17f, 0.55f, "night-3", 0f, 0f, 0.2f, 4u);
            s.Prism(6, new Vector3(0f, 0.55f, 0f), 0.17f, 0f, 0.75f, "grey-mid", 0f, 0f, 0.2f, 4u);
            s.Prism(5, new Vector3(0.3f, 0f, 0.12f), 0.14f, 0f, 0.5f, "night-3", 0f, 30f);
        }

        private static void Pine(Shape s)
        {
            s.Conifer(Vector3.zero, 1f, 1u, "harbour", "teal", "mint");
        }

        private static void Bush(Shape s)
        {
            string[] leaves = { "harbour", "teal", "mint" };
            s.Foliage(new Vector3(0f, 0.34f, 0f), new Vector3(0.9f, 0.72f, 0.8f), "harbour", leaves, 90, 0.17f, 61u);
            s.Foliage(new Vector3(0.4f, 0.24f, 0.15f), new Vector3(0.6f, 0.5f, 0.6f), "harbour", leaves, 50, 0.15f, 62u);
            s.Foliage(new Vector3(-0.35f, 0.22f, -0.2f), new Vector3(0.55f, 0.46f, 0.5f), "harbour", leaves, 46, 0.15f, 63u);
        }

        private static void Mushroom(Shape s, string colour)
        {
            foreach ((Vector3 foot, float size) in new[] { (Vector3.zero, 1f), (new Vector3(0.21f, 0f, 0.08f), 0.5f), (new Vector3(-0.1f, 0f, 0.17f), 0.34f) })
            {
                Vector2[] Sized(params object[] parts) => Profile(parts).Select(p => p * size).ToArray();
                s.Lathe(foot, Sized((0.07f, 0f), (0.052f, 0.03f), (0.042f, 0.1f), (0.045f, 0.2f)), "cream", 0f, 12);
                s.Lathe(foot + Vector3.up * 0.135f * size, Sized((0.078f, 0f), (0.052f, 0.022f), (0.044f, 0.02f)), "paper", 0f, 14);
                // Gills under the cap, and the cap over them.
                s.Lathe(foot + Vector3.up * 0.18f * size, Sized((0.19f, 0f), (0.196f, 0.008f)), "cream", 0.1f, 20);
                s.Lathe(foot + Vector3.up * 0.184f * size, Sized((0.196f, 0f), (0.206f, 0.018f), (0.196f, 0.05f), (0.16f, 0.1f), (0.105f, 0.143f), (0.05f, 0.164f), (0f, 0.17f)), colour, 0.55f, 20);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f, up = i == 0 ? 0f : i < 4 ? 0.5f : 0.82f;
                    s.Ball(foot + new Vector3(Mathf.Sin(a) * 0.2f * up, 0.184f + 0.17f * Mathf.Sqrt(1f - up * up * 0.97f), Mathf.Cos(a) * 0.2f * up) * size, new Vector3(0.04f, 0.018f, 0.04f) * size, "white", 0.3f, 8);
                }
            }
        }

        private static void LanternPost(Shape s)
        {
            s.Finish(Shape.Painted);
            s.Course(Vector3.zero, 0.17f, 0.17f, 0.02f, Profile((0f, 0f), (0f, 0.09f), Cyma(V(0f, 0.09f), V(-0.07f, 0.16f), true, 4)), "ink", true, true, 0f, 2);
            s.Lathe(new Vector3(0f, 0.15f, 0f), Profile((0.09f, 0f), Torus(V(0.085f, 0f), V(0.085f, 0.05f), 1f, 4), (0.07f, 0.06f), (0.062f, 0.5f), Torus(V(0.062f, 0.5f), V(0.062f, 0.55f), 1f, 4), (0.045f, 0.58f), (0.038f, 1.95f), Torus(V(0.038f, 1.95f), V(0.038f, 2.0f), 1.2f, 4), Cyma(V(0.036f, 2.02f), V(0.13f, 2.17f), false, 4), (0.15f, 2.19f), (0f, 2.19f)), "ink", 0f, 14);
            s.Tube(new[] { new Vector3(-0.2f, 1.95f, 0f), new Vector3(0.2f, 1.95f, 0f) }, 0.014f, "ink");
            foreach (int x in new[] { -1, 1 }) s.Ball(new Vector3(x * 0.21f, 1.95f, 0f), Vector3.one * 0.045f, "brass", 0f, 8);
            s.Box(new Vector3(0f, 2.53f, 0f), new Vector3(0.24f, 0.38f, 0.24f), "glow-warm", 1f, 1.25f, 0f);
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                s.Tube(new[] { new Vector3(x * 0.122f, 2.33f, z * 0.122f), new Vector3(x * 0.155f, 2.73f, z * 0.155f) }, 0.013f, "ink", 0f, false, 6);
            s.Course(new Vector3(0f, 2.72f, 0f), 0.15f, 0.15f, 0.01f, Profile((0f, 0f), (0.05f, 0f), (0.05f, 0.025f), Cyma(V(0.05f, 0.025f), V(-0.1f, 0.16f), true, 5), (-0.11f, 0.2f)), "ink", true, true, 0f, 1);
            s.Lathe(new Vector3(0f, 2.92f, 0f), Profile((0.05f, 0f), (0.02f, 0.02f), Torus(V(0.02f, 0.02f), V(0f, 0.09f), 0.8f, 4)), "brass", 0f, 10);
            s.Finish();
        }

        private static void Lantern(Shape s)
        {
            LanternWith(s, false);
        }

        /// <summary>The same lantern, burning: what stands in a dark one's place once it is lit.</summary>
        private static void LanternLit(Shape s)
        {
            LanternWith(s, true);
        }

        private static void LanternWith(Shape s, bool lit)
        {
            s.Finish(Shape.Painted);
            s.Course(Vector3.zero, 0.16f, 0.16f, 0.015f, Profile((0f, 0f), (0f, 0.035f), Cyma(V(0f, 0.035f), V(-0.03f, 0.08f), true, 3)), "grey-dark", true, true, 0f, 2);
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                s.Box(new Vector3(x * 0.117f, 0.3f, z * 0.117f), new Vector3(0.026f, 0.45f, 0.026f), "grey-dark", 0f, 1f, 0.005f);
            // A guard of wires round the glass.
            foreach (float y in new[] { 0.2f, 0.4f })
                s.Tube(new[] { new Vector3(-0.125f, y, -0.125f), new Vector3(0.125f, y, -0.125f), new Vector3(0.125f, y, 0.125f), new Vector3(-0.125f, y, 0.125f) }, 0.006f, "grey-dark", 0f, true, 5);
            s.Finish();
            s.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.42f, 0.2f), lit ? "glow-warm" : "night-4", lit ? 1f : 0f, 1f, 0f);
            s.Finish(Shape.Painted);
            s.Course(new Vector3(0f, 0.51f, 0f), 0.13f, 0.13f, 0.012f, Profile((0f, 0f), (0.04f, 0f), (0.04f, 0.02f), Cyma(V(0.04f, 0.02f), V(-0.07f, 0.13f), true, 4), (-0.07f, 0.16f), (-0.04f, 0.17f), (-0.04f, 0.185f), (-0.09f, 0.2f)), "grey-dark", true, true, 0f, 2);
            s.Finish();
            s.Tube(Enumerable.Range(0, 11).Select(i => Mathf.PI * i / 10f).Select(a => new Vector3(Mathf.Cos(a) * 0.075f, 0.69f + Mathf.Sin(a) * 0.085f, 0f)).ToArray(), 0.009f, "brass");
        }

        private static void LanternLight(Shape s)
        {
            s.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.212f, 0.41f, 0.212f), "glow-warm", 1f, 1f, 0f);
        }

        private static void Planter(Shape s)
        {
            s.Lathe(Vector3.zero, Profile((0.72f, 0f), Torus(V(0.74f, 0f), V(0.74f, 0.09f), 1f, 5), (0.68f, 0.1f), Cyma(V(0.68f, 0.1f), V(0.76f, 0.36f), true, 5), (0.76f, 0.4f), Torus(V(0.8f, 0.41f), V(0.8f, 0.51f), 1f, 6), (0.69f, 0.51f), (0.68f, 0.45f)), "grey-light", 0f, 32);
            s.Lathe(Vector3.up * 0.46f, Profile((0.69f, 0f), (0.4f, 0.025f), (0f, 0.04f)), "wood-dark", 0f, 24);
        }

        /// <summary>Where the beanstalk ends, in its own space: the same sums as <see cref="Vine"/> makes.</summary>
        public static Vector3 VineTop => new Vector3((Shape.Hash(5u, 71u) - 0.5f) * 0.3f, 3f, (Shape.Hash(5u, 72u) - 0.5f) * 0.3f);

        // Three metres of beanstalk from the soil up; it is shown by scaling its height.
        private static void Vine(Shape s)
        {
            Vector3 at = Vector3.zero;
            for (uint i = 0; i < 6u; i++)
            {
                var next = new Vector3((Shape.Hash(i, 71u) - 0.5f) * 0.3f, (i + 1u) * 0.5f, (Shape.Hash(i, 72u) - 0.5f) * 0.3f);
                Vector3 along = next - at;
                s.At(at, Quaternion.FromToRotation(Vector3.up, along.normalized).eulerAngles);
                s.Prism(5, Vector3.zero, 0.1f - i * 0.012f, 0.088f - i * 0.012f, along.magnitude, i % 2u == 0u ? "teal" : "harbour");
                s.At(next, new Vector3(20f + Shape.Hash(i, 73u) * 30f, Shape.Hash(i, 74u) * 360f, 0f));
                s.Face(new[] { Vector3.zero, new Vector3(-0.14f, 0f, 0.22f), new Vector3(0f, 0f, 0.46f), new Vector3(0.14f, 0f, 0.22f) }, Vector3.down, "leaf", 0f, true);
                s.At(next, new Vector3(20f + Shape.Hash(i, 75u) * 30f, Shape.Hash(i, 74u) * 360f + 150f, 0f));
                s.Face(new[] { Vector3.zero, new Vector3(-0.11f, 0f, 0.18f), new Vector3(0f, 0f, 0.36f), new Vector3(0.11f, 0f, 0.18f) }, Vector3.down, "mint", 0f, true);
                at = next;
            }

            s.Home();
        }

        private static void Bud(Shape s)
        {
            s.Blob(Vector3.zero, new Vector3(0.36f, 0.44f, 0.36f), "glow-green", 81u, 0.12f, 1f);
            s.Prism(5, new Vector3(0f, 0.16f, 0f), 0.12f, 0f, 0.16f, "leaf");
        }

        // Hangs on a wall at z = 0, facing -Z; its top is the origin.
        private static void Banner(Shape s)
        {
            s.Box(new Vector3(0f, 0f, -0.05f), new Vector3(1f, 0.07f, 0.07f), "wood-dark");
            var behind = new Vector3(0f, -0.8f, 1f);
            s.Face(new[] { new Vector3(-0.4f, 0f, -0.04f), new Vector3(0f, 0f, -0.04f), new Vector3(0f, -1.5f, -0.04f), new Vector3(-0.4f, -1.8f, -0.04f) }, behind, "violet");
            s.Face(new[] { new Vector3(0f, 0f, -0.04f), new Vector3(0.4f, 0f, -0.04f), new Vector3(0.4f, -1.8f, -0.04f), new Vector3(0f, -1.5f, -0.04f) }, behind, "indigo");
            s.Face(new[] { new Vector3(-0.4f, -0.1f, -0.045f), new Vector3(0.4f, -0.1f, -0.045f), new Vector3(0.4f, -0.2f, -0.045f), new Vector3(-0.4f, -0.2f, -0.045f) }, behind, "orange");
            s.Face(new[] { new Vector3(-0.4f, -1.05f, -0.045f), new Vector3(0.4f, -1.05f, -0.045f), new Vector3(0.4f, -1.12f, -0.045f), new Vector3(-0.4f, -1.12f, -0.045f) }, behind, "orange");
        }

        // One unit across and one high; scaled to tens of metres where it stands.
        private static void Mountain(Shape s)
        {
            s.Prism(7, Vector3.zero, 0.5f, 0.2f, 0.6f, "night-4", 0f, 0f, 0.22f, 31u);
            s.Prism(7, new Vector3(0f, 0.6f, 0f), 0.2f, 0f, 0.4f, "lilac-0", 0f, 0f, 0.22f, 31u);
            s.Prism(6, new Vector3(0.38f, 0f, 0.1f), 0.34f, 0f, 0.55f, "night-3", 0f, 10f, 0.2f, 32u);
        }

        private static void Campfire(Shape s)
        {
            for (uint i = 0; i < 12u; i++)
            {
                float angle = (i * 30f + Shape.Hash(i, 2u) * 8f) * Mathf.Deg2Rad, size = 0.85f + 0.4f * Shape.Hash(i, 5u);
                s.Blob(new Vector3(Mathf.Sin(angle) * 0.64f, 0.07f, Mathf.Cos(angle) * 0.64f), new Vector3(0.29f, 0.22f, 0.25f) * size, i % 3u == 0u ? "grey-light" : i % 3u == 1u ? "grey-mid" : "night-3", 90u + i, 0.28f);
            }
            s.Lathe(Vector3.zero, Profile((0.56f, 0.004f), (0.4f, 0.03f), (0f, 0.055f)), "soot", 0f, 20);
            for (uint i = 0; i < 22u; i++)
            {
                float a = i * 2.4f, r = 0.4f * Mathf.Sqrt((i + 0.5f) / 22f);
                s.Blob(new Vector3(Mathf.Sin(a) * r, 0.055f, Mathf.Cos(a) * r), Vector3.one * (0.07f + 0.05f * Shape.Hash(i, 7u)), i % 3u == 0u ? "soot" : "glow-orange", i, 0.3f, i % 3u == 0u ? 0f : 0.8f);
            }
            // Split logs leaning together over the coals.
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f + 20f;
                s.At(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.03f, 0.43f), (Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-47f, 0f, 0f) * Quaternion.Euler(0f, i * 30f, 0f)).eulerAngles);
                s.Trunk(Vector3.zero, 0.066f + 0.012f * (i % 2), 0.74f, (uint)i + 3u, i % 2 == 0 ? "bark" : "wood-dark");
            }
            s.Home();
            s.Flame(new Vector3(0f, 0.08f, 0f), 0.25f, 1.0f, new Vector3(0.1f, 0f, 0.03f), "glow-orange");
            s.Flame(new Vector3(0.14f, 0.07f, 0.08f), 0.13f, 0.7f, new Vector3(0.12f, 0f, 0.06f), "glow-orange", 2f);
            s.Flame(new Vector3(-0.15f, 0.07f, 0.05f), 0.13f, 0.62f, new Vector3(-0.1f, 0f, 0.05f), "glow-orange", 4f);
            s.Flame(new Vector3(0.05f, 0.07f, -0.17f), 0.12f, 0.6f, new Vector3(0.05f, 0f, -0.1f), "glow-warm", 1f);
            s.Flame(new Vector3(-0.1f, 0.07f, -0.13f), 0.1f, 0.48f, new Vector3(-0.08f, 0f, -0.06f), "glow-warm", 3f);
            s.Flame(new Vector3(-0.02f, 0.07f, 0.2f), 0.11f, 0.52f, new Vector3(0.02f, 0f, 0.08f), "glow-warm", 5f);
        }

        // A log lying along x, 1.7 m of it, to sit on: its top is 0.42 m up.
        private static void Log(Shape s)
        {
            s.At(new Vector3(-0.85f, 0.21f, 0f), new Vector3(0f, 0f, -90f));
            s.Trunk(Vector3.zero, 0.215f, 1.7f, 7u);
            // The stub of a branch, sawn off.
            s.At(new Vector3(0.3f, 0.33f, -0.1f), new Vector3(-48f, 0f, -18f));
            s.Trunk(Vector3.zero, 0.045f, 0.16f, 9u, "wood-dark", "cream", "cream");
            s.Home();
        }

        // A round table for six, 78 cm high.
        private static void Table(Shape s)
        {
            s.Lathe(Vector3.zero, Profile((0.42f, 0f), (0.42f, 0.03f), Cyma(V(0.42f, 0.03f), V(0.16f, 0.1f), true, 5), (0.1f, 0.13f), Torus(V(0.1f, 0.13f), V(0.1f, 0.19f), 1f, 4), (0.07f, 0.22f), (0.12f, 0.34f), (0.115f, 0.4f), (0.06f, 0.56f), Torus(V(0.07f, 0.57f), V(0.07f, 0.61f), 1f, 4), Cyma(V(0.07f, 0.62f), V(0.3f, 0.7f), false, 4), (0f, 0.7f)), "wood-dark", 0f, 24);
            s.Lathe(Vector3.zero, Profile((0.9f, 0.665f), (0.93f, 0.665f), (0.95f, 0.7f), (0.94f, 0.715f), (0f, 0.715f)), "brass", 0f, 40);
            s.Lathe(Vector3.zero, Profile((1.0f, 0.7f), (1.03f, 0.708f), Torus(V(1.035f, 0.715f), V(1.035f, 0.765f), 0.8f, 5), (1.02f, 0.78f), (0f, 0.78f)), "wood", 0f, 40);
        }

        // An avatar's pedestal, base and top in one closed shape: 2.2 m across, its top 0.26 m up.
        private static void Pedestal(Shape s, string top)
        {
            s.Lathe(Vector3.zero, Profile((1.1f, 0f), (1.1f, 0.07f), Cyma(V(1.1f, 0.07f), V(1.04f, 0.15f), true, 4), (1.04f, 0.2f)), "ink", 0f, 48);
            s.Lathe(Vector3.zero, Profile((1.02f, 0.2f), Torus(V(1.03f, 0.2f), V(1.03f, 0.225f), 1f, 3), (1.02f, 0.226f)), "brass", 0f, 48);
            s.Lathe(Vector3.zero, Profile((1f, 0.2f), (1f, 0.25f), (0.99f, 0.26f), (0f, 0.26f)), top, 0f, 48);
        }

        // The plinth in the middle of the plaza: pale, with an orange band round its top, which is the top.
        private static void Plinth(Shape s)
        {
            s.Lathe(Vector3.zero, Profile((2.24f, 0f), (2.24f, 0.08f), Cyma(V(2.24f, 0.08f), V(2.17f, 0.15f), true, 4), (2.17f, 0.4f), Cyma(V(2.17f, 0.4f), V(2.22f, 0.47f), false, 4), (0f, 0.47f)), "ice", 0f, 64);
            s.Lathe(new Vector3(0f, 0.47f, 0f), Profile((2.22f, 0f), Torus(V(2.24f, 0.005f), V(2.24f, 0.05f), 0.7f, 4), (2.22f, 0.06f), (0f, 0.06f)), "orange", 0f, 64);
        }

        // A kettle grill, standing on the floor: three legs, an ash pan, the bowl, its grate and the
        // lid propped open on its hinge behind. The coals and the patty are the grill's own objects,
        // laid in the bowl at 0.86 m. Nothing in the CC0 packs is a grill.
        private static void Grill(Shape s)
        {
            s.Finish(Shape.Painted);
            for (int leg = 0; leg < 3; leg++)
            {
                Vector3 way = Quaternion.Euler(0f, leg * 120f + 30f, 0f) * Vector3.forward;
                s.Tube(new[] { way * 0.37f + Vector3.up * 0.02f, way * 0.25f + Vector3.up * 0.68f }, 0.018f, "grey-dark");
                s.Ball(way * 0.37f + Vector3.up * 0.025f, Vector3.one * 0.05f, "ink", 0f, 8);
            }
            s.Lathe(new Vector3(0f, 0.28f, 0f), Profile((0f, 0f), (0.3f, 0f), (0.315f, 0.025f), (0.3f, 0.03f), (0f, 0.03f)), "grey-mid", 0f, 24);
            // The kettle: a bowl with a rolled rim and sooty insides.
            s.Lathe(new Vector3(0f, 0.58f, 0f), Profile((0f, 0f), (0.15f, 0.012f), (0.28f, 0.06f), (0.37f, 0.13f), (0.425f, 0.22f), Torus(V(0.435f, 0.245f), V(0.435f, 0.27f), 1f, 4), (0.42f, 0.27f), (0.415f, 0.26f)), "orange", 0f, 32);
            s.Lathe(new Vector3(0f, 0.58f, 0f), Profile((0.422f, 0.265f), (0.41f, 0.22f), (0.35f, 0.16f), (0.2f, 0.13f), (0f, 0.125f)), "soot", 0f, 28);
            s.Finish(Shape.Metal);
            s.Tube(Enumerable.Range(0, 28).Select(i => i * Mathf.PI / 14f).Select(a => new Vector3(Mathf.Sin(a) * 0.41f, 0.882f, Mathf.Cos(a) * 0.41f)).ToArray(), 0.007f, "silver", 0f, true, 6);
            for (int bar = -6; bar <= 6; bar++)
            {
                float x = bar * 0.06f, reach = Mathf.Sqrt(0.41f * 0.41f - x * x);
                s.Tube(new[] { new Vector3(x, 0.885f, -reach), new Vector3(x, 0.885f, reach) }, 0.005f, "silver", 0f, false, 6);
            }
            s.Finish(Shape.Painted);
            // The lid, a dome on its back behind the bowl, and its handle.
            s.At(new Vector3(0f, 0.9f, 0.46f), new Vector3(-100f, 0f, 0f));
            s.Lathe(Vector3.zero, Profile((0.4f, 0.01f), (0.44f, 0f), (0.445f, 0.02f), (0.43f, 0.1f), (0.36f, 0.2f), (0.24f, 0.27f), (0.1f, 0.3f), (0f, 0.304f)), "orange", 0f, 32);
            foreach (int x in new[] { -1, 1 }) s.Tube(new[] { new Vector3(x * 0.08f, 0.28f, 0f), new Vector3(x * 0.08f, 0.35f, 0f) }, 0.009f, "grey-mid");
            s.Finish();
            s.Tube(new[] { new Vector3(-0.11f, 0.355f, 0f), new Vector3(0.11f, 0.355f, 0f) }, 0.018f, "wood-dark");
            s.Home();
            s.Box(new Vector3(0.56f, 0.8f, 0f), new Vector3(0.24f, 0.025f, 0.32f), "wood");
            foreach (int z in new[] { -1, 1 }) s.Tube(new[] { new Vector3(0.4f, 0.74f, z * 0.1f), new Vector3(0.64f, 0.785f, z * 0.1f) }, 0.008f, "grey-mid");
        }

        // A cool box: a lid of another colour on a box, a handle across.
        private static void Cooler(Shape s)
        {
            s.Finish(Shape.Painted);
            s.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.58f, 0.39f, 0.36f), "teal", 0f, 1.04f, 0.035f);
            s.Box(new Vector3(0f, 0.2f, -0.18f), new Vector3(0.4f, 0.2f, 0.02f), "harbour", 0f, 1f, 0.008f);
            s.Box(new Vector3(0f, 0.43f, 0f), new Vector3(0.63f, 0.075f, 0.41f), "ice", 0f, 0.96f, 0.025f);
            s.Finish();
            s.Tube(new[] { new Vector3(-0.32f, 0.36f, 0f), new Vector3(-0.33f, 0.5f, 0f), new Vector3(-0.29f, 0.535f, 0f), new Vector3(0.29f, 0.535f, 0f), new Vector3(0.33f, 0.5f, 0f), new Vector3(0.32f, 0.36f, 0f) }, 0.014f, "grey-dark");
        }

        // A picnic table with its benches, all one: the table runs along x.
        private static void PicnicTable(Shape s)
        {
            for (int i = 0; i < 5; i++) s.Box(new Vector3(0f, 0.745f, -0.33f + i * 0.165f), new Vector3(1.8f, 0.045f, 0.152f), i % 2 == 0 ? "wood" : "bark", 0f, 1f, 0.01f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 2; i++) s.Box(new Vector3(0f, 0.445f, side * (0.585f + i * 0.152f)), new Vector3(1.8f, 0.045f, 0.14f), i == 0 ? "bark" : "wood", 0f, 1f, 0.01f);
                foreach (float x in new[] { -0.62f, 0.62f })
                {
                    s.At(new Vector3(x - side * 0.036f, 0.365f, side * 0.35f), new Vector3(side * 28f, 0f, 0f));
                    s.Box(Vector3.zero, new Vector3(0.07f, 0.8f, 0.09f), "wood-dark", 0f, 1f, 0.01f);
                    s.Home();
                }
            }
            foreach (float x in new[] { -0.62f, 0.62f })
            {
                s.Box(new Vector3(x, 0.385f, 0f), new Vector3(0.05f, 0.07f, 1.56f), "wood-dark", 0f, 1f, 0.01f);
                s.Box(new Vector3(x, 0.69f, 0f), new Vector3(0.05f, 0.06f, 0.78f), "wood-dark", 0f, 1f, 0.01f);
            }
        }

        // A folding paper fan held by its handle at the origin, open upwards, read from -Z.
        private static void PaperFan(Shape s)
        {
            s.Box(new Vector3(0f, -0.06f, 0f), new Vector3(0.03f, 0.16f, 0.02f), "wood-dark");
            const int folds = 9;
            for (int i = 0; i < folds; i++)
            {
                float a0 = Mathf.Lerp(-60f, 60f, i / (float)folds) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-60f, 60f, (i + 1) / (float)folds) * Mathf.Deg2Rad;
                Vector3 inner0 = new Vector3(Mathf.Sin(a0), Mathf.Cos(a0), 0f) * 0.08f, inner1 = new Vector3(Mathf.Sin(a1), Mathf.Cos(a1), 0f) * 0.08f;
                Vector3 outer0 = new Vector3(Mathf.Sin(a0), Mathf.Cos(a0), 0f) * 0.3f, outer1 = new Vector3(Mathf.Sin(a1), Mathf.Cos(a1), 0f) * 0.3f;
                // Pleats: every other fold stands a little forward.
                var lift = new Vector3(0f, 0f, i % 2 == 0 ? -0.012f : 0.012f);
                s.Face(new[] { inner0, outer0 + lift, outer1 - lift, inner1 }, new Vector3(0f, 0.15f, 1f), i % 2 == 0 ? "pink" : "magenta", 0f, true);
            }
            s.Box(new Vector3(0f, 0.04f, 0f), new Vector3(0.05f, 0.05f, 0.03f), "brass");
        }

        // A watering can held by its handle at the origin: body, handle over, spout and rose forward (-Z).
        private static void WateringCan(Shape s)
        {
            s.Finish(Shape.Painted);
            s.Lathe(new Vector3(0f, -0.2f, 0f), Profile((0.12f, 0f), Torus(V(0.125f, 0f), V(0.125f, 0.016f), 1f, 3), (0.125f, 0.02f), (0.115f, 0.16f), Torus(V(0.117f, 0.16f), V(0.117f, 0.175f), 1f, 3), (0.1f, 0.19f), (0.04f, 0.2f), (0f, 0.2f)), "teal", 0f, 24);
            s.Tube(new[] { new Vector3(0f, -0.01f, -0.07f), new Vector3(0f, 0.04f, -0.045f), new Vector3(0f, 0.055f, 0.02f), new Vector3(0f, 0.03f, 0.1f), new Vector3(0f, -0.03f, 0.145f), new Vector3(0f, -0.1f, 0.14f), new Vector3(0f, -0.14f, 0.11f) }, 0.013f, "harbour");
            s.Tube(new[] { new Vector3(0f, -0.16f, -0.1f), new Vector3(0f, -0.12f, -0.18f), new Vector3(0f, -0.03f, -0.27f), new Vector3(0f, 0.03f, -0.33f) }, 0.026f, "teal", 0f, false, 12, 0.6f);
            s.At(new Vector3(0f, 0.02f, -0.32f), new Vector3(-50f, 0f, 0f));
            s.Finish(Shape.Metal);
            s.Lathe(Vector3.zero, Profile((0.016f, 0f), (0.022f, 0.02f), (0.055f, 0.05f), (0.055f, 0.058f), (0f, 0.066f)), "silver", 0f, 16);
            s.Finish();
            s.Home();
        }

        // A round stone basin for a fountain, 1.6 m across.
        private static void Basin(Shape s)
        {
            // The water, low in it, inside a rim turned in one piece; a baluster in the middle with a bowl on it.
            s.Lathe(Vector3.zero, Profile((1.42f, 0.3f), (0f, 0.3f)), "harbour", 0f, 40);
            s.Lathe(Vector3.zero, Profile((1.62f, 0f), Cyma(V(1.6f, 0.06f), V(1.52f, 0.13f), true, 3), (1.5f, 0.14f), Cyma(V(1.5f, 0.22f), V(1.58f, 0.36f), false, 4), Torus(V(1.6f, 0.36f), V(1.6f, 0.43f), 1f, 5), (1.42f, 0.43f), (1.41f, 0.36f), (1.4f, 0.2f)), "grey-light", 0f, 48);
            s.Lathe(new Vector3(0f, 0.2f, 0f), Profile((0.3f, 0f), (0.3f, 0.12f), Cyma(V(0.28f, 0.12f), V(0.1f, 0.26f), true, 5), (0.14f, 0.42f), (0.12f, 0.52f), (0.08f, 0.6f), Cyma(V(0.1f, 0.62f), V(0.34f, 0.76f), false, 4), (0.35f, 0.79f), (0.3f, 0.79f), (0.1f, 0.74f), (0.06f, 0.82f), (0f, 0.83f)), "lilac-0", 0f, 28);
        }

        // Three steps of seats for an audience, 4 m long along x, rising to +Z.
        private static void Bleacher(Shape s)
        {
            for (int step = 0; step < 3; step++)
            {
                s.Box(new Vector3(0f, 0.2f * (step + 1) - 0.03f, step * 0.6f), new Vector3(3.94f, 0.4f * (step + 1) - 0.06f, 0.56f), "lilac-1", 0f, 1f, 0.015f);
                for (int board = 0; board < 2; board++)
                    s.Box(new Vector3(0f, 0.4f * (step + 1) - 0.03f, step * 0.6f - 0.155f + board * 0.29f), new Vector3(4f, 0.06f, 0.275f), "lilac-0", 0f, 1f, 0.018f);
            }
        }

        // A stand that holds a torch upright in its ring, 1.1 m up.
        private static void TorchStand(Shape s)
        {
            s.Finish(Shape.Painted);
            s.Lathe(Vector3.zero, Profile((0.22f, 0f), (0.22f, 0.02f), Cyma(V(0.22f, 0.02f), V(0.04f, 0.1f), true, 5), Torus(V(0.04f, 0.1f), V(0.04f, 0.14f), 1f, 4), (0.026f, 0.16f), (0.022f, 1f), Cyma(V(0.024f, 1f), V(0.06f, 1.04f), false, 3)), "grey-dark", 0f, 20);
            s.Finish();
            s.Lathe(new Vector3(0f, 1.02f, 0f), Profile((0.06f, 0f), Torus(V(0.068f, 0f), V(0.068f, 0.035f), 1f, 5), (0.055f, 0.035f), (0.055f, 0f)), "brass", 0f, 20);
        }

        // A flat disc a metre across, facing up: a shadow on the floor under something round.
        private static void Disc(Shape s)
        {
            var corners = new Vector3[20];
            for (int i = 0; i < corners.Length; i++)
            {
                float angle = (9f + i * 18f) * Mathf.Deg2Rad;
                corners[i] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            }
            s.Face(corners, Vector3.down, "violet");
        }

        // A length of trunk stood on end, to sit on: its top is 0.44 m up.
        private static void Stool(Shape s)
        {
            s.Trunk(Vector3.zero, 0.22f, 0.44f, 13u);
        }

        // A set of shelves against a wall at z = 0, with things on them.
        private static void Shelf(Shape s)
        {
            for (int x = -1; x <= 1; x += 2) s.Box(new Vector3(x * 0.6f, 0.9f, -0.16f), new Vector3(0.08f, 1.8f, 0.32f), "wood-dark");
            for (int i = 0; i < 4; i++) s.Box(new Vector3(0f, 0.1f + i * 0.55f, -0.16f), new Vector3(1.2f, 0.06f, 0.32f), "wood");
            string[] spines = { "violet", "orange", "harbour", "cream", "indigo", "teal", "brass" };
            for (uint shelf = 0; shelf < 3u; shelf++)
            {
                float x = -0.5f;
                for (uint i = 0; x < 0.45f; i++)
                {
                    float thick = 0.05f + Shape.Hash(shelf, i) * 0.06f, tall = 0.26f + Shape.Hash(shelf, i + 40u) * 0.16f;
                    if (Shape.Hash(shelf, i + 80u) > 0.25f)
                        s.Box(new Vector3(x + thick * 0.5f, 0.13f + shelf * 0.55f + tall * 0.5f, -0.16f), new Vector3(thick, tall, 0.22f), spines[(int)((shelf * 3u + i) % (uint)spines.Length)]);
                    x += thick + 0.012f;
                }
            }
        }
    }
}

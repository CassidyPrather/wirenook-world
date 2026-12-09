using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// One low-poly mesh in the making: flat faces, a palette colour on every corner, and how much
    /// each face glows in the first texture coordinate. Everything built here is drawn by one
    /// material (the Prop shader), which lays a pixel grain over the colours, so a prop is one mesh
    /// and one draw however many colours it has.
    /// </summary>
    internal sealed class Shape
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<Vector2> _glow = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();
        private Matrix4x4 _at = Matrix4x4.identity;
        private uint _face;

        /// <summary>Where the pieces added next go: a place, a turn and a scale within the mesh.</summary>
        public Shape At(Vector3 position, Vector3 angles = default, Vector3? scale = null)
        {
            _at = Matrix4x4.TRS(position, Quaternion.Euler(angles), scale ?? Vector3.one);
            return this;
        }

        public Shape Home()
        {
            _at = Matrix4x4.identity;
            return this;
        }

        /// <summary>A number from 0 to 1 that depends only on what it is given.</summary>
        public static float Hash(uint a, uint b = 0u)
        {
            uint h = a * 374761393u + b * 668265263u + 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFFu) / (float)0x1000000;
        }

        /// <summary>A flat face on those corners (convex, in order either way round), seen from the side away from <paramref name="inside"/>.</summary>
        public void Face(Vector3[] corners, Vector3 inside, string colour, float glow = 0f, bool bothSides = false)
        {
            Face(corners, inside, WorldArt.Colour(colour), glow, bothSides);
        }

        /// <summary>As the other, in a colour made from the palette's (a blend of two of them).</summary>
        public void Face(Vector3[] corners, Vector3 inside, Color colour, float glow = 0f, bool bothSides = false)
        {
            var placed = new Vector3[corners.Length];
            for (int i = 0; i < corners.Length; i++) placed[i] = _at.MultiplyPoint3x4(corners[i]);
            Vector3 within = _at.MultiplyPoint3x4(inside);

            Vector3 normal = Vector3.zero;
            for (int i = 1; i + 1 < placed.Length && normal.sqrMagnitude < 1e-12f; i++)
                normal = Vector3.Cross(placed[i] - placed[0], placed[i + 1] - placed[0]);
            if (normal.sqrMagnitude < 1e-12f) return;
            normal.Normalize();
            bool flip = Vector3.Dot(normal, placed[0] - within) < 0f;
            if (flip) normal = -normal;

            // A little light from above and a little chance, painted in: under one flat ambient
            // colour the faces of a low-poly thing would otherwise all be the same.
            _face++;
            float lit = 0.84f + 0.16f * (0.5f + 0.5f * Vector3.Dot(normal, new Vector3(0.24f, 0.93f, -0.28f)));
            lit *= 0.96f + 0.04f * Hash(_face, 77u);
            Color tint = colour.linear * (glow > 0f ? 1f : lit);
            tint.a = 1f;

            for (int side = 0; side < (bothSides ? 2 : 1); side++)
            {
                bool reversed = flip != (side == 1);
                int first = _vertices.Count;
                for (int i = 0; i < placed.Length; i++)
                {
                    _vertices.Add(placed[i]);
                    _normals.Add(side == 0 ? normal : -normal);
                    _colours.Add(tint);
                    _glow.Add(new Vector2(glow, 0f));
                }

                for (int i = 1; i + 1 < placed.Length; i++)
                {
                    _triangles.Add(first);
                    _triangles.Add(first + (reversed ? i + 1 : i));
                    _triangles.Add(first + (reversed ? i : i + 1));
                }
            }
        }

        /// <summary>A box about a centre. <paramref name="taper"/> scales its top face in x and z.</summary>
        public void Box(Vector3 centre, Vector3 size, string colour, float glow = 0f, float taper = 1f)
        {
            Box(centre, size, WorldArt.Colour(colour), glow, taper);
        }

        /// <summary>As the other, in a colour made from the palette's (a blend of two of them).</summary>
        public void Box(Vector3 centre, Vector3 size, Color colour, float glow = 0f, float taper = 1f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z)
            {
                float k = y > 0f ? taper : 1f;
                return centre + new Vector3(x * h.x * k, y * h.y, z * h.z * k);
            }

            Face(new[] { P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1) }, centre, colour, glow);
            Face(new[] { P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1) }, centre, colour, glow);
            Face(new[] { P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1) }, centre, colour, glow);
            Face(new[] { P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1) }, centre, colour, glow);
            Face(new[] { P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1) }, centre, colour, glow);
            Face(new[] { P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1) }, centre, colour, glow);
        }

        /// <summary>
        /// An upright column of so many sides standing on <paramref name="foot"/>, one radius at the
        /// bottom and another at the top (none makes a point). <paramref name="rough"/> pushes each
        /// corner in or out by up to that share, the same way at both ends, so stacked columns meet.
        /// </summary>
        public void Prism(int sides, Vector3 foot, float bottom, float top, float height, string colour, float glow = 0f,
            float turn = 0f, float rough = 0f, uint seed = 1u, string cap = null)
        {
            var low = new Vector3[sides];
            var high = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = (turn + 360f * i / sides) * Mathf.Deg2Rad;
                float reach = 1f + rough * (Hash(seed, (uint)i) * 2f - 1f);
                var out_ = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                low[i] = foot + out_ * (bottom * reach);
                high[i] = foot + Vector3.up * height + out_ * (top * reach);
            }

            Vector3 middle = foot + Vector3.up * (height * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                if (top <= 0f) Face(new[] { low[i], low[next], high[i] }, middle, colour, glow);
                else if (bottom <= 0f) Face(new[] { low[i], high[next], high[i] }, middle, colour, glow);
                else Face(new[] { low[i], low[next], high[next], high[i] }, middle, colour, glow);
            }

            if (top > 0f) Face(high, middle, cap ?? colour, glow);
        }

        /// <summary>A twenty-sided lump about a centre, its corners pushed about by up to <paramref name="rough"/> of its size.</summary>
        public void Blob(Vector3 centre, Vector3 size, string colour, uint seed, float rough = 0.2f, float glow = 0f, string second = null)
        {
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
            var placed = new Vector3[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                float reach = 0.5f * (1f + rough * (Hash(seed, (uint)i) * 2f - 1f));
                placed[i] = centre + Vector3.Scale(corners[i].normalized * reach, size);
            }

            for (int i = 0; i < faces.Length; i += 3)
            {
                string shade = second != null && Hash(seed, (uint)(100 + i)) > 0.6f ? second : colour;
                Face(new[] { placed[faces[i]], placed[faces[i + 1]], placed[faces[i + 2]] }, centre, shade, glow);
            }
        }

        /// <summary>Writes the mesh into the package, over the one of that name if there is one.</summary>
        public Mesh Save(string name)
        {
            string path = $"{WorldArt.Root}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = name };

            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colours);
            mesh.SetUVs(0, _glow);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }

    /// <summary>
    /// The world's props, each a low-poly mesh made by arithmetic from palette colours: what
    /// stands about in a dungeon (torches, pillars, barrels, a chest, crystals, mushrooms) and
    /// round the edge of the map (pines, rocks, mountains). The look is the meta avatars': few
    /// faces, flat colours, pixel detail from the shader's grain.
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
            s.Box(new Vector3(0f, 0f, -0.03f), new Vector3(0.14f, 0.42f, 0.06f), "grey-dark");
            s.Box(new Vector3(0f, -0.06f, -0.15f), new Vector3(0.06f, 0.06f, 0.24f), "grey-dark");
            s.Prism(6, new Vector3(0f, -0.04f, -0.27f), 0.05f, 0.11f, 0.16f, "brass", 0f, 0f, 0f, 1u, "soot");
            s.Prism(5, new Vector3(0f, 0.12f, -0.27f), 0.095f, 0.06f, 0.15f, "glow-orange", 1f, 20f);
            s.Prism(5, new Vector3(0f, 0.27f, -0.27f), 0.06f, 0f, 0.24f, "glow-warm", 1f, 20f);
        }

        // Stands on the floor, 4.2 m to its top like the dungeon's walls.
        private static void Pillar(Shape s)
        {
            s.Box(new Vector3(0f, 0.16f, 0f), new Vector3(0.74f, 0.32f, 0.74f), "grey-mid");
            s.Prism(8, new Vector3(0f, 0.32f, 0f), 0.3f, 0.26f, 0.12f, "grey-light", 0f, 22.5f);
            s.Prism(8, new Vector3(0f, 0.44f, 0f), 0.25f, 0.22f, 3.3f, "lilac-0", 0f, 22.5f);
            s.Prism(8, new Vector3(0f, 3.74f, 0f), 0.24f, 0.32f, 0.14f, "grey-light", 0f, 22.5f);
            s.Box(new Vector3(0f, 4.04f, 0f), new Vector3(0.8f, 0.32f, 0.8f), "grey-mid");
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
            s.Prism(8, Vector3.zero, 0.27f, 0.34f, 0.45f, "wood");
            s.Prism(8, new Vector3(0f, 0.45f, 0f), 0.34f, 0.27f, 0.45f, "wood", 0f, 0f, 0f, 1u, "wood-dark");
            s.Prism(8, new Vector3(0f, 0.1f, 0f), 0.3f, 0.31f, 0.07f, "brass");
            s.Prism(8, new Vector3(0f, 0.415f, 0f), 0.352f, 0.352f, 0.07f, "brass");
            s.Prism(8, new Vector3(0f, 0.74f, 0f), 0.31f, 0.3f, 0.07f, "brass");
        }

        private static void Crate(Shape s)
        {
            s.Box(new Vector3(0f, 0.35f, 0f), new Vector3(0.66f, 0.66f, 0.66f), "wood");
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                    s.Box(new Vector3(x * 0.31f, 0.35f, z * 0.31f), new Vector3(0.1f, 0.7f, 0.1f), "wood-dark");
            }

            s.Box(new Vector3(0f, 0.66f, 0f), new Vector3(0.7f, 0.08f, 0.7f), "wood-dark");
            s.Box(new Vector3(0f, 0.04f, 0f), new Vector3(0.7f, 0.08f, 0.7f), "wood-dark");
        }

        // The chest's front is its -Z side.
        private static void ChestBase(Shape s)
        {
            s.Box(new Vector3(0f, 0.22f, 0f), new Vector3(0.9f, 0.44f, 0.56f), "wood");
            for (int x = -1; x <= 1; x += 2) s.Box(new Vector3(x * 0.3f, 0.22f, 0f), new Vector3(0.09f, 0.46f, 0.6f), "brass");
            s.Box(new Vector3(0f, 0.36f, -0.29f), new Vector3(0.16f, 0.18f, 0.04f), "brass");
            s.Box(new Vector3(0f, 0.34f, -0.315f), new Vector3(0.04f, 0.07f, 0.02f), "ink");
        }

        // The lid, hinged along its back edge: the mesh's origin is the hinge.
        private static void ChestLid(Shape s)
        {
            s.Box(new Vector3(0f, 0.11f, -0.28f), new Vector3(0.9f, 0.22f, 0.56f), "wood-dark", 0f, 0.86f);
            for (int x = -1; x <= 1; x += 2) s.Box(new Vector3(x * 0.3f, 0.115f, -0.28f), new Vector3(0.09f, 0.24f, 0.6f), "brass", 0f, 0.86f);
        }

        private static void GoldPile(Shape s)
        {
            s.Blob(new Vector3(0f, 0.1f, 0f), new Vector3(1.1f, 0.42f, 0.9f), "brass", 7u, 0.25f, 0.2f, "banana");
            s.Blob(new Vector3(0.3f, 0.16f, 0.1f), new Vector3(0.5f, 0.4f, 0.5f), "brass", 9u, 0.25f, 0.2f, "banana");
            for (uint i = 0; i < 9u; i++)
            {
                float angle = Shape.Hash(i, 3u) * Mathf.PI * 2f, reach = 0.25f + Shape.Hash(i, 4u) * 0.45f;
                s.At(new Vector3(Mathf.Cos(angle) * reach, 0.02f + Shape.Hash(i, 6u) * 0.05f, Mathf.Sin(angle) * reach * 0.8f),
                    new Vector3(Shape.Hash(i, 8u) * 30f, 0f, Shape.Hash(i, 9u) * 30f));
                s.Prism(6, Vector3.zero, 0.06f, 0.06f, 0.02f, "banana", 0.3f);
            }

            s.Home();
        }

        private static void Crown(Shape s)
        {
            s.Prism(8, Vector3.zero, 0.115f, 0.12f, 0.07f, "brass", 0.25f, 0f, 0f, 1u, "violet");
            for (int i = 0; i < 8; i++)
            {
                float angle = (22.5f + 45f * i) * Mathf.Deg2Rad;
                s.Prism(4, new Vector3(Mathf.Sin(angle) * 0.1f, 0.07f, Mathf.Cos(angle) * 0.1f), 0.032f, 0f, i % 2 == 0 ? 0.1f : 0.06f, "banana", 0.25f);
            }

            s.Box(new Vector3(0f, 0.035f, -0.12f), new Vector3(0.04f, 0.04f, 0.02f), "glow-orange", 1f);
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
                s.At(new Vector3(Mathf.Sin(round * Mathf.Deg2Rad) * 0.1f, 0.05f, Mathf.Cos(round * Mathf.Deg2Rad) * 0.1f), new Vector3(lean, round, 0f));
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
            s.Prism(6, Vector3.zero, 0.17f, 0.11f, 1.1f, "wood-dark");
            s.Prism(7, new Vector3(0f, 0.8f, 0f), 1.15f, 0.42f, 1.15f, "harbour", 0f, 0f, 0.12f, 2u);
            s.Prism(7, new Vector3(0f, 1.7f, 0f), 0.9f, 0.28f, 1.05f, "teal", 0f, 25f, 0.12f, 3u);
            s.Prism(7, new Vector3(0f, 2.5f, 0f), 0.62f, 0f, 1.25f, "mint", 0f, 50f, 0.12f, 4u);
        }

        private static void Bush(Shape s)
        {
            s.Blob(new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.7f, 0.8f), "harbour", 61u, 0.25f, 0f, "teal");
            s.Blob(new Vector3(0.4f, 0.22f, 0.15f), new Vector3(0.6f, 0.5f, 0.6f), "teal", 62u, 0.25f, 0f, "mint");
            s.Blob(new Vector3(-0.35f, 0.2f, -0.2f), new Vector3(0.55f, 0.45f, 0.5f), "teal", 63u, 0.25f, 0f, "harbour");
        }

        private static void Mushroom(Shape s, string colour)
        {
            s.Prism(6, Vector3.zero, 0.06f, 0.045f, 0.2f, "cream");
            s.Prism(7, new Vector3(0f, 0.17f, 0f), 0.11f, 0.2f, 0.04f, "cream");
            s.Prism(7, new Vector3(0f, 0.21f, 0f), 0.2f, 0.03f, 0.14f, colour, 0.55f);
            s.Prism(5, new Vector3(0.2f, 0f, 0.08f), 0.035f, 0.03f, 0.1f, "cream");
            s.Prism(6, new Vector3(0.2f, 0.09f, 0.08f), 0.1f, 0.02f, 0.08f, colour, 0.55f);
        }

        private static void LanternPost(Shape s)
        {
            s.Box(new Vector3(0f, 0.07f, 0f), new Vector3(0.34f, 0.14f, 0.34f), "ink");
            s.Prism(6, new Vector3(0f, 0.14f, 0f), 0.06f, 0.045f, 2.2f, "ink");
            s.Box(new Vector3(0f, 2.36f, 0f), new Vector3(0.36f, 0.06f, 0.36f), "ink");
            s.Box(new Vector3(0f, 2.56f, 0f), new Vector3(0.28f, 0.34f, 0.28f), "glow-warm", 1f, 1.15f);
            s.Prism(4, new Vector3(0f, 2.73f, 0f), 0.3f, 0f, 0.22f, "ink", 0f, 45f);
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
            s.Box(new Vector3(0f, 0.04f, 0f), new Vector3(0.32f, 0.08f, 0.32f), "grey-dark");
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                    s.Box(new Vector3(x * 0.13f, 0.3f, z * 0.13f), new Vector3(0.04f, 0.44f, 0.04f), "grey-dark");
            }

            if (lit) s.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.4f, 0.2f), "glow-warm", 1f);
            else s.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.4f, 0.2f), "night-4");
            s.Prism(4, new Vector3(0f, 0.52f, 0f), 0.25f, 0.05f, 0.16f, "grey-dark", 0f, 45f);
            s.Box(new Vector3(0f, 0.72f, 0f), new Vector3(0.06f, 0.08f, 0.06f), "brass");
        }

        private static void LanternLight(Shape s)
        {
            s.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.22f, 0.4f, 0.22f), "glow-warm", 1f);
        }

        private static void Planter(Shape s)
        {
            s.Prism(8, Vector3.zero, 0.8f, 0.72f, 0.45f, "grey-mid", 0f, 22.5f, 0f, 1u, "wood-dark");
            s.Prism(8, new Vector3(0f, 0.45f, 0f), 0.78f, 0.78f, 0.06f, "grey-light", 0f, 22.5f, 0f, 1u, "wood-dark");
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
            for (uint i = 0; i < 9u; i++)
            {
                float angle = i * 40f * Mathf.Deg2Rad;
                s.Blob(new Vector3(Mathf.Sin(angle) * 0.62f, 0.07f, Mathf.Cos(angle) * 0.62f), new Vector3(0.3f, 0.2f, 0.26f), i % 2u == 0u ? "grey-mid" : "night-3", 90u + i, 0.3f);
            }

            for (int i = 0; i < 4; i++)
            {
                s.At(Vector3.zero, new Vector3(52f, i * 90f + 20f, 0f));
                s.Prism(6, new Vector3(0f, -0.55f, 0f), 0.085f, 0.07f, 1.05f, i % 2 == 0 ? "wood" : "wood-dark", 0f, 0f, 0f, 1u, "cream");
            }

            s.Home();
            s.Blob(new Vector3(0f, 0.06f, 0f), new Vector3(0.7f, 0.14f, 0.7f), "glow-orange", 99u, 0.3f, 0.8f, "soot");
            s.Prism(6, new Vector3(0f, 0.08f, 0f), 0.26f, 0.2f, 0.3f, "glow-orange", 1f, 10f);
            s.Prism(6, new Vector3(0f, 0.38f, 0f), 0.2f, 0f, 0.55f, "glow-orange", 1f, 10f);
            s.Prism(5, new Vector3(0.05f, 0.1f, -0.04f), 0.15f, 0f, 0.6f, "glow-warm", 1f, 40f);
            s.Prism(4, new Vector3(-0.2f, 0.08f, 0.1f), 0.09f, 0f, 0.42f, "glow-warm", 1f, 0f);
            s.Prism(4, new Vector3(0.18f, 0.08f, 0.16f), 0.08f, 0f, 0.36f, "glow-orange", 1f, 30f);
        }

        // A log lying along x, 1.7 m of it, to sit on: its top is 0.42 m up.
        private static void Log(Shape s)
        {
            s.At(new Vector3(-0.85f, 0.21f, 0f), new Vector3(0f, 0f, -90f));
            s.Prism(8, Vector3.zero, 0.21f, 0.2f, 1.7f, "wood-dark", 0f, 22.5f, 0.06f, 7u, "cream");
            s.At(new Vector3(-0.85f, 0.21f, 0f), new Vector3(0f, 0f, 90f));
            s.Prism(8, Vector3.zero, 0.21f, 0.21f, 0.001f, "cream", 0f, 22.5f, 0.06f, 7u);
            s.At(new Vector3(0.3f, 0.36f, 0.1f), new Vector3(40f, 0f, -20f));
            s.Prism(5, Vector3.zero, 0.04f, 0.03f, 0.16f, "wood", 0f, 0f, 0f, 1u, "cream");
            s.Home();
        }

        // A round table for six, 78 cm high.
        private static void Table(Shape s)
        {
            s.Prism(8, Vector3.zero, 0.5f, 0.42f, 0.06f, "wood-dark", 0f, 22.5f);
            s.Prism(8, new Vector3(0f, 0.06f, 0f), 0.16f, 0.12f, 0.64f, "wood-dark", 0f, 22.5f);
            s.Prism(10, new Vector3(0f, 0.7f, 0f), 1.02f, 1.05f, 0.08f, "wood", 0f, 18f, 0f, 1u, "wood");
            s.Prism(10, new Vector3(0f, 0.66f, 0f), 0.9f, 0.9f, 0.04f, "brass", 0f, 18f);
        }

        // An avatar's pedestal, base and top in one closed shape: 2.2 m across, its top 0.26 m up.
        private static void Pedestal(Shape s, string top)
        {
            s.Prism(20, Vector3.zero, 1.1f, 1.1f, 0.2f, "ink", 0f, 9f, 0f, 1u, "ink");
            s.Prism(20, new Vector3(0f, 0.2f, 0f), 1f, 1f, 0.06f, top, 0f, 9f);
        }

        // The plinth in the middle of the plaza: pale, with an orange band round its top, which is the top.
        private static void Plinth(Shape s)
        {
            s.Prism(24, Vector3.zero, 2.2f, 2.2f, 0.47f, "ice", 0f, 7.5f, 0f, 1u, "ice");
            s.Prism(24, new Vector3(0f, 0.47f, 0f), 2.25f, 2.25f, 0.06f, "orange", 0f, 7.5f);
        }

        // A kettle grill, standing on the floor: three legs, an ash pan, the bowl, its grate and the
        // lid propped open on its hinge behind. The coals and the patty are the grill's own objects,
        // laid in the bowl at 0.86 m. Nothing in the CC0 packs is a grill.
        private static void Grill(Shape s)
        {
            for (int leg = 0; leg < 3; leg++)
            {
                float angle = (leg * 120f + 30f) * Mathf.Deg2Rad;
                var foot = new Vector3(Mathf.Sin(angle) * 0.36f, 0f, Mathf.Cos(angle) * 0.36f);
                s.At(foot, new Vector3(0f, leg * 120f + 30f, 9f));
                s.Box(new Vector3(0f, 0.36f, 0f), new Vector3(0.05f, 0.72f, 0.05f), "grey-dark");
                s.Home();
            }
            s.Prism(10, new Vector3(0f, 0.28f, 0f), 0.24f, 0.24f, 0.04f, "grey-mid", 0f, 18f);
            s.Prism(12, new Vector3(0f, 0.62f, 0f), 0.2f, 0.44f, 0.22f, "orange", 0f, 15f, 0f, 1u, "soot");
            for (int bar = -3; bar <= 3; bar++)
                s.Box(new Vector3(bar * 0.11f, 0.885f, 0f), new Vector3(0.015f, 0.015f, 0.8f - Mathf.Abs(bar) * 0.06f), "silver");
            // The lid, a dome on its back behind the bowl, and its handle.
            s.At(new Vector3(0f, 0.9f, 0.46f), new Vector3(-100f, 0f, 0f));
            s.Prism(12, Vector3.zero, 0.46f, 0.12f, 0.3f, "orange", 0f, 15f, 0f, 1u, "orange");
            s.Box(new Vector3(0f, 0.34f, 0f), new Vector3(0.18f, 0.04f, 0.04f), "wood-dark");
            s.Home();
            s.Box(new Vector3(0.5f, 0.7f, 0f), new Vector3(0.22f, 0.03f, 0.3f), "wood");
        }

        // A cool box: a lid of another colour on a box, a handle across.
        private static void Cooler(Shape s)
        {
            s.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.4f, 0.38f), "teal");
            s.Box(new Vector3(0f, 0.43f, 0f), new Vector3(0.62f, 0.06f, 0.4f), "ice");
            s.Box(new Vector3(0f, 0.49f, 0f), new Vector3(0.34f, 0.04f, 0.05f), "grey-dark");
        }

        // A picnic table with its benches, all one: the table runs along x.
        private static void PicnicTable(Shape s)
        {
            s.Box(new Vector3(0f, 0.74f, 0f), new Vector3(1.8f, 0.06f, 0.8f), "wood");
            for (int side = -1; side <= 1; side += 2)
            {
                s.Box(new Vector3(0f, 0.44f, side * 0.66f), new Vector3(1.8f, 0.05f, 0.3f), "wood");
                foreach (float x in new[] { -0.7f, 0.7f })
                {
                    s.At(new Vector3(x, 0.38f, side * 0.3f), new Vector3(side * 28f, 0f, 0f));
                    s.Box(Vector3.zero, new Vector3(0.07f, 0.84f, 0.07f), "wood-dark");
                    s.Home();
                }
            }
            foreach (float x in new[] { -0.7f, 0.7f })
                s.Box(new Vector3(x, 0.41f, 0f), new Vector3(0.06f, 0.05f, 1.6f), "wood-dark");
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
            s.Prism(10, new Vector3(0f, -0.2f, 0f), 0.13f, 0.12f, 0.2f, "teal", 0f, 18f, 0f, 1u, "teal");
            s.Box(new Vector3(0f, 0.03f, 0.04f), new Vector3(0.03f, 0.03f, 0.2f), "harbour");
            s.Box(new Vector3(0f, -0.04f, 0.13f), new Vector3(0.03f, 0.14f, 0.03f), "harbour");
            s.At(new Vector3(0f, -0.1f, -0.2f), new Vector3(-50f, 0f, 0f));
            s.Prism(6, Vector3.zero, 0.025f, 0.02f, 0.26f, "teal", 0f, 30f);
            s.Prism(8, new Vector3(0f, 0.26f, 0f), 0.03f, 0.06f, 0.04f, "silver", 0f, 22.5f, 0f, 1u, "grey-light");
            s.Home();
        }

        // A round stone basin for a fountain, 1.6 m across.
        private static void Basin(Shape s)
        {
            // The water, low in it, and a rim of sixteen blocks standing round it: no face of one lies on another's.
            s.Prism(16, Vector3.zero, 1.5f, 1.5f, 0.3f, "harbour", 0f, 11.25f, 0f, 1u, "harbour");
            for (int i = 0; i < 16; i++)
            {
                float angle = (i * 22.5f + 11.25f) * Mathf.Deg2Rad;
                s.At(new Vector3(Mathf.Sin(angle) * 1.52f, 0f, Mathf.Cos(angle) * 1.52f), new Vector3(0f, i * 22.5f + 11.25f, 0f));
                s.Box(new Vector3(0f, 0.225f, 0f), new Vector3(0.62f, 0.45f, 0.2f), i % 2 == 0 ? "grey-light" : "lilac-0");
                s.Home();
            }
            s.Prism(8, new Vector3(0f, 0.3f, 0f), 0.22f, 0.16f, 0.7f, "lilac-0", 0f, 22.5f, 0f, 1u, "grey-light");
        }

        // Three steps of seats for an audience, 4 m long along x, rising to +Z.
        private static void Bleacher(Shape s)
        {
            for (int step = 0; step < 3; step++)
                s.Box(new Vector3(0f, 0.2f * (step + 1), step * 0.6f), new Vector3(4f, 0.4f * (step + 1), 0.6f), step % 2 == 0 ? "lilac-0" : "lilac-1");
        }

        // A stand that holds a torch upright in its ring, 1.1 m up.
        private static void TorchStand(Shape s)
        {
            s.Prism(6, Vector3.zero, 0.22f, 0.16f, 0.06f, "grey-dark", 0f, 30f);
            s.Prism(6, new Vector3(0f, 0.06f, 0f), 0.035f, 0.03f, 1.0f, "grey-dark", 0f, 30f);
            s.Prism(8, new Vector3(0f, 1.0f, 0f), 0.07f, 0.07f, 0.05f, "brass", 0f, 22.5f);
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
            s.Prism(8, Vector3.zero, 0.23f, 0.2f, 0.44f, "wood-dark", 0f, 22.5f, 0.06f, 13u, "cream");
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

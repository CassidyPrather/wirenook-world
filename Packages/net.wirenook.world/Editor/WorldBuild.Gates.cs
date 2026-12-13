using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The styles ways are built in, the shapes they share, and the gates. The pieces of the ways
    /// themselves are in WorldBuild.Ways.cs.
    /// </summary>
    public static partial class WorldBuild
    {
        /// <summary>Half of 8 m; a hall's half width, the height its walls reach, and the top of its vault.</summary>
        private const float Half = Islands.Tile * 0.5f, HallWide = Islands.HallHalf, WallHigh = 3f, VaultHigh = 4.5f;
        /// <summary>Every doorway: half its width, where its arch springs from, and how far that rises.</summary>
        private const float DoorHalf = 1.4f, DoorSpring = 2.3f, DoorRise = 1.1f;

        internal sealed class Style
        {
            public string Name;
            /// <summary>Surfaces (scripts/import-surfaces.py) and the tints they are used in.</summary>
            public (string picture, string tint) Floor, Border, Wall, Vault;
            /// <summary>Palette colours: mouldings and rails, door leaves, lamps.</summary>
            public string Trim, Leaf, Glow;
            /// <summary>What its gates carry against the sky, and their columns: none, fluted, banded, or turned from the trim's own wood.</summary>
            public Crown Crown;
            public int Columns = 1;
            /// <summary>What stands in the niches of its halls.</summary>
            public string[] Things;
            /// <summary>Which mains run along its halls (Mains.cs): not every way carries everything.</summary>
            public int[] Mains;
        }

        internal static readonly Style[] Styles =
        {
            new Style { Name = "marble", Crown = Crown.Segment, Columns = 1, Floor = ("terrazzo", "lilac-4"), Border = ("marble-navy", null), Wall = ("marble", null), Vault = ("plaster", "lilac-4"),
                Trim = "brass", Leaf = "indigo", Glow = "glow-lavender", Things = new[] { "bunny", "cone", "icosahedron", "urn" }, Mains = new[] { 0, 1, 3 } },
            new Style { Name = "library", Crown = Crown.Swan, Columns = 3, Floor = ("parquet", null), Border = ("marble-green", null), Wall = ("plaster", "cream"), Vault = ("plaster", "paper"),
                Trim = "wood-dark", Leaf = "wood", Glow = "glow-warm", Things = new[] { "books", "books", "bunny", "urn" }, Mains = new[] { 2, 0 } },
            new Style { Name = "porch", Crown = Crown.Eyebrow, Columns = 3, Floor = ("parquet", "wood"), Border = ("parquet", "wood-dark"), Wall = ("plaster", "paper"), Vault = ("plaster", "ice"),
                Trim = "paper", Leaf = "teal", Glow = "glow-warm", Things = new[] { "urn", "books", "barrel", "urn" }, Mains = new[] { 1, 0 } },
            new Style { Name = "seized", Crown = Crown.Gable, Columns = 1, Floor = ("carpet", "night-3"), Border = ("marble-green", null), Wall = ("marble", "lilac-3"), Vault = ("plaster", "night-3"),
                Trim = "brass", Leaf = "soot", Glow = "glow-red", Things = new[] { "cone", "crate", "crate", "cone" }, Mains = new[] { 3 } },
            new Style { Name = "cohost", Crown = Crown.Lunette, Columns = 2, Floor = ("checker", "cohost-white"), Border = ("plaster", "cohost-cherry"), Wall = ("plaster", "cohost-white"), Vault = ("plaster", "cohost-mango"),
                Trim = "cohost-cherry", Leaf = "cohost-strawberry", Glow = "glow-orange", Things = new[] { "bunny", "urn", "bunny", "books" }, Mains = new[] { 4, 0 } },
            new Style { Name = "works", Crown = Crown.Slab, Columns = 2, Floor = ("plate", null), Border = ("tactile", null), Wall = ("concrete", null), Vault = ("concrete", null),
                Trim = "orange", Leaf = "grey-dark", Glow = "glow-cyan", Things = new[] { "crate", "barrel", "valve", "valve" }, Mains = new[] { 0, 1, 2, 3, 4 } },
            new Style { Name = "velvet", Crown = Crown.Ogee, Columns = 1, Floor = ("carpet", "lilac-2"), Border = ("marble-amber", null), Wall = ("plaster", "violet"), Vault = ("plaster", "night-4"),
                Trim = "brass", Leaf = "cohost-cherry", Glow = "glow-warm", Things = new[] { "urn", "bunny", "icosahedron", "urn" }, Mains = new[] { 0, 4 } },
            new Style { Name = "utopiya", Crown = Crown.Slab, Columns = 0, Floor = ("asphalt", "utopiya-line"), Border = ("concrete", "utopiya"), Wall = ("concrete", "grey-mid"), Vault = ("concrete", "utopiya-line"),
                Trim = "utopiya", Leaf = "utopiya-black", Glow = "glow-red", Things = new[] { "crate", "icosahedron", "crate", "barrel" }, Mains = new[] { 4, 0 } },
        };

        /// <summary>A floor out of doors, lifted over the body it lies on.</summary>
        private static string FloorOf(WorldKit kit, (string picture, string tint) surface)
        {
            return kit.Surface(surface.picture, surface.tint, 1f, WorldKit.LiftPaving);
        }

        /// <summary>The same in a hall of that style, where there is less sky and there are lamps.</summary>
        private static string Indoors(WorldKit kit, Style style, (string picture, string tint) surface, float bright = 0.8f)
        {
            return kit.Surface(surface.picture, surface.tint, 0.35f, 0f, style.Glow, bright);
        }

        private static Style StyleOf(Room room)
        {
            return Styles.First(style => style.Name == room.Style);
        }

        // ---- meshes in several materials ----

        /// <summary>Shapes by the material each will be drawn in, so a piece built of many parts is drawn in as few.</summary>
        private sealed class Batch
        {
            private readonly Dictionary<string, Shape> _shapes = new Dictionary<string, Shape>();
            private readonly Dictionary<string, Mesh> _saved = new Dictionary<string, Mesh>();

            /// <summary>The shape drawn in that material; "prop" is the props' (colours and glow from the mesh).</summary>
            public Shape this[string material]
            {
                get
                {
                    if (!_shapes.TryGetValue(material, out Shape shape)) _shapes[material] = shape = new Shape();
                    return shape;
                }
            }

            /// <summary>One object for each material, under <paramref name="parent"/>. A batch drawn again under the same key is the same meshes.</summary>
            public Renderer[] Draw(WorldKit kit, GameObject parent, string key, bool shadows = false)
            {
                var all = new List<Renderer>();
                foreach (KeyValuePair<string, Shape> each in _shapes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    string name = "batch-" + key + "-" + each.Key;
                    if (!_saved.TryGetValue(name, out Mesh mesh)) _saved[name] = mesh = each.Value.Save(name);
                    GameObject drawn = kit.Drawn(parent, "Drawn " + each.Key, mesh,
                        each.Key == "prop" ? kit.PropMaterial() : kit.Mat(each.Key), Vector3.zero);
                    MeshRenderer shown = drawn.GetComponent<MeshRenderer>();
                    if (shadows) shown.shadowCastingMode = ShadowCastingMode.On;
                    all.Add(shown);
                }
                return all.ToArray();
            }
        }

        /// <summary>
        /// A wall with an arch through it, in the shape's own XY plane from x = -width/2, y = 0: its
        /// front at z = 0 looking towards -Z, its back (if it has one) at z = thick. The opening is
        /// <paramref name="half"/> either side of <paramref name="centre"/>, from the sill up to the spring and
        /// then round over. With no back the wall is seen from the front only.
        /// </summary>
        private static void ArchedWall(Shape shape, float width, float height, float centre, float half, float sill, float spring, float rise, float thick, bool back, int steps = 18)
        {
            if (!shape.Smoothing)
            {
                // One surface: flat where it is flat, and the light running on round the arch.
                shape.Smooth(() => ArchedWall(shape, width, height, centre, half, sill, spring, rise, thick, back, steps));
                return;
            }
            var arch = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * i / steps;
                arch[i] = new Vector3(centre - half * Mathf.Cos(a), spring + rise * Mathf.Sin(a), 0f);
            }
            float left = -width * 0.5f, right = width * 0.5f;
            Vector3 deep = Vector3.forward * thick;
            void Panel(params Vector3[] corners)
            {
                Vector3 middle = Vector3.zero;
                foreach (Vector3 corner in corners) middle += corner / corners.Length;
                shape.Face(corners, middle + Vector3.forward, "white");
                if (back) shape.Face(corners.Select(corner => corner + deep).ToArray(), middle, "white");
            }

            if (centre - half > left + 0.001f) Panel(new Vector3(left, 0f), new Vector3(left, height), new Vector3(centre - half, height), new Vector3(centre - half, 0f));
            if (centre + half < right - 0.001f) Panel(new Vector3(centre + half, 0f), new Vector3(centre + half, height), new Vector3(right, height), new Vector3(right, 0f));
            if (sill > 0f) Panel(new Vector3(centre - half, 0f), new Vector3(centre - half, sill), new Vector3(centre + half, sill), new Vector3(centre + half, 0f));
            for (int i = 0; i < steps; i++)
                Panel(arch[i], new Vector3(arch[i].x, height), new Vector3(arch[i + 1].x, height), arch[i + 1]);

            // The thickness of the wall, seen in the opening: every face looks at the opening's middle.
            void Reveal(Vector3 a, Vector3 b, Vector3 away) => shape.Face(new[] { a, b, b + deep, a + deep }, (a + b) * 0.5f + away, "white");
            Reveal(new Vector3(centre - half, sill), new Vector3(centre - half, spring), Vector3.left);
            Reveal(new Vector3(centre + half, sill), new Vector3(centre + half, spring), Vector3.right);
            if (sill > 0f) Reveal(new Vector3(centre - half, sill), new Vector3(centre + half, sill), Vector3.down);
            for (int i = 0; i < steps; i++) Reveal(arch[i], arch[i + 1], (arch[i] + arch[i + 1]) * 0.5f - new Vector3(centre, spring));
        }

        /// <summary>
        /// A moulding that runs level along a wall, in the wall's own frame (-Z is the room): the
        /// profile is (up the wall, out from it), from <paramref name="y"/>.
        /// </summary>
        private static void Level(Shape shape, float from, float to, float y, float z, Vector2[] profile, string colour)
        {
            shape.Finish(colour == "brass" ? Shape.Metal : Shape.Painted);
            shape.Sweep(new[] { new Vector3(from, y, z), new Vector3(to, y, z) }, new[] { Vector3.up, Vector3.up }, Vector3.back, profile, colour);
            shape.Finish();
        }

        private static Vector2[] SkirtLine => Profile((0f, 0f), (0f, 0.05f), (0.15f, 0.05f), (0.155f, 0.04f), Cyma(V(0.165f, 0.04f), V(0.22f, 0.012f), true, 4), (0.22f, 0f));

        private static Vector2[] RailLine => Profile((0f, 0f), (0f, 0.012f), Cyma(V(0.01f, 0.012f), V(0.075f, 0.06f), true, 4), (0.08f, 0.075f), (0.105f, 0.075f), (0.11f, 0.05f), (0.11f, 0f));

        /// <summary>A window's sill, in the wall's own frame: a nosed board and the moulding under it.</summary>
        private static void Sill(Shape shape, float centre, float half, float y, string colour)
        {
            shape.Finish(colour == "brass" ? Shape.Metal : Shape.Painted);
            shape.Box(new Vector3(centre, y - 0.025f, -0.04f), new Vector3(half * 2f, 0.05f, 0.2f), colour, 0f, 1f, 0.018f);
            shape.Finish();
            Level(shape, centre - half + 0.06f, centre + half - 0.06f, y - 0.12f, 0f, Profile((0f, 0f), (0f, 0.015f), Cyma(V(0f, 0.015f), V(0.08f, 0.08f), true, 4), (0.08f, 0f)), colour);
        }

        /// <summary>A panel on a wall, in its own frame: a mitred frame of moulding with the wall left plain inside it.</summary>
        private static void Panel(Shape shape, float x0, float x1, float y0, float y1, float z, string colour)
        {
            var line = new[] { new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z) };
            shape.Finish(colour == "brass" ? Shape.Metal : Shape.Painted);
            shape.Sweep(line, Shape.Across(line, Vector3.back, true), Vector3.back, Profile((0f, 0f), (0f, 0.012f), Torus(V(0.008f, 0.012f), V(0.035f, 0.012f), 1f, 4), (0.045f, 0.01f), (0.055f, 0f)), colour, 0f, true);
            shape.Finish();
        }

        /// <summary>A moulding round an arch, on the wall's face, from the foot of one side over to the foot of the other.</summary>
        private static void Moulding(Shape shape, float centre, float half, float foot, float spring, float rise, float wide, float proud, string colour, float glow = 0f)
        {
            Vector3[] line = ArchLine(centre, half, foot, spring, rise, 18);
            shape.Finish(colour == "brass" ? Shape.Metal : Shape.Painted);
            shape.Sweep(line, Shape.Across(line, Vector3.back), Vector3.back,
                Profile((0f, 0f), (0f, proud * 0.75f), (wide * 0.32f, proud * 0.75f), (wide * 0.32f, proud), Cyma(V(wide * 0.32f, proud), V(wide * 0.86f, proud * 1.5f), true, 3), (wide, proud * 1.5f), (wide, 0f)), colour, glow);
            shape.Finish();
        }

        /// <summary>A pipe along a line, round enough, capped by whatever it runs into.</summary>
        private static void Pipe(Shape shape, Vector3 from, Vector3 to, float radius, string colour, float glow = 0f, int sides = 8)
        {
            shape.Smooth(() =>
            {
                Vector3 along = (to - from).normalized;
                Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(along, side);
                int round = Mathf.Max(sides, 14);
                for (int i = 0; i < round; i++)
                {
                    float a = i * Mathf.PI * 2f / round, b = (i + 1) * Mathf.PI * 2f / round;
                    Vector3 p = (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius, q = (side * Mathf.Cos(b) + up * Mathf.Sin(b)) * radius;
                    shape.Face(new[] { from + p, from + q, to + q, to + p }, (from + to) * 0.5f, colour, glow);
                }
            });
        }

        // ---- the gates ----

        /// <summary>
        /// A gate at the edge of its room: an arch, the URL it goes to over it, and two leaves that
        /// slide into its piers. Its way out is its own +Z. On the far side is the URL of the room
        /// it is in, for whoever comes the other way.
        /// </summary>
        private static Gate BuildGate(WorldKit kit, GameObject holder, Room room, (int side, int slot) at)
        {
            Style style = StyleOf(room);
            GameObject node = kit.Node(holder, "Gate " + "NESW"[at.side] + at.slot, room.GateAt(at), room.GateTurn(at));
            Text label = Arch(kit, node, style, "https://wirenook.net/_", "https://wirenook.net" + room.Path);

            const float deep = 0.9f, leaf = DoorHalf + 0.02f, leafHigh = DoorSpring + DoorRise + 0.05f;
            Mesh leafMesh = LeafOf(style, leaf, leafHigh);
            var gate = kit.Udon<Gate>(node);
            gate.leftShut = new Vector3(-leaf * 0.5f, 0f, -deep * 0.5f);
            gate.leftOpen = new Vector3(-leaf * 1.5f, 0f, -deep * 0.5f);
            gate.rightShut = new Vector3(leaf * 0.5f, 0f, -deep * 0.5f);
            gate.rightOpen = new Vector3(leaf * 1.5f, 0f, -deep * 0.5f);
            gate.leafLeft = kit.Drawn(node, "Leaf Left", leafMesh, kit.PropMaterial(), gate.leftShut).transform;
            gate.leafRight = kit.Drawn(node, "Leaf Right", leafMesh, kit.PropMaterial(), gate.rightShut).transform;
            GameObject blocker = kit.Node(node, "Blocker", new Vector3(0f, 1.75f, -deep * 0.5f));
            kit.Get<BoxCollider>(blocker).size = new Vector3(DoorHalf * 2f, 3.5f, 0.3f);
            gate.blocker = blocker.GetComponent<BoxCollider>();

            var feel = new Shape();
            feel.Box(new Vector3(0f, -0.12f, 3f), new Vector3(2.2f, 0.2f, 6f), style.Trim);
            for (int i = 0; i < 5; i++) feel.Prism(6, new Vector3((i - 2) * 0.45f, -0.1f, 5.9f), 0.07f, 0.02f, 0.3f, style.Glow, 1f);
            GameObject feeler = kit.Drawn(node, "Feeler", feel.Save("gate-feeler-" + style.Name), kit.PropMaterial(), Vector3.zero);
            feeler.SetActive(false);
            gate.feeler = feeler.transform;
            gate.reach = 6f;

            gate.label = label;
            AudioSource voice = kit.Get<AudioSource>(kit.Node(node, "Voice", new Vector3(0f, 2f, 0f)));
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 2f;
            voice.maxDistance = 22f;
            voice.volume = 0.6f;
            kit.Heard(voice);
            gate.voice = voice;
            gate.opening = WorldArt.Recorded("stone-door");
            gate.shutting = WorldArt.Recorded("stone-door");
            gate.refusing = WorldArt.Clip("undone");
            kit.Done(gate);
            return gate;
        }

        /// <summary>Makes one line of words no wider than that.</summary>
        private static void Fit(TextMesh words, float width)
        {
            float wide = WorldKit.Measure(words.text, words.characterSize * WorldKit.FontSize / 10f).x;
            if (wide > width) words.characterSize *= width / wide;
        }

        /// <summary>A collider and nothing to see.</summary>
        private static void Solid(WorldKit kit, GameObject parent, string name, Vector3 centre, Vector3 size)
        {
            kit.Get<BoxCollider>(kit.Node(parent, name, centre)).size = size;
        }
    }
}

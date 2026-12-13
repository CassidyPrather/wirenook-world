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
            /// <summary>What stands in the niches of its halls.</summary>
            public string[] Things;
        }

        internal static readonly Style[] Styles =
        {
            new Style { Name = "marble", Floor = ("terrazzo", "lilac-4"), Border = ("marble-navy", null), Wall = ("marble", null), Vault = ("plaster", "lilac-4"),
                Trim = "brass", Leaf = "indigo", Glow = "glow-lavender", Things = new[] { "bunny", "cone", "icosahedron", "urn" } },
            new Style { Name = "library", Floor = ("parquet", null), Border = ("marble-green", null), Wall = ("plaster", "cream"), Vault = ("plaster", "paper"),
                Trim = "wood-dark", Leaf = "wood", Glow = "glow-warm", Things = new[] { "books", "books", "bunny", "urn" } },
            new Style { Name = "porch", Floor = ("parquet", "wood"), Border = ("parquet", "wood-dark"), Wall = ("plaster", "paper"), Vault = ("plaster", "ice"),
                Trim = "paper", Leaf = "teal", Glow = "glow-warm", Things = new[] { "urn", "books", "barrel", "urn" } },
            new Style { Name = "seized", Floor = ("carpet", "night-3"), Border = ("marble-green", null), Wall = ("marble", "lilac-3"), Vault = ("plaster", "night-3"),
                Trim = "brass", Leaf = "soot", Glow = "glow-red", Things = new[] { "cone", "crate", "crate", "cone" } },
            new Style { Name = "cohost", Floor = ("checker", "cohost-white"), Border = ("plaster", "cohost-cherry"), Wall = ("plaster", "cohost-white"), Vault = ("plaster", "cohost-mango"),
                Trim = "cohost-cherry", Leaf = "cohost-strawberry", Glow = "glow-orange", Things = new[] { "bunny", "urn", "bunny", "books" } },
            new Style { Name = "works", Floor = ("plate", null), Border = ("tactile", null), Wall = ("concrete", null), Vault = ("concrete", null),
                Trim = "orange", Leaf = "grey-dark", Glow = "glow-cyan", Things = new[] { "crate", "barrel", "valve", "valve" } },
            new Style { Name = "velvet", Floor = ("carpet", "lilac-2"), Border = ("marble-amber", null), Wall = ("plaster", "violet"), Vault = ("plaster", "night-4"),
                Trim = "brass", Leaf = "cohost-cherry", Glow = "glow-warm", Things = new[] { "urn", "bunny", "icosahedron", "urn" } },
            new Style { Name = "utopiya", Floor = ("asphalt", "utopiya-line"), Border = ("concrete", "utopiya"), Wall = ("concrete", "grey-mid"), Vault = ("concrete", "utopiya-line"),
                Trim = "utopiya", Leaf = "utopiya-black", Glow = "glow-red", Things = new[] { "crate", "icosahedron", "crate", "barrel" } },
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

            /// <summary>The shape drawn in that material; "prop" is the props' (colours and glow from the mesh).</summary>
            public Shape this[string material]
            {
                get
                {
                    if (!_shapes.TryGetValue(material, out Shape shape)) _shapes[material] = shape = new Shape();
                    return shape;
                }
            }

            /// <summary>One object for each material, under <paramref name="parent"/>.</summary>
            public void Draw(WorldKit kit, GameObject parent, string key, bool shadows = false)
            {
                foreach (KeyValuePair<string, Shape> each in _shapes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    GameObject drawn = kit.Drawn(parent, "Drawn " + each.Key, each.Value.Save("batch-" + key + "-" + each.Key),
                        each.Key == "prop" ? kit.PropMaterial() : kit.Mat(each.Key), Vector3.zero);
                    if (shadows) drawn.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }

        /// <summary>
        /// A wall with an arch through it, in the shape's own XY plane from x = -width/2, y = 0: its
        /// front at z = 0 looking towards -Z, its back (if it has one) at z = thick. The opening is
        /// <paramref name="half"/> either side of <paramref name="centre"/>, from the sill up to the spring and
        /// then round over. With no back the wall is seen from the front only.
        /// </summary>
        private static void ArchedWall(Shape shape, float width, float height, float centre, float half, float sill, float spring, float rise, float thick, bool back)
        {
            const int steps = 10;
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

        /// <summary>A moulding round an arch: a band on the wall's face, from the foot of one side over to the foot of the other.</summary>
        private static void Moulding(Shape shape, float centre, float half, float foot, float spring, float rise, float wide, float proud, string colour, float glow = 0f)
        {
            const int steps = 14;
            var inner = new List<Vector3> { new Vector3(centre - half, foot) };
            var outer = new List<Vector3> { new Vector3(centre - half - wide, foot) };
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * i / steps;
                var around = new Vector3(-Mathf.Cos(a), Mathf.Sin(a));
                inner.Add(new Vector3(centre + half * around.x, spring + rise * around.y));
                outer.Add(new Vector3(centre + (half + wide) * around.x, spring + (rise + wide) * around.y));
            }
            inner.Add(new Vector3(centre + half, foot));
            outer.Add(new Vector3(centre + half + wide, foot));
            Vector3 front = Vector3.back * proud;
            for (int i = 0; i + 1 < inner.Count; i++)
            {
                Vector3 middle = (inner[i] + outer[i + 1]) * 0.5f;
                shape.Face(new[] { inner[i] + front, inner[i + 1] + front, outer[i + 1] + front, outer[i] + front }, middle + Vector3.forward, colour, glow);
                shape.Face(new[] { outer[i], outer[i + 1], outer[i + 1] + front, outer[i] + front }, middle, colour, glow);
                shape.Face(new[] { inner[i], inner[i + 1], inner[i + 1] + front, inner[i] + front }, middle, colour, glow);
            }
        }

        /// <summary>A pipe along a line, round enough, capped by whatever it runs into.</summary>
        private static void Pipe(Shape shape, Vector3 from, Vector3 to, float radius, string colour, float glow = 0f, int sides = 8)
        {
            Vector3 along = (to - from).normalized;
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(along, side);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p = (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius, q = (side * Mathf.Cos(b) + up * Mathf.Sin(b)) * radius;
                shape.Face(new[] { from + p, from + q, to + q, to + p }, (from + to) * 0.5f, colour, glow);
            }
        }

        /// <summary>The mains, in the order they run side by side: power, water, translation, coherence, attention. See docs/GATES.md.</summary>
        internal static readonly (string name, string colour, float radius, float glow)[] Mains =
        {
            ("Power", "orange", 0.05f, 0f), ("Water", "signal-blue", 0.09f, 0f), ("Translation", "mint", 0.045f, 0.25f),
            ("Coherence", "glow-cyan", 0.06f, 1f), ("Attention", "magenta", 0.04f, 0.2f),
        };

        /// <summary>The mains along a line, side by side across <paramref name="across"/>, with a bracket every so often.</summary>
        private static void RunMains(Shape shape, Vector3 from, Vector3 to, Vector3 across, float apart = 0.2f, bool brackets = true)
        {
            for (int i = 0; i < Mains.Length; i++)
            {
                Vector3 aside = across * ((i - (Mains.Length - 1) * 0.5f) * apart);
                Pipe(shape, from + aside, to + aside, Mains[i].radius, Mains[i].colour, Mains[i].glow);
            }
            if (!brackets) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) / 2f));
            Vector3 along = (to - from).normalized;
            for (int i = 0; i < count; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, (i + 0.5f) / count);
                Vector3 size = new Vector3(0.22f, 0.22f, 0.22f) + new Vector3(Mathf.Abs(across.x), Mathf.Abs(across.y), Mathf.Abs(across.z)) * ((Mains.Length - 1) * apart);
                size -= new Vector3(Mathf.Abs(along.x), Mathf.Abs(along.y), Mathf.Abs(along.z)) * 0.16f;
                shape.Box(at, size, "grey-dark");
            }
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
            var leafShape = new Shape();
            leafShape.Box(new Vector3(0f, leafHigh * 0.5f, 0f), new Vector3(leaf, leafHigh, 0.08f), style.Leaf);
            foreach (float z in new[] { -0.05f, 0.05f })
            {
                leafShape.Box(new Vector3(0f, 0.75f, z), new Vector3(leaf - 0.36f, 0.9f, 0.04f), style.Trim);
                leafShape.Box(new Vector3(0f, 2.1f, z), new Vector3(leaf - 0.36f, 1.2f, 0.04f), style.Trim);
                leafShape.Box(new Vector3(0f, 0.75f, z * 1.5f), new Vector3(leaf - 0.5f, 0.76f, 0.04f), style.Leaf);
                leafShape.Box(new Vector3(0f, 2.1f, z * 1.5f), new Vector3(leaf - 0.5f, 1.06f, 0.04f), style.Leaf);
            }
            Mesh leafMesh = leafShape.Save("gate-leaf-" + style.Name);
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

        /// <summary>
        /// The arch of a gate, without its leaves: two piers, the arch, the board over it on each side
        /// with a URL, a pediment, and the piers' colliders. Returns the words on the room's side.
        /// </summary>
        private static Text Arch(WorldKit kit, GameObject node, Style style, string url, string back)
        {
            const float deep = 0.9f, outer = 3f, high = 4.5f;
            var batch = new Batch();
            Shape stone = batch[kit.Surface(style.Wall.picture, style.Wall.tint)];
            stone.At(new Vector3(0f, 0f, -deep));
            ArchedWall(stone, outer * 2f, high, 0f, DoorHalf, 0f, DoorSpring, DoorRise, deep, true);
            stone.Home();
            foreach (float x in new[] { -outer, outer })
                stone.Face(new[] { new Vector3(x, 0f, -deep), new Vector3(x, high, -deep), new Vector3(x, high, 0f), new Vector3(x, 0f, 0f) }, new Vector3(0f, 1f, -0.4f), "white");
            // The pediment.
            Vector3 p0 = new Vector3(-outer, high + 0.2f, -deep), p1 = new Vector3(outer, high + 0.2f, -deep), p2 = new Vector3(0f, high + 1.25f, -deep), through = Vector3.forward * deep;
            stone.Face(new[] { p0, p2, p1 }, p0 + through, "white");
            stone.Face(new[] { p0 + through, p2 + through, p1 + through }, p0, "white");

            Shape trim = batch["prop"];
            trim.Box(new Vector3(0f, high + 0.1f, -deep * 0.5f), new Vector3(outer * 2f + 0.35f, 0.2f, deep + 0.35f), style.Trim);
            foreach (int side in new[] { -1, 1 })
            {
                // The pediment's slopes, the feet and the caps of the piers, a lamp on each.
                Vector3 low = new Vector3(side * (outer + 0.2f), high + 0.2f, -deep * 0.5f), top = new Vector3(0f, high + 1.35f, -deep * 0.5f);
                trim.At((low + top) * 0.5f, new Vector3(0f, 0f, Mathf.Atan2(top.y - low.y, top.x - low.x) * Mathf.Rad2Deg));
                trim.Box(Vector3.zero, new Vector3((top - low).magnitude, 0.14f, deep + 0.3f), style.Trim);
                trim.Home();
                float x = side * (DoorHalf + outer) * 0.5f;
                trim.Box(new Vector3(x, 0.14f, -deep * 0.5f), new Vector3(outer - DoorHalf + 0.12f, 0.36f, deep + 0.16f), style.Trim);
                trim.Box(new Vector3(x, DoorSpring, -deep * 0.5f), new Vector3(outer - DoorHalf + 0.1f, 0.12f, deep + 0.1f), style.Trim);
                foreach (float z in new[] { -deep - 0.14f, 0.14f })
                {
                    trim.Box(new Vector3(x, 1.72f, z), new Vector3(0.1f, 0.5f, 0.1f), style.Trim);
                    trim.Prism(6, new Vector3(x, 1.95f, z), 0.1f, 0.15f, 0.22f, style.Glow, 1f);
                }
            }
            trim.At(new Vector3(0f, 0f, -deep));
            Moulding(trim, 0f, DoorHalf, 0.32f, DoorSpring, DoorRise, 0.16f, 0.05f, style.Trim);
            trim.At(Vector3.zero, new Vector3(0f, 180f, 0f));
            Moulding(trim, 0f, DoorHalf, 0.32f, DoorSpring, DoorRise, 0.16f, 0.05f, style.Trim);
            trim.Home();
            // The boards the URLs are on.
            trim.Box(new Vector3(0f, 4f, -deep - 0.04f), new Vector3(5.5f, 0.56f, 0.08f), "night-1");
            trim.Box(new Vector3(0f, 4f, 0.04f), new Vector3(5.5f, 0.56f, 0.08f), "night-1");
            batch.Draw(kit, node, "gate-" + style.Name, true);

            foreach (int side in new[] { -1, 1 })
                Solid(kit, node, side < 0 ? "Pier Left" : "Pier Right", new Vector3(side * (DoorHalf + outer) * 0.5f, high * 0.5f, -deep * 0.5f), new Vector3(outer - DoorHalf, high, deep));

            Text label = kit.Label(node, "Url", url, new Vector3(0f, 4f, -deep - 0.1f), new Vector2(5.2f, 0.42f), "ice");
            GameObject behind = kit.Words(node, "Url Back", back, new Vector3(0f, 4f, 0.1f), 0.32f, "ice", new Vector3(0f, 180f, 0f));
            Fit(behind.GetComponent<TextMesh>(), 5.1f);
            return label;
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

using System;
using System.Linq;
using UnityEngine;
using Wirenook.Coherence.Editor;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// What ways are built of: in each style, the four pieces <see cref="Islands"/> lays on the map's
    /// tiles (a bridge, a vestibule, a length of hall, a corner). Every piece is 8 m square about its
    /// middle. A bridge and a vestibule run out from the gate along +Z; a hall runs along Z; a
    /// corner joins its south side to its east.
    /// </summary>
    public static partial class WorldBuild
    {
        private static GameObject[] BuildPieces(WorldKit kit, GameObject world)
        {
            GameObject store = kit.Node(world, "Pieces", new Vector3(0f, -300f, 0f));
            var pieces = new GameObject[Styles.Length * Islands.Kinds];
            for (int i = 0; i < Styles.Length; i++)
            {
                Style style = Styles[i];
                GameObject Piece(string kind, int k, Action<WorldKit, GameObject, Style> build)
                {
                    GameObject piece = kit.Node(store, style.Name + " " + kind, new Vector3(i * 16f, 0f, k * 16f));
                    build(kit, piece, style);
                    return piece;
                }
                pieces[i * Islands.Kinds + Islands.Leg] = Piece("Bridge", 0, BridgePiece);
                pieces[i * Islands.Kinds + Islands.Vestibule] = Piece("Vestibule", 1, VestibulePiece);
                pieces[i * Islands.Kinds + Islands.Hall] = Piece("Hall", 2, HallPiece);
                pieces[i * Islands.Kinds + Islands.Corner] = Piece("Corner", 3, CornerPiece);
            }
            store.SetActive(false);
            return pieces;
        }

        /// <summary>A floor strip with a border down each side, from one z to another.</summary>
        private static void FloorStrip(WorldKit kit, Batch batch, Style style, float half, float from, float to, float border, bool indoors)
        {
            string floor = indoors ? Indoors(kit, style, style.Floor) : kit.Surface(style.Floor.picture, style.Floor.tint);
            string edge = indoors ? Indoors(kit, style, style.Border) : kit.Surface(style.Border.picture, style.Border.tint);
            Level(batch[floor], -half + border, half - border, from, to, 0f);
            Level(batch[edge], -half, -half + border, from, to, 0f);
            Level(batch[edge], half - border, half, from, to, 0f);
        }

        /// <summary>A level rectangle, seen from above or from below.</summary>
        private static void Level(Shape shape, float x0, float x1, float z0, float z1, float y, bool fromBelow = false, string colour = "white")
        {
            shape.Face(new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) },
                new Vector3((x0 + x1) * 0.5f, y + (fromBelow ? 1f : -1f), (z0 + z1) * 0.5f), colour);
        }

        /// <summary>An upright rectangle facing -Z in the shape's own frame, at depth z.</summary>
        private static void Upright(Shape shape, float x0, float x1, float y0, float y1, float z, string colour = "white", float glow = 0f)
        {
            shape.Face(new[] { new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z) },
                new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z + 1f), colour, glow);
        }

        /// <summary>An open bridge: the deck on a shallow arch, balusters and a rail, a lamp at the middle, the mains slung under one side.</summary>
        private static void BridgePiece(WorldKit kit, GameObject piece, Style style)
        {
            const float half = 1.95f;
            var batch = new Batch();
            FloorStrip(kit, batch, style, half, -Half, Half, 0.35f, false);
            Shape stone = batch[kit.Surface(style.Wall.picture, style.Wall.tint)];
            Shape trim = batch["prop"];
            // The body: deep at the ends, thin in the middle.
            const int steps = 10;
            float Under(float z) => -0.3f - 0.75f * Mathf.Pow(Mathf.Abs(z) / Half, 2f);
            for (int i = 0; i < steps; i++)
            {
                float a = -Half + 8f * i / steps, b = -Half + 8f * (i + 1) / steps;
                foreach (int side in new[] { -1, 1 })
                    stone.Face(new[] { new Vector3(side * half, 0f, a), new Vector3(side * half, 0f, b), new Vector3(side * half, Under(b), b), new Vector3(side * half, Under(a), a) },
                        new Vector3(0f, -0.2f, (a + b) * 0.5f), "white");
                stone.Face(new[] { new Vector3(-half, Under(a), a), new Vector3(half, Under(a), a), new Vector3(half, Under(b), b), new Vector3(-half, Under(b), b) }, new Vector3(0f, 0f, (a + b) * 0.5f), "white");
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (half - 0.14f);
                trim.Finish(style.Trim == "brass" ? Shape.Metal : Shape.Painted);
                trim.Box(new Vector3(x, 0.07f, 0f), new Vector3(0.26f, 0.14f, 8f), style.Trim, 0f, 1f, 0.02f);
                stone.Box(new Vector3(x, 1.02f, 0f), new Vector3(0.27f, 0.13f, 8f), "white", 0f, 1f, 0.035f);
                for (int i = 0; i < 16; i++)
                {
                    float z = -Half + 0.25f + i * 0.5f;
                    if (Mathf.Abs(z) < 0.3f) continue;
                    stone.Lathe(new Vector3(x, 0.13f, z), Profile((0.085f, 0f), (0.085f, 0.06f), (0.045f, 0.09f), (0.08f, 0.24f), (0.072f, 0.36f), (0.038f, 0.66f), (0.06f, 0.72f), (0.08f, 0.74f), (0.08f, 0.84f)), "white", 0f, 9, 0, 0f, 60f);
                }
                stone.Box(new Vector3(x, 0.585f, 0f), new Vector3(0.34f, 1.23f, 0.34f), "white", 0f, 1f, 0.025f);
                trim.Course(new Vector3(x, 1.2f, 0f), 0.17f, 0.17f, 0.025f, Profile((0f, 0f), Cyma(V(0f, 0f), V(0.05f, 0.05f), false, 3), (0.05f, 0.08f), (0f, 0.1f)), style.Trim, true, false, 0f, 2);
                var post = new Vector3(x, 1.28f, 0f);
                trim.Lathe(post, Profile((0.09f, 0f), Cyma(V(0.09f, 0f), V(0.028f, 0.1f), true, 4), (0.022f, 0.4f), Torus(V(0.022f, 0.4f), V(0.022f, 0.45f), 1.2f, 4), (0.02f, 0.66f), Cyma(V(0.02f, 0.66f), V(0.1f, 0.74f), true, 4), (0.1f, 0.76f), (0.07f, 0.765f)), style.Trim, 0f, 14);
                trim.Ball(post + Vector3.up * 0.92f, new Vector3(0.28f, 0.32f, 0.28f), style.Glow, 1f, 16);
                trim.Lathe(post + Vector3.up * 1.05f, Profile((0.09f, 0f), (0.095f, 0.015f), Cyma(V(0.095f, 0.015f), V(0.018f, 0.09f), true, 4), Torus(V(0.018f, 0.09f), V(0f, 0.15f), 0.8f, 3)), style.Trim, 0f, 14);
                trim.Finish();
                Solid(kit, piece, side < 0 ? "Wall West" : "Wall East", new Vector3(side * half, 1.2f, 0f), new Vector3(0.2f, 2.4f, 8f));
            }
            var mains = new KitShape();
            RunMains(mains, style, new[] { new Vector3(-half - 0.16f, -0.62f, -Half), new Vector3(-half - 0.16f, -0.62f, Half) }, Vector3.up, 0.2f, 0);
            DrawKit(kit, piece, "Mains", mains, "bridge-" + style.Name);
            batch.Draw(kit, piece, "bridge-" + style.Name, true);
            Solid(kit, piece, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(half * 2f, 0.5f, 8f));
        }

        /// <summary>
        /// The little house at the end of a bridge. Two walls across it leave a passage between them,
        /// in by the left and out by the right, so nobody ever sees through it; halfway along the
        /// passage is where one zone ends and the next begins.
        /// </summary>
        private static void VestibulePiece(WorldKit kit, GameObject piece, Style style)
        {
            const float inner = 3.4f, outer = 3.7f, high = 4.6f, gap = 1.8f, thick = 0.2f;
            const float across = Islands.Passage;
            var batch = new Batch();
            Shape inside = batch[Indoors(kit, style, style.Wall)], outside = batch[kit.Surface(style.Wall.picture, style.Wall.tint)], trim = batch["prop"], sky = batch["sky-pane"];

            // Floor: the passage in the border's stone.
            Level(batch[Indoors(kit, style, style.Floor)], -inner, inner, -Half, -across, 0f);
            Level(batch[Indoors(kit, style, style.Floor)], -inner, inner, across, Half, 0f);
            Level(batch[Indoors(kit, style, style.Border)], -inner, inner, -across, across, 0f);
            Level(batch[Indoors(kit, style, style.Vault, 2.2f)], -inner, inner, -Half, Half, high, true);

            foreach (int end in new[] { -1, 1 })
            {
                // Each end: the front looks out, the back looks in.
                string named = end < 0 ? "Front" : "Back";
                Vector3 outward = end < 0 ? Vector3.zero : new Vector3(0f, 180f, 0f), inward = end < 0 ? new Vector3(0f, 180f, 0f) : Vector3.zero;
                outside.At(new Vector3(0f, 0f, end * Half), outward);
                ArchedWall(outside, outer * 2f, high + 0.2f, 0f, DoorHalf, 0f, DoorSpring, DoorRise, 0.299f, false);
                outside.Home();
                inside.At(new Vector3(0f, 0f, end * (Half - 0.3f)), inward);
                ArchedWall(inside, inner * 2f, high, 0f, DoorHalf, 0f, DoorSpring, DoorRise, 0.001f, false);
                inside.Home();
                trim.At(new Vector3(0f, 0f, end * Half), outward);
                Moulding(trim, 0f, DoorHalf + 0.03f, 0f, DoorSpring, DoorRise + 0.03f, 0.16f, 0.05f, style.Trim);
                trim.Home();
                trim.At(new Vector3(0f, 0f, end * (Half - 0.3f)), inward);
                Moulding(trim, 0f, DoorHalf + 0.03f, 0f, DoorSpring, DoorRise + 0.03f, 0.14f, 0.03f, style.Trim);
                foreach (int side in new[] { -1, 1 })
                {
                    float near = DoorHalf + 0.17f;
                    Level(trim, side < 0 ? -inner : near, side < 0 ? -near : inner, 0f, 0f, SkirtLine, style.Trim);
                    Panel(trim, side * (near + inner) * 0.5f - 0.6f, side * (near + inner) * 0.5f + 0.6f, 0.5f, 3.7f, 0f, style.Trim);
                }
                Level(trim, -inner, inner, high - 0.5f, 0f, RailLine, style.Trim);
                trim.Home();
                foreach (int side in new[] { -1, 1 })
                    Solid(kit, piece, named + (side < 0 ? " Left" : " Right"), new Vector3(side * (DoorHalf + outer) * 0.5f, high * 0.5f, end * (Half - 0.15f)), new Vector3(outer - DoorHalf, high, 0.3f));

                // Each side.
                float x = end * inner, far = end * outer;
                inside.Face(new[] { new Vector3(x, 0f, -Half), new Vector3(x, high, -Half), new Vector3(x, high, Half), new Vector3(x, 0f, Half) }, new Vector3(x + end, 2f, 0f), "white");
                trim.At(new Vector3(x, 0f, 0f), new Vector3(0f, end * 90f, 0f));
                Level(trim, 0.3f - Half, Half - 0.3f, 0f, 0f, SkirtLine, style.Trim);
                Level(trim, 0.3f - Half, Half - 0.3f, high - 0.5f, 0f, RailLine, style.Trim);
                foreach (int part in new[] { -1, 1 }) Panel(trim, part * 2.42f - 0.95f, part * 2.42f + 0.95f, 0.5f, 3.7f, 0f, style.Trim);
                trim.Home();
                outside.Face(new[] { new Vector3(far, -0.9f, -Half), new Vector3(far, high + 0.2f, -Half), new Vector3(far, high + 0.2f, Half), new Vector3(far, -0.9f, Half) }, new Vector3(0f, 2f, 0f), "white");
                Solid(kit, piece, end < 0 ? "Side West" : "Side East", new Vector3(end * (inner + outer) * 0.5f, high * 0.5f, 0f), new Vector3(outer - inner, high, 8f));

                // The wall across. The arch on its door side frames the sky, so that from outside
                // the house seems to have nothing in it. The gap is on the left going in.
                float from = end < 0 ? -gap : -inner, to = end < 0 ? inner : gap;
                float width = to - from, middle = (from + to) * 0.5f, z = end * across;
                foreach (int face in new[] { -1, 1 })
                {
                    bool door = face == end;
                    Vector3 turn = face < 0 ? Vector3.zero : new Vector3(0f, 180f, 0f);
                    var at = new Vector3(middle, 0f, z + face * thick * 0.5f);
                    float centre = door ? (face < 0 ? -middle : middle) : 0f;
                    float half = door ? 1.1f : 0.55f, sill = door ? 0.8f : 1.1f, rise = door ? 0.9f : 0.45f;
                    inside.At(at, turn);
                    ArchedWall(inside, width, high, centre, half, sill, 2.2f, rise, 0.06f, false);
                    inside.Home();
                    sky.At(at, turn);
                    Upright(sky, centre - half - 0.02f, centre + half + 0.02f, sill - 0.02f, 2.25f + rise, 0.055f);
                    sky.Home();
                    trim.At(at, turn);
                    Moulding(trim, centre, half, sill, 2.2f, rise, 0.1f, 0.03f, style.Trim);
                    Sill(trim, centre, half + 0.18f, sill + 0.026f, style.Trim);
                    Level(trim, -width * 0.5f, width * 0.5f, 0f, 0f, SkirtLine, style.Trim);
                    Level(trim, -width * 0.5f, width * 0.5f, high - 0.5f, 0f, RailLine, style.Trim);
                    trim.Box(new Vector3(0f, high - 0.14f, -0.04f), new Vector3(width - 0.1f, 0.06f, 0.06f), style.Glow, 1f);
                    trim.Home();
                }
                float edge = end < 0 ? from : to;
                inside.Face(new[] { new Vector3(edge, 0f, z - thick * 0.5f), new Vector3(edge, high, z - thick * 0.5f), new Vector3(edge, high, z + thick * 0.5f), new Vector3(edge, 0f, z + thick * 0.5f) },
                    new Vector3(middle, 2f, z), "white");
                Solid(kit, piece, "Across " + named, new Vector3(middle, high * 0.5f, z), new Vector3(width, high, thick));
            }

            HouseOutside(kit, batch, style, outer, high);
            Level(outside, -outer, outer, -Half, Half, -0.9f, true);
            batch.Draw(kit, piece, "vestibule-" + style.Name, true);
            Solid(kit, piece, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(outer * 2f, 0.5f, 8f));
        }

        /// <summary>
        /// What the end of a bridge is from outside: pilasters at the corners, a band and a cornice, a
        /// round lit window in each long side, and a bell of a roof with a lantern on it.
        /// </summary>
        private static void HouseOutside(WorldKit kit, Batch batch, Style style, float outer, float high)
        {
            Shape stone = batch[kit.Surface(style.Wall.picture, style.Wall.tint)], trim = batch["prop"];
            // A roof of the border's stone; the works have their plate.
            (string picture, string tint) slates = style.Name == "works" ? style.Floor : style.Border;
            Shape roof = batch[kit.Surface(slates.picture, slates.tint)], dark = batch[kit.Surface(style.Border.picture, style.Border.tint)];
            trim.Finish(style.Trim == "brass" ? Shape.Metal : Shape.Painted);

            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                // Clear of the room inside, whose walls are 0.3 m within.
                var foot = new Vector3(x * (outer - 0.02f), 0f, z * (Half - 0.08f));
                dark.Course(foot + Vector3.down * 0.93f, 0.17f, 0.16f, 0.03f, Profile((0.03f, 0f), (0.03f, 1.18f), Cyma(V(0.03f, 1.18f), V(0f, 1.27f), false, 3)), "white", true, true, 0f, 2);
                stone.Course(foot, 0.15f, 0.14f, 0.03f, new[] { V(0f, 0.3f), V(0f, high - 0.55f) }, "white", false, false, 0f, 2);
                trim.Course(foot + Vector3.up * (high - 0.72f), 0.155f, 0.145f, 0.03f, Profile((0f, 0f), Torus(V(0.005f, 0f), V(0.005f, 0.03f), 1f, 3), (0f, 0.05f), Cyma(V(0f, 0.05f), V(0.06f, 0.17f), false, 4), (0.06f, 0.2f), (0f, 0.21f)), style.Trim, true, false, 0f, 2);
            }
            trim.Course(new Vector3(0f, high - 0.5f, 0f), outer, Half, 0.03f, Profile((0f, 0f), (0.02f, 0f), (0.02f, 0.06f), (0.04f, 0.06f), Cyma(V(0.04f, 0.06f), V(0.085f, 0.12f), false, 3), (0.085f, 0.15f), (0f, 0.16f)), style.Trim, false, false, 0f, 2);
            trim.Course(new Vector3(0f, high + 0.05f, 0f), outer, Half, 0.03f, Profile((-0.05f, 0f), (0.04f, 0f), (0.04f, 0.04f), Cyma(V(0.04f, 0.04f), V(0.13f, 0.12f), false, 3), (0.22f, 0.12f), (0.22f, 0.2f), Cyma(V(0.22f, 0.2f), V(0.31f, 0.31f), true, 4), (0.31f, 0.35f)), style.Trim, true, true, 0f, 2);

            // The roof flares at the eaves and rounds over to the lantern, on four sides with hips between.
            var bell = new[] { V(1.02f, 0.38f), V(0.97f, 0.43f), V(0.92f, 0.53f), V(0.87f, 0.7f), V(0.81f, 0.92f), V(0.72f, 1.16f), V(0.6f, 1.38f), V(0.46f, 1.55f), V(0.31f, 1.66f), V(0.15f, 1.72f) };
            roof.Smooth(() =>
            {
                for (int i = 0; i + 1 < bell.Length; i++)
                for (int side = 0; side < 4; side++)
                {
                    Vector3 On(int ring, int k) => new Vector3((k % 4 == 0 || k % 4 == 3 ? -1f : 1f) * outer * bell[ring].x, high + bell[ring].y, (k % 4 < 2 ? -1f : 1f) * Half * bell[ring].x);
                    roof.Face(new[] { On(i, side), On(i + 1, side), On(i + 1, side + 1), On(i, side + 1) }, new Vector3(0f, high, 0f), "white");
                }
            }, 30f);
            for (int k = 0; k < 4; k++)
                trim.Tube(bell.Select(p => new Vector3((k == 0 || k == 3 ? -1f : 1f) * outer * p.x, high + p.y + 0.01f, (k < 2 ? -1f : 1f) * Half * p.x)).ToArray(), 0.045f, style.Trim, 0f, false, 7);
            var lantern = new Vector3(0f, high + 1.66f, 0f);
            trim.Lathe(lantern, Profile((0.72f, 0f), (0.72f, 0.08f), Cyma(V(0.72f, 0.08f), V(0.5f, 0.18f), true, 4), (0.5f, 0.22f), (0.44f, 0.22f)), style.Trim, 0f, 24);
            trim.Lathe(lantern + Vector3.up * 0.2f, Profile((0.42f, 0f), (0.45f, 0.3f), (0.42f, 0.62f)), style.Glow, 1f, 24);
            for (int i = 0; i < 8; i++) trim.Box(lantern + Round(i / 8f) * 0.47f + Vector3.up * 0.51f, new Vector3(0.05f, 0.62f, 0.05f), style.Trim);
            trim.Lathe(lantern + Vector3.up * 0.8f, Profile((0.44f, 0f), (0.56f, 0f), (0.56f, 0.05f), Cyma(V(0.56f, 0.05f), V(0.42f, 0.2f), true, 3), (0.34f, 0.36f), (0.2f, 0.5f), (0.06f, 0.58f), (0.03f, 0.66f), Torus(V(0.03f, 0.66f), V(0f, 0.86f), 0.7f, 5)), style.Trim, 0f, 24);

            // A window in each long side that only shines.
            foreach (int side in new[] { -1, 1 })
            {
                foreach (Shape shape in new[] { trim }) shape.At(new Vector3(side * outer, 2.45f, 0f), new Vector3(0f, 0f, -side * 90f));
                trim.Lathe(Vector3.zero, Profile((0.94f, 0f), (0.94f, 0.04f), Torus(V(0.93f, 0.04f), V(0.8f, 0.05f), 0.8f, 5), (0.76f, 0.03f), (0.76f, 0f)), style.Trim, 0f, 32);
                trim.Lathe(Vector3.zero, Profile((0.77f, 0.012f), (0f, 0.02f)), style.Glow, 0.8f, 32);
                trim.Lathe(Vector3.zero, Profile((0.24f, 0.012f), Torus(V(0.24f, 0.015f), V(0.18f, 0.015f), 1f, 4)), style.Trim, 0f, 20);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 way = Round(i / 8f);
                    trim.Tube(new[] { way * 0.22f + Vector3.up * 0.025f, way * 0.78f + Vector3.up * 0.025f }, 0.018f, style.Trim, 0f, false, 5);
                }
                trim.Home();
                // Pilasters either side of it.
                foreach (int z in new[] { -1, 1 })
                {
                    stone.Box(new Vector3(side * (outer + 0.02f), (high - 0.5f) * 0.5f, z * 1.75f), new Vector3(0.1f, high - 0.5f, 0.42f), "white", 0f, 1f, 0.02f);
                    dark.Box(new Vector3(side * (outer + 0.02f), -0.28f, z * 1.75f), new Vector3(0.16f, 1.2f, 0.5f), "white", 0f, 1f, 0.025f);
                    trim.Box(new Vector3(side * (outer + 0.01f), high - 0.6f, z * 1.75f), new Vector3(0.2f, 0.12f, 0.5f), style.Trim, 0f, 1f, 0.025f);
                }
            }

            // Over the way in and the way out, a keystone.
            foreach (int end in new[] { -1, 1 })
            {
                stone.Box(new Vector3(0f, 3.56f, end * (Half + 0.04f)), new Vector3(0.24f, 0.4f, 0.16f), "white", 0f, 1.4f, 0.025f);
                trim.Ball(new Vector3(0f, 3.58f, end * (Half + 0.13f)), new Vector3(0.12f, 0.12f, 0.07f), style.Trim, 0f, 12);
            }
            trim.Finish();
        }

        /// <summary>Scenery from behind: what the outside of a hall is, for whoever gets there. Boards, studs and a rail, facing -Z.</summary>
        private static void Flats(Shape shape, Vector3 foot, Vector3 angles, float width, float height)
        {
            shape.At(foot, angles);
            Upright(shape, -width * 0.5f, width * 0.5f, 0f, height, 0f, "wood");
            int studs = Mathf.Max(2, Mathf.RoundToInt(width / 1.3f) + 1);
            for (int i = 0; i < studs; i++)
            {
                float x = Mathf.Lerp(-width * 0.5f + 0.06f, width * 0.5f - 0.06f, i / (studs - 1f));
                shape.Box(new Vector3(x, height * 0.5f, -0.05f), new Vector3(0.1f, height, 0.1f), "wood-dark");
            }
            shape.Box(new Vector3(0f, height - 0.05f, -0.06f), new Vector3(width, 0.1f, 0.12f), "wood-dark");
            shape.Box(new Vector3(0f, height * 0.5f, -0.06f), new Vector3(width, 0.1f, 0.12f), "wood-dark");
            shape.Home();
        }

        private const int VaultSteps = 16;

        /// <summary>The vault over a length of hall: plaster underneath, boards on top, a rib at each end.</summary>
        private static void Vault(Shape plaster, Shape trim, float half, float from, float to, string rib, bool ribs = true)
        {
            if (!plaster.Smoothing)
            {
                plaster.Smooth(() => trim.Smooth(() => Vault(plaster, trim, half, from, to, rib, ribs)));
                return;
            }
            const int steps = VaultSteps;
            Vector3 At(int i, float z, float out_ = 0f)
            {
                float a = Mathf.PI * i / steps;
                return new Vector3(-(half + out_) * Mathf.Cos(a), WallHigh + (VaultHigh - WallHigh + out_) * Mathf.Sin(a), z);
            }
            for (int i = 0; i < steps; i++)
            {
                var middle = new Vector3(0f, WallHigh, (from + to) * 0.5f);
                Vector3 beyond = middle + (At(i, 0f) + At(i + 1, 0f) - new Vector3(0f, WallHigh * 2f)) * 2f;
                plaster.Face(new[] { At(i, from), At(i + 1, from), At(i + 1, to), At(i, to) }, beyond, "white");
                trim.Face(new[] { At(i, from, 0.12f), At(i + 1, from, 0.12f), At(i + 1, to, 0.12f), At(i, to, 0.12f) }, middle, "wood");
                if (!ribs) continue;
                foreach ((float a, float b) in new[] { (from, from + 0.18f), (to - 0.18f, to) })
                {
                    trim.Face(new[] { At(i, a, -0.12f), At(i + 1, a, -0.12f), At(i + 1, b, -0.12f), At(i, b, -0.12f) }, beyond, rib);
                    foreach (float z in new[] { a, b })
                        trim.Face(new[] { At(i, z, -0.12f), At(i + 1, z, -0.12f), At(i + 1, z), At(i, z) }, new Vector3(0f, WallHigh, (a + b) * 0.5f), rib);
                }
            }
        }

        /// <summary>A length of hall: a window or a niche each side, chosen by which tile it is on, and the mains along the top of one wall.</summary>
        private static void HallPiece(WorldKit kit, GameObject piece, Style style)
        {
            var batch = new Batch();
            FloorStrip(kit, batch, style, HallWide, -Half, Half, 0.4f, true);
            Shape wall = batch[Indoors(kit, style, style.Wall)], trim = batch["prop"];
            foreach (int side in new[] { -1, 1 })
            {
                var turn = new Vector3(0f, side * 90f, 0f);
                var at = new Vector3(side * HallWide, 0f, 0f);
                wall.At(at, turn);
                ArchedWall(wall, 8f, WallHigh, 0f, 1.5f, 0.75f, 1.75f, 0.95f, 0.45f, false);
                wall.Home();
                trim.At(at, turn);
                Moulding(trim, 0f, 1.5f, 0.75f, 1.75f, 0.95f, 0.14f, 0.05f, style.Trim);
                Sill(trim, 0f, 1.75f, 0.77f, style.Trim);
                Level(trim, -4f, 4f, 0f, 0f, SkirtLine, style.Trim);
                foreach (int half in new[] { -1, 1 }) Panel(trim, half * 3f - 0.62f, half * 3f + 0.62f, 0.5f, 2.02f, 0f, style.Trim);
                trim.Box(new Vector3(0f, WallHigh - 0.06f, -0.07f), new Vector3(8f, 0.12f, 0.14f), style.Trim);
                trim.Box(new Vector3(0f, WallHigh + 0.02f, -0.11f), new Vector3(8f, 0.03f, 0.05f), style.Glow, 1f);
                foreach (float x in new[] { -3f, 3f })
                {
                    trim.Box(new Vector3(x, 1.68f, -0.02f), new Vector3(0.13f, 0.36f, 0.04f), style.Trim, 0f, 1f, 0.012f);
                    trim.Tube(new[] { new Vector3(x, 1.56f, -0.03f), new Vector3(x, 1.52f, -0.1f), new Vector3(x, 1.55f, -0.155f), new Vector3(x, 1.62f, -0.165f) }, 0.014f, style.Trim);
                    trim.Lathe(new Vector3(x, 1.61f, -0.165f), Profile((0.02f, 0f), (0.06f, 0.02f), (0.065f, 0.035f), (0f, 0.035f)), style.Trim, 0f, 16);
                    trim.Lathe(new Vector3(x, 1.645f, -0.165f), Profile((0.05f, 0f), (0.07f, 0.05f), (0.072f, 0.1f), (0.06f, 0.16f), (0.075f, 0.21f), (0f, 0.2f)), style.Glow, 1f, 16);
                }
                trim.Home();
                Flats(trim, new Vector3(side * (HallWide + 0.5f), 0f, 0f), new Vector3(0f, -side * 90f, 0f), 8f, WallHigh);
                Solid(kit, piece, side < 0 ? "Wall West" : "Wall East", new Vector3(side * (HallWide + 0.25f), WallHigh * 0.5f, 0f), new Vector3(0.5f, WallHigh, 8f));

                // What is in the arch: the sky, or a niche with something in it.
                GameObject pick = kit.Node(piece, side < 0 ? "Pick West" : "Pick East", at, turn);
                var sky = new Batch();
                Upright(sky["sky-pane"], -1.52f, 1.52f, 0.73f, 2.72f, 0.3f);
                foreach (float x in new[] { -0.5f, 0.5f }) sky["prop"].Box(new Vector3(x, 1.72f, 0.26f), new Vector3(0.05f, 2f, 0.05f), style.Trim);
                sky["prop"].Box(new Vector3(0f, 1.75f, 0.26f), new Vector3(3f, 0.05f, 0.05f), style.Trim);
                // As many windows as niches: halls look out as often as they look in.
                for (int i = 0; i < style.Things.Length; i++) sky.Draw(kit, kit.Node(pick, "Window " + i), "hall-window-" + style.Name);
                for (int i = 0; i < style.Things.Length; i++) Niche(kit, kit.Node(pick, "Niche " + i), style, style.Things[i], i);
            }

            // The mains: along the west wall, and over the arch behind its moulding.
            const float pipes = 2.3f, over = 3.08f;
            float near = -HallWide + 0.23f;
            var mains = new KitShape();
            RunMains(mains, style, new[] { new Vector3(near, pipes, -Half), new Vector3(near, pipes, -2.3f), new Vector3(near, over, -1.75f), new Vector3(near, over, 1.75f), new Vector3(near, pipes, 2.3f), new Vector3(near, pipes, Half) },
                Vector3.up, 0.13f, 0, 2, 4);
            DrawKit(kit, piece, "Mains", mains, "hall-" + style.Name);

            Vault(batch[Indoors(kit, style, style.Vault, 2.2f)], trim, HallWide, -Half, Half, style.Trim);
            // A lamp on a chain.
            var lamp = new Vector3(0f, 3.4f, 0f);
            for (int i = 0; i < 11; i++)
            {
                // Links, turned a quarter each time.
                trim.At(lamp + Vector3.up * (0.56f + i * 0.055f), new Vector3(0f, i % 2 * 90f, 0f));
                trim.Tube(Enumerable.Range(0, 8).Select(k => k * Mathf.PI / 4f).Select(k => new Vector3(Mathf.Sin(k) * 0.017f, Mathf.Cos(k) * 0.034f, 0f)).ToArray(), 0.0055f, style.Trim, 0f, true, 5);
            }
            trim.Home();
            trim.Lathe(lamp, Profile((0.012f, -0.06f), Torus(V(0.02f, -0.05f), V(0.03f, 0f), 1f, 4), (0.12f, 0.02f), (0.13f, 0.04f), (0f, 0.04f)), style.Trim, 0f, 24);
            trim.Lathe(lamp, Profile((0.11f, 0.04f), (0.18f, 0.12f), (0.21f, 0.24f), (0.2f, 0.34f), (0f, 0.35f)), style.Glow, 1f, 24);
            trim.Lathe(lamp, Profile((0.2f, 0.335f), (0.25f, 0.335f), (0.25f, 0.36f), Cyma(V(0.25f, 0.36f), V(0.06f, 0.47f), true, 5), (0.03f, 0.5f), Torus(V(0.03f, 0.5f), V(0f, 0.55f), 1f, 4)), style.Trim, 0f, 24);
            for (int i = 0; i < 6; i++)
            {
                Vector3 way = Round(i / 6f);
                trim.Tube(new[] { way * 0.125f + Vector3.up * 0.035f, way * 0.192f + Vector3.up * 0.12f, way * 0.222f + Vector3.up * 0.24f, way * 0.212f + Vector3.up * 0.34f }.Select(p => p + lamp).ToArray(), 0.007f, style.Trim, 0f, false, 5);
            }
            batch.Draw(kit, piece, "hall-" + style.Name);
            Solid(kit, piece, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(HallWide * 2f + 1f, 0.5f, 8f));
        }

        /// <summary>A niche's back wall and what stands in it, in the arch's own frame: -Z looks into the hall, the sill is 0.75 m up.</summary>
        private static void Niche(WorldKit kit, GameObject niche, Style style, string thing, int index)
        {
            var batch = new Batch();
            Upright(batch[Indoors(kit, style, style.Border)], -1.52f, 1.52f, 0.73f, 2.72f, 0.44f);
            Shape shape = batch["prop"];
            // A light at the foot of the back wall, thrown up it.
            shape.Box(new Vector3(0f, 0.86f, 0.4f), new Vector3(2.6f, 0.04f, 0.04f), style.Glow, 1f);
            var foot = new Vector3(0f, 0.75f, 0.2f);
            switch (thing)
            {
                case "books":
                    string[] covers = { "violet", "blue", "cohost-cherry", "teal", "brass", "ink", "lilac-2", "leaf", "orange" };
                    for (int shelf = 0; shelf < 3; shelf++)
                    {
                        float y = 0.75f + shelf * 0.58f, reach = shelf == 2 ? 0.9f : 1.42f;
                        shape.Box(new Vector3(0f, y + 0.56f, 0.24f), new Vector3(shelf == 2 ? 2.3f : 3f, 0.04f, 0.34f), style.Trim);
                        float x = -reach;
                        for (uint book = 0; x < reach; book++)
                        {
                            uint seed = (uint)(shelf + index * 7);
                            float wide = 0.04f + 0.06f * Shape.Hash(book, seed), tall = 0.3f + 0.2f * Shape.Hash(book, seed + 90u);
                            if (Shape.Hash(book, seed + 40u) > 0.12f)
                                shape.Box(new Vector3(x + wide * 0.5f, y + tall * 0.5f + 0.005f, 0.26f), new Vector3(wide * 0.94f, tall, 0.24f), covers[(int)(Shape.Hash(book, seed + 70u) * covers.Length)]);
                            x += wide;
                        }
                    }
                    break;
                case "cone":
                    shape.Prism(16, foot, 0.5f, 0.5f, 0.08f, style.Trim);
                    Vector3 tip = foot + Vector3.up * 0.1f;
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6f, b = (i + 1) * Mathf.PI / 6f;
                        Vector3 p = foot + new Vector3(Mathf.Sin(a) * 0.4f, 1.5f, Mathf.Cos(a) * 0.2f), q = foot + new Vector3(Mathf.Sin(b) * 0.4f, 1.5f, Mathf.Cos(b) * 0.2f);
                        Strut(shape, p, tip, 0.02f, "glow-cyan");
                        Strut(shape, p, q, 0.02f, "glow-cyan");
                        Strut(shape, Vector3.Lerp(p, tip, 0.5f), Vector3.Lerp(q, tip, 0.5f), 0.015f, "glow-lavender");
                    }
                    break;
                case "valve":
                    foreach (float x in new[] { -0.75f, 0f, 0.75f }) Valve(shape, new Vector3(x, 1.43f, 0.28f), x == 0f ? "orange" : "grey-mid");
                    break;
                case "urn":
                    // A krater: foot, a full belly, a waisted neck with a rolled lip, two handles.
                    shape.Lathe(foot, Profile((0.18f, 0f), (0.18f, 0.03f), Cyma(V(0.18f, 0.03f), V(0.06f, 0.09f), true, 4), (0.06f, 0.1f)), style.Trim, 0f, 24);
                    shape.Finish(Shape.Painted);
                    shape.Lathe(foot + Vector3.up * 0.1f, Profile((0.06f, 0f), (0.16f, 0.06f), (0.25f, 0.16f), (0.29f, 0.27f), (0.29f, 0.36f), (0.24f, 0.46f), (0.17f, 0.52f), (0.15f, 0.58f), (0.17f, 0.64f)), "teal", 0f, 28);
                    shape.Finish();
                    shape.Lathe(foot + Vector3.up * 0.43f, Profile((0.288f, 0f), Torus(V(0.29f, 0f), V(0.29f, 0.025f), 1f, 4)), style.Trim, 0f, 28);
                    shape.Lathe(foot + Vector3.up * 0.73f, Profile((0.16f, 0f), Cyma(V(0.17f, 0f), V(0.23f, 0.05f), false, 3), Torus(V(0.23f, 0.05f), V(0.22f, 0.075f), 1f, 4), (0.17f, 0.06f), (0.15f, 0f)), style.Trim, 0f, 24);
                    shape.Lathe(foot + Vector3.up * 0.74f, Profile((0.165f, 0f), (0f, 0.02f)), "bark", 0f, 18);
                    foreach (int side in new[] { -1, 1 })
                        shape.Tube(Enumerable.Range(0, 9).Select(i => Mathf.PI * i / 8f).Select(a => foot + new Vector3(side * (0.19f + 0.14f * Mathf.Sin(a)), 0.58f + 0.11f * Mathf.Cos(a), 0f)).ToArray(), 0.014f, style.Trim, 0f, false, 8);
                    Leaves(shape, foot + Vector3.up * 0.8f, 0.3f);
                    break;
            }
            batch.Draw(kit, niche, "niche-" + style.Name + "-" + thing + (thing == "books" ? index.ToString() : ""));
            if (thing == "bunny") kit.Drawn(niche, "Bunny", WorldProps.Get("stanford-bunny"), kit.Mat(kit.Surface("marble", null, 0.35f)), foot + Vector3.up * 0.02f, new Vector3(0f, 150f, 0f), Vector3.one * 0.75f);
            if (thing == "icosahedron") kit.Drawn(niche, "Icosahedron", Icosahedron(), kit.PropMaterial(), foot + Vector3.up * 0.75f, new Vector3(15f, 30f, 0f), Vector3.one * 0.25f);
            if (thing == "crate" || thing == "barrel") kit.Prop(niche, "Thing", thing, foot, new Vector3(0f, 20f + index * 40f, 0f), 0.75f);
        }

        /// <summary>A handful of long leaves from a point, leaning out no further than <paramref name="flat"/> of it towards the viewer. Leaves; never flowers.</summary>
        private static void Leaves(Shape shape, Vector3 root, float flat, float size = 1f)
        {
            for (uint i = 0; i < 9; i++)
            {
                float a = i * 0.7f, lean = 0.25f + 0.4f * Shape.Hash(i, 5u);
                Vector3 tip = root + new Vector3(Mathf.Sin(a) * lean, 0.55f + 0.35f * Shape.Hash(i, 9u), Mathf.Cos(a) * lean * flat) * size;
                Vector3 side = Vector3.Cross(tip - root, Vector3.forward).normalized * 0.07f * size, middle = Vector3.Lerp(root, tip, 0.55f);
                shape.Face(new[] { root, middle + side, tip, middle - side }, middle + Vector3.forward, "leaf", 0f, true);
            }
        }

        /// <summary>A length of pipe standing up with a handwheel on it, its wheel towards -Z.</summary>
        private static void Valve(Shape shape, Vector3 at, string pipe)
        {
            Pipe(shape, at + Vector3.down * 0.68f, at + Vector3.up * 1.07f, 0.09f, pipe);
            shape.Prism(8, at + Vector3.down * 0.08f, 0.15f, 0.15f, 0.16f, "grey-dark");
            Vector3 hub = at + Vector3.back * 0.2f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f, b = (i + 1) * Mathf.PI / 3f;
                Vector3 p = hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.2f, q = hub + new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * 0.2f;
                Strut(shape, p, q, 0.035f, "glow-red", 0.2f);
                if (i % 2 == 0) Strut(shape, hub, p, 0.025f, "glow-red", 0.2f);
            }
            Strut(shape, at, hub, 0.04f, "grey-dark", 0f);
        }

        /// <summary>A corner: a square room between two short vaults, open to its south and its east.</summary>
        private static void CornerPiece(WorldKit kit, GameObject piece, Style style)
        {
            var batch = new Batch();
            const float w = HallWide, top = VaultHigh + 0.1f;
            Shape floor = batch[Indoors(kit, style, style.Floor)], wall = batch[Indoors(kit, style, style.Wall)], plaster = batch[Indoors(kit, style, style.Vault, 2.2f)], trim = batch["prop"], sky = batch["sky-pane"];
            // Floor: a square of the border's stone turned on its point, set in the floor's.
            Vector3[] point = { new Vector3(0f, 0f, w * 0.7f), new Vector3(w * 0.7f, 0f, 0f), new Vector3(0f, 0f, -w * 0.7f), new Vector3(-w * 0.7f, 0f, 0f) };
            batch[Indoors(kit, style, style.Border)].Face(point, Vector3.down, "white");
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = point[i], b = point[(i + 1) % 4], ca = a.normalized * w, cb = b.normalized * w, corner = ca + cb;
                floor.Face(new[] { a, ca, corner }, Vector3.down, "white");
                floor.Face(new[] { b, corner, cb }, Vector3.down, "white");
                floor.Face(new[] { a, corner, b }, Vector3.down, "white");
            }
            Level(floor, -w, w, -Half, -w, 0f);
            Level(floor, w, Half, -w, w, 0f);

            // The two whole walls, west and north, each with a window onto the sky.
            foreach (bool north in new[] { false, true })
            {
                Vector3 at = north ? new Vector3(0f, 0f, w) : new Vector3(-w, 0f, 0f);
                Vector3 turn = north ? Vector3.zero : new Vector3(0f, -90f, 0f);
                wall.At(at, turn);
                ArchedWall(wall, w * 2f, top, 0f, 1.3f, 0.6f, 2.1f, 1.3f, 0.45f, false);
                wall.Home();
                trim.At(at, turn);
                Moulding(trim, 0f, 1.3f, 0.6f, 2.1f, 1.3f, 0.16f, 0.06f, style.Trim);
                Sill(trim, 0f, 1.58f, 0.62f, style.Trim);
                Level(trim, -w, w, 0f, 0f, SkirtLine, style.Trim);
                Level(trim, -w, w, top - 0.24f, 0f, RailLine, style.Trim);
                trim.Home();
                sky.At(at, turn);
                Upright(sky, -1.32f, 1.32f, 0.58f, 3.42f, 0.3f);
                sky.Home();
                Flats(trim, at * 1.2f, north ? new Vector3(0f, 180f, 0f) : new Vector3(0f, 90f, 0f), w * 2f, top);
                Solid(kit, piece, north ? "Wall North" : "Wall West", at * 1.1f + Vector3.up * top * 0.5f, north ? new Vector3(w * 2f + 1f, top, 0.55f) : new Vector3(0.55f, top, w * 2f + 1f));
            }

            // The two short arms, and over each, where it meets the square, the wall above its arch.
            // In an arm's own frame it runs out along +Z from the square's edge.
            foreach (Vector3 turn in new[] { new Vector3(0f, 90f, 0f), new Vector3(0f, 180f, 0f) })
            {
                foreach (Shape shape in new[] { wall, trim, plaster }) shape.At(Vector3.zero, turn);
                Vault(plaster, trim, w, w, Half, style.Trim, false);
                foreach (int side in new[] { -1, 1 })
                {
                    wall.Face(new[] { new Vector3(side * w, 0f, w), new Vector3(side * w, WallHigh, w), new Vector3(side * w, WallHigh, Half), new Vector3(side * w, 0f, Half) }, new Vector3(side * 9f, 1f, 3f), "white");
                }
                Level(trim, -w, w, top - 0.24f, w, RailLine, style.Trim);
                const int steps = VaultSteps;
                for (int i = 0; i < steps; i++)
                {
                    float a = Mathf.PI * i / steps, b = Mathf.PI * (i + 1) / steps;
                    var p = new Vector3(-w * Mathf.Cos(a), WallHigh + (VaultHigh - WallHigh) * Mathf.Sin(a), w);
                    var q = new Vector3(-w * Mathf.Cos(b), WallHigh + (VaultHigh - WallHigh) * Mathf.Sin(b), w);
                    wall.Face(new[] { p, new Vector3(p.x, top, w), new Vector3(q.x, top, w), q }, new Vector3(0f, 4f, 9f), "white");
                }
                foreach (int side in new[] { -1, 1 })
                {
                    trim.At(Quaternion.Euler(turn) * new Vector3(side * w, 0f, 0f), turn + new Vector3(0f, side * 90f, 0f));
                    Level(trim, side < 0 ? w : -Half, side < 0 ? Half : -w, 0f, 0f, SkirtLine, style.Trim);
                    Level(trim, side < 0 ? w : -Half, side < 0 ? Half : -w, WallHigh - 0.11f, 0f, RailLine, style.Trim);
                }
                foreach (Shape shape in new[] { wall, trim, plaster }) shape.Home();
            }
            Solid(kit, piece, "Arm South West", new Vector3(-w - 0.25f, top * 0.5f, -(w + Half) * 0.5f), new Vector3(0.5f, top, Half - w));
            Solid(kit, piece, "Arm South East", new Vector3((w + Half) * 0.5f, top * 0.5f, -(w + Half) * 0.5f), new Vector3(Half - w, top, Half - w));
            Solid(kit, piece, "Arm East North", new Vector3((w + Half) * 0.5f, top * 0.5f, w + 0.25f), new Vector3(Half - w, top, 0.5f));

            Level(plaster, -w, w, -w, w, top, true);
            Level(trim, -w, w, -w, w, top + 0.12f, false, "wood");
            // In the middle of the ceiling, a ring of light with the sky in it.
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16f, b = (i + 1) * Mathf.PI / 16f;
                Vector3 da = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), db = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)), up = Vector3.up * (top - 0.05f);
                sky.Face(new[] { up, up + da * 1.1f, up + db * 1.1f }, up + Vector3.up, "white");
                trim.Face(new[] { up + da * 1.1f, up + db * 1.1f, up + db * 1.3f, up + da * 1.3f }, up + Vector3.up, style.Glow, 1f);
                trim.Face(new[] { up + da * 1.3f, up + db * 1.3f, up + db * 1.3f + Vector3.up * 0.05f, up + da * 1.3f + Vector3.up * 0.05f }, up, style.Trim);
            }

            // The mains turn the corner along the outside walls, over the windows.
            const float pipes = 2.3f, over = 4f, near = w - 0.14f;
            var mains = new KitShape();
            RunMains(mains, style, new[] { new Vector3(-near, pipes, -Half), new Vector3(-near, pipes, -2.3f), new Vector3(-near, over, -1.7f), new Vector3(-near, over, near), new Vector3(1.7f, over, near),
                new Vector3(2.3f, pipes, near), new Vector3(Half, pipes, near) }, Vector3.up, 0.13f, 0, 2, 3, 5);
            DrawKit(kit, piece, "Mains", mains, "corner-" + style.Name);
            batch.Draw(kit, piece, "corner-" + style.Name);
            Solid(kit, piece, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(8f, 0.5f, 8f));
        }

        // ---- behind it all ----

        /// <summary>
        /// What is there for whoever gets out of bounds: the halls are scenery, seen from behind,
        /// and somebody has been watching all along.
        /// </summary>
        private static GameObject Backstage(WorldKit kit, GameObject world, Islands islands)
        {
            GameObject stage = kit.Node(world, "Backstage");
            kit.Drawn(stage, "Watcher", WorldProps.Get("stanford-bunny"), kit.Mat(kit.Surface("marble")), new Vector3(0f, -120f, 330f), new Vector3(0f, 180f, 0f), Vector3.one * 220f);
            stage.SetActive(false);
            return stage;
        }
    }
}

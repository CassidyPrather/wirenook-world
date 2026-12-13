using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>The site's smaller pages: the games, the guestbook and the licences; and the sofa.</summary>
    public static partial class WorldBuild
    {
        /// <summary>A shape drawn where it is wanted, with a shadow.</summary>
        private static GameObject Stands(WorldKit kit, GameObject parent, string name, Shape shape, string mesh, Vector3 at = default, Vector3 angles = default)
        {
            GameObject drawn = kit.Drawn(parent, name, shape.Save(mesh), kit.PropMaterial(), at, angles);
            drawn.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            return drawn;
        }

        /// <summary>A round bar lying along X, or along Z if <paramref name="deep"/>, its ends eased.</summary>
        private static void Roll(Shape shape, Vector3 middle, float length, float radius, string colour, bool deep)
        {
            shape.At(middle, deep ? new Vector3(90f, 0f, 0f) : new Vector3(0f, 0f, 90f));
            shape.Prism(12, Vector3.down * (length * 0.5f), radius * 0.86f, radius, 0.04f, colour);
            shape.Prism(12, Vector3.down * (length * 0.5f - 0.04f), radius, radius, length - 0.08f, colour);
            shape.Prism(12, Vector3.up * (length * 0.5f - 0.04f), radius, radius * 0.86f, 0.04f, colour);
            shape.Home();
        }

        /// <summary>
        /// A seat for two, facing -Z: turned feet, a sprung rail, rolled arms and back, and loose
        /// cushions with piping along their seams. The cloth is a real one (teddy), shaded where it is tucked in.
        /// </summary>
        private static void Upholstery(WorldKit kit, Batch batch, bool fine)
        {
            Shape body = batch[kit.Surface("teddy", "blue")], soft = batch[kit.Surface("teddy", "panel-strong")], made = batch["prop"];
            int cloth = fine ? 9 : 4;
            made.Finish(Shape.Painted);

            // The arm's outline: a straight side that rolls over outwards at the top.
            var roll = new List<Vector2> { new Vector2(0.05f, 0.13f), new Vector2(0.2f, 0.13f), new Vector2(0.208f, 0.28f), new Vector2(0.206f, 0.42f) };
            int turn = fine ? 13 : 6;
            for (int i = 0; i <= turn; i++)
            {
                float a = Mathf.Lerp(-28f, 208f, i / (float)turn) * Mathf.Deg2Rad;
                roll.Add(new Vector2(0.13f + 0.122f * Mathf.Cos(a), 0.552f + 0.122f * Mathf.Sin(a)));
            }
            roll.Add(new Vector2(0.044f, 0.42f));
            roll.Add(new Vector2(0.045f, 0.28f));
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                    made.Lathe(new Vector3(side * 0.99f, 0f, z * 0.31f), Profile((0.018f, 0f), (0.024f, 0.012f), Cyma(V(0.024f, 0.012f), V(0.036f, 0.075f), false, 3), Torus(V(0.036f, 0.078f), V(0.034f, 0.1f), 1f, 3), (0.044f, 0.105f), (0.046f, 0.15f)), "brass", 0f, fine ? 12 : 6);
                foreach (Shape shape in new[] { body, made }) shape.At(new Vector3(side * 0.89f, 0f, 0f), default, new Vector3(side, 1f, 1f));
                body.Loaf(roll.ToArray(), new Vector2(0.126f, 0.46f), -0.425f, 0.405f, 0.028f, 0.014f, "white", fine ? 4 : 2, fine ? 5 : 2);
                if (fine)
                {
                    // Piping round the arm's face, and a button in the middle of the roll.
                    made.Tube(roll.Select(p => new Vector3(p.x, p.y, -0.418f)).ToArray(), 0.0075f, "ice", 0f, true, 6);
                    made.At(new Vector3(side * 0.89f, 0f, 0f) + new Vector3(side * 0.13f, 0.552f, -0.43f), new Vector3(-90f, 0f, 0f));
                    made.Lathe(Vector3.zero, Profile((0.022f, 0f), Torus(V(0.022f, 0f), V(0f, 0.01f), 0.4f, 4)), "ice", 0f, 12);
                }
                foreach (Shape shape in new[] { body, made }) shape.Home();
            }

            // The back, leaning, with a roll along its top: the same kind of outline lying the other way.
            var back = new List<Vector2> { new Vector2(-0.415f, 0.13f), new Vector2(-0.2f, 0.13f), new Vector2(-0.225f, 0.45f), new Vector2(-0.262f, 0.72f) };
            for (int i = 0; i <= turn; i++)
            {
                float a = Mathf.Lerp(-20f, 205f, i / (float)turn) * Mathf.Deg2Rad;
                back.Add(new Vector2(-0.35f + 0.098f * Mathf.Cos(a), 0.83f + 0.098f * Mathf.Sin(a)));
            }
            back.Add(new Vector2(-0.43f, 0.72f));
            back.Add(new Vector2(-0.42f, 0.45f));
            body.At(Vector3.zero, new Vector3(0f, 90f, 0f));
            body.Loaf(back.ToArray(), new Vector2(-0.32f, 0.55f), -1.03f, 1.03f, 0.03f, 0.014f, "white", fine ? 4 : 2, fine ? 9 : 2);
            body.Home();
            body.Cushion(new Vector3(0f, 0.215f, -0.02f), new Vector3(1.88f, 0.17f, 0.79f), 0.03f, new Vector3(0f, 0f, 0.012f), "white", cloth);

            foreach (int x in new[] { -1, 1 })
            {
                Vector3 seat = new Vector3(x * 0.4665f, 0.385f, -0.095f), seatSize = new Vector3(0.925f, 0.17f, 0.68f), seatSwell = new Vector3(0.002f, 0.032f, 0.02f);
                soft.Cushion(seat, seatSize, 0.045f, seatSwell, "white", cloth);
                Vector3 rest = new Vector3(0f, 0f, 0f), restSize = new Vector3(0.9f, 0.42f, 0.15f), restSwell = new Vector3(0.014f, 0.022f, 0.055f);
                foreach (Shape shape in new[] { soft, made }) shape.At(new Vector3(x * 0.4665f, 0.695f, 0.115f), new Vector3(11f, x * 1.5f, x * -1.2f));
                soft.Cushion(rest, restSize, 0.07f, restSwell, "white", cloth);
                if (fine) made.Tube(Shape.Seam(rest, restSize, 0.07f, restSwell, 2, 0f), 0.0125f, "blue", 0f, true, 6);
                foreach (Shape shape in new[] { soft, made }) shape.Home();
                if (!fine) continue;
                foreach (float level in new[] { -0.82f, 0.82f }) made.Tube(Shape.Seam(seat, seatSize, 0.045f, seatSwell, 1, level), 0.0125f, "blue", 0f, true, 6);
            }
            made.Finish();
            body.Shade(0.3f, 0.8f, true, soft);
            soft.Shade(0.3f, 0.7f, true, body);
        }

        /// <summary>The two sofas every other is: close to, and from across a room. Built on first asking in a run.</summary>
        private static Batch[] _sofas = new Batch[2];

        private static void Sofa(WorldKit kit, GameObject parent, string name, Vector3 at, Vector3 angles)
        {
            GameObject sofa = kit.Node(parent, name, at, angles);
            kit.Levels(sofa, 0.16f, level =>
            {
                if (_sofas[level] == null) Upholstery(kit, _sofas[level] = new Batch(), level == 0);
                return _sofas[level].Draw(kit, kit.Node(sofa, level == 0 ? "Drawn" : "Far"), level == 0 ? "sofa" : "sofa-far", true);
            });
            Solid(kit, sofa, "Seat", new Vector3(0f, 0.245f, -0.02f), new Vector3(2.26f, 0.49f, 0.8f));
            Solid(kit, sofa, "Back", new Vector3(0f, 0.65f, 0.34f), new Vector3(2.06f, 0.55f, 0.18f));
            for (int side = 0; side < 2; side++)
                Sit(kit, sofa, "Place " + side, new Vector3(side == 0 ? -0.5f : 0.5f, 0.5f, -0.05f), new Vector3(0f, 180f, 0f));
        }

        // ---- the licences ----

        [Serializable]
        private class CreditsSpec
        {
            public string[] packages, avatars;
        }

        /// <summary>
        /// /licenses/: who made what the world, the packages and the avatars are made of, and the
        /// copyleft standing in the middle. The world's list is this repository's CREDITS.md; the
        /// other two are Spec/credits.json (scripts/site-credits.py).
        /// </summary>
        private static void Licenses(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "checker"));
            List<string> world = Credits("CREDITS.md");
            // The rest is the world's own, under the repository's licence (CREDITS.md's first line).
            world.Insert(0, "Source: " + ReadWorld().source + " (AGPL-3.0-or-later)");
            CreditsBoard(kit, page, "World", new Vector3(0f, 0f, 6.3f), world, true);
            CreditsSpec others = JsonUtility.FromJson<CreditsSpec>(System.IO.File.ReadAllText(WorldArt.Root + "/Spec/credits.json"));
            CreditsBoard(kit, page, "Packages", new Vector3(-7.6f, 0f, 4.4f), others.packages.ToList(), false, new Vector3(0f, -42f, 0f));
            CreditsBoard(kit, page, "Avatars", new Vector3(7.6f, 0f, 4.4f), others.avatars.ToList(), false, new Vector3(0f, 42f, 0f));

            // The C turned round: a ring, and most of a smaller one with its gap to the left.
            GameObject sign = kit.Node(page, "Copyleft", new Vector3(0f, 0f, 0.4f));
            var made = new Shape();
            made.Prism(8, Vector3.zero, 0.9f, 0.86f, 0.16f, "night-1", 0f, 22.5f);
            made.Prism(8, Vector3.up * 0.16f, 0.62f, 0.5f, 0.3f, "brass", 0f, 22.5f);
            Stands(kit, sign, "Plinth", made, "copyleft-plinth");
            var letter = new Shape();
            Arc(letter, 0.95f, 0.16f, 0.2f, 0f, 360f, 40, "brass");
            Arc(letter, 0.46f, 0.18f, 0.2f, -138f, 138f, 26, "brass");
            GameObject turning = Stands(kit, sign, "Letter", letter, "copyleft-letter", new Vector3(0f, 1.62f, 0f));
            var spin = kit.Udon<Spin>(turning);
            spin.degrees = new Vector3(0f, 14f, 0f);
            kit.Done(spin);
            Solid(kit, sign, "Wall", new Vector3(0f, 0.3f, 0f), new Vector3(1.6f, 0.6f, 1.6f));
        }

        /// <summary>Part of a flat ring standing up in X and Y, square in section, from one bearing (0: +X) round to another.</summary>
        private static void Arc(Shape shape, float radius, float thick, float deep, float from, float to, int steps, string colour)
        {
            Vector3 P(float angle, float r, float z) => new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, z);
            float outer = radius + thick * 0.5f, inner = radius - thick * 0.5f, d = deep * 0.5f;
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1f) / steps) * Mathf.Deg2Rad;
                Vector3 inside = P((a + b) * 0.5f, radius, 0f);
                foreach (float z in new[] { -d, d }) shape.Face(new[] { P(a, inner, z), P(a, outer, z), P(b, outer, z), P(b, inner, z) }, inside, colour);
                foreach (float r in new[] { outer, inner }) shape.Face(new[] { P(a, r, -d), P(b, r, -d), P(b, r, d), P(a, r, d) }, inside, colour);
                if (to - from > 359f) continue;
                if (i == 0) shape.Face(new[] { P(a, inner, -d), P(a, outer, -d), P(a, outer, d), P(a, inner, d) }, inside, colour);
                if (i == steps - 1) shape.Face(new[] { P(b, inner, -d), P(b, outer, -d), P(b, outer, d), P(b, inner, d) }, inside, colour);
            }
        }

        // ---- the games ----

        /// <summary>/games/: the games the page lists, each a cabinet with its picture and its line from there.</summary>
        private static void Games(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "carpet", "violet"), Floor(kit, "terrazzo-night"));
            SiteGame[] games = ReadSite().games;
            string[] bodies = { "orange", "night-2", "cyan", "ink", "banana", "blue" }, trims = { "banana", "magenta", "indigo", "glow-cyan", "orange", "pink" };
            for (int i = 0; i < games.Length; i++)
            {
                float bearing = (i - (games.Length - 1) * 0.5f) * Mathf.Min(22f, 130f / games.Length);
                Cabinet(kit, page, games[i], Round(bearing / 360f) * 6.4f + Vector3.back * 0.6f, bearing, bodies[i % bodies.Length], trims[i % trims.Length]);
            }

            // Lines of light let into the carpet, as arcades have.
            var lines = new Shape();
            string[] glows = { "glow-cyan", "glow-magenta", "glow-orange" };
            for (int line = 0; line < 3; line++)
                for (int i = 0; i < 48; i++)
                {
                    float a = i * 7.5f, r = 3.1f + line * 0.22f, zig = i % 2 == 0 ? 0f : 0.45f;
                    Vector3 from = Round(a / 360f) * (r + zig), to = Round((a + 7.5f) / 360f) * (r + 0.45f - zig);
                    Vector3 way = to - from;
                    lines.At((from + to) * 0.5f + Vector3.up * 0.015f, new Vector3(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f));
                    lines.Box(Vector3.zero, new Vector3(0.05f, 0.03f, way.magnitude), glows[line], 1f);
                }
            lines.Home();
            kit.Drawn(page, "Lines", lines.Save("games-lines"), kit.PropMaterial(), Vector3.zero);

            // Over the cabinets, a bent beam with the same three lights wound round it.
            var beam = new Shape();
            const int bays = 8;
            Vector3 Top(float i) => Round((-76f + i * 152f / bays) / 360f) * 7.2f + new Vector3(0f, 3.1f, -0.6f);
            for (int i = 0; i <= bays; i++)
            {
                if (i % 2 == 0) Pipe(beam, Vector3.Scale(Top(i), new Vector3(1f, 0f, 1f)), Top(i) + Vector3.up * 0.5f, 0.05f, "grey-dark");
                if (i == bays) break;
                Pipe(beam, Top(i), Top(i + 1f), 0.035f, "grey-dark", 0f, 6);
                Pipe(beam, Top(i) + Vector3.up * 0.45f, Top(i + 1f) + Vector3.up * 0.45f, 0.035f, "grey-dark", 0f, 6);
                for (int j = 0; j < 6; j++)
                {
                    Vector3 In(int k) => Vector3.Lerp(Top(i), Top(i + 1f), k / 6f) + Vector3.up * (k % 2 == 0 ? 0.04f : 0.41f);
                    Pipe(beam, In(j), In(j + 1), 0.018f, glows[(i * 6 + j) / 2 % 3], 1f, 6);
                }
            }
            Stands(kit, page, "Beam", beam, "games-beam");

            // A stick for somebody very large.
            GameObject stick = kit.Node(page, "Stick", Vector3.zero);
            var big = new Shape();
            big.Box(new Vector3(0f, 0.25f, 0f), new Vector3(3.4f, 0.5f, 2f), "night-2", 0f, 0.94f);
            big.Box(new Vector3(0f, 0.515f, 0f), new Vector3(3.05f, 0.03f, 1.74f), "night-0");
            big.Prism(20, new Vector3(-0.8f, 0.53f, 0f), 0.55f, 0.42f, 0.08f, "grey-dark");
            big.At(new Vector3(-0.8f, 0.55f, 0f), new Vector3(8f, 0f, 11f));
            big.Prism(14, Vector3.zero, 0.1f, 0.1f, 1.1f, "silver");
            big.Blob(Vector3.up * 1.3f, Vector3.one * 0.72f, "glow-red", 3u, 0f, 0.25f);
            big.Home();
            (float x, float z, string colour)[] buttons = { (0.35f, 0.35f, "glow-orange"), (0.95f, 0.45f, "glow-cyan"), (0.45f, -0.35f, "glow-magenta"), (1.05f, -0.25f, "glow-green") };
            foreach ((float x, float z, string colour) in buttons)
            {
                big.Prism(20, new Vector3(x, 0.53f, z), 0.25f, 0.25f, 0.05f, "grey-dark");
                big.Prism(20, new Vector3(x, 0.58f, z), 0.2f, 0.17f, 0.09f, colour, 0.8f);
            }
            Stands(kit, stick, "Drawn", big, "games-stick");
            Solid(kit, stick, "Base", new Vector3(0f, 0.26f, 0f), new Vector3(3.3f, 0.53f, 1.9f));

            Claw(kit, page, new Vector3(-9.8f, 0f, 3.4f), 285f);
            foreach (float x in new[] { -8.6f, -7.2f, 7.2f, 8.6f }) Stool(kit, page, "Stool " + x, new Vector3(x, 0f, -6.4f));
        }

        private static void Stool(WorldKit kit, GameObject page, string name, Vector3 at)
        {
            GameObject stool = kit.Node(page, name, at);
            var made = new Shape();
            made.Prism(16, Vector3.zero, 0.24f, 0.22f, 0.04f, "silver");
            made.Prism(10, Vector3.up * 0.04f, 0.04f, 0.04f, 0.46f, "silver");
            made.Prism(16, Vector3.up * 0.5f, 0.2f, 0.23f, 0.04f, "silver");
            made.Prism(16, Vector3.up * 0.54f, 0.23f, 0.2f, 0.07f, "magenta");
            Stands(kit, stool, "Drawn", made, "games-stool");
            Solid(kit, stool, "Seat Solid", new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, 0.6f, 0.4f));
            Sit(kit, stool, "Place", new Vector3(0f, 0.62f, 0f), new Vector3(0f, 180f, 0f));
        }

        private static void Cabinet(WorldKit kit, GameObject page, SiteGame game, Vector3 at, float bearing, string body, string trim)
        {
            GameObject cabinet = kit.Node(page, game.title, at, new Vector3(0f, bearing, 0f));
            var made = new Shape();
            const float half = 0.42f;
            made.Box(new Vector3(0f, 0.05f, 0.04f), new Vector3(half * 2f - 0.06f, 0.1f, 0.74f), "soot");
            made.Box(new Vector3(0f, 0.5f, 0f), new Vector3(half * 2f, 0.8f, 0.84f), body);
            made.Box(new Vector3(0f, 1.35f, 0.24f), new Vector3(half * 2f, 0.9f, 0.36f), "soot");
            made.Box(new Vector3(0f, 1.9f, 0.1f), new Vector3(half * 2f, 0.2f, 0.64f), body);
            foreach (int side in new[] { -1, 1 })
            {
                // The sides, proud of the rest, with stripes down them.
                float x = side * (half + 0.025f), outside = side * (half + 0.056f);
                made.Box(new Vector3(x, 0.52f, 0f), new Vector3(0.05f, 0.94f, 0.9f), body);
                made.Box(new Vector3(x, 1.35f, 0.16f), new Vector3(0.05f, 0.72f, 0.58f), body);
                made.Box(new Vector3(x, 1.87f, 0.08f), new Vector3(0.05f, 0.32f, 0.74f), body);
                made.Box(new Vector3(outside, 0.95f, 0.22f), new Vector3(0.012f, 1.7f, 0.1f), trim, 0.5f);
                made.Box(new Vector3(outside, 0.95f, 0.06f), new Vector3(0.012f, 1.1f, 0.05f), trim, 0.5f);
                made.Box(new Vector3(side * 0.12f, 0.3f, -0.432f), new Vector3(0.15f, 0.22f, 0.024f), "soot");
                made.Box(new Vector3(side * 0.12f, 0.34f, -0.45f), new Vector3(0.03f, 0.05f, 0.02f), "glow-red", 0.9f);
            }
            // The deck: a stick, and buttons.
            made.At(new Vector3(0f, 0.96f, -0.2f), new Vector3(-9f, 0f, 0f));
            made.Box(Vector3.zero, new Vector3(half * 2f - 0.01f, 0.07f, 0.48f), "night-0");
            made.Prism(10, new Vector3(-0.22f, 0.035f, -0.04f), 0.045f, 0.03f, 0.015f, "grey-dark");
            made.Prism(8, new Vector3(-0.22f, 0.05f, -0.04f), 0.01f, 0.01f, 0.07f, "silver");
            made.Blob(new Vector3(-0.22f, 0.135f, -0.04f), Vector3.one * 0.06f, trim, 1u, 0f, 0.4f);
            for (int i = 0; i < 6; i++)
                made.Prism(10, new Vector3(0.04f + i % 3 * 0.1f, 0.035f, (i < 3 ? 0.03f : -0.08f) + i % 3 * 0.015f), 0.034f, 0.028f, 0.022f, i % 2 == 0 ? trim : "glow-white", 0.6f);
            made.Home();
            made.Box(new Vector3(0f, 1.88f, -0.245f), new Vector3(half * 2f - 0.02f, 0.26f, 0.05f), trim, 0.9f);
            made.Box(new Vector3(0f, 1.88f, -0.28f), new Vector3(half * 2f - 0.08f, 0.2f, 0.03f), "ink");
            // The screen leans back in its surround.
            made.At(new Vector3(0f, 1.37f, 0.03f), new Vector3(12f, 0f, 0f));
            made.Box(Vector3.zero, new Vector3(half * 2f - 0.01f, 0.72f, 0.05f), "soot");
            made.Home();
            Stands(kit, cabinet, "Body", made, "cabinet-" + game.path);
            Solid(kit, cabinet, "Wall", new Vector3(0f, 1f, 0f), new Vector3(0.94f, 2f, 0.9f));

            string shot = "site/game-" + game.path;
            WorldArt.Composed(shot, 512);
            Material screen = kit.Pane("game-" + game.path, Color.white, shot, (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true, 0f, false, null, null, WorldKit.LiftPicture);
            GameObject picture = kit.Card(cabinet, "Screen", screen, new Vector3(0f, 1.376f, 0.002f), new Vector2(0.76f, 0.57f), new Vector3(12f, 0f, 0f));
            WhenWhole(Wirenook.World.Mains.Power, picture);
            Fit(kit.Words(cabinet, "Title", game.title, new Vector3(0f, 1.88f, -0.3f), 0.12f, "banana").GetComponent<TextMesh>(), 0.72f);
            kit.Words(cabinet, "Caption", game.caption, new Vector3(0f, 0.68f, -0.426f), 0.058f, WorldArt.Colour(body).grayscale > 0.5f ? "ink" : "ice", default, TextAnchor.MiddleCenter, 26);
        }

        /// <summary>The machine with the claw. What is in it is a rabbit, several times.</summary>
        private static void Claw(WorldKit kit, GameObject page, Vector3 at, float bearing)
        {
            GameObject machine = kit.Node(page, "Claw", at, new Vector3(0f, bearing, 0f));
            var made = new Shape();
            made.Box(new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.9f, 1.3f), "magenta");
            made.Box(new Vector3(0f, 0.92f, 0f), new Vector3(1.6f, 0.06f, 1.4f), "banana", 0.4f);
            made.Box(new Vector3(0f, 2.35f, 0f), new Vector3(1.6f, 0.36f, 1.4f), "magenta");
            made.Box(new Vector3(0f, 2.16f, 0f), new Vector3(1.4f, 0.03f, 1.2f), "glow-white", 1f);
            made.Box(new Vector3(0.42f, 0.4f, -0.66f), new Vector3(0.46f, 0.42f, 0.03f), "soot");
            made.Box(new Vector3(-0.3f, 0.98f, -0.76f), new Vector3(0.7f, 0.08f, 0.32f), "night-0");
            made.Prism(8, new Vector3(-0.45f, 1.02f, -0.8f), 0.012f, 0.012f, 0.1f, "silver");
            made.Blob(new Vector3(-0.45f, 1.14f, -0.8f), Vector3.one * 0.07f, "glow-red", 1u, 0f, 0.5f);
            made.Prism(10, new Vector3(-0.15f, 1.02f, -0.8f), 0.05f, 0.045f, 0.03f, "glow-green", 0.9f);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) made.Box(new Vector3(x * 0.74f, 1.56f, z * 0.64f), new Vector3(0.07f, 1.22f, 0.07f), "silver");
            // The claw, half way down and half shut.
            var hub = new Vector3(0.1f, 1.74f, 0.05f);
            made.Prism(8, hub + Vector3.up * 0.06f, 0.012f, 0.012f, 0.35f, "grey-dark");
            made.Prism(10, hub, 0.07f, 0.04f, 0.07f, "silver");
            for (int i = 0; i < 3; i++)
            {
                Vector3 way = Round(i / 3f), elbow = hub + way * 0.17f + Vector3.down * 0.12f;
                Pipe(made, hub + way * 0.05f, elbow, 0.012f, "silver");
                Pipe(made, elbow, hub + way * 0.06f + Vector3.down * 0.27f, 0.012f, "silver");
            }
            Stands(kit, machine, "Drawn", made, "games-claw");
            string[] skins = { "marble-lilac", "marble-rose", "onyx-teal", "marble-amber", "marble" };
            for (int i = 0; i < skins.Length; i++)
                kit.Drawn(machine, "Rabbit " + i, WorldProps.Get("stanford-bunny"), kit.Mat(kit.Surface(skins[i])), new Vector3(-0.46f + i * 0.23f, 0.95f, i % 2 == 0 ? 0.24f : -0.2f), new Vector3(0f, i * 71f, 0f), Vector3.one * 0.19f);
            Material glass = kit.Pane("claw-glass", new Color(0.7f, 0.95f, 1f, 0.1f), null, (int)RenderQueue.Transparent, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, false, 0f, true);
            kit.Card(machine, "Glass Front", glass, new Vector3(0f, 1.56f, -0.64f), new Vector2(1.41f, 1.2f));
            kit.Card(machine, "Glass Left", glass, new Vector3(-0.74f, 1.56f, 0f), new Vector2(1.21f, 1.2f), new Vector3(0f, 90f, 0f));
            kit.Card(machine, "Glass Right", glass, new Vector3(0.74f, 1.56f, 0f), new Vector2(1.21f, 1.2f), new Vector3(0f, 270f, 0f));
            Solid(kit, machine, "Wall", new Vector3(0f, 1.25f, 0f), new Vector3(1.6f, 2.5f, 1.4f));
        }

        // ---- the guestbook ----

        /// <summary>
        /// /guestbook/: shut, for roadworks. The book is there, as big as the road it is in the way
        /// of, with nothing in it; the machine that lays the line has a pen where the paint comes out.
        /// </summary>
        private static void Guestbook(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "asphalt"), Floor(kit, "concrete"));
            var road = new Shape();
            for (int i = 0; i < 9; i++) road.Box(new Vector3(-9.2f + i * 2.3f, 0.012f, -4f), new Vector3(1.3f, 0.024f, 0.14f), "paper");
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 2; i++) Barrier(road, new Vector3(side * (4.6f + i * 3.3f), 0f, -0.9f), i * 4f - 2f);
            // Where the line was going before somebody had an idea. It never crosses itself.
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= 44; i++)
            {
                float t = i / 44f;
                var next = new Vector3(-9.6f + t * 4.3f, 0.012f, 1.9f + Mathf.Sin(t * Mathf.PI * 9f) * (0.15f + 0.6f * t));
                if (i > 0)
                {
                    Vector3 way = next - last;
                    road.At((last + next) * 0.5f, new Vector3(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f));
                    road.Box(Vector3.zero, new Vector3(0.1f, 0.024f, way.magnitude), "banana");
                }
                last = next;
            }
            road.Home();
            (float x, float z)[] cones = { (-2.7f, -1.2f), (2.7f, -1.2f), (-2.9f, 0.6f), (2.9f, 1.4f), (-2.8f, 3.9f), (2.7f, 4.2f), (10.2f, 0.8f), (-10.1f, 0.4f), (3.6f, -2.5f) };
            for (int i = 0; i < cones.Length; i++) Cone(road, new Vector3(cones[i].x, 0f, cones[i].z), i == 8 ? 72f : 0f, i * 37f);
            Stands(kit, page, "Roadworks", road, "guestbook-road");
            foreach (int side in new[] { -1, 1 }) Solid(kit, page, side < 0 ? "Barrier West" : "Barrier East", new Vector3(side * 6.25f, 0.55f, -0.9f), new Vector3(6.2f, 1.1f, 0.4f));

            BlankBook(kit, page, new Vector3(6.6f, 0f, 3.6f), 12f);
            Paver(kit, page, new Vector3(-5.4f, 0f, 4.6f), 160f);

            // The sign: a diamond, as roadworks have them.
            GameObject sign = kit.Node(page, "Sign", new Vector3(-3.6f, 0f, -2.2f), new Vector3(0f, -8f, 0f));
            var diamond = new Shape();
            foreach (int side in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) Pipe(diamond, new Vector3(side * 0.6f, 0f, 0.1f + z * 0.35f), new Vector3(side * 0.08f, 1f, 0.06f), 0.025f, "grey-dark", 0f, 6);
            diamond.At(new Vector3(0f, 1.65f, 0f), new Vector3(0f, 0f, 45f));
            diamond.Box(new Vector3(0f, 0f, 0.02f), new Vector3(1.3f, 1.3f, 0.03f), "soot");
            diamond.Box(Vector3.zero, new Vector3(1.22f, 1.22f, 0.04f), "orange", 0.15f);
            diamond.Home();
            Stands(kit, sign, "Drawn", diamond, "guestbook-sign");
            Fit(kit.Words(sign, "Title", "Guestbook", new Vector3(0f, 1.65f, -0.045f), 0.3f, "soot").GetComponent<TextMesh>(), 1.3f);
        }

        /// <summary>The book, open on trestles, leaning to be read.</summary>
        private static void BlankBook(WorldKit kit, GameObject page, Vector3 at, float bearing)
        {
            GameObject book = kit.Node(page, "Book", at, new Vector3(0f, bearing, 0f));
            var made = new Shape();
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Pipe(made, new Vector3(x * 1.5f, 0f, z * 0.95f), new Vector3(x * 1.3f, z < 0 ? 0.68f : 1.24f, z * 0.75f), 0.05f, "wood", 0f, 6);
            made.At(new Vector3(0f, 1f, 0f), new Vector3(-21f, 0f, 0f));
            made.Box(Vector3.zero, new Vector3(4.3f, 0.08f, 2.7f), "violet");
            foreach (int side in new[] { -1, 1 })
            {
                // Pages in a swell from the gutter, in four flat falls.
                float[] xs = { 0f, 0.18f, 0.6f, 1.3f, 2.04f }, ys = { 0.06f, 0.2f, 0.27f, 0.23f, 0.12f };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 P(int k, float z) => new Vector3(side * xs[k], ys[k], z);
                    var inside = new Vector3(side * (xs[i] + xs[i + 1]) * 0.5f, 0.04f, 0f);
                    made.Face(new[] { P(i, -1.25f), P(i + 1, -1.25f), P(i + 1, 1.25f), P(i, 1.25f) }, inside, "cream");
                    foreach (float z in new[] { -1.25f, 1.25f })
                        made.Face(new[] { P(i, z), P(i + 1, z), new Vector3(side * xs[i + 1], 0.04f, z), new Vector3(side * xs[i], 0.04f, z) }, inside, "lilac-4");
                }
                float edge = side * 2.04f;
                made.Face(new[] { new Vector3(edge, 0.12f, -1.25f), new Vector3(edge, 0.12f, 1.25f), new Vector3(edge, 0.04f, 1.25f), new Vector3(edge, 0.04f, -1.25f) }, Vector3.zero, "lilac-4");
            }
            made.Box(new Vector3(0.1f, 0.1f, -1.5f), new Vector3(0.12f, 0.012f, 0.7f), "orange");
            made.Home();
            Stands(kit, book, "Drawn", made, "guestbook-book");
            Solid(kit, book, "Wall", new Vector3(0f, 0.75f, 0f), new Vector3(4.2f, 1.5f, 2.4f));
        }

        /// <summary>A roller with a pen behind it, where the paint should come out.</summary>
        private static void Paver(WorldKit kit, GameObject page, Vector3 at, float bearing)
        {
            GameObject paver = kit.Node(page, "Paver", at, new Vector3(0f, bearing, 0f));
            var machine = new Shape();
            foreach (int side in new[] { -1, 1 })
            {
                machine.At(new Vector3(side * 0.62f, 0.36f, 0.75f), new Vector3(0f, 0f, 90f));
                machine.Prism(16, Vector3.down * 0.14f, 0.36f, 0.36f, 0.28f, "soot");
                machine.At(new Vector3(side * 0.78f, 0.36f, 0.75f), new Vector3(0f, 0f, 90f));
                machine.Prism(12, Vector3.down * 0.015f, 0.17f, 0.17f, 0.03f, "banana");
                machine.Home();
                Pipe(machine, new Vector3(side * 0.5f, 0.9f, 0.95f), new Vector3(side * 0.5f, 2.03f, 0.85f), 0.035f, "soot");
                Pipe(machine, new Vector3(side * 0.5f, 0.9f, -0.05f), new Vector3(side * 0.5f, 2.03f, 0.05f), 0.035f, "soot");
                machine.Prism(10, new Vector3(side * 0.3f, 1.16f, -0.8f), 0.07f, 0.07f, 0.1f, "glow-warm", 1f);
            }
            machine.At(new Vector3(0f, 0.42f, -0.95f), new Vector3(0f, 0f, 90f));
            machine.Prism(20, Vector3.down * 0.6f, 0.42f, 0.42f, 1.2f, "silver");
            machine.Home();
            machine.Box(new Vector3(0f, 0.66f, 0.1f), new Vector3(0.94f, 0.5f, 2.1f), "orange");
            machine.Box(new Vector3(0f, 1.04f, -0.55f), new Vector3(0.9f, 0.26f, 0.8f), "orange", 0f, 0.85f);
            machine.Box(new Vector3(0f, 0.98f, 0.5f), new Vector3(0.5f, 0.14f, 0.5f), "soot");
            machine.Box(new Vector3(0f, 1.25f, 0.74f), new Vector3(0.5f, 0.46f, 0.1f), "soot");
            machine.Box(new Vector3(0f, 2.04f, 0.45f), new Vector3(1.2f, 0.08f, 1.1f), "orange");
            machine.Prism(10, new Vector3(0f, 2.08f, 0.45f), 0.09f, 0.07f, 0.14f, "glow-orange", 1f);
            machine.At(new Vector3(0f, 0.02f, 1.75f), new Vector3(-24f, 0f, 0f));
            machine.Prism(6, Vector3.zero, 0.012f, 0.05f, 0.14f, "soot");
            machine.Prism(6, Vector3.up * 0.14f, 0.05f, 0.14f, 0.26f, "wood-light");
            machine.Prism(6, Vector3.up * 0.4f, 0.14f, 0.14f, 2f, "banana");
            machine.Prism(12, Vector3.up * 2.4f, 0.145f, 0.145f, 0.16f, "silver");
            machine.Prism(12, Vector3.up * 2.56f, 0.135f, 0.12f, 0.18f, "cohost-strawberry");
            machine.Home();
            Pipe(machine, new Vector3(0f, 0.85f, 1.1f), new Vector3(0f, 1.1f, 1.4f), 0.05f, "soot");
            Stands(kit, paver, "Drawn", machine, "guestbook-paver");
            Solid(kit, paver, "Wall", new Vector3(0f, 1f, 0.1f), new Vector3(1.4f, 2f, 2.6f));
        }

        private static void Barrier(Shape shape, Vector3 at, float turn)
        {
            shape.At(at, new Vector3(0f, turn, 0f));
            for (int bar = 0; bar < 2; bar++)
                for (int i = 0; i < 10; i++)
                    shape.Box(new Vector3(-1.35f + i * 0.3f, 0.55f + bar * 0.38f, 0f), new Vector3(0.3f, 0.24f, 0.05f), (i + bar) % 2 == 0 ? "orange" : "paper", 0.12f);
            foreach (int side in new[] { -1, 1 })
            {
                shape.Box(new Vector3(side * 1.2f, 0.55f, 0.055f), new Vector3(0.07f, 1.1f, 0.06f), "grey-mid");
                shape.Box(new Vector3(side * 1.2f, 0.03f, 0.03f), new Vector3(0.1f, 0.06f, 0.8f), "soot");
                shape.Prism(10, new Vector3(side * 1.2f, 1.1f, 0.05f), 0.07f, 0.07f, 0.04f, "soot");
                shape.Prism(10, new Vector3(side * 1.2f, 1.14f, 0.05f), 0.08f, 0.06f, 0.13f, "glow-orange", 1f);
            }
            shape.Home();
        }

        private static void Cone(Shape shape, Vector3 at, float fallen, float turn)
        {
            shape.At(at + Vector3.up * (fallen > 0f ? 0.2f : 0f), new Vector3(0f, turn, fallen));
            shape.Box(new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.04f, 0.42f), "soot");
            float[] radii = { 0.16f, 0.12f, 0.085f, 0.062f, 0.04f, 0.025f }, heights = { 0.04f, 0.22f, 0.37f, 0.47f, 0.57f, 0.65f };
            for (int i = 0; i < 5; i++)
                shape.Prism(14, Vector3.up * heights[i], radii[i], radii[i + 1], heights[i + 1] - heights[i], i % 2 == 0 ? "orange" : "paper", 0.12f);
            shape.Home();
        }
    }
}

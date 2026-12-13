using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The stonework of a gate. One order for all of them (plinth, columns, entablature, pediment),
    /// and for each style its own outline against the sky: that is what is seen from across a room.
    /// </summary>
    public static partial class WorldBuild
    {
        /// <summary>What a gate carries over its cornice.</summary>
        internal enum Crown
        {
            /// <summary>Part of a circle.</summary>
            Segment,
            /// <summary>Two curves that rise towards each other and stop short, as on a bookcase, with an urn between.</summary>
            Swan,
            /// <summary>A low bow.</summary>
            Eyebrow,
            /// <summary>A courthouse's triangle.</summary>
            Gable,
            /// <summary>Half an ellipse, nearly a circle.</summary>
            Lunette,
            /// <summary>An S up each side to a point.</summary>
            Ogee,
            /// <summary>A slab with its shoulders rounded off.</summary>
            Slab,
        }

        private const float GateDeep = 0.9f, PierOuter = 3f, ColumnAt = 2.72f, PlinthTop = 0.42f, CorniceFoot = 4.32f, CorniceTop = 4.63f;

        /// <summary>An S between two points of a profile. It leaves the first going across if <paramref name="across"/>, otherwise going up.</summary>
        internal static IEnumerable<Vector2> Cyma(Vector2 a, Vector2 b, bool across, int steps = 4)
        {
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, s = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);
                float x = Mathf.Lerp(a.x, b.x, across ? Mathf.Lerp(t, Mathf.Sin(t * Mathf.PI * 0.5f), 0.5f) : s), y = Mathf.Lerp(a.y, b.y, across ? s : t);
                yield return new Vector2(x, y);
            }
        }

        /// <summary>Half a round between two points of a profile, bulging to the right of the way from one to the other (out, going up).</summary>
        internal static IEnumerable<Vector2> Torus(Vector2 a, Vector2 b, float bulge = 1f, int steps = 5)
        {
            Vector2 middle = (a + b) * 0.5f, half = (b - a) * 0.5f, out_ = new Vector2(half.y, -half.x) * bulge;
            for (int i = 1; i <= steps; i++)
            {
                float t = Mathf.PI * i / steps;
                yield return middle - half * Mathf.Cos(t) + out_ * Mathf.Sin(t);
            }
        }

        internal static Vector2[] Profile(params object[] parts)
        {
            var points = new List<Vector2>();
            foreach (object part in parts)
            {
                if (part is Vector2 point) points.Add(point);
                else if (part is (float x, float y)) points.Add(new Vector2(x, y));
                else points.AddRange((IEnumerable<Vector2>)part);
            }
            return points.ToArray();
        }

        internal static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>The line of an arch: up from the foot, over, and down to the other foot.</summary>
        private static Vector3[] ArchLine(float centre, float half, float foot, float spring, float rise, int steps = 22)
        {
            var line = new List<Vector3>();
            if (foot < spring - 0.001f) line.Add(new Vector3(centre - half, foot));
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * i / steps;
                line.Add(new Vector3(centre - half * Mathf.Cos(a), spring + rise * Mathf.Sin(a)));
            }
            if (foot < spring - 0.001f) line.Add(new Vector3(centre + half, foot));
            return line.ToArray();
        }

        /// <summary>The outline of a crown over its middle, from one side to the other. The swan's two halves are two lines.</summary>
        private static List<Vector3[]> CrownLines(Crown crown, float wide, float foot, int steps)
        {
            float Height(float x)
            {
                float t = 1f - Mathf.Abs(x) / wide;
                switch (crown)
                {
                    case Crown.Segment:
                    case Crown.Eyebrow:
                        float rise = crown == Crown.Segment ? 0.98f : 0.5f, radius = (wide * wide + rise * rise) / (2f * rise);
                        return Mathf.Sqrt(Mathf.Max(0f, radius * radius - x * x)) - (radius - rise);
                    case Crown.Gable: return 1.05f * t;
                    case Crown.Lunette: return 1.45f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (wide * wide)));
                    case Crown.Ogee: return t < 0.55f ? 0.72f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - t / 0.55f, 2f))) : 0.72f + 0.95f * Mathf.Pow((t - 0.55f) / 0.45f, 2.2f);
                    case Crown.Slab: return 0.62f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(x) / wide, 7f)), 0.4f);
                    default: // the swan: an S, then falling away a little into its scroll
                        float s = Mathf.Clamp01(t / 0.8f);
                        return 1.12f * s * s * (3f - 2f * s);
                }
            }
            var lines = new List<Vector3[]>();
            if (crown == Crown.Swan)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var line = Enumerable.Range(0, steps / 2 + 1).Select(i => wide * Mathf.Lerp(1f, 0.19f, i / (steps / 2f))).Select(x => new Vector3(-x, foot + Height(x))).ToArray();
                    if (side > 0) line = line.Select(p => new Vector3(-p.x, p.y)).Reverse().ToArray();
                    lines.Add(line);
                }
            }
            else
            {
                if (crown == Crown.Gable) steps = 2;
                // Bunched towards the ends, where the round ones stand up straight.
                lines.Add(Enumerable.Range(0, steps + 1).Select(i => crown == Crown.Gable ? -1f + 2f * i / steps : -Mathf.Cos(Mathf.PI * i / steps))
                    .Select(x => new Vector3(x * wide, foot + Height(x * wide))).ToArray());
            }
            return lines;
        }

        /// <summary>The arch, its piers and columns, and what they carry, in the gate's own frame: the room is towards -Z and the gate stands from z = -0.9 to 0.</summary>
        private static void Stonework(WorldKit kit, Batch batch, Style style, bool fine)
        {
            const float mid = -GateDeep * 0.5f, halfDeep = GateDeep * 0.5f, corner = 0.12f;
            Shape stone = batch[kit.Surface(style.Wall.picture, style.Wall.tint)], dark = batch[kit.Surface(style.Border.picture, style.Border.tint)], trim = batch["prop"];
            trim.Finish(style.Trim == "brass" ? Shape.Metal : Shape.Painted);
            int arch = fine ? 22 : 12, bend = fine ? 3 : 1;

            // The wall the arch goes through, its outer corners rounded.
            stone.At(new Vector3(0f, 0f, -GateDeep));
            ArchedWall(stone, (PierOuter - corner) * 2f, CorniceFoot + 0.02f, 0f, DoorHalf, 0f, DoorSpring, DoorRise, GateDeep, true, arch);
            stone.Home();
            Vector2[] plan = Shape.Rounded(PierOuter, halfDeep, corner, bend);
            stone.Smooth(() =>
            {
                for (int i = 0; i < plan.Length; i++)
                {
                    Vector2 a = plan[i], b = plan[(i + 1) % plan.Length];
                    if (Mathf.Abs(a.x - b.x) > 1f) continue; // the front and the back, which are the wall itself
                    stone.Face(new[] { new Vector3(a.x, 0f, mid + a.y), new Vector3(a.x, CorniceFoot + 0.02f, mid + a.y), new Vector3(b.x, CorniceFoot + 0.02f, mid + b.y), new Vector3(b.x, 0f, mid + b.y) },
                        new Vector3(a.x * 0.8f, 1f, mid), "white");
                }
            });

            // Plinths, the band the arch springs from, the architrave and the cornice.
            Vector2[] plinth = Profile((0.05f, 0f), (0.05f, 0.24f), Cyma(V(0.05f, 0.24f), V(0.025f, 0.33f), false), Torus(V(0.02f, 0.34f), V(0.02f, 0.39f), 1f, 4), (0f, PlinthTop));
            Vector2[] band = Profile((0f, -0.09f), (0.015f, -0.09f), Cyma(V(0.015f, -0.09f), V(0.05f, -0.03f), false), (0.05f, 0.03f), (0.062f, 0.03f), (0.062f, 0.06f), (0f, 0.075f));
            Vector2[] architrave = Profile((0f, 0f), (0.025f, 0f), (0.025f, 0.05f), (0.042f, 0.05f), Cyma(V(0.042f, 0.05f), V(0.08f, 0.1f), false), (0.08f, 0.12f), (0f, 0.13f));
            Vector2[] cornice = Profile((0f, 0f), (0.03f, 0f), (0.03f, 0.03f), Cyma(V(0.03f, 0.03f), V(0.11f, 0.1f), false), (0.19f, 0.1f), (0.19f, 0.17f), (0.21f, 0.17f), Cyma(V(0.21f, 0.17f), V(0.29f, 0.27f), true), (0.29f, CorniceTop - CorniceFoot));
            foreach (int side in new[] { -1, 1 })
            {
                var pier = new Vector3(side * (DoorHalf + PierOuter) * 0.5f, 0f, mid);
                float half = (PierOuter - DoorHalf) * 0.5f;
                dark.Course(pier, half, halfDeep, corner, plinth, "white", true, false, 0f, bend);
                trim.Course(pier + Vector3.up * DoorSpring, half, halfDeep, corner, band, style.Trim, false, false, 0f, bend);
            }
            trim.Course(new Vector3(0f, 3.58f, mid), PierOuter, halfDeep, corner, architrave, style.Trim, false, false, 0f, bend);
            trim.Course(new Vector3(0f, CorniceFoot, mid), PierOuter, halfDeep, corner, cornice, style.Trim, true, true, 0f, bend);

            // The moulding round the arch, in three steps and a round, and its keystone.
            Vector2[] archivolt = Profile((0f, 0f), (0f, 0.05f), (0.06f, 0.05f), (0.06f, 0.068f), (0.125f, 0.068f), (0.125f, 0.09f), Cyma(V(0.125f, 0.09f), V(0.185f, 0.125f), true, 3), (0.205f, 0.125f), (0.205f, 0f));
            Vector3[] line = ArchLine(0f, DoorHalf, PlinthTop - 0.02f, DoorSpring, DoorRise, arch);
            foreach (bool back in new[] { false, true })
            {
                trim.At(new Vector3(0f, 0f, back ? 0f : -GateDeep), new Vector3(0f, back ? 180f : 0f, 0f));
                trim.Sweep(line, Shape.Across(line, Vector3.back), Vector3.back, archivolt, style.Trim);
                stone.At(new Vector3(0f, 0f, back ? 0f : -GateDeep), new Vector3(0f, back ? 180f : 0f, 0f));
                stone.Box(new Vector3(0f, 3.5f, -0.07f), new Vector3(0.22f, 0.36f, 0.2f), "white", 0f, 1.4f, 0.02f);
                trim.At(new Vector3(0f, 3.52f, back ? 0.18f : -GateDeep - 0.18f), new Vector3(back ? 90f : -90f, 0f, 0f));
                trim.Lathe(Vector3.zero, Profile((0.075f, 0f), Torus(V(0.075f, 0f), V(0.06f, 0.025f)), (0.05f, 0.02f), Cyma(V(0.05f, 0.02f), V(0f, 0.06f), false)), style.Trim, 0f, fine ? 14 : 8);
            }
            stone.Home();
            trim.Home();

            // Columns at the corners, each on its own block, with the entablature stepped out over them.
            foreach (int side in new[] { -1, 1 })
            foreach (int face in new[] { -1, 1 })
            {
                var foot = new Vector3(side * ColumnAt, 0f, mid + face * (halfDeep + 0.1f));
                if (style.Columns != 0)
                {
                    dark.Course(foot, 0.185f, 0.185f, 0.02f, plinth.Select(p => V(p.x * 0.6f, p.y)).ToArray(), "white", true, false, 0f, 1);
                    Shape shaft = style.Columns == 3 ? trim : stone;
                    string colour = style.Columns == 3 ? style.Trim : "white";
                    trim.Lathe(foot + Vector3.up * PlinthTop, Profile((0.185f, 0f), Torus(V(0.185f, 0f), V(0.18f, 0.05f), 1f, fine ? 4 : 2), (0.16f, 0.055f), Cyma(V(0.16f, 0.055f), V(0.165f, 0.085f), true, 2),
                        Torus(V(0.165f, 0.09f), V(0.16f, 0.125f), 1f, fine ? 4 : 2), (0.145f, 0.13f)), style.Trim, 0f, fine ? 18 : 10);
                    shaft.Lathe(foot + Vector3.up * (PlinthTop + 0.12f), Profile((0.148f, 0f), (0.15f, 0.9f), (0.143f, 1.9f), (0.128f, 2.84f)), colour, 0f, fine ? 18 : 8, style.Columns == 1 && fine ? 10 : 0, 0.11f, 30f);
                    trim.Lathe(foot + Vector3.up * 3.36f, Profile((0.13f, 0f), Torus(V(0.13f, 0f), V(0.13f, 0.03f), 1f, fine ? 4 : 2), (0.13f, 0.06f), Cyma(V(0.13f, 0.06f), V(0.2f, 0.18f), false, fine ? 5 : 2), (0.21f, 0.19f)), style.Trim, 0f, fine ? 18 : 10);
                    if (style.Columns == 2)
                        foreach (float y in new[] { 1.2f, 2.2f }) trim.Lathe(foot + Vector3.up * y, Profile((0.14f, 0f), (0.17f, 0.005f), (0.17f, 0.055f), (0.14f, 0.06f)), style.Trim, 0f, fine ? 18 : 10);
                    trim.Box(foot + Vector3.up * 3.57f, new Vector3(0.44f, 0.06f, 0.44f), style.Trim);
                    stone.Course(foot + Vector3.up * 3.59f, 0.185f, 0.185f, 0.015f, new[] { V(0f, 0f), V(0f, CorniceFoot - 3.58f) }, "white", false, false, 0f, 1);
                    trim.Course(foot + Vector3.up * 3.6f, 0.185f, 0.185f, 0.015f, architrave.Select(p => V(p.x > 0f ? p.x * 0.6f + 0.015f : 0f, p.y)).ToArray(), style.Trim, false, false, 0f, 1);
                    trim.Course(foot + Vector3.up * (CorniceFoot - 0.004f), 0.185f, 0.185f, 0.015f, cornice.Select(p => V(p.x > 0f ? p.x * 0.77f + 0.007f : 0f, p.y)).ToArray(), style.Trim, true, true, 0f, 1);
                }

                // A lamp on a scroll, over where a panel may be.
                var wall = new Vector3(side * 2.055f, 1.78f, mid + face * halfDeep);
                trim.At(wall, new Vector3(0f, face < 0 ? 0f : 180f, 0f));
                trim.Box(new Vector3(0f, 0.04f, -0.012f), new Vector3(0.1f, 0.24f, 0.03f), style.Trim, 0f, 1f, 0.008f);
                trim.Tube(Enumerable.Range(0, fine ? 10 : 5).Select(i => i / (fine ? 9f : 4f)).Select(t => new Vector3(0f, 0.02f - 0.075f * Mathf.Sin(t * Mathf.PI) + 0.1f * t * t, -0.02f - 0.15f * Mathf.Sin(t * Mathf.PI * 0.5f))).ToArray(), 0.016f, style.Trim, 0f, false, fine ? 8 : 5);
                var cup = new Vector3(0f, 0.11f, -0.17f);
                trim.Lathe(cup, Profile((0.012f, 0f), Cyma(V(0.012f, 0f), V(0.062f, 0.05f), true, 3), (0.066f, 0.06f), (0.05f, 0.062f)), style.Trim, 0f, fine ? 14 : 8);
                trim.Ball(cup + Vector3.up * 0.15f, new Vector3(0.19f, 0.21f, 0.19f), style.Glow, 1f, fine ? 16 : 8);
                trim.Lathe(cup + Vector3.up * 0.235f, Profile((0.06f, 0f), (0.062f, 0.012f), Cyma(V(0.062f, 0.012f), V(0.012f, 0.06f), true, 3), Torus(V(0.012f, 0.06f), V(0f, 0.095f), 0.8f, 3)), style.Trim, 0f, fine ? 14 : 8);
                trim.Home();
            }

            // The crown: the cornice's own mouldings carried over the top, and the wall under them.
            float wide = style.Columns != 0 ? 2.52f : 2.9f;
            Vector2[] edge = Profile((0f, 0.36f), (0f, 0.42f), (0.025f, 0.42f), Cyma(V(0.025f, 0.42f), V(0.07f, 0.5f), true, 3), (0.07f, 0.56f), (0.14f, 0.56f), (0.14f, 0.58f), Cyma(V(0.14f, 0.58f), V(0.22f, 0.65f), true, 3), (0.245f, 0.65f));
            edge = edge.Concat(edge.Reverse().Select(p => V(p.x, -p.y))).ToArray();
            foreach (Vector3[] over in CrownLines(style.Crown, wide, CorniceTop - 0.01f, fine ? 28 : 14))
            {
                trim.At(Vector3.forward * mid);
                trim.Sweep(over, Shape.Across(over, Vector3.back), Vector3.back, edge, style.Trim);
                trim.Home();
                stone.Smooth(() =>
                {
                    for (int i = 0; i + 1 < over.Length; i++)
                    foreach (float z in new[] { mid - 0.39f, mid + 0.39f })
                    {
                        var a = new Vector3(over[i].x, 0f, z);
                        var b = new Vector3(over[i + 1].x, 0f, z);
                        stone.Face(new[] { a + Vector3.up * (CorniceTop - 0.01f), a + Vector3.up * over[i].y, b + Vector3.up * over[i + 1].y, b + Vector3.up * (CorniceTop - 0.01f) }, new Vector3(a.x, 4.7f, mid), "white");
                    }
                    if (style.Crown == Crown.Swan)
                    {
                        // Where a half stops short its end is closed.
                        Vector3 end = Mathf.Abs(over[0].x) < Mathf.Abs(over[over.Length - 1].x) ? over[0] : over[over.Length - 1];
                        stone.Face(new[] { new Vector3(end.x, CorniceTop - 0.01f, mid - 0.39f), new Vector3(end.x, end.y, mid - 0.39f), new Vector3(end.x, end.y, mid + 0.39f), new Vector3(end.x, CorniceTop - 0.01f, mid + 0.39f) }, new Vector3(end.x * 2f, 5f, mid), "white");
                    }
                });
                if (style.Crown != Crown.Swan) continue;
                Vector3 tip = Mathf.Abs(over[0].x) < Mathf.Abs(over[over.Length - 1].x) ? over[0] : over[over.Length - 1];
                trim.At(new Vector3(tip.x, tip.y + 0.04f, mid), new Vector3(-90f, 0f, 0f));
                trim.Lathe(Vector3.down * 0.7f, Profile((0.06f, 0f), (0.1f, 0.01f), (0.1f, 0.03f), (0.2f, 0.035f), Torus(V(0.2f, 0.035f), V(0.2f, 0.085f), 1f, 3), (0.2f, 1.315f), Torus(V(0.2f, 1.315f), V(0.2f, 1.365f), 1f, 3), (0.1f, 1.37f), (0.1f, 1.39f), (0.06f, 1.4f)), style.Trim, 0f, fine ? 20 : 10);
                trim.Home();
            }

            // A lamp in the pediment, round, seen from both sides; or the urn between the swan's necks.
            (float at, float round) = style.Crown switch
            {
                Crown.Segment => (0.42f, 0.25f),
                Crown.Gable => (0.4f, 0.22f),
                Crown.Lunette => (0.68f, 0.38f),
                Crown.Ogee => (0.6f, 0.28f),
                _ => (0f, 0f),
            };
            if (round > 0f)
            {
                foreach (int face in new[] { -1, 1 })
                {
                    trim.At(new Vector3(0f, CorniceTop + at, mid + face * 0.385f), new Vector3(face < 0 ? -90f : 90f, 0f, 0f));
                    trim.Lathe(Vector3.zero, Profile((round + 0.07f, 0f), (round + 0.07f, 0.02f), Torus(V(round + 0.06f, 0.02f), V(round, 0.03f), 0.9f, 5), (round - 0.02f, 0.015f), (round - 0.02f, 0f)), style.Trim, 0f, fine ? 28 : 14);
                    trim.Lathe(Vector3.zero, Profile((round - 0.015f, 0.005f), (round * 0.75f, 0.035f), (round * 0.4f, 0.055f), (0f, 0.062f)), style.Glow, 0.85f, fine ? 28 : 14);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * 0.25f;
                        trim.Tube(new[] { -1f, -0.5f, 0f, 0.5f, 1f }.Select(t => new Vector3(Mathf.Cos(a) * t * (round - 0.01f), 0.066f - 0.052f * t * t, Mathf.Sin(a) * t * (round - 0.01f))).ToArray(), 0.009f, style.Trim, 0f, false, 5);
                    }
                }
                trim.Home();
            }

            void Finial(Vector3 foot, float size)
            {
                trim.Lathe(foot, Profile(new[] { V(0.1f, 0f), V(0.1f, 0.05f) }, Cyma(V(0.1f, 0.05f), V(0.04f, 0.11f), true, 3), Torus(V(0.035f, 0.11f), V(0.035f, 0.14f), 1f, 3), Torus(V(0.04f, 0.15f), V(0.035f, 0.37f), 0.95f, fine ? 7 : 4),
                    Cyma(V(0.03f, 0.38f), V(0f, 0.5f), true, 3)).Select(p => p * size).ToArray(), style.Trim, 0f, fine ? 16 : 8);
            }
            if (style.Columns != 0)
                foreach (int side in new[] { -1, 1 }) Finial(new Vector3(side * ColumnAt, CorniceTop - 0.01f, mid), 1.05f);
            if (style.Crown == Crown.Swan)
            {
                stone.Course(new Vector3(0f, CorniceTop - 0.01f, mid), 0.2f, 0.2f, 0.02f, Profile((0.05f, 0f), (0.05f, 0.06f), Cyma(V(0.05f, 0.06f), V(0f, 0.12f), false, 3), (0f, 0.34f), Cyma(V(0f, 0.34f), V(0.05f, 0.4f), false, 3), (0.05f, 0.44f)), "white", true, true, 0f, 1);
                Finial(new Vector3(0f, CorniceTop + 0.42f, mid), 1.9f);
            }
            float top = style.Crown switch { Crown.Segment => 0.98f, Crown.Gable => 1.05f, Crown.Lunette => 1.45f, Crown.Ogee => 1.67f, _ => 0f };
            if (top > 0f) Finial(new Vector3(0f, CorniceTop + top + 0.21f, mid), 1.25f);

            // The boards the URLs are on: round-ended, in a moulded frame.
            Vector2[] board = Shape.Rounded(BoardHalf, 0.235f, 0.235f, fine ? 7 : 3);
            Vector3[] rim = board.Reverse().Select(p => new Vector3(p.x, 3.995f + p.y)).ToArray();
            foreach (bool back in new[] { false, true })
            {
                trim.At(new Vector3(0f, 0f, back ? 0f : -GateDeep), new Vector3(0f, back ? 180f : 0f, 0f));
                for (int i = 0; i < rim.Length; i++)
                    trim.Face(new[] { new Vector3(0f, 3.995f, -0.04f), rim[i] + Vector3.back * 0.04f, rim[(i + 1) % rim.Length] + Vector3.back * 0.04f }, new Vector3(0f, 3.995f, 1f), WorldArt.Colour("night-1"), 0f, false, Shape.Painted);
                trim.Sweep(rim, Shape.Across(rim, Vector3.back, true), Vector3.back, Profile((-0.012f, 0f), (-0.012f, 0.05f), Torus(V(-0.012f, 0.05f), V(0.028f, 0.05f), -1f, 4), (0.034f, 0.03f), (0.045f, 0f)), style.Trim, 0f, true);
            }
            trim.Home();
            trim.Finish();
        }

        /// <summary>The gates every other gate is, a near one and a far one in each style. Built on first asking in a run.</summary>
        private static readonly Dictionary<string, Batch> _stonework = new Dictionary<string, Batch>();

        /// <summary>Half the width of the board with the URL on it.</summary>
        private const float BoardHalf = 2.42f;

        /// <summary>
        /// A gate without its leaves: the stonework, the URL on each side of it, and the piers'
        /// colliders. Returns the words on the room's side.
        /// </summary>
        private static Text Arch(WorldKit kit, GameObject node, Style style, string url, string back)
        {
            kit.Levels(node, 0.3f, level =>
            {
                string key = "gate-" + style.Name + (level == 0 ? "" : "-far");
                if (!_stonework.TryGetValue(key, out Batch batch)) Stonework(kit, _stonework[key] = batch = new Batch(), style, level == 0);
                return batch.Draw(kit, kit.Node(node, level == 0 ? "Stonework" : "Stonework Far"), key, true);
            });

            foreach (int side in new[] { -1, 1 })
                Solid(kit, node, side < 0 ? "Pier Left" : "Pier Right", new Vector3(side * (DoorHalf + PierOuter) * 0.5f, 2.3f, -GateDeep * 0.5f), new Vector3(PierOuter - DoorHalf, 4.6f, GateDeep + 0.1f));

            Text label = kit.Label(node, "Url", Wirenook.World.Gate.Shown(url), new Vector3(0f, 3.995f, -GateDeep - 0.052f), new Vector2(BoardHalf * 2f - 0.34f, 0.44f), "ice");
            GameObject Behind(string name, string text)
            {
                GameObject words = kit.Words(node, name, Wirenook.World.Gate.Shown(text), new Vector3(0f, 3.995f, 0.052f), 0.33f, "ice", new Vector3(0f, 180f, 0f));
                Fit(words.GetComponent<TextMesh>(), BoardHalf * 2f - 0.4f);
                return words;
            }
            GameObject behind = Behind("Url Back", back);
            string path = back.Substring("https://wirenook.net".Length), other = LojbanPath(path);
            if (other != path)
            {
                WhenWhole(Wirenook.World.Mains.Translation, behind);
                WhenCut(Wirenook.World.Mains.Translation, Behind("Url Back Jbo", "https://wirenook.net" + other));
            }
            return label;
        }

        /// <summary>One leaf of a gate, about its own middle at the floor: two panels in moulded frames on each face, and a ring to pull.</summary>
        private static Mesh LeafOf(Style style, float wide, float high)
        {
            var made = new Shape();
            made.Finish(Shape.Painted);
            made.Box(new Vector3(0f, high * 0.5f, 0f), new Vector3(wide, high, 0.08f), style.Leaf, 0f, 1f, 0.006f);
            float finish = style.Trim == "brass" ? Shape.Metal : Shape.Painted;
            Vector2[] frame = Profile((0f, 0f), (0f, 0.02f), Cyma(V(0f, 0.02f), V(0.03f, 0.038f), true, 3), (0.045f, 0.038f), Cyma(V(0.045f, 0.038f), V(0.07f, 0f), false, 3));
            foreach (bool back in new[] { false, true })
            {
                made.At(new Vector3(0f, 0f, back ? 0.04f : -0.04f), new Vector3(0f, back ? 180f : 0f, 0f));
                foreach ((float from, float to) in new[] { (0.26f, 1.1f), (1.42f, 3.02f) })
                {
                    float half = wide * 0.5f - 0.24f;
                    Vector3[] path = { new Vector3(-half, from), new Vector3(-half, to), new Vector3(half, to), new Vector3(half, from) };
                    made.Finish(finish).Sweep(path, Shape.Across(path, Vector3.back, true), Vector3.back, frame, style.Trim, 0f, true);
                    made.Finish(Shape.Painted).Box(new Vector3(0f, (from + to) * 0.5f, 0f), new Vector3(half * 2f - 0.1f, to - from - 0.1f, 0.05f), style.Leaf, 0f, 1f, 0.024f);
                }
                made.Finish(finish);
                made.At(new Vector3(0f, 1.26f, back ? 0.04f : -0.04f), new Vector3(back ? 90f : -90f, 0f, 0f));
                made.Lathe(Vector3.zero, Profile((0.075f, 0f), (0.075f, 0.008f), Cyma(V(0.075f, 0.008f), V(0.03f, 0.03f), true, 3), Torus(V(0.026f, 0.03f), V(0f, 0.062f), 0.6f, 4)), style.Trim, 0f, 16);
                made.At(new Vector3(0f, 1.2f, back ? 0.085f : -0.085f), new Vector3(0f, 0f, 0f));
                made.Tube(Enumerable.Range(0, 18).Select(i => new Vector3(Mathf.Sin(i * Mathf.PI / 9f), Mathf.Cos(i * Mathf.PI / 9f)) * 0.065f).ToArray(), 0.009f, style.Trim, 0f, true, 7);
            }
            made.Home();
            return made.Save("gate-leaf-" + style.Name);
        }
    }
}

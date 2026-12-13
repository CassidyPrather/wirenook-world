using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>The forms things are built from: turned on a lathe, swept along a line, cut from a block and softened, or stuffed.</summary>
    internal sealed partial class Shape
    {
        /// <summary>How many sides something that round needs before it reads as round, and no more.</summary>
        private static int Sides(float radius, int least = 8, int most = 36)
        {
            float miss = 0.0035f + 0.014f * Mathf.Abs(radius);
            int sides = Mathf.CeilToInt(Mathf.PI / Mathf.Acos(1f - Mathf.Min(0.9f, miss / Mathf.Max(Mathf.Abs(radius), 0.004f))));
            return Mathf.Clamp(sides, least, most);
        }

        /// <summary>
        /// An upright column of so many sides standing on <paramref name="foot"/>, one radius at the
        /// bottom and another at the top (none makes a point), closed at both ends. Seven sides or
        /// fewer, or a <paramref name="rough"/> edge, is meant to have corners; anything else is
        /// round, and <paramref name="turn"/> says nothing. <paramref name="rough"/> pushes each corner in or out by
        /// up to that share, the same way at both ends, so stacked columns meet.
        /// </summary>
        public void Prism(int sides, Vector3 foot, float bottom, float top, float height, string colour, float glow = 0f,
            float turn = 0f, float rough = 0f, uint seed = 1u, string cap = null)
        {
            if (sides >= 8 && rough == 0f)
            {
                float ease = Mathf.Min(0.006f, height * 0.12f, Mathf.Max(bottom, top) * 0.15f);
                var profile = new List<Vector2>();
                if (bottom > 0f)
                {
                    profile.Add(new Vector2(0f, 0f));
                    profile.Add(new Vector2(bottom - Mathf.Min(ease, bottom * 0.5f), 0f));
                    profile.Add(new Vector2(Mathf.Lerp(bottom, top, ease / height), ease));
                }
                else profile.Add(new Vector2(0f, 0f));
                if (top > 0f)
                {
                    if (cap == null)
                    {
                        profile.Add(new Vector2(Mathf.Lerp(top, bottom, ease / height), height - ease));
                        profile.Add(new Vector2(top - Mathf.Min(ease, top * 0.5f), height));
                        profile.Add(new Vector2(0f, height));
                    }
                    else profile.Add(new Vector2(top, height));
                }
                else profile.Add(new Vector2(0f, height));
                int round = Mathf.Max(sides, Sides(Mathf.Max(bottom, top)));
                Lathe(foot, profile.ToArray(), colour, glow, round);
                if (top > 0f && cap != null) Lathe(foot, new[] { new Vector2(top, height), new Vector2(0f, height) }, cap, glow, round);
                return;
            }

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
            if (bottom > 0f) Face(low, middle, colour, glow);
        }

        /// <summary>
        /// Turned on a lathe: <paramref name="profile"/> is (radius, height) from the foot up along the
        /// outside, standing on <paramref name="foot"/>. End it at radius 0, or it is closed flat, unless it ends
        /// on the way down (the inside of a cup) or where it began (a ring).
        /// <paramref name="flutes"/> cuts that many grooves, <paramref name="cut"/> of the radius deep.
        /// </summary>
        public void Lathe(Vector3 foot, Vector2[] profile, string colour, float glow = 0f, int sides = 0, int flutes = 0, float cut = 0f, float crease = 38f)
        {
            float widest = profile.Max(p => p.x);
            if (sides <= 0) sides = Sides(widest, 10, 28);
            if (flutes > 0) sides = flutes * 4;
            Smooth(() =>
            {
                Vector3 On(int row, int i)
                {
                    float a = Mathf.PI * 2f * (i % sides) / sides, r = profile[row].x;
                    if (flutes > 0) r *= i % 4 == 2 ? 1f - cut : i % 4 == 0 ? 1f : 1f - cut * 0.62f;
                    return foot + new Vector3(Mathf.Sin(a) * r, profile[row].y, Mathf.Cos(a) * r);
                }
                for (int row = 0; row + 1 < profile.Length; row++)
                {
                    Vector2 p = profile[row], q = profile[row + 1], along = (q - p).normalized;
                    if ((q - p).sqrMagnitude < 1e-12f) continue;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = Mathf.PI * 2f * (i + 0.5f) / sides;
                        // Away from the face is down its own outward normal: along the profile, turned outward.
                        Vector3 out_ = new Vector3(Mathf.Sin(a) * along.y, -along.x, Mathf.Cos(a) * along.y);
                        var corners = new List<Vector3> { On(row, i) };
                        if (p.x > 1e-6f) corners.Add(On(row, i + 1));
                        corners.Add(On(row + 1, i + 1));
                        if (q.x > 1e-6f) corners.Add(On(row + 1, i));
                        Quad(corners, out_, colour, glow);
                    }
                }
                foreach (int end in new[] { 0, profile.Length - 1 })
                {
                    if (profile[end].x <= 1e-6f || profile[0] == profile[profile.Length - 1]) continue;
                    // A profile that ends going down is the inside of something, whose floor is its owner's affair.
                    if (end > 0 && profile[end].y < profile[end - 1].y - 1e-6f) continue;
                    var rim = Enumerable.Range(0, sides).Select(i => On(end, i)).ToList();
                    Fan(rim, foot + Vector3.up * profile[end].y, end == 0 ? Vector3.down : Vector3.up, colour, glow);
                }
            }, crease);
        }

        /// <summary>Corners in order, seen from the way <paramref name="out_"/> points. Split across its shorter side, so what bends stays smooth.</summary>
        private void Quad(List<Vector3> corners, Vector3 out_, string colour, float glow)
        {
            Vector3 middle = Vector3.zero;
            foreach (Vector3 corner in corners) middle += corner / corners.Count;
            if (corners.Count == 4 && (corners[0] - corners[2]).sqrMagnitude > (corners[1] - corners[3]).sqrMagnitude * 1.001f)
                corners = new List<Vector3> { corners[1], corners[2], corners[3], corners[0] };
            Face(corners.ToArray(), middle - out_ * 0.1f, colour, glow);
        }

        /// <summary>A rim closed with triangles to a point in it, for an outline every corner of which that point can see.</summary>
        private void Fan(IList<Vector3> rim, Vector3 point, Vector3 out_, string colour, float glow = 0f)
        {
            for (int i = 0; i < rim.Count; i++)
                Face(new[] { point, rim[i], rim[(i + 1) % rim.Count] }, point - out_ * 0.1f, colour, glow);
        }

        /// <summary>
        /// A moulding: <paramref name="profile"/> carried along <paramref name="path"/>. Its x runs across
        /// the path (towards <paramref name="across"/>, given for each point of it; longer at a mitre),
        /// its y stands out along <paramref name="proud"/>. The profile is the outside of the moulding from
        /// one edge of it to the other; the side that lies against the wall is left open unless
        /// <paramref name="backed"/>. The ends are closed unless the path comes round to its start.
        /// </summary>
        public void Sweep(Vector3[] path, Vector3[] across, Vector3 proud, Vector2[] profile, string colour, float glow = 0f, bool closed = false, bool backed = false, float crease = 38f)
        {
            int count = path.Length, spans = closed ? count : count - 1, rows = profile.Length;
            Vector3 On(int i, int row) => path[i % count] + across[i % count] * profile[row].x + proud * profile[row].y;
            float area = 0f;
            for (int r = 0; r < rows; r++)
            {
                Vector2 p = profile[r], q = profile[(r + 1) % rows];
                area += p.x * q.y - q.x * p.y;
            }
            float turn = area < 0f ? 1f : -1f; // which side of the profile is out
            Smooth(() =>
            {
                for (int i = 0; i < spans; i++)
                {
                    Vector3 side = ((across[i % count] + across[(i + 1) % count]) * 0.5f).normalized;
                    for (int r = 0; r + 1 < rows + (backed ? 1 : 0); r++)
                    {
                        Vector2 p = profile[r], q = profile[(r + 1) % rows], along = (q - p).normalized;
                        Vector3 out_ = (side * -along.y + proud * along.x) * turn;
                        Quad(new List<Vector3> { On(i, r), On(i + 1, r), On(i + 1, (r + 1) % rows), On(i, (r + 1) % rows) }, out_, colour, glow);
                    }
                }
                if (closed) return;
                Vector2 middle = new Vector2((profile[0].x + profile[rows - 1].x) * 0.5f, (profile[0].y + profile[rows - 1].y) * 0.5f);
                if (backed) middle = profile.Aggregate(Vector2.zero, (sum, p) => sum + p / rows);
                foreach (int end in new[] { 0, count - 1 })
                {
                    Vector3 out_ = end == 0 ? path[0] - path[1] : path[count - 1] - path[count - 2];
                    Vector3 point = path[end] + across[end] * middle.x + proud * middle.y;
                    for (int r = 0; r + 1 < rows + (backed ? 1 : 0); r++)
                        Face(new[] { point, On(end, r), On(end, (r + 1) % rows) }, point - out_.normalized * 0.1f, colour, glow);
                }
            }, crease);
        }

        /// <summary>The way across at each point of a path in a plane, away from the side <paramref name="facing"/> × its direction points to; mitred at its corners.</summary>
        public static Vector3[] Across(Vector3[] path, Vector3 facing, bool closed = false)
        {
            int count = path.Length;
            var across = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 before = closed || i > 0 ? path[i] - path[(i + count - 1) % count] : path[1] - path[0];
                Vector3 after = closed || i < count - 1 ? path[(i + 1) % count] - path[i] : path[i] - path[i - 1];
                Vector3 a = Vector3.Cross(before.normalized, facing).normalized, b = Vector3.Cross(after.normalized, facing).normalized;
                Vector3 mean = (a + b).normalized;
                across[i] = mean / Mathf.Max(0.35f, Vector3.Dot(mean, a));
            }
            return across;
        }

        /// <summary>A rectangle about the origin with round corners, anticlockwise from above: x across, y along. For a plinth, a cornice, a cushion's seam.</summary>
        public static Vector2[] Rounded(float halfX, float halfY, float radius, int steps = 4)
        {
            radius = Mathf.Min(radius, Mathf.Min(halfX, halfY) - 0.0005f);
            var points = new List<Vector2>();
            for (int corner = 0; corner < 4; corner++)
            {
                var centre = new Vector2((corner == 0 || corner == 3 ? 1f : -1f) * (halfX - radius), (corner < 2 ? 1f : -1f) * (halfY - radius));
                for (int i = 0; i <= steps; i++)
                {
                    float a = (corner + i / (float)steps) * Mathf.PI * 0.5f;
                    points.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                }
            }
            return points.ToArray();
        }

        /// <summary>
        /// A moulding that runs level round a block with rounded corners: (how far out from the
        /// block's side, how high) from its lower edge up over the outside to its upper one, and the
        /// top closed over if <paramref name="lid"/>.
        /// </summary>
        public void Course(Vector3 centre, float halfX, float halfZ, float radius, Vector2[] profile, string colour, bool lid = true, bool bottom = true, float glow = 0f, int steps = 4, float crease = 38f)
        {
            Vector2[] round = Rounded(halfX, halfZ, radius, steps);
            int count = round.Length;
            Vector3 On(int i, int row)
            {
                i %= count;
                int corner = i / (steps + 1);
                float a = (corner + i % (steps + 1) / (float)steps) * Mathf.PI * 0.5f;
                Vector2 p = round[i] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * profile[row].x;
                return centre + new Vector3(p.x, profile[row].y, p.y);
            }
            Smooth(() =>
            {
                for (int i = 0; i < count; i++)
                for (int r = 0; r + 1 < profile.Length; r++)
                {
                    Vector2 along = (profile[r + 1] - profile[r]).normalized;
                    Vector3 edge = On(i + 1, r) - On(i, r);
                    if (edge.sqrMagnitude < 1e-10f) edge = On(i + 1, r + 1) - On(i, r + 1);
                    Vector3 side = Vector3.Cross(edge, Vector3.up).normalized;
                    if (Vector3.Dot(side, On(i, r) - centre) < 0f) side = -side;
                    Quad(new List<Vector3> { On(i, r), On(i + 1, r), On(i + 1, r + 1), On(i, r + 1) }, side * along.y + Vector3.down * along.x, colour, glow);
                }
                if (bottom) Fan(Enumerable.Range(0, count).Select(i => On(i, 0)).ToList(), centre + Vector3.up * profile[0].y, Vector3.down, colour, glow);
                int last = profile.Length - 1;
                if (lid) Fan(Enumerable.Range(0, count).Select(i => On(i, last)).ToList(), centre + Vector3.up * profile[last].y, Vector3.up, colour, glow);
            }, crease);
        }

        /// <summary>A round bar along a line that may bend, its ends domed. For piping, a handle, a bracket.</summary>
        public void Tube(Vector3[] path, float radius, string colour, float glow = 0f, bool closed = false, int sides = 0, float taper = 1f)
        {
            if (sides <= 0) sides = Sides(radius, 6, 20);
            int count = path.Length;
            var out_ = new Vector3[count];
            var up = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 along = closed ? path[(i + 1) % count] - path[(i + count - 1) % count] : path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)];
                along.Normalize();
                // The frame is carried from the point before, so the bar does not twist.
                Vector3 last = i > 0 ? out_[i - 1] : Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up);
                out_[i] = (last - along * Vector3.Dot(last, along)).normalized;
                up[i] = Vector3.Cross(along, out_[i]);
            }
            Vector3 On(int i, int s)
            {
                float a = Mathf.PI * 2f * s / sides, r = radius * (closed ? 1f : Mathf.Lerp(1f, taper, i / (count - 1f)));
                return path[i % count] + (out_[i % count] * Mathf.Cos(a) + up[i % count] * Mathf.Sin(a)) * r;
            }
            Smooth(() =>
            {
                int spans = closed ? count : count - 1;
                for (int i = 0; i < spans; i++)
                for (int s = 0; s < sides; s++)
                {
                    float a = Mathf.PI * 2f * (s + 0.5f) / sides;
                    Vector3 away = out_[i] * Mathf.Cos(a) + up[i] * Mathf.Sin(a);
                    // Round a closed line the frame may not come back to itself: then the nearest corner is joined.
                    Quad(new List<Vector3> { On(i, s), On(i, s + 1), On(i + 1, s + 1), On(i + 1, s) }, away, colour, glow);
                }
                if (closed) return;
                foreach (int end in new[] { 0, count - 1 })
                {
                    Vector3 away = (end == 0 ? path[0] - path[1] : path[end] - path[end - 1]).normalized;
                    Fan(Enumerable.Range(0, sides).Select(s => On(end, s)).ToList(), path[end] + away * radius * 0.45f * (end == 0 ? 1f : taper), away, colour, glow);
                }
            }, 60f);
        }

        /// <summary>A ball, or an egg if its sizes differ.</summary>
        public void Ball(Vector3 centre, Vector3 size, string colour, float glow = 0f, int sides = 0)
        {
            if (sides <= 0) sides = Sides(Mathf.Max(size.x, size.y, size.z) * 0.5f, 10, 26);
            int rows = Mathf.Max(5, sides / 2);
            Smooth(() =>
            {
                Vector3 On(int row, int i)
                {
                    float a = Mathf.PI * 2f * (i % sides) / sides, b = Mathf.PI * row / rows;
                    return centre + Vector3.Scale(size * 0.5f, new Vector3(Mathf.Sin(a) * Mathf.Sin(b), -Mathf.Cos(b), Mathf.Cos(a) * Mathf.Sin(b)));
                }
                for (int row = 0; row < rows; row++)
                for (int i = 0; i < sides; i++)
                {
                    var corners = new List<Vector3> { On(row, i) };
                    if (row > 0) corners.Add(On(row, i + 1));
                    corners.Add(On(row + 1, i + 1));
                    if (row < rows - 1) corners.Add(On(row + 1, i));
                    Vector3 middle = corners.Aggregate(Vector3.zero, (sum, p) => sum + p / corners.Count);
                    Quad(corners, middle - centre, colour, glow);
                }
            }, 80f);
        }

        /// <summary>
        /// A stuffed block: a box with round edges whose faces swell. <paramref name="swell"/> is how far
        /// each pair of faces (x, y, z) stands out at its middle, beyond the size given.
        /// </summary>
        public void Cushion(Vector3 centre, Vector3 size, float radius, Vector3 swell, string colour, int fine = 8)
        {
            Vector3 half = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
            // Along each side, as many corners in the round of the edge as across the flat.
            float[] Steps(float h)
            {
                int bend = Mathf.Max(2, fine / 3), flat = Mathf.Max(2, fine - bend);
                var at = new List<float>();
                for (int i = 0; i < bend; i++) at.Add(-h + radius * (i / (float)bend));
                for (int i = 0; i <= flat; i++) at.Add(Mathf.Lerp(-h + radius, h - radius, i / (float)flat));
                for (int i = 1; i <= bend; i++) at.Add(h - radius + radius * (i / (float)bend));
                return at.ToArray();
            }
            Vector3 Soft(Vector3 p) => centre + Stuffed(p, half, radius, swell);
            Smooth(() =>
            {
                for (int axis = 0; axis < 3; axis++)
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    float[] along = Steps(half[u]), over = Steps(half[v]);
                    foreach (float end in new[] { -half[axis], half[axis] })
                    for (int i = 0; i + 1 < along.Length; i++)
                    for (int j = 0; j + 1 < over.Length; j++)
                    {
                        Vector3 On(int a, int b)
                        {
                            var p = new Vector3();
                            p[axis] = end;
                            p[u] = along[a];
                            p[v] = over[b];
                            return Soft(p);
                        }
                        var out_ = new Vector3();
                        out_[axis] = end;
                        var corners = new List<Vector3> { On(i, j), On(i + 1, j), On(i + 1, j + 1), On(i, j + 1) };
                        Vector3 middle = (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25f;
                        Quad(corners, (out_.normalized + (middle - centre).normalized * 0.8f).normalized, colour, 0f);
                    }
                }
            }, 80f);
        }

        /// <summary>Where a point on a box's side is once the box is a cushion.</summary>
        private static Vector3 Stuffed(Vector3 p, Vector3 half, float radius, Vector3 swell)
        {
            var core = new Vector3(Mathf.Clamp(p.x, -half.x + radius, half.x - radius), Mathf.Clamp(p.y, -half.y + radius, half.y - radius), Mathf.Clamp(p.z, -half.z + radius, half.z - radius));
            Vector3 away = p - core;
            // The cube's own grid bunches at its corners: spread it evenly round the bend.
            for (int k = 0; k < 3; k++) away[k] = Mathf.Tan(Mathf.Clamp(away[k] / radius, -1f, 1f) * Mathf.PI * 0.25f);
            Vector3 q = core + (away.sqrMagnitude < 1e-12f ? Vector3.zero : away.normalized * radius);
            var n = new Vector3(q.x / half.x, q.y / half.y, q.z / half.z);
            float Full(float a, float b) => Mathf.Pow(Mathf.Max(0f, 1f - a * a) * Mathf.Max(0f, 1f - b * b), 0.75f);
            return q + new Vector3(swell.x * n.x * Full(n.y, n.z), swell.y * n.y * Full(n.x, n.z), swell.z * n.z * Full(n.x, n.y));
        }

        /// <summary>
        /// The line a seam takes round a <see cref="Cushion"/> of that size: across <paramref name="axis"/>
        /// (0, 1, 2 for x, y, z), <paramref name="level"/> of the way from its middle to its side.
        /// </summary>
        public static Vector3[] Seam(Vector3 centre, Vector3 size, float radius, Vector3 swell, int axis, float level, int each = 7, int bend = 3)
        {
            Vector3 half = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            var line = new List<Vector3>();
            void On(float a, float b)
            {
                var p = new Vector3();
                p[axis] = half[axis] * level;
                p[u] = a;
                p[v] = b;
                line.Add(centre + Stuffed(p, half, radius, swell));
            }
            void Side(float fromA, float fromB, float toA, float toB)
            {
                // Round the corner in small steps, then along the flat.
                Vector2 a = new Vector2(fromA, fromB), b = new Vector2(toA, toB), way = (b - a).normalized;
                float length = (b - a).magnitude;
                for (int i = 0; i < bend; i++) { Vector2 p = a + way * (radius * i / bend); On(p.x, p.y); }
                for (int i = 0; i <= each; i++) { Vector2 p = a + way * Mathf.Lerp(radius, length - radius, i / (float)each); On(p.x, p.y); }
                for (int i = 1; i < bend; i++) { Vector2 p = b - way * (radius * (1f - i / (float)bend)); On(p.x, p.y); }
            }
            Side(-half[u], -half[v], half[u], -half[v]);
            Side(half[u], -half[v], half[u], half[v]);
            Side(half[u], half[v], -half[u], half[v]);
            Side(-half[u], half[v], -half[u], -half[v]);
            return line.ToArray();
        }

        /// <summary>
        /// A length of something with that outline (in x and y, in order, every corner of it visible from
        /// <paramref name="heart"/>), lying along Z, its ends rounded over by <paramref name="radius"/> and
        /// swollen a little: an arm of a sofa, a bolster, a step's nose.
        /// </summary>
        public void Loaf(Vector2[] outline, Vector2 heart, float from, float to, float radius, float swell, string colour, int bend = 4, int along = 1, float crease = 50f)
        {
            int count = outline.Length;
            float area = 0f;
            for (int i = 0; i < count; i++) area += outline[i].x * outline[(i + 1) % count].y - outline[(i + 1) % count].x * outline[i].y;
            var out_ = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 a = (outline[i] - outline[(i + count - 1) % count]).normalized, b = (outline[(i + 1) % count] - outline[i]).normalized;
                var n = new Vector2(a.y + b.y, -a.x - b.x);
                out_[i] = (n.sqrMagnitude < 1e-8f ? new Vector2(a.y, -a.x) : n.normalized) * (area > 0f ? 1f : -1f);
            }
            // Rings of the outline, drawn in towards each end as the corner goes round.
            var rings = new List<(float inset, float z)>();
            for (int i = 0; i <= bend; i++)
            {
                float a = Mathf.PI * 0.5f * i / bend;
                rings.Add((radius * (1f - Mathf.Sin(a)), from + radius * (1f - Mathf.Cos(a))));
            }
            for (int i = 1; i < along; i++) rings.Add((0f, Mathf.Lerp(from + radius, to - radius, i / (float)along)));
            for (int i = bend; i >= 0; i--)
            {
                float a = Mathf.PI * 0.5f * i / bend;
                rings.Add((radius * (1f - Mathf.Sin(a)), to - radius * (1f - Mathf.Cos(a))));
            }
            Vector3 On(int ring, int i)
            {
                Vector2 p = outline[i % count] - out_[i % count] * rings[ring].inset;
                return new Vector3(p.x, p.y, rings[ring].z);
            }
            Smooth(() =>
            {
                for (int ring = 0; ring + 1 < rings.Count; ring++)
                for (int i = 0; i < count; i++)
                {
                    Vector2 n = (out_[i] + out_[(i + 1) % count]).normalized;
                    float lean = rings[ring].inset - rings[ring + 1].inset, go = Mathf.Max(1e-5f, rings[ring + 1].z - rings[ring].z);
                    Vector3 away = new Vector3(n.x, n.y, -lean / go * 0.999f).normalized;
                    Quad(new List<Vector3> { On(ring, i), On(ring, i + 1), On(ring + 1, i + 1), On(ring + 1, i) }, away, colour, 0f);
                }
                foreach (int end in new[] { 0, rings.Count - 1 })
                {
                    Vector3 away = end == 0 ? Vector3.back : Vector3.forward;
                    // Two steps in to the middle, so that the end is a dome and not a point.
                    var middle = new Vector3(heart.x, heart.y, rings[end].z) + away * swell;
                    var half = Enumerable.Range(0, count).Select(i => Vector3.Lerp(On(end, i), middle, 0.5f) + away * swell * 0.28f).ToList();
                    for (int i = 0; i < count; i++)
                        Quad(new List<Vector3> { On(end, i), On(end, i + 1), half[(i + 1) % count], half[i] }, away, colour, 0f);
                    Fan(half, middle, away, colour);
                }
            }, crease);
        }

        /// <summary>
        /// A crown of leaves: a dark ball, and on it so many folded leaves, each tipped a little out
        /// of the ball's surface and hanging by as much as <paramref name="droop"/>.
        /// </summary>
        public void Foliage(Vector3 centre, Vector3 size, string deep, string[] leaves, int count, float leaf, uint seed, float droop = 0.35f)
        {
            Ball(centre, size * 0.86f, deep, 0f, 12);
            for (int i = 0; i < count; i++)
            {
                // Spread evenly over a ball by the golden angle, then nudged.
                float y = 1f - 2f * (i + 0.5f) / count, a = i * 2.39996f + (Hash((uint)i, seed) - 0.5f) * 0.6f, r = Mathf.Sqrt(1f - y * y);
                var away = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                Vector3 root = centre + Vector3.Scale(away, size * (0.41f + 0.05f * Hash((uint)i, seed + 3u)));
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down + new Vector3(Hash((uint)i, seed + 5u) - 0.5f, 0f, Hash((uint)i, seed + 7u) - 0.5f) * 1.6f, away).normalized;
                Vector3 along = (down + away * (0.75f - droop + 0.4f * Hash((uint)i, seed + 9u))).normalized;
                Vector3 side = Vector3.Cross(along, away).normalized, lift = Vector3.Cross(side, along).normalized;
                float length = leaf * (0.75f + 0.5f * Hash((uint)i, seed + 11u)), wide = length * 0.3f;
                Vector3 tip = root + along * length - lift * length * 0.12f, middle = root + along * length * 0.45f;
                string colour = leaves[(int)(Hash((uint)i, seed + 13u) * leaves.Length) % leaves.Length];
                foreach (int s in new[] { -1, 1 })
                    Face(new[] { root, middle + side * (s * wide) + lift * wide * 0.35f, tip, middle }, middle - lift, colour, 0f, true);
            }
        }

        /// <summary>A pine or a cedar, 3.8 m tall at its full size, its boughs in three colours from the bottom up.</summary>
        public void Conifer(Vector3 foot, float size, uint seed, string low, string middle, string high)
        {
            Lathe(foot, new[] { new Vector2(0.24f, 0f), new Vector2(0.17f, 0.12f), new Vector2(0.14f, 0.5f), new Vector2(0.1f, 1.4f), new Vector2(0.03f, 3.3f) }.Select(p => p * size).ToArray(), "wood-dark", 0f, 10);
            // Boughs in whorls, each a drooping blade with a fringe, shorter and lighter towards the top.
            const int whorls = 11;
            for (int w = 0; w < whorls; w++)
            {
                float share = w / (whorls - 1f), y = Mathf.Lerp(0.85f, 3.45f, share), reach = Mathf.Lerp(1.22f, 0.16f, Mathf.Pow(share, 0.9f));
                int boughs = Mathf.RoundToInt(Mathf.Lerp(11f, 5f, share));
                string colour = w < 4 ? low : w < 8 ? middle : high;
                for (int b = 0; b < boughs; b++)
                {
                    uint id = (uint)(w * 20 + b) + seed * 1000u;
                    float a = (b + 0.5f * (w % 2) + 0.35f * (Hash(id, 2u) - 0.5f)) / boughs * 360f, length = reach * (0.85f + 0.3f * Hash(id, 4u)), wide = length * 0.34f + 0.05f;
                    Quaternion way = Quaternion.Euler(0f, a, 0f);
                    Vector3 P(float side, float up, float out_) => foot + (way * new Vector3(side * wide, up, out_ * length) + Vector3.up * y) * size;
                    Vector3 root = P(0f, 0.16f, 0.02f), ridge = P(0f, 0.02f, 0.55f), tip = P(0f, -0.24f * length, 1f);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector3 near = P(side * 0.85f, -0.16f - 0.1f * length, 0.42f), far = P(side * 0.7f, -0.2f - 0.16f * length, 0.76f), notch = P(side * 0.5f, -0.09f * length - 0.05f, 0.58f);
                        Face(new[] { root, near, notch, ridge }, P(0f, -1f, 0.3f), colour, 0f, true);
                        Face(new[] { ridge, notch, far, tip }, P(0f, -1f, 0.6f), colour, 0f, true);
                    }
                }
            }
            Lathe(foot + Vector3.up * 3.35f * size, new[] { new Vector2(0.09f, 0f), new Vector2(0.045f, 0.2f), Vector2.up * 0.42f }.Select(p => p * size).ToArray(), high, 0f, 7);
        }

        /// <summary>
        /// A tongue of flame standing on <paramref name="foot"/>: full low down, drawn out to a point
        /// that wanders off by <paramref name="lean"/>.
        /// </summary>
        public void Flame(Vector3 foot, float radius, float height, Vector3 lean, string colour, float twist = 0f)
        {
            const int rows = 10, sides = 10;
            Vector3 On(int row, int i)
            {
                float t = row / (float)rows, a = Mathf.PI * 2f * (i % sides) / sides;
                float r = row == 0 || row == rows ? 0f : radius * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.55f)), 0.8f) * (1f - 0.35f * t);
                r *= 1f + 0.16f * Mathf.Sin(a * 3f + twist + t * 5f);
                Vector3 bend = lean * (t * t) + Vector3.Cross(Vector3.up, lean) * (0.35f * Mathf.Sin(t * Mathf.PI * 2f));
                return foot + bend + new Vector3(Mathf.Sin(a) * r, t * height, Mathf.Cos(a) * r);
            }
            Smooth(() =>
            {
                for (int row = 0; row < rows; row++)
                for (int i = 0; i < sides; i++)
                {
                    var corners = new List<Vector3> { On(row, i) };
                    if (row > 0) corners.Add(On(row, i + 1));
                    corners.Add(On(row + 1, i + 1));
                    if (row < rows - 1) corners.Add(On(row + 1, i));
                    float a = Mathf.PI * 2f * (i + 0.5f) / sides;
                    Quad(corners, new Vector3(Mathf.Sin(a), row == 0 ? -1f : 0.2f, Mathf.Cos(a)), colour, 1f);
                }
            }, 80f);
        }

        /// <summary>
        /// A length of trunk standing on <paramref name="foot"/>: furrowed bark, and at each end pale
        /// wood with its rings, set in a little.
        /// </summary>
        public void Trunk(Vector3 foot, float radius, float height, uint seed, string bark = "wood-dark", string heart = "cream", string ring = "wood")
        {
            const int sides = 26, rows = 5;
            float Reach(int i, int row) => radius * (1f + 0.05f * Mathf.Sin(i * Mathf.PI * 2f / sides * 3f + seed) + (i % 2 == 0 ? 0f : -0.07f) +
                                                     0.05f * (Hash(seed + (uint)i, (uint)(row / 2)) - 0.5f) + (row == 0 || row == rows ? -0.03f : 0f));
            Vector3 On(int row, int i)
            {
                float a = Mathf.PI * 2f * (i % sides) / sides;
                return foot + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Reach(i % sides, row) + Vector3.up * (height * row / rows);
            }
            Smooth(() =>
            {
                for (int row = 0; row < rows; row++)
                for (int i = 0; i < sides; i++)
                {
                    float a = Mathf.PI * 2f * (i + 0.5f) / sides;
                    Quad(new List<Vector3> { On(row, i), On(row, i + 1), On(row + 1, i + 1), On(row + 1, i) }, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), bark, 0f);
                }
            }, 24f);
            float[] rings = { 0.9f, 0.7f, 0.62f, 0.44f, 0.37f, 0.18f, 0.12f, 0f };
            foreach (int end in new[] { 0, 1 })
            {
                Vector3 up = end == 0 ? Vector3.down : Vector3.up, middle = foot + Vector3.up * (height * end);
                Vector3[] rim = Enumerable.Range(0, sides).Select(i => On(end * rows, i)).ToArray();
                Vector3 In(int which, int s) => which < 0 ? rim[s % sides] : middle - up * 0.012f + (rim[s % sides] - middle) * rings[which];
                // The bark's own edge first, then heartwood and rings by turns.
                for (int k = -1; k + 1 < rings.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    var corners = new List<Vector3> { In(k, i), In(k, i + 1), In(k + 1, i + 1) };
                    if (rings[k + 1] > 0f) corners.Add(In(k + 1, i));
                    Quad(corners, up, k < 0 ? bark : k % 2 == 0 ? heart : ring, 0f);
                }
            }
        }

        /// <summary>A twenty-sided lump about a centre, its corners pushed about by up to <paramref name="rough"/> of its size; with none, a ball.</summary>
        public void Blob(Vector3 centre, Vector3 size, string colour, uint seed, float rough = 0.2f, float glow = 0f, string second = null)
        {
            if (rough <= 0f && second == null)
            {
                Ball(centre, size, colour, glow);
                return;
            }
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
    }
}

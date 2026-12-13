using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// One mesh in the making: a palette colour on every corner, and in the first texture coordinate
    /// how much it glows and what it is finished in. Everything built here is drawn by one material
    /// (the Prop shader), so a prop is one mesh and one draw however many colours it has; or, in
    /// white or a shade of it, by one of the real materials (the Surface shader).
    ///
    /// This part is the joinery: faces, smoothing, what is closed and what is bevelled. The forms
    /// (turned, swept, stuffed) are in WorldShape.Forms.cs. Two rules keep things from looking
    /// made of boxes: nothing is left open, whichever way up it ends, and no edge is a bare corner:
    /// a box's are broken by a bevel that catches the light, and what is round is round.
    /// </summary>
    internal sealed partial class Shape
    {
        /// <summary>What the Prop shader draws a face as: the pixel grain, metal, or paint (smooth, no grain).</summary>
        public const float Grained = 0f, Metal = 1f, Painted = 2f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<Vector2> _glow = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();
        private Matrix4x4 _at = Matrix4x4.identity;
        private uint _face;
        private float _finish = -1f;
        private List<Facet> _smoothing;

        private struct Facet
        {
            public Vector3 A, B, C, Normal;
            public Color Colour;
            public float Glow, Finish;
        }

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

        /// <summary>Whether what is added now is part of one smooth surface.</summary>
        public bool Smoothing => _smoothing != null;

        /// <summary>What the pieces added next are finished in, until told otherwise. Brass is metal and the rest has the grain, unless this says.</summary>
        public Shape Finish(float finish = -1f)
        {
            _finish = finish;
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

        // ---- faces ----

        /// <summary>A flat face on those corners (convex, in order either way round), seen from the side away from <paramref name="inside"/>.</summary>
        public void Face(Vector3[] corners, Vector3 inside, string colour, float glow = 0f, bool bothSides = false)
        {
            Face(corners, inside, WorldArt.Colour(colour), glow, bothSides, FinishOf(colour));
        }

        /// <summary>As the other, in a colour made from the palette's (a blend of two of them).</summary>
        public void Face(Vector3[] corners, Vector3 inside, Color colour, float glow = 0f, bool bothSides = false, float finish = -1f)
        {
            var placed = new Vector3[corners.Length];
            for (int i = 0; i < corners.Length; i++) placed[i] = _at.MultiplyPoint3x4(corners[i]);
            Vector3 within = _at.MultiplyPoint3x4(inside);
            if (finish < 0f) finish = Mathf.Max(_finish, 0f);

            Vector3 normal = Vector3.zero;
            for (int i = 1; i + 1 < placed.Length && normal.sqrMagnitude < 1e-16f; i++)
                normal = Vector3.Cross(placed[i] - placed[0], placed[i + 1] - placed[0]);
            if (normal.sqrMagnitude < 1e-16f) return;
            normal.Normalize();
            bool flip = Vector3.Dot(normal, placed[0] - within) < 0f;
            if (flip) normal = -normal;

            if (_smoothing != null && !bothSides)
            {
                for (int i = 1; i + 1 < placed.Length; i++)
                {
                    Vector3 b = placed[flip ? i + 1 : i], c = placed[flip ? i : i + 1];
                    Vector3 own = Vector3.Cross(b - placed[0], c - placed[0]);
                    if (own.sqrMagnitude < 1e-18f) continue;
                    _smoothing.Add(new Facet { A = placed[0], B = b, C = c, Normal = own.normalized, Colour = colour, Glow = glow, Finish = finish });
                }
                return;
            }

            _face++;
            Color tint = Tinted(colour, normal, glow, _face);
            for (int side = 0; side < (bothSides ? 2 : 1); side++)
            {
                bool reversed = flip != (side == 1);
                int first = _vertices.Count;
                for (int i = 0; i < placed.Length; i++) Corner(placed[i], side == 0 ? normal : -normal, tint, glow, finish);
                for (int i = 1; i + 1 < placed.Length; i++)
                {
                    _triangles.Add(first);
                    _triangles.Add(first + (reversed ? i + 1 : i));
                    _triangles.Add(first + (reversed ? i : i + 1));
                }
            }
        }

        private float FinishOf(string colour)
        {
            return _finish >= 0f ? _finish : colour == "brass" ? Metal : Grained;
        }

        // A little light from above and a little chance, painted in: under one flat ambient
        // colour the faces of a thing would otherwise all be the same.
        private static Color Tinted(Color colour, Vector3 normal, float glow, uint face)
        {
            float lit = 0.84f + 0.16f * (0.5f + 0.5f * Vector3.Dot(normal, new Vector3(0.24f, 0.93f, -0.28f)));
            if (face > 0u) lit *= 0.96f + 0.04f * Hash(face, 77u);
            Color tint = colour.linear * (glow > 0f ? 1f : lit);
            tint.a = 1f;
            return tint;
        }

        private int Corner(Vector3 at, Vector3 normal, Color tint, float glow, float finish)
        {
            _vertices.Add(at);
            _normals.Add(normal);
            _colours.Add(tint);
            _glow.Add(new Vector2(glow, finish));
            return _vertices.Count - 1;
        }

        /// <summary>
        /// The faces added by <paramref name="build"/> are one surface: where two of them meet at less
        /// than <paramref name="crease"/> degrees the light runs on over the edge, and where they meet
        /// at more there is an edge.
        /// </summary>
        public Shape Smooth(Action build, float crease = 38f)
        {
            if (_smoothing != null)
            {
                build(); // already part of a surface
                return this;
            }
            _smoothing = new List<Facet>();
            build();
            List<Facet> facets = _smoothing;
            _smoothing = null;

            (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.x * 5000f), Mathf.RoundToInt(p.y * 5000f), Mathf.RoundToInt(p.z * 5000f));
            var meeting = new Dictionary<(int, int, int), List<(int facet, float angle)>>();
            for (int f = 0; f < facets.Count; f++)
            {
                Facet facet = facets[f];
                Vector3[] at = { facet.A, facet.B, facet.C };
                for (int k = 0; k < 3; k++)
                {
                    (int, int, int) key = Key(at[k]);
                    if (!meeting.TryGetValue(key, out List<(int, float)> here)) meeting[key] = here = new List<(int, float)>();
                    here.Add((f, Vector3.Angle(at[(k + 1) % 3] - at[k], at[(k + 2) % 3] - at[k])));
                }
            }

            float least = Mathf.Cos(crease * Mathf.Deg2Rad);
            var made = new Dictionary<((int, int, int) at, (int, int, int) normal, Color colour, float glow, float finish), int>();
            foreach (Facet facet in facets)
            {
                foreach (Vector3 at in new[] { facet.A, facet.B, facet.C })
                {
                    (int, int, int) key = Key(at);
                    Vector3 normal = Vector3.zero;
                    foreach ((int other, float angle) in meeting[key])
                        if (Vector3.Dot(facets[other].Normal, facet.Normal) >= least) normal += facets[other].Normal * angle;
                    normal = normal.sqrMagnitude < 1e-8f ? facet.Normal : normal.normalized;
                    var corner = (key, (Mathf.RoundToInt(normal.x * 200f), Mathf.RoundToInt(normal.y * 200f), Mathf.RoundToInt(normal.z * 200f)), facet.Colour, facet.Glow, facet.Finish);
                    if (!made.TryGetValue(corner, out int index))
                        made[corner] = index = Corner(at, normal, Tinted(facet.Colour, normal, facet.Glow, 0u), facet.Glow, facet.Finish);
                    _triangles.Add(index);
                }
            }
            return this;
        }

        // ---- boxes ----

        /// <summary>A box about a centre. <paramref name="taper"/> scales its top face in x and z. <paramref name="bevel"/> is how far its edges are broken; left out, it suits the box.</summary>
        public void Box(Vector3 centre, Vector3 size, string colour, float glow = 0f, float taper = 1f, float bevel = -1f)
        {
            Box(centre, size, WorldArt.Colour(colour), glow, taper, bevel, FinishOf(colour));
        }

        /// <summary>As the other, in a colour made from the palette's (a blend of two of them).</summary>
        public void Box(Vector3 centre, Vector3 size, Color colour, float glow = 0f, float taper = 1f, float bevel = -1f, float finish = -1f)
        {
            Vector3 h = size * 0.5f;
            var corner = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float k = (i & 2) != 0 ? taper : 1f;
                corner[i] = centre + new Vector3(((i & 1) != 0 ? h.x : -h.x) * k, (i & 2) != 0 ? h.y : -h.y, ((i & 4) != 0 ? h.z : -h.z) * k);
            }
            if (finish < 0f) finish = Mathf.Max(_finish, 0f);
            float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * Mathf.Min(1f, taper);
            if (bevel < 0f) bevel = Mathf.Min(0.016f, thin * 0.16f);
            if (bevel < 0.0012f) bevel = 0f;

            // Each face drawn in by the bevel, lit flat; the strips between them run from one face's
            // light to the next one's, so an edge reads as rounded for no more corners than a bare box has.
            int[][] faces = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 }, new[] { 2, 6, 7, 3 }, new[] { 0, 1, 5, 4 } };
            var index = new int[6, 8];
            Vector3 middle = _at.MultiplyPoint3x4(centre);
            bool mirrored = _at.determinant < 0f;
            for (int f = 0; f < 6; f++)
            {
                int[] face = faces[f];
                var at = new Vector3[4];
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = corner[face[k]], next = corner[face[(k + 1) % 4]] - p, last = corner[face[(k + 3) % 4]] - p;
                    at[k] = _at.MultiplyPoint3x4(p + Inset(next, bevel) + Inset(last, bevel));
                }
                Vector3 normal = Vector3.Cross(at[1] - at[0], at[2] - at[0]);
                if (normal.sqrMagnitude < 1e-16f) normal = Vector3.Cross(at[2] - at[0], at[3] - at[0]);
                normal.Normalize();
                if (Vector3.Dot(normal, at[0] - middle) < 0f) normal = -normal;
                Color tint = Tinted(colour, normal, glow, ++_face);
                for (int k = 0; k < 4; k++) index[f, face[k]] = Corner(at[k], normal, tint, glow, finish);
                Outward(middle, mirrored, index[f, face[0]], index[f, face[1]], index[f, face[2]]);
                Outward(middle, mirrored, index[f, face[0]], index[f, face[2]], index[f, face[3]]);
            }
            if (bevel <= 0f) return;
            for (int f = 0; f < 6; f++)
            for (int g = f + 1; g < 6; g++)
            {
                int[] both = faces[f].Intersect(faces[g]).ToArray();
                if (both.Length != 2) continue;
                Outward(middle, mirrored, index[f, both[0]], index[f, both[1]], index[g, both[1]]);
                Outward(middle, mirrored, index[f, both[0]], index[g, both[1]], index[g, both[0]]);
            }
            for (int c = 0; c < 8; c++)
            {
                int[] three = Enumerable.Range(0, 6).Where(f => faces[f].Contains(c)).ToArray();
                Outward(middle, mirrored, index[three[0], c], index[three[1], c], index[three[2], c]);
            }
        }

        private static Vector3 Inset(Vector3 along, float by)
        {
            float length = along.magnitude;
            return length < 1e-5f ? Vector3.zero : along * (Mathf.Min(by, length * 0.45f) / length);
        }

        /// <summary>A triangle on three corners there already are, seen from outside a convex thing about that middle.</summary>
        private void Outward(Vector3 middle, bool mirrored, int a, int b, int c)
        {
            Vector3 normal = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            if (normal.sqrMagnitude < 1e-18f) return;
            bool flip = Vector3.Dot(normal, (_vertices[a] + _vertices[b] + _vertices[c]) / 3f - middle) < 0f;
            _triangles.Add(a);
            _triangles.Add(flip ? c : b);
            _triangles.Add(flip ? b : c);
        }

        // ---- the mesh ----

        public int Triangles => _triangles.Count / 3;

        /// <summary>
        /// Darkens each corner by how much of what is above it the rest of the mesh hides, with the
        /// floor at y = 0 counted: what is tucked in is dark, as under a cushion. For things that
        /// are built finely enough for their corners to carry it. <paramref name="others"/> are the
        /// rest of the thing, in other materials.
        /// </summary>
        public Shape Shade(float reach = 0.35f, float strength = 0.75f, bool floor = true, params Shape[] others)
        {
            const int rays = 40;
            var corners = others.Where(other => other != this).Append(this).SelectMany(shape => shape._triangles.Select(i => shape._vertices[i])).ToArray();
            int count = corners.Length / 3;
            var lows = new Vector3[count];
            var highs = new Vector3[count];
            for (int t = 0; t < count; t++)
            {
                lows[t] = Vector3.Min(corners[t * 3], Vector3.Min(corners[t * 3 + 1], corners[t * 3 + 2]));
                highs[t] = Vector3.Max(corners[t * 3], Vector3.Max(corners[t * 3 + 1], corners[t * 3 + 2]));
            }
            var known = new Dictionary<(Vector3, Vector3), float>();
            for (int v = 0; v < _vertices.Count; v++)
            {
                if (_glow[v].x > 0f) continue;
                Vector3 normal = _normals[v], from = _vertices[v] + normal * 0.004f;
                if (!known.TryGetValue((_vertices[v], normal), out float open))
                {
                    var near = new List<int>();
                    for (int t = 0; t < count; t++)
                    {
                        Vector3 low = lows[t], high = highs[t];
                        if (low.x < from.x + reach && high.x > from.x - reach && low.y < from.y + reach && high.y > from.y - reach && low.z < from.z + reach && high.z > from.z - reach) near.Add(t);
                    }
                    Vector3 side = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(normal, side);
                    float hidden = 0f;
                    for (int r = 0; r < rays; r++)
                    {
                        // Evenly over the half sphere, more of them straight out (the cosine's own share).
                        float away = Mathf.Sqrt((r + 0.5f) / rays), turn = r * 2.399963f;
                        Vector3 ray = side * (away * Mathf.Cos(turn)) + other * (away * Mathf.Sin(turn)) + normal * Mathf.Sqrt(1f - away * away);
                        float met = reach;
                        if (floor && ray.y < -1e-4f) met = Mathf.Min(met, Mathf.Max(0f, -from.y / ray.y));
                        foreach (int t in near) met = Mathf.Min(met, Hits(from, ray, corners[t * 3], corners[t * 3 + 1], corners[t * 3 + 2]));
                        hidden += 1f - met / reach;
                    }
                    open = 1f - strength * hidden / rays;
                    known[(_vertices[v], normal)] = open;
                }
                Color tint = _colours[v] * open;
                tint.a = 1f;
                _colours[v] = tint;
            }
            return this;
        }

        private static float Hits(Vector3 from, Vector3 ray, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, p = Vector3.Cross(ray, ac);
            float det = Vector3.Dot(ab, p);
            if (Mathf.Abs(det) < 1e-9f) return float.MaxValue;
            Vector3 s = from - a;
            float u = Vector3.Dot(s, p) / det;
            if (u < 0f || u > 1f) return float.MaxValue;
            Vector3 q = Vector3.Cross(s, ab);
            float v = Vector3.Dot(ray, q) / det;
            if (v < 0f || u + v > 1f) return float.MaxValue;
            float t = Vector3.Dot(ac, q) / det;
            return t > 1e-4f ? t : float.MaxValue;
        }

        /// <summary>Writes the mesh into the package, over the one of that name if there is one.</summary>
        public Mesh Save(string name)
        {
            string path = $"{WorldArt.Root}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = name };

            mesh.Clear();
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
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
}

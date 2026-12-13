using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Finds surfaces that fight for the same depth: two faces of different things that lie in
    /// the same plane, or within <see cref="Gap"/> of it, face the same way and overlap. Up close
    /// one of them wins by a hair; from across the plaza neither does, and the two flicker
    /// through each other. A still taken from one place shows the winner and hides the fight,
    /// so this reads the scene's triangles instead of looking at it.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldSurfaces.Report
    ///
    /// What is not a fight:
    /// - two faces drawn with the same material where that material looks the same at the same
    ///   place whichever mesh it is on (a colour, or stone laid by world position);
    /// - two faces whose materials are lifted by different amounts (<see cref="LiftOf"/>), the
    ///   nearer one the more: the shader pulls a lifted face towards the eye by steps of the
    ///   depth buffer, which is what a thing lying on a surface needs at every distance, and
    ///   what no gap gives;
    /// - two faces neither of which writes depth (two glows): each is drawn whole;
    /// - two faces with something solid over the nearer one (the undersides of two floors, both
    ///   in the ground): a box or a cylinder that is drawn opaque;
    /// - two things that are never shown together: the two sides of one switch, or two of the
    ///   three stretches of a range.
    ///
    /// Two faces a hair apart (not in one plane, but within the gap) only flicker from far off,
    /// and from far off a small thing is a few pixels: such a pair has to share more, in
    /// proportion to how far apart the faces are, before it counts (<see cref="Far"/>).
    /// </summary>
    public static class WorldSurfaces
    {
        /// <summary>Metres between two overlapping faces under which they count as fighting.</summary>
        public const float Gap = 0.02f;

        /// <summary>Square metres two faces in one plane have to share before it is worth a word.</summary>
        public const float Area = 0.0004f;

        /// <summary>Metres under which two faces are in one plane, and fight from any distance.</summary>
        public const float Flush = 0.002f;

        /// <summary>
        /// Square metres two faces must share for each metre they are apart, when they are not
        /// flush. On a headset's depth buffer two faces g apart start to flicker some
        /// sqrt(84000 g) metres off; three pixels square at that distance is 0.57 g square metres.
        /// </summary>
        public const float Far = 0.57f;

        /// <summary>The property a material says its lift with: 0 for a surface, less for what lies on one.</summary>
        public const string Lift = "_Lift";

        public sealed class Fight
        {
            public string First;
            public string Second;
            public string Materials;
            public float Shared;
            public float Apart;

            /// <summary>Which way the first pair of their faces looks, and how far along that way it lies.</summary>
            public string Where;

            /// <summary>The part of what they share that is flush, and the part that is only near, with the least distance of that part.</summary>
            public float SharedFlush, SharedNear, NearApart = float.MaxValue;
        }

        private struct Face
        {
            public int Owner;
            public Vector3 Normal;
            public float Distance;
            public Vector3 Middle;
            public Vector2 A, B, C;
            public Vector2 Min, Max;

            /// <summary>For a prop in metal or paint, which have no grain, the colour it is all over; otherwise nothing.</summary>
            public Color32? Plain;
        }

        private sealed class Owner
        {
            public string Path;
            public Material Material;
            public float Lift;
            public bool Words;
            public bool WritesDepth;
            public HashSet<(int, int)> Sides;
        }

        /// <summary>A box or an upright cylinder drawn opaque: nothing inside it is seen.</summary>
        private struct Solid
        {
            public Matrix4x4 ToLocal;
            public bool Round;
            public Bounds Box;

            /// <summary>Half the mesh's own size: a cylinder's radius and half its height, a box's half sides.</summary>
            public Vector3 Half;
        }

        public static string Report()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            List<Fight> fights = Find(scene);
            var lines = new List<string> { $"surfaces: {fights.Count} pairs of things fight for the same depth" };
            lines.AddRange(fights.Select(Describe));
            return string.Join("\n", lines);
        }

        /// <summary>The same, and for the pairs whose paths hold the given text, which faces it is: which way they look and where.</summary>
        public static string Explain(string part)
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            // Walking the world lays its ways out, as the check itself does.
            foreach (var _ in WorldChecks.Walks(scene)) { }
            Told = new List<string>();
            Telling = part;
            try
            {
                List<Fight> fights = Find(scene);
                return string.Join("\n", fights.Where(fight => (fight.First + " | " + fight.Second).Contains(part)).Select(Describe).Concat(Told.Take(200)));
            }
            finally
            {
                Telling = null;
                Told = null;
            }
        }

        private static List<string> Probe;
        private static string Telling;
        private static List<string> Told;

        /// <summary>
        /// Tries the check on a scene made for it: two boxes of two colours with their tops in one
        /// plane and half over each other are a fight; lift the one and they are not; stand a
        /// third box on the place and they are not either. A check that found nothing in the
        /// world would otherwise look the same as a check that could find nothing.
        /// </summary>
        public static bool Proves()
        {
            Scene before = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var made = new List<UnityEngine.Object>();
            try
            {
                Shader standard = Shader.Find("Standard"), stone = Shader.Find("Wirenook/World/Stone");
                var red = new Material(standard) { name = "proof-red", color = Color.red };
                var blue = new Material(standard) { name = "proof-blue", color = Color.blue };
                var laid = new Material(stone) { name = "proof-laid" };
                laid.SetFloat(Lift, -1f);
                made.AddRange(new UnityEngine.Object[] { red, blue, laid });

                GameObject Box(string name, Material material, Vector3 at, Vector3 size)
                {
                    GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = name;
                    SceneManager.MoveGameObjectToScene(box, scene);
                    box.transform.position = at;
                    box.transform.localScale = size;
                    box.GetComponent<MeshRenderer>().sharedMaterial = material;
                    return box;
                }

                GameObject one = Box("One", red, new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f));
                // Narrower front to back, so that only their tops share a plane.
                GameObject other = Box("Other", blue, new Vector3(1f, 0.75f, 0f), new Vector3(2f, 0.5f, 1.6f));
                bool fights = Find(scene).Count == 1;

                other.GetComponent<MeshRenderer>().sharedMaterial = laid;
                bool lifted = Find(scene).Count == 0;

                other.GetComponent<MeshRenderer>().sharedMaterial = blue;
                Box("Cover", red, new Vector3(0.5f, 1.5f, 0f), new Vector3(1f, 1f, 2f));
                bool covered = Find(scene).Count == 0;

                // A hair apart instead of flush: still a fight, the faces being two metres square.
                UnityEngine.Object.DestroyImmediate(scene.GetRootGameObjects().First(root => root.name == "Cover"));
                other.transform.position = new Vector3(1f, 0.755f, 0f);
                bool near = Find(scene).Count == 1;
                return fights && lifted && covered && near;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                foreach (UnityEngine.Object thing in made) UnityEngine.Object.DestroyImmediate(thing);
                if (before.IsValid()) SceneManager.SetActiveScene(before);
            }
        }

        public static string Describe(Fight fight)
        {
            return $"{fight.Shared:0.000} m2, {fight.Apart * 1000f:0.0} mm apart: {fight.First} | {fight.Second} ({fight.Materials}), {fight.Where}";
        }

        /// <summary>How far towards the eye a material's shader pulls it. The text shader always does.</summary>
        public static float LiftOf(Material material)
        {
            if (material == null) return 0f;
            if (material.shader != null && material.shader.name == "Wirenook/World/Text") return WorldKit.LiftWords;
            return material.HasProperty(Lift) ? material.GetFloat(Lift) : 0f;
        }

        private static bool WritesDepth(Material material)
        {
            if (material.shader != null && material.shader.name == "Wirenook/World/Text") return false;
            return !material.HasProperty("_ZWrite") || material.GetFloat("_ZWrite") > 0.5f;
        }

        public static List<Fight> Find(Scene scene)
        {
            var owners = new List<Owner>();
            var faces = new List<Face>();
            var solids = new List<Solid>();
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"), cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");

            // The two sides of a switch are never drawn together. Each side is numbered; things
            // under a side carry its number, and two things carrying the two numbers of one
            // switch are passed over.
            // A switch has two sides, and a range three stretches; each is numbered (twice the
            // switch's number for its sides, one more for its stretches), and two things are
            // passed over when they carry different parts under one number.
            var sides = new Dictionary<Transform, (int, int)>();
            int switches = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SkillToggle toggle in root.GetComponentsInChildren<SkillToggle>(true))
                {
                    switches++;
                    GameObject[][] parts = { toggle.whenComplete, toggle.whenIncomplete, toggle.belowRange, toggle.insideRange, toggle.aboveRange };
                    for (int part = 0; part < parts.Length; part++)
                    {
                        foreach (GameObject shown in parts[part] ?? new GameObject[0])
                            if (shown != null) sides[shown.transform] = (switches * 2 + (part < 2 ? 0 : 1), part);
                    }
                }
            }

            // Of the things a piece of hall might have, it has one (Islands.Dress).
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform group in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!group.name.StartsWith("Pick", StringComparison.Ordinal)) continue;
                    switches++;
                    for (int choice = 0; choice < group.childCount; choice++) sides[group.GetChild(choice)] = (switches * 2, choice);
                }
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (WorldKit.IsFar(renderer)) continue;
                    if (!renderer.enabled || renderer.CompareTag("EditorOnly")) continue;
                    Material material = renderer.sharedMaterial;
                    if (material == null) continue;
                    // Fog has no surface: on a computer its mesh is only where to look, and a sheet of it says itself that it lies over.
                    if (material.shader.name == "Wirenook/World/Fog") continue;

                    var held = new HashSet<(int, int)>();
                    for (Transform at = renderer.transform; at != null; at = at.parent)
                        if (sides.TryGetValue(at, out (int, int) side)) held.Add(side);

                    var owner = new Owner
                    {
                        Path = WorldKit.Path(renderer.gameObject),
                        Material = material,
                        Lift = LiftOf(material),
                        Words = renderer.GetComponent<TextMesh>() != null,
                        WritesDepth = WritesDepth(material),
                        Sides = held,
                    };
                    int index = owners.Count;
                    owners.Add(owner);

                    bool bothSides = material.HasProperty("_Cull") && material.GetFloat("_Cull") < 0.5f;
                    Matrix4x4 place = renderer.transform.localToWorldMatrix;
                    if (owner.Words)
                    {
                        // Words are a mesh Unity makes as it draws; their box stands in for them.
                        Bounds box = renderer.localBounds;
                        if (box.size.x <= 0f || box.size.y <= 0f) continue;
                        Vector3 a = place.MultiplyPoint3x4(new Vector3(box.min.x, box.min.y, box.center.z));
                        Vector3 b = place.MultiplyPoint3x4(new Vector3(box.max.x, box.min.y, box.center.z));
                        Vector3 c = place.MultiplyPoint3x4(new Vector3(box.max.x, box.max.y, box.center.z));
                        Vector3 d = place.MultiplyPoint3x4(new Vector3(box.min.x, box.max.y, box.center.z));
                        Add(faces, index, a, c, b, false);
                        Add(faces, index, a, d, c, false);
                        continue;
                    }

                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null) continue;

                    Mesh shape = filter.sharedMesh;
                    if ((shape == cube || shape == cylinder) && owner.WritesDepth && !bothSides && material.renderQueue < 2450 &&
                        renderer.gameObject.activeInHierarchy && held.Count == 0)
                    {
                        solids.Add(new Solid
                        {
                            ToLocal = renderer.transform.worldToLocalMatrix,
                            Round = shape == cylinder,
                            Box = renderer.bounds,
                            Half = shape.bounds.extents,
                        });
                    }

                    Vector3[] vertices = filter.sharedMesh.vertices;
                    int[] triangles = filter.sharedMesh.triangles;
                    var placed = new Vector3[vertices.Length];
                    for (int i = 0; i < vertices.Length; i++) placed[i] = place.MultiplyPoint3x4(vertices[i]);
                    bool mirrored = place.determinant < 0f;
                    Color32[] colours = material.shader.name == "Wirenook/World/Prop" ? shape.colors32 : new Color32[0];
                    Vector2[] finishes = colours.Length > 0 ? shape.uv : new Vector2[0];
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                    {
                        Color32? plain = null;
                        if (finishes.Length == vertices.Length && Enumerable.Range(i, 3).All(k => finishes[triangles[k]].y > 0.5f && Alike(colours[triangles[k]], colours[triangles[i]])))
                            plain = colours[triangles[i]];
                        Vector3 a = placed[triangles[i]], b = placed[triangles[mirrored ? i + 2 : i + 1]], c = placed[triangles[mirrored ? i + 1 : i + 2]];
                        Add(faces, index, a, b, c, bothSides, plain);
                    }
                }
            }

            // Faces that could share a plane are put together: by which way they face, to a
            // degree or so, and how far along that way they lie, to the gap. A face is entered
            // under its own slab and the next, so two within the gap always meet in one.
            var slabs = new Dictionary<(int, int, int, int), List<int>>();
            for (int i = 0; i < faces.Count; i++)
            {
                Face face = faces[i];
                int nx = Mathf.RoundToInt(face.Normal.x * 64f), ny = Mathf.RoundToInt(face.Normal.y * 64f), nz = Mathf.RoundToInt(face.Normal.z * 64f);
                int slab = Mathf.FloorToInt(face.Distance / Gap);
                for (int step = 0; step <= 1; step++)
                {
                    var key = (nx, ny, nz, slab + step);
                    if (!slabs.TryGetValue(key, out List<int> list)) slabs[key] = list = new List<int>();
                    list.Add(i);
                }
            }

            var found = new Dictionary<(int, int), Fight>();
            var seen = new HashSet<(int, int)>();
            foreach (List<int> list in slabs.Values)
            {
                // In order along the plane, so that a face is only held against those it reaches.
                list.Sort((a, b) => faces[a].Min.x != faces[b].Min.x ? faces[a].Min.x.CompareTo(faces[b].Min.x) : a.CompareTo(b));
                for (int i = 0; i < list.Count; i++)
                {
                    Face one = faces[list[i]];
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        Face other = faces[list[j]];
                        if (other.Min.x >= one.Max.x) break;
                        if (one.Owner == other.Owner) continue;
                        // Measured at the other face and not from the origin, a hundred metres from which
                        // two faces a hair out of parallel seem nowhere near where they are.
                        float beyond = Vector3.Dot(one.Normal, other.Middle) - one.Distance, apart = Mathf.Abs(beyond);
                        // A hair under the gap: a floor at four centimetres and one at six are two apart, give or take a float.
                        if (apart >= Gap - 0.0002f) continue;
                        if (one.Max.x <= other.Min.x || other.Max.x <= one.Min.x || one.Max.y <= other.Min.y || other.Max.y <= one.Min.y) continue;
                        if (Vector3.Dot(one.Normal, other.Normal) < 0.9995f) continue;
                        if (!seen.Add((Mathf.Min(list[i], list[j]), Mathf.Max(list[i], list[j])))) continue;

                        Owner first = owners[one.Owner], second = owners[other.Owner];
                        // The one further along the way both face is the nearer to whoever looks at them.
                        bool firstNearer = beyond <= 0f;
                        if (Settled(firstNearer ? first : second, firstNearer ? second : first, apart)) continue;
                        // One colour on both, in one material: whichever wins, it is the same.
                        if (first.Material == second.Material && one.Plain.HasValue && other.Plain.HasValue && Alike(one.Plain.Value, other.Plain.Value)) continue;

                        Probe = Telling != null && (first.Path + " | " + second.Path + " | " + first.Path).Contains(Telling) ? Told : null;
                        float shared = Shared(one, other, firstNearer ? one : other, solids);
                        Probe = null;
                        if (shared <= 0f) continue;
                        var pair = (Mathf.Min(one.Owner, other.Owner), Mathf.Max(one.Owner, other.Owner));
                        if (!found.TryGetValue(pair, out Fight fight))
                        {
                            Owner low = owners[pair.Item1], high = owners[pair.Item2];
                            found[pair] = fight = new Fight
                            {
                                First = low.Path,
                                Second = high.Path,
                                Materials = low.Material.name + (low.Lift != 0f ? " lift " + low.Lift : "") + ", " +
                                            high.Material.name + (high.Lift != 0f ? " lift " + high.Lift : ""),
                                Apart = apart,
                                Where = $"facing {one.Normal:0.00}, {one.Distance:0.00} along it",
                            };
                        }

                        if (Telling != null && (fight.First + " | " + fight.Second).Contains(Telling))
                            Told.Add($"  {shared:0.0000} m2, {apart * 1000f:0.0} mm, facing {one.Normal:0.00}, {one.Distance:0.000} along it; within {one.Min:0.00}..{one.Max:0.00}{(one.Plain.HasValue ? ", all " + one.Plain.Value : "")}{(other.Plain.HasValue ? " on " + other.Plain.Value : "")}");

                        fight.Shared += shared;
                        fight.Apart = Mathf.Min(fight.Apart, apart);
                        if (apart < Flush)
                        {
                            fight.SharedFlush += shared;
                        }
                        else
                        {
                            fight.SharedNear += shared;
                            fight.NearApart = Mathf.Min(fight.NearApart, apart);
                        }
                    }
                }
            }

            return found.Values.Where(fight => fight.SharedFlush >= Area || fight.SharedNear >= Mathf.Max(Area, Far * fight.NearApart))
                .OrderByDescending(fight => fight.Shared)
                .ThenBy(fight => fight.First, StringComparer.Ordinal)
                .ThenBy(fight => fight.Second, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>The same colour but for the shade a corner has by which way it looks (Shape's tint).</summary>
        private static bool Alike(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 24;
        }

        /// <summary>Whether two things can lie in one plane, the first of them the nearer, without anybody seeing a fight.</summary>
        private static bool Settled(Owner nearer, Owner farther, float apart)
        {
            if (!nearer.WritesDepth && !farther.WritesDepth) return true;
            // A lift settles it when it is the nearer face that is lifted more; in one plane, either.
            if (nearer.Lift < farther.Lift || (nearer.Lift > farther.Lift && apart < 0.0005f)) return true;
            // A glow or a word behind something by a hair is lifted and writes no depth: far off
            // it is drawn over that thing, which it lights or labels anyway, and never flickers with it.
            if (farther.Lift < nearer.Lift && !farther.WritesDepth) return true;
            if (nearer.Sides.Any(side => farther.Sides.Any(other => other.Item1 == side.Item1 && other.Item2 != side.Item2))) return true;
            if (nearer.Material != farther.Material || nearer.Words || farther.Words) return false;

            // The same material on both: no fight shows if it draws the same thing at the same
            // place on either mesh. Stone is laid by world position; a colour with no picture is
            // the same everywhere. A prop has its colours in its mesh, and a picture goes by the
            // coordinates of the mesh it is on.
            string shader = nearer.Material.shader.name;
            if (shader == "Wirenook/World/Stone" || (shader == "Wirenook/World/Surface" && nearer.Material.GetFloat("_Regards") < 0.5f)) return true;
            return shader != "Wirenook/World/Prop" && (!nearer.Material.HasProperty("_MainTex") || nearer.Material.mainTexture == null);
        }

        private static void Add(List<Face> faces, int owner, Vector3 a, Vector3 b, Vector3 c, bool bothSides, Color32? plain = null)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            float size = normal.magnitude;
            if (size < 1e-8f) return;
            normal /= size;
            Face face = Flat(owner, normal, a, b, c);
            face.Plain = plain;
            faces.Add(face);
            if (!bothSides) return;
            face = Flat(owner, -normal, a, c, b);
            face.Plain = plain;
            faces.Add(face);
        }

        /// <summary>Two axes across a plane, chosen from its normal to a degree or so, so that every face of a plane is laid out on the same pair.</summary>
        private static void Axes(Vector3 normal, out Vector3 rounded, out Vector3 across, out Vector3 along)
        {
            rounded = new Vector3(Mathf.Round(normal.x * 64f), Mathf.Round(normal.y * 64f), Mathf.Round(normal.z * 64f)).normalized;
            across = Mathf.Abs(rounded.y) < 0.9f ? Vector3.Cross(Vector3.up, rounded).normalized : Vector3.Cross(Vector3.right, rounded).normalized;
            along = Vector3.Cross(rounded, across);
        }

        private static Face Flat(int owner, Vector3 normal, Vector3 a, Vector3 b, Vector3 c)
        {
            Axes(normal, out _, out Vector3 across, out Vector3 along);
            var face = new Face
            {
                Owner = owner,
                Normal = normal,
                Distance = Vector3.Dot(normal, a),
                Middle = (a + b + c) / 3f,
                A = new Vector2(Vector3.Dot(a, across), Vector3.Dot(a, along)),
                B = new Vector2(Vector3.Dot(b, across), Vector3.Dot(b, along)),
                C = new Vector2(Vector3.Dot(c, across), Vector3.Dot(c, along)),
            };
            face.Min = Vector2.Min(face.A, Vector2.Min(face.B, face.C));
            face.Max = Vector2.Max(face.A, Vector2.Max(face.B, face.C));
            return face;
        }

        /// <summary>
        /// The area two triangles laid out on one plane have in common and that can be seen: one
        /// is cut by each edge of the other, and what is left is tried at a handful of points, a
        /// millimetre off the nearer face, for being inside something solid.
        /// </summary>
        private static float Shared(Face one, Face other, Face nearer, List<Solid> solids)
        {
            var shape = new List<Vector2> { one.A, one.B, one.C };
            Vector2[] cutter = { other.A, other.B, other.C };
            float turn = Cross(cutter[1] - cutter[0], cutter[2] - cutter[0]);
            if (Mathf.Abs(turn) < 1e-10f) return 0f;
            for (int edge = 0; edge < 3 && shape.Count > 0; edge++)
            {
                Vector2 from = cutter[edge], to = cutter[(edge + 1) % 3];
                var kept = new List<Vector2>();
                for (int i = 0; i < shape.Count; i++)
                {
                    Vector2 here = shape[i], next = shape[(i + 1) % shape.Count];
                    float sideHere = Cross(to - from, here - from) * Mathf.Sign(turn);
                    float sideNext = Cross(to - from, next - from) * Mathf.Sign(turn);
                    if (sideHere >= 0f) kept.Add(here);
                    if (sideHere >= 0f != sideNext >= 0f)
                        kept.Add(here + (next - here) * (sideHere / (sideHere - sideNext)));
                }

                shape = kept;
            }

            if (shape.Count < 3) return 0f;
            float twice = 0f;
            for (int i = 0; i < shape.Count; i++) twice += Cross(shape[i], shape[(i + 1) % shape.Count]);
            float area = Mathf.Abs(twice) * 0.5f;
            if (area <= 0f) return 0f;

            Axes(nearer.Normal, out Vector3 rounded, out Vector3 across, out Vector3 along);
            Vector2 middle = Vector2.zero;
            foreach (Vector2 corner in shape) middle += corner;
            middle /= shape.Count;
            var points = new List<Vector2> { middle };
            foreach (Vector2 corner in shape)
            {
                points.Add(Vector2.Lerp(middle, corner, 0.5f));
                points.Add(Vector2.Lerp(middle, corner, 0.9f));
            }

            float lean = Mathf.Max(Vector3.Dot(nearer.Normal, rounded), 0.5f);
            int open = 0;
            foreach (Vector2 point in points)
            {
                // Back onto the plane of the nearer face, then a millimetre out of it.
                Vector3 inPlane = across * point.x + along * point.y;
                float height = (nearer.Distance - Vector3.Dot(nearer.Normal, inPlane)) / lean;
                bool inside = Inside(inPlane + rounded * height + nearer.Normal * 0.001f, solids);
                if (!inside) open++;
                if (Probe != null && Probe.Count < 40) Probe.Add($"    point {(inPlane + rounded * height + nearer.Normal * 0.001f):0.0000} inside {inside}; nearer at {nearer.Distance:0.0000} facing {nearer.Normal:0.000}");
            }

            return area * open / points.Count;
        }

        private static bool Inside(Vector3 point, List<Solid> solids)
        {
            foreach (Solid solid in solids)
            {
                if (!solid.Box.Contains(point)) continue;
                Vector3 local = solid.ToLocal.MultiplyPoint3x4(point);
                if (solid.Round)
                {
                    // A little inside its round: the mesh is flat-sided, and the flats lie inside the circle.
                    float radius = solid.Half.x * 0.985f;
                    if (Mathf.Abs(local.y) <= solid.Half.y && local.x * local.x + local.z * local.z <= radius * radius) return true;
                }
                else if (Mathf.Abs(local.x) <= solid.Half.x && Mathf.Abs(local.y) <= solid.Half.y && Mathf.Abs(local.z) <= solid.Half.z)
                {
                    return true;
                }
            }

            return false;
        }

        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }
    }
}

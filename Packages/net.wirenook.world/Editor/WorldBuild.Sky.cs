using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>Where the world's far things are centred: the middle of the mountains' ring.</summary>
        private static readonly Vector3 HorizonCentre = new Vector3(0f, 0f, 8f);

        /// <summary>
        /// What is seen past the mountains: the sky (a shader with no picture wrapped round it, so
        /// no seam and no pinch overhead), a ring of far hills on the horizon, the ground run on out
        /// under them so there is no edge anywhere, and clouds drifting slowly round.
        /// </summary>
        private static void Sky(WorldKit kit, GameObject world)
        {
            // Not "sky.mat": that is the palette colour of the same name (SKILL.md).
            string path = WorldArt.Root + "/Materials/night-sky.mat";
            Shader night = Shader.Find("Wirenook/World/NightSky");
            if (night == null) throw new InvalidOperationException("the NightSky shader is missing");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(night) { name = "night-sky" };
                AssetDatabase.CreateAsset(sky, path);
            }

            if (sky.shader != night) sky.shader = night;
            // Whatever the panorama left behind on the material is of no use to this shader.
            foreach (string name in sky.GetTexturePropertyNames())
                if (name != "_MoonTex") sky.SetTexture(name, null);
            sky.shaderKeywords = new string[0];
            sky.SetColor("_Below", Color.Lerp(WorldArt.Colour("night-1"), WorldArt.Colour("night-4"), 0.5f));
            sky.SetColor("_Horizon", WorldArt.Colour("indigo"));
            sky.SetColor("_Middle", WorldArt.Colour("night-2"));
            sky.SetColor("_Zenith", WorldArt.Colour("night-0"));
            sky.SetColor("_Star", WorldArt.Colour("panel-strong"));
            sky.SetFloat("_StarCells", 150f);
            sky.SetFloat("_StarShare", 0.12f);
            sky.SetTexture("_MoonTex", WorldArt.Load("moon"));
            // In the north, 28 degrees up, as the panorama had it; the picture's disc is nine degrees across the middle.
            sky.SetVector("_MoonDir", new Vector4(0f, Mathf.Sin(28f * Mathf.Deg2Rad), Mathf.Cos(28f * Mathf.Deg2Rad), 0f));
            sky.SetFloat("_MoonSize", 9f / 0.82f * Mathf.Deg2Rad);
            sky.SetColor("_MoonGlow", WorldArt.Colour("indigo") * 0.35f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            GameObject far = kit.Node(world, "Horizon");
            Material distant = DistantMaterial(kit, "distant", 0f);
            kit.Drawn(far, "Far Hills", FarHills(), distant, Vector3.zero);
            kit.Drawn(far, "Far Ground", FarGround(), distant, Vector3.zero);
            // About a turn in three hours: seen to move if watched, never noticed otherwise.
            // Both sides: a few of the clouds' bent quads come out facing in once split into triangles.
            kit.Drawn(far, "Clouds", Clouds(), DistantMaterial(kit, "clouds", 0.033f, true), Vector3.zero);
        }

        private static Material DistantMaterial(WorldKit kit, string name, float drift, bool bothSides = false)
        {
            Material material = kit.Shaded(name, "Wirenook/World/Distant");
            material.SetFloat("_Drift", drift);
            material.SetColor("_Tint", Color.white);
            material.SetFloat("_Cull", (float)(bothSides ? CullMode.Off : CullMode.Back));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// A ring of low hills 230 to 290 m out, 64 of them side by side, each its own height:
        /// a dark crest over a lighter foot that runs down into the ground beyond the map.
        /// </summary>
        private static Mesh FarHills()
        {
            var shape = new Shape();
            const int segments = 64;
            var foot = new Vector3[segments];
            var crest = new Vector3[segments];
            var back = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = (i + 0.5f * Shape.Hash((uint)i, 301u)) * Mathf.PI * 2f / segments;
                var outward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                float reach = 232f + Shape.Hash((uint)i, 302u) * 26f;
                float high = 6f + Shape.Hash((uint)i, 303u) * Shape.Hash((uint)i, 304u) * 18f;
                foot[i] = HorizonCentre + outward * reach + Vector3.down * 1.2f;
                crest[i] = HorizonCentre + outward * (reach + 14f + high * 0.6f) + Vector3.up * high;
                back[i] = HorizonCentre + outward * (reach + 40f + high) + Vector3.down * 1.2f;
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                Vector3 middleFoot = (foot[i] + crest[i]) * 0.5f, middleNext = (foot[next] + crest[next]) * 0.5f;
                // Behind the near slope is out and down from it; behind the far slope, in and down.
                Vector3 behind = crest[i] + (crest[i] - HorizonCentre).normalized * 60f + Vector3.down * 80f;
                Vector3 within = HorizonCentre + Vector3.down * 50f;
                // The slope facing the world in two bands, the lower lighter (the haze at the foot).
                shape.Face(new[] { foot[i], foot[next], middleNext, middleFoot }, behind, "night-4");
                shape.Face(new[] { middleFoot, middleNext, crest[next], crest[i] }, behind, "night-2");
                // The far slope, for whoever flies high enough to see over.
                shape.Face(new[] { crest[i], crest[next], back[next], back[i] }, within, "night-1");
            }

            return shape.Save("far-hills");
        }

        /// <summary>The ground beyond the map's: a flat ring a metre under it, from inside its edge out under the hills.</summary>
        private static Mesh FarGround()
        {
            var shape = new Shape();
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                var outA = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var outB = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
                Vector3 down = Vector3.down * 1f;
                shape.Face(new[]
                {
                    HorizonCentre + outA * 132f + down, HorizonCentre + outB * 132f + down,
                    HorizonCentre + outB * 300f + down, HorizonCentre + outA * 300f + down,
                }, HorizonCentre + Vector3.down * 10f, "night-1");
            }

            return shape.Save("far-ground");
        }

        /// <summary>
        /// Ten clouds 90 to 170 m out and 45 to 70 m up, 20 to 35 m long, one mesh: KayKit's (CC0) two low-poly
        /// clouds, read from their OBJ files in Meshes~, each placed, turned and sized by a hash,
        /// light grey-violet on top and darker beneath.
        /// </summary>
        private static Mesh Clouds()
        {
            List<Vector3[]> big = ReadObj("cloud_big.obj"), small = ReadObj("cloud_small.obj");
            var shape = new Shape();
            for (uint i = 0; i < 10u; i++)
            {
                float angle = (i * 36f + Shape.Hash(i, 311u) * 24f) * Mathf.Deg2Rad;
                float reach = 90f + Shape.Hash(i, 312u) * 80f;
                float high = 45f + Shape.Hash(i, 313u) * 25f;
                List<Vector3[]> faces = i % 3u == 2u ? small : big;
                float size = (i % 3u == 2u ? 7f : 5.5f) + Shape.Hash(i, 314u) * 3f;
                var at = HorizonCentre + new Vector3(Mathf.Sin(angle) * reach, high, Mathf.Cos(angle) * reach);
                Quaternion turn = Quaternion.Euler(0f, Shape.Hash(i, 315u) * 360f, 0f);
                foreach (Vector3[] face in faces)
                {
                    var corners = new Vector3[face.Length];
                    Vector3 centroid = Vector3.zero;
                    for (int c = 0; c < face.Length; c++)
                    {
                        corners[c] = at + turn * Vector3.Scale(face[c] * size, new Vector3(1f, 0.7f, 1f));
                        centroid += corners[c];
                    }

                    centroid /= face.Length;
                    // The OBJ's winding says which side is out (anticlockwise, right-handed; mirrored on
                    // reading, which turns it round). Newell's sum over every edge, not the first corner's
                    // cross product, which a face bent at that corner gets backwards.
                    Vector3 normal = Vector3.zero;
                    for (int c = 0; c < corners.Length; c++)
                    {
                        Vector3 here = corners[c], next = corners[(c + 1) % corners.Length];
                        normal += new Vector3((here.y - next.y) * (here.z + next.z), (here.z - next.z) * (here.x + next.x), (here.x - next.x) * (here.y + next.y));
                    }
                    normal = -normal.normalized;
                    shape.Face(corners, centroid - normal * 0.05f, normal.y > 0.25f ? "lilac-4" : normal.y > -0.35f ? "lilac-0" : "lilac-1");
                }
            }

            return shape.Save("clouds");
        }

        /// <summary>The faces of an OBJ file in Meshes~, as corner lists, with x mirrored into Unity's left-handed space.</summary>
        private static List<Vector3[]> ReadObj(string file)
        {
            string path = WorldArt.Root + "/Meshes~/" + file;
            var positions = new List<Vector3>();
            var faces = new List<Vector3[]>();
            foreach (string raw in File.ReadAllLines(path))
            {
                string[] parts = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (parts[0] == "v")
                {
                    positions.Add(new Vector3(
                        -float.Parse(parts[1], CultureInfo.InvariantCulture),
                        float.Parse(parts[2], CultureInfo.InvariantCulture),
                        float.Parse(parts[3], CultureInfo.InvariantCulture)));
                }
                else if (parts[0] == "f")
                {
                    var corners = new Vector3[parts.Length - 1];
                    for (int c = 1; c < parts.Length; c++)
                    {
                        int index = int.Parse(parts[c].Split('/')[0], CultureInfo.InvariantCulture);
                        corners[c - 1] = positions[index > 0 ? index - 1 : positions.Count + index];
                    }
                    faces.Add(corners);
                }
            }

            if (faces.Count == 0) throw new InvalidOperationException("no faces in " + path);
            return faces;
        }
    }
}

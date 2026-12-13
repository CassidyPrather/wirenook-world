using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Wirenook.Coherence.Editor;

namespace Wirenook.World.Editor
{
    /// <summary>What is in the air: the cabbages' skins, the large things a long way off, and the fog on the floors.</summary>
    public static partial class WorldBuild
    {
        // ---- winter cabbages ----

        /// <summary>The lacquer a cabbage of that degree has in the sky, turning at its own pace.</summary>
        private static Material CabbageSkin(WorldKit kit, string name, int degree, float rate, float second)
        {
            Material skin = kit.Shaded(name, "Wirenook/World/Cabbage");
            Skied(skin);
            skin.SetFloat("_Degree", degree);
            skin.SetColor("_Warm", WorldArt.Colour("pink"));
            skin.SetColor("_Cool", WorldArt.Colour("cyan"));
            skin.SetFloat("_Turn", 45f);
            skin.SetFloat("_Rate", rate);
            skin.SetFloat("_Second", second);
            return InSky(skin, 2);
        }

        /// <summary>
        /// The ones that are always there. They can be seen only while nothing keeps the picture
        /// together, from any room, and these do not mind being looked at.
        /// </summary>
        private static void LooseCabbages(WorldKit kit, GameObject things)
        {
            GameObject holder = kit.Node(things, "Loose Cabbages");
            var skins = new[] { 3, 4, 5 }.Select(degree => CabbageSkin(kit, "cabbage-loose-" + degree, degree, 34f - degree * 4f, 11f)).ToArray();
            for (int i = 0; i < 14; i++)
            {
                int degree = 3 + i % 3;
                // Round the sky by the golden angle, so that some are in view whichever way you look.
                float bearing = i * 137.508f, up = 8f + 46f * Shape.Hash((uint)i, 5u), away = 46f + 60f * Shape.Hash((uint)i, 9u);
                Vector3 at = Quaternion.Euler(-up, bearing, 0f) * Vector3.forward * away;
                GameObject body = kit.Drawn(holder, "Cabbage " + i, CoherenceKit.Mesh("manifold-" + degree), skins[i % 3], at, new Vector3(i * 40f, i * 71f, 0f), Vector3.one * (9f + 9f * Shape.Hash((uint)i, 13u)));
                MeshRenderer shown = body.GetComponent<MeshRenderer>();
                shown.shadowCastingMode = ShadowCastingMode.Off;
                shown.receiveShadows = false;
            }
            WhenCut(Wirenook.World.Mains.Coherence, holder);
        }

        // ---- the large things ----

        /// <summary>
        /// Tall things on the horizon, filled in with sky (Shaders/WirenookMonolith.shader). They are there
        /// for most of a minute, now and then, by the server's clock; and all the while nobody is
        /// paying attention.
        /// </summary>
        private static void Monoliths(WorldKit kit, GameObject things)
        {
            Material skin = kit.Shaded("monolith", "Wirenook/World/Monolith");
            Skied(skin);
            InSky(skin);
            Mesh cluster = Kept("monoliths", mesh =>
            {
                var points = new List<Vector3>();
                var across = new List<Vector2>();
                var faces = new List<int>();
                float run = 0f;
                for (int i = 0; i < 11; i++)
                {
                    uint seed = (uint)i;
                    float x = (i - 5f) * 11f + (Shape.Hash(seed, 1u) - 0.5f) * 9f, z = (Shape.Hash(seed, 2u) - 0.5f) * 44f;
                    float wide = 5f + 9f * Shape.Hash(seed, 3u), deep = 5f + 8f * Shape.Hash(seed, 4u);
                    float high = (70f + 110f * Shape.Hash(seed, 5u)) * (1f - Mathf.Abs(i - 5f) * 0.08f);
                    Quaternion turn = Quaternion.Euler(0f, (Shape.Hash(seed, 6u) - 0.5f) * 30f, 0f);
                    for (int side = 0; side < 4; side++)
                    {
                        Quaternion way = turn * Quaternion.Euler(0f, side * 90f, 0f);
                        float half = (side % 2 == 0 ? wide : deep) * 0.5f, out_ = (side % 2 == 0 ? deep : wide) * 0.5f;
                        int first = points.Count;
                        foreach ((float s, float up) in new[] { (-1f, 0f), (1f, 0f), (1f, 1f), (-1f, 1f) })
                        {
                            points.Add(new Vector3(x, 0f, z) + way * new Vector3(s * half, up * high, -out_));
                            across.Add(new Vector2(run + (s + 1f) * half, up));
                        }
                        // Columns are numbered along the faces one after another, a whole number to each.
                        run += Mathf.Ceil(half * 4f) * 0.5f + 1f;
                        faces.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                    }
                }
                mesh.SetVertices(points);
                mesh.SetUVs(0, across);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateNormals();
            });

            GameObject Cluster(GameObject parent, string name, float bearing, float away, float size)
            {
                Vector3 at = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * away + Vector3.down * 34f;
                GameObject body = kit.Drawn(parent, name, cluster, skin, at, new Vector3(0f, bearing, 0f), Vector3.one * size);
                MeshRenderer shown = body.GetComponent<MeshRenderer>();
                shown.shadowCastingMode = ShadowCastingMode.Off;
                shown.receiveShadows = false;
                return body;
            }

            GameObject holder = kit.Node(things, "Large");
            GameObject visiting = kit.Node(holder, "Visiting");
            GameObject one = Cluster(visiting, "Body", 38f, 230f, 1f);
            var comes = kit.Udon<Drifter>(visiting);
            comes.body = one.transform;
            comes.from = comes.to = one.transform.localPosition;
            comes.period = 660f;
            comes.crossing = 47f;
            comes.offset = 300f;
            comes.bob = 0f;
            comes.spin = Vector3.zero;
            kit.Done(comes);

            GameObject unwatched = kit.Node(holder, "Unwatched");
            (float bearing, float away, float size)[] others = { (118f, 210f, 0.9f), (204f, 250f, 1.3f), (297f, 190f, 0.75f), (350f, 280f, 1.5f) };
            for (int i = 0; i < others.Length; i++) Cluster(unwatched, "Cluster " + i, others[i].bearing, others[i].away, others[i].size);
            WhenCut(Wirenook.World.Mains.Attention, unwatched);
        }

        // ---- fog ----

        /// <summary>The rooms with fog on the floor: how high it stands, how thick and how much of it, its colour, and what glows under it.</summary>
        private static readonly (string room, float high, float thick, float cover, string colour, string glow, float bright)[] Fogs =
        {
            ("Index", 0.26f, 1.6f, 0.56f, "lilac-4", null, 0f),
            ("Moloch", 0.5f, 1.4f, 0.62f, "paper", null, 0f),
            ("Notice of Seizure", 0.45f, 2.2f, 0.7f, "lilac-4", "signal-blue", 0.1f),
            ("Theater", 0.4f, 2.4f, 0.72f, "lavender", "magenta", 0.12f),
            ("Games", 0.3f, 1.8f, 0.5f, "lavender", "cyan", 0.1f),
            ("Lazuli", 0.4f, 2f, 0.7f, "ice", "indigo", 0.25f),
            ("Power", 0.4f, 1.8f, 0.6f, "lilac-4", "orange", 0.12f),
            ("Water", 0.65f, 2.6f, 0.8f, "ice", "signal-blue", 0.15f),
            ("Translation", 0.4f, 1.8f, 0.6f, "lilac-4", "mint", 0.1f),
            ("Coherence", 0.7f, 2.4f, 0.75f, "lavender", "cyan", 0.16f),
            ("Attention", 0.4f, 1.8f, 0.6f, "lilac-4", "magenta", 0.12f),
        };

        private static void Fog(WorldKit kit)
        {
            foreach ((string name, float high, float thick, float cover, string colour, string glow, float bright) in Fogs)
            {
                Room room = Named(name);
                float hx = room.Size.x * 0.5f, hz = room.Size.y * 0.5f;
                string key = Wirenook.World.Editor.WorldBuild.Key(name);
                Material skin = kit.Shaded("fog-" + key, "Wirenook/World/Fog");
                skin.SetTexture("_CloudNoise", WorldArt.Load("cloud-noise"));
                skin.SetColor("_Color", WorldArt.Colour(colour));
                skin.SetColor("_Glow", glow == null ? Color.black : WorldArt.Colour(glow) * bright);
                skin.SetVector("_Size", new Vector4(hx, hz, high, 0f));
                skin.SetFloat("_Thick", thick);
                skin.SetFloat("_Cover", cover);
                skin.SetVector("_Flow", new Vector4(0.13f, 0.08f, 0f, 0f));
                skin.renderQueue = (int)RenderQueue.Transparent - 20;

                Mesh body = Kept("fog-" + key, mesh =>
                {
                    var points = new List<Vector3>();
                    var which = new List<Vector2>();
                    var faces = new List<int>();
                    const float over = 1.5f, under = -2.2f;
                    // The box the march is done in.
                    float x = hx + over, z = hz + over, up = high * 1.6f;
                    for (int i = 0; i < 8; i++) points.Add(new Vector3((i & 1) == 0 ? -x : x, (i & 2) == 0 ? under : up, (i & 4) == 0 ? -z : z));
                    faces.AddRange(new[] { 0, 2, 1, 1, 2, 3, 5, 7, 4, 4, 7, 6, 4, 6, 0, 0, 6, 2, 1, 3, 5, 5, 3, 7, 2, 6, 3, 3, 6, 7, 4, 0, 5, 5, 0, 1 });
                    for (int i = 0; i < 8; i++) which.Add(Vector2.zero);
                    // And the sheets, lowest first, so that each is drawn over the one under it.
                    for (int sheet = 0; sheet < 4; sheet++)
                    {
                        int first = points.Count;
                        float y = high * (0.12f + sheet * 0.3f);
                        points.AddRange(new[] { new Vector3(-hx, y, -hz), new Vector3(-hx, y, hz), new Vector3(hx, y, hz), new Vector3(hx, y, -hz) });
                        for (int i = 0; i < 4; i++) which.Add(Vector2.right);
                        faces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }
                    mesh.SetVertices(points);
                    mesh.SetUVs(0, which);
                    mesh.SetTriangles(faces, 0);
                    mesh.RecalculateNormals();
                });
                MeshRenderer shown = kit.Drawn(room.Node, "Fog", body, skin, Vector3.zero).GetComponent<MeshRenderer>();
                shown.shadowCastingMode = ShadowCastingMode.Off;
                shown.receiveShadows = false;
            }
        }
    }
}

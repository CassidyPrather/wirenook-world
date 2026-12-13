using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The pages that come from the site's content (Spec/site.json, scripts/site-pages.py): the
    /// blog and a small island for each post, the review hall, and the theater. The words on them
    /// are the site's own titles and dates, lettered into two pictures (scripts/site-atlas.py).
    /// </summary>
    public static partial class WorldBuild
    {
        // ---- the site's content ----

        [Serializable]
        private class SiteEntry
        {
            public string path;
            public string title;
            public string date;
            public string section;
            public string theme;
            public Newsprint newsprint;
            /// <summary>Where a review was first put up: steam, goodreads, vndb, or blog for a board game's.</summary>
            public string site;
        }

        /// <summary>The front page a post printed as a broadsheet opens with: its newsprint-head shortcode.</summary>
        [Serializable]
        private class Newsprint
        {
            public string paper, motto, edition, place, date, price, headline, deck, byline;
        }

        [Serializable]
        private class SiteSpec
        {
            public SiteEntry[] posts;
            public SiteEntry[] reviews;
            public SiteGame[] games;
            public SiteBrief brief;
            public SitePalette[] palettes;
        }

        [Serializable]
        private class SitePalette
        {
            public string title;
            public string[] colors;
        }

        [Serializable]
        private class SiteGame
        {
            public string path, title, caption;
        }

        /// <summary>The designer's brief, as the press kit quotes it.</summary>
        [Serializable]
        private class SiteBrief
        {
            public string[] points;
            public string by;
        }

        [Serializable]
        private class AtlasGrid
        {
            public int columns, cellWidth, cellHeight, width, height, count;
            public string[] years;
        }

        [Serializable]
        private class AtlasSpec
        {
            public AtlasGrid reviews;
            public AtlasGrid posts;
        }

        private static SiteSpec ReadSite()
        {
            return JsonUtility.FromJson<SiteSpec>(File.ReadAllText(WorldArt.Root + "/Spec/site.json"));
        }

        private static AtlasSpec ReadAtlas()
        {
            return JsonUtility.FromJson<AtlasSpec>(File.ReadAllText(WorldArt.Root + "/Spec/site-atlas.json"));
        }

        /// <summary>Where cell <paramref name="index"/> is in an atlas, in texture coordinates, half a texel in from its edges.</summary>
        private static Rect Cell(AtlasGrid grid, int index)
        {
            int column = index % grid.columns, row = index / grid.columns;
            float u0 = (column * grid.cellWidth + 0.5f) / grid.width, u1 = ((column + 1) * grid.cellWidth - 0.5f) / grid.width;
            float v1 = 1f - (row * grid.cellHeight + 0.5f) / grid.height, v0 = 1f - ((row + 1) * grid.cellHeight - 0.5f) / grid.height;
            return Rect.MinMaxRect(u0, v0, u1, v1);
        }

        private static DateTime Day(string date)
        {
            if (DateTime.TryParseExact(date ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day)) return day;
            return new DateTime(2018, 1, 1);
        }

        /// <summary>
        /// Many quads from one atlas, merged into one mesh: each faces -Z where it is put, as a
        /// <see cref="WorldKit.Card"/> does, and shows its cell of the picture.
        /// </summary>
        private sealed class Cards
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _triangles = new List<int>();

            public void Add(Vector3 centre, Quaternion turn, Vector2 size, Rect cell)
            {
                int first = _vertices.Count;
                float hx = size.x * 0.5f, hy = size.y * 0.5f;
                _vertices.Add(centre + turn * new Vector3(-hx, -hy, 0f));
                _vertices.Add(centre + turn * new Vector3(hx, -hy, 0f));
                _vertices.Add(centre + turn * new Vector3(hx, hy, 0f));
                _vertices.Add(centre + turn * new Vector3(-hx, hy, 0f));
                Vector3 normal = turn * Vector3.back;
                for (int i = 0; i < 4; i++) _normals.Add(normal);
                _uvs.Add(new Vector2(cell.xMin, cell.yMin));
                _uvs.Add(new Vector2(cell.xMax, cell.yMin));
                _uvs.Add(new Vector2(cell.xMax, cell.yMax));
                _uvs.Add(new Vector2(cell.xMin, cell.yMax));
                _triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }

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
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateBounds();
                if (fresh) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
                return mesh;
            }
        }

        /// <summary>The material of an atlas's cards: unlit, as the site's panels are, lying just in front of what holds them.</summary>
        private static Material AtlasMaterial(WorldKit kit, string name, string picture, int largest)
        {
            WorldArt.Composed(picture, largest);
            Material cards = kit.Pane(name, Color.white, picture, (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true, 0f, false, null, null, WorldKit.LiftPicture);
            // The same cards in lojban, for while nothing is translated.
            AtlasGrid grid = name == "posts" ? ReadAtlas().posts : ReadAtlas().reviews;
            cards.SetTexture("_Other", WorldArt.Composed(picture + "-jbo", largest));
            cards.SetVector("_Cells", new Vector4(grid.columns, (float)grid.height / grid.cellHeight, 0f, 0f));
            return cards;
        }

        private static GameObject Arrival(WorldKit kit, GameObject parent, string name, Vector3 at, float bearing)
        {
            return kit.Node(parent, name, at, new Vector3(0f, bearing, 0f));
        }

        /// <summary>The site's <c>blog.archiveFade</c> (hugo.toml): how many posts the drift takes to arrive, and to leave.</summary>
        private const int ArchiveFade = 8;

        /// <summary>
        /// How far each post, newest first, has fallen back into the cohost era, from 0 (wirenook
        /// as it is) to 1 (cohost as it was): the site's layouts/partials/blog/drift.html. The
        /// era runs from the newest cohost post to the oldest, and everything in it drifts. The
        /// drift arrives over <paramref name="fade"/> posts from the first, and leaves over as
        /// many after the last. The site counts its reviews in the feed too; the world's posts are
        /// posts only, so the ramp lands a little differently here.
        /// </summary>
        private static float[] Drift(bool[] fromCohost, int fade)
        {
            int first = Array.IndexOf(fromCohost, true), last = Array.LastIndexOf(fromCohost, true);
            var drift = new float[fromCohost.Length];
            if (first < 0) return drift;
            float steps = Mathf.Max(2, fade);
            for (int i = first; i < drift.Length; i++)
            {
                float arrived = Mathf.Min(1f, (Mathf.Min(i, last) - first + 1) / steps);
                drift[i] = i > last ? Mathf.Max(0f, arrived - (i - last) / steps) : arrived;
            }
            return drift;
        }

        // ---- the theater ----

        /// <summary>/playlists/ is a theater: a screen facing rows of seats.</summary>
        private static void Theater(WorldKit kit, GameObject theater)
        {
            Island(kit, theater);

            // The screen, at the south side, facing north.
            GameObject screen = kit.Node(theater, "Screen", new Vector3(0f, 0f, -8.6f));
            kit.Box(screen, "Frame", kit.Grain("ink"), new Vector3(0f, 3.4f, -0.12f), new Vector3(9.8f, 5.7f, 0.2f));
            kit.Box(screen, "Leg West", kit.Grain("violet"), new Vector3(-4.2f, 0.4f, -0.12f), new Vector3(0.3f, 0.8f, 0.3f));
            kit.Box(screen, "Leg East", kit.Grain("violet"), new Vector3(4.2f, 0.4f, -0.12f), new Vector3(0.3f, 0.8f, 0.3f));
            VideoPlayer(kit, theater, screen.transform.localPosition + new Vector3(0f, 3.4f, 0.03f), new Vector2(9.2f, 5.175f));

            // Rows of seats facing it, the back rows a step up.
            for (int row = 0; row < 3; row++)
            {
                float z = -1.6f + row * 2.6f, rise = row * 0.3f;
                if (row > 0) kit.Box(theater, "Step " + row, kit.Grain("lilac-3", WorldKit.LiftRaised), new Vector3(0f, rise * 0.5f, z), new Vector3(10.5f, rise, 2.6f));
                for (int seat = -1; seat <= 1; seat++)
                    Sofa(kit, theater, $"Row {row} Seat {seat + 1}", new Vector3(seat * 2.9f, rise, z), Vector3.zero);
            }
        }

        private const string PlayerPrefab = "Assets/USharpVideo/USharpVideo.prefab";

        /// <summary>
        /// USharpVideo (MerlinVR, MIT; Assets/USharpVideo, as the apartment world carries it), its
        /// screen at <paramref name="centre"/> facing north, its controls on a stand by the front
        /// row, its sound from the screen and heard across the theater but not beyond.
        /// </summary>
        private static void VideoPlayer(WorldKit kit, GameObject theater, Vector3 centre, Vector2 size)
        {
            // The player's quad shows from its -Z side; north is +Z, so the player turns round.
            GameObject player = kit.Instance(theater, "Video Player", PlayerPrefab, centre, new Vector3(0f, 180f, 0f));
            Transform quad = player.transform.Find("VideoScreen");
            quad.localPosition = Vector3.zero;
            quad.localRotation = Quaternion.identity;
            quad.localScale = new Vector3(size.x, size.y, 1f);
            var shown = quad.GetComponent<MeshRenderer>();
            // The world's own screen shader: USharpVideo's does not compile for Quest.
            Material screen = kit.Shaded("video-screen", "Wirenook/World/Video Screen");
            screen.SetFloat("_TargetAspectRatio", size.x / size.y);
            EditorUtility.SetDirty(screen);
            shown.sharedMaterial = screen;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;

            var controls = (RectTransform)player.transform.Find("ControlsUI");
            controls.position = theater.transform.TransformPoint(new Vector3(5.4f, 1.15f, -4.4f));
            controls.rotation = Quaternion.Euler(-25f, 180f + 20f, 0f);
            float scale = 0.9f / Mathf.Max(1f, controls.rect.width);
            controls.localScale = Vector3.one * scale;
            GameObject stand = kit.Node(theater, "Controls Stand", new Vector3(5.4f, 0f, -4.4f), new Vector3(0f, 20f, 0f));
            kit.Box(stand, "Post", kit.Grain("violet"), new Vector3(0f, 0.5f, 0.08f), new Vector3(0.12f, 1f, 0.12f));

            Transform audio = player.transform.Find("AudioSources");
            audio.localPosition = new Vector3(0f, 0f, -0.05f);
            // Left and right as the audience, facing south, hears them: left is east.
            foreach (AudioSource source in audio.GetComponentsInChildren<AudioSource>(true))
            {
                float side = source.name.EndsWith("L") ? -1f : source.name.EndsWith("R") ? 1f : 0f;
                source.transform.position = theater.transform.TransformPoint(centre + new Vector3(-side * (size.x * 0.5f - 0.2f), 0f, 0.05f));
                source.spatialBlend = 1f;
                source.spread = 0f;
                source.dopplerLevel = 0f;
                var spatial = source.GetComponent<VRCSpatialAudioSource>();
                if (spatial == null) continue;
                spatial.EnableSpatialization = true;
                spatial.UseAudioSourceVolumeCurve = false;
                spatial.Gain = 10f;
                spatial.Near = 6f;
                spatial.Far = 28f;
                spatial.VolumetricRadius = 1.5f;
                EditorUtility.SetDirty(spatial);
            }
            EditorUtility.SetDirty(player);
        }

    }
}

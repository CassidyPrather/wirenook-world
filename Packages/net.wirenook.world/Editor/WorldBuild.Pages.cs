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
        /// <summary>/blog/: north of the Index, a little higher, with its posts floating round it.</summary>
        internal static readonly Vector3 BlogAt = new Vector3(0f, 2f, 64f);
        internal const float BlogRadius = 11f;

        /// <summary>The theater, south of the Index and a little lower.</summary>
        internal static readonly Vector3 TheaterAt = new Vector3(0f, -1.5f, -60f);
        internal const float TheaterRadius = 13f;

        /// <summary>The review hall: a pier east from the blog, as long as the reviews need.</summary>
        internal const float PierWidth = 8f;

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
            return kit.Pane(name, Color.white, picture, (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true, 0f, false, null, null, WorldKit.LiftPicture);
        }

        private static GameObject Arrival(WorldKit kit, GameObject parent, string name, Vector3 at, float bearing)
        {
            return kit.Node(parent, name, at, new Vector3(0f, bearing, 0f));
        }

        private static Portal PortalTo(WorldKit kit, GameObject holder, Transform to, bool walkIn, string text = null)
        {
            var portal = kit.Udon<Portal>(holder);
            portal.to = to;
            portal.walkIn = walkIn;
            kit.Done(portal, text);
            return portal;
        }

        // ---- the blog ----

        /// <summary>
        /// The blog: an island with every post's card in a rack, and each post an island of its own
        /// floating round it, older further out and higher. Pressing a card takes you to its post;
        /// the glowing pad on a post's island takes you back.
        /// </summary>
        private static void Blog(WorldKit kit, GameObject world)
        {
            SiteSpec site = ReadSite();
            AtlasSpec atlas = ReadAtlas();
            GameObject hub = Island(kit, world, "Blog", BlogAt, BlogRadius, "site-floor", 0f, new[] { 180f, 90f });
            Bridge(kit, world, "Bridge Blog", Edge(IndexAt, IndexRadius, 0f), Edge(BlogAt, BlogRadius, 180f));

            Material cardSkin = AtlasMaterial(kit, "posts", "site/posts", 2048);
            var order = Enumerable.Range(0, site.posts.Length).OrderByDescending(i => Day(site.posts[i].date)).ThenBy(i => i).ToArray();
            float[] drift = Drift(order.Select(i => site.posts[i].section == "cohost").ToArray(), ArchiveFade);

            // Where you arrive back on the hub: south of the rack, facing it.
            Transform home = Arrival(kit, hub, "Arrive", new Vector3(0f, 0.05f, -2f), 0f).transform;

            // The rack: an arc north of the middle, its cards facing the middle, newest top left.
            const int perRow = 12;
            const float rackRadius = 7f;
            var rackCards = new Cards();
            var rackFrame = new Shape();
            var rackHolder = kit.Node(hub, "Rack");
            int rows = (order.Length + perRow - 1) / perRow;
            float spread = 104f;
            for (int column = 0; column < perRow; column++)
            {
                float bearing = -spread * 0.5f + spread * (column + 0.5f) / perRow, a = bearing * Mathf.Deg2Rad;
                Vector3 foot = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (rackRadius + 0.06f);
                rackFrame.At(foot, new Vector3(0f, bearing, 0f));
                rackFrame.Box(new Vector3(0f, 0.25f + rows * 0.21f, 0.03f), new Vector3(1.12f, 0.5f + rows * 0.42f, 0.04f), "violet");
                rackFrame.Box(new Vector3(0f, 0.12f, 0.03f), new Vector3(0.9f, 0.24f, 0.3f), "ink");
            }
            rackFrame.Home();
            for (int k = 0; k < order.Length; k++)
            {
                int index = order[k];
                int column = k % perRow, row = k / perRow;
                float bearing = -spread * 0.5f + spread * (column + 0.5f) / perRow, a = bearing * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * rackRadius + Vector3.up * (0.45f + (rows - row) * 0.42f);
                Quaternion turn = Quaternion.Euler(0f, bearing, 0f);
                rackCards.Add(at, turn, new Vector2(1.06f, 0.33f), Cell(atlas.posts, index));
                // Behind each card, showing above and below it, a plate in the card's place on the
                // drift from wirenook into the cohost era (see Drift), as the site's feed shows it.
                rackFrame.At(at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.035f, new Vector3(0f, bearing, 0f));
                rackFrame.Box(Vector3.zero, new Vector3(1.0f, 0.39f, 0.02f), Color.Lerp(WorldArt.Colour("violet"), WorldArt.Colour("cohost-cherry"), drift[k]));
                rackFrame.Home();
            }
            kit.Drawn(rackHolder, "Frame", rackFrame.Save("blog-rack"), kit.PropMaterial(), Vector3.zero);
            GameObject shownCards = kit.Drawn(rackHolder, "Cards", rackCards.Save("blog-rack-cards"), cardSkin, Vector3.zero);
            shownCards.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // The posts' islands: in rings round the hub's north side, older further out.
            var floors = new Shape();
            // The posts more than halfway into the cohost era (see Drift), on cohost's floor.
            var cohostFloors = new Shape();
            var trim = new Shape();
            var fences = new Shape();
            var postCards = new Cards();
            GameObject islands = kit.Node(world, "Posts");
            int[] perRing = { 8, 11, 15, 19 };
            int ring = 0, inRing = 0;
            const float postRadius = 3.2f;
            for (int k = 0; k < order.Length; k++)
            {
                if (inRing >= perRing[Mathf.Min(ring, perRing.Length - 1)]) { ring++; inRing = 0; }
                int count = perRing[Mathf.Min(ring, perRing.Length - 1)];
                float distance = 24f + ring * 12f;
                float bearing = -100f + 150f * (inRing + 0.5f + (ring % 2) * 0.35f) / count;
                inRing++;
                float a = bearing * Mathf.Deg2Rad;
                float rise = 2f + ring * 3f + (Shape.Hash((uint)k, 811u) - 0.5f) * 3f;
                Vector3 centre = BlogAt + new Vector3(Mathf.Sin(a) * distance, rise, Mathf.Cos(a) * distance);
                int index = order[k];
                SiteEntry post = site.posts[index];
                if (drift[k] >= 1f && _cohostView == Vector3.zero)
                {
                    Quaternion seen = Quaternion.Euler(0f, Mathf.Atan2((BlogAt - centre).x, (BlogAt - centre).z) * Mathf.Rad2Deg, 0f);
                    _cohostView = centre + seen * new Vector3(0.8f, 1.7f, 3.4f);
                    _cohostLook = centre + seen * new Vector3(0f, 1f, -1.6f);
                }

                // Facing the hub: the card on the far side, the pad on the near.
                Vector3 toHub = (BlogAt - centre);
                toHub.y = 0f;
                float facing = Mathf.Atan2(toHub.x, toHub.z) * Mathf.Rad2Deg;
                Quaternion turn = Quaternion.Euler(0f, facing, 0f);

                const int segments = 20;
                for (int i = 0; i < segments; i++)
                {
                    float p = i * Mathf.PI * 2f / segments, q = (i + 1) * Mathf.PI * 2f / segments;
                    Vector3 dp = new Vector3(Mathf.Sin(p), 0f, Mathf.Cos(p)), dq = new Vector3(Mathf.Sin(q), 0f, Mathf.Cos(q));
                    (drift[k] >= 0.5f ? cohostFloors : floors).Face(new[] { centre, centre + dq * postRadius, centre + dp * postRadius }, centre + Vector3.down, "white");
                    Vector3 down = Vector3.down * 0.5f;
                    trim.Face(new[] { centre + dp * postRadius, centre + dq * postRadius, centre + dq * postRadius + down, centre + dp * postRadius + down }, centre + down * 0.5f, "blue");
                    trim.Face(new[] { centre + dp * postRadius + down, centre + dq * postRadius + down, centre + down }, centre, "sky");
                    Vector3 up = Vector3.up * 0.06f;
                    float inner = postRadius - 0.16f;
                    trim.Face(new[] { centre + dp * inner + up, centre + dq * inner + up, centre + dq * postRadius + up, centre + dp * postRadius + up }, centre + Vector3.down * 3f, "panel-strong", 0.35f);
                    trim.Face(new[] { centre + dp * postRadius, centre + dq * postRadius, centre + dq * postRadius + up, centre + dp * postRadius + up }, centre, "panel-strong", 0.35f);
                    trim.Face(new[] { centre + dq * inner, centre + dp * inner, centre + dp * inner + up, centre + dq * inner + up }, centre + (dp + dq) * postRadius, "panel-strong", 0.35f);
                    if (i % 4 == 0) Strut(trim, centre + dp * postRadius + down, centre + Vector3.down * (0.5f + postRadius * 0.9f), 0.05f, "glow-cyan");
                    // A wall nobody sees round the edge.
                    Vector3 wall = Vector3.up * 1.5f;
                    fences.Face(new[] { centre + dp * postRadius, centre + dq * postRadius, centre + dq * postRadius + wall, centre + dp * postRadius + wall }, centre, "white", 0f, true);
                }

                // The card on its lectern, at the far side, facing the hub.
                Vector3 back = centre - turn * Vector3.forward * 1.6f;
                trim.At(back, new Vector3(0f, facing, 0f));
                // The lectern drifts from wirenook's violet into cohost's cherry and back, as
                // the cards on the site's feed do.
                Color board = Color.Lerp(WorldArt.Colour("violet"), WorldArt.Colour("cohost-cherry"), drift[k]);
                trim.Box(new Vector3(0f, 0.55f, -0.1f), new Vector3(0.18f, 1.1f, 0.18f), board);
                trim.Box(new Vector3(0f, 1.38f, -0.04f), new Vector3(2.5f, 0.86f, 0.06f), board);
                trim.Home();
                // The card faces the hub (+Z here), just clear of its board.
                postCards.Add(back + Vector3.up * 1.38f + turn * Vector3.forward * 0.004f, Quaternion.Euler(0f, facing + 180f, 0f), new Vector2(2.4f, 0.75f), Cell(atlas.posts, index));

                // The pad home, on the near side; arriving in the middle, facing the card.
                Vector3 near = centre + turn * Vector3.forward * 2.1f;
                trim.At(near, new Vector3(0f, facing, 0f));
                trim.Prism(12, Vector3.zero, 0.5f, 0.5f, 0.04f, "glow-cyan", 1f);
                trim.Home();

                GameObject holder = kit.Node(islands, "Post " + k, centre);
                Transform arrive = Arrival(kit, holder, "Arrive", Vector3.up * 0.05f + turn * Vector3.forward * 0.4f, facing + 180f).transform;
                GameObject pad = kit.Node(holder, "Pad", near - centre + Vector3.up * 0.5f);
                var padTrigger = kit.Get<BoxCollider>(pad);
                padTrigger.isTrigger = true;
                padTrigger.size = new Vector3(0.9f, 1f, 0.9f);
                PortalTo(kit, pad, home, true);

                if (post.theme == "fake-news" && post.newsprint != null && !string.IsNullOrEmpty(post.newsprint.headline))
                    Broadsheet(kit, islands, centre, turn, facing, post.newsprint);

                // Its card in the rack takes you here.
                int column = k % perRow, row = k / perRow;
                float rackBearing = -spread * 0.5f + spread * (column + 0.5f) / perRow, ra = rackBearing * Mathf.Deg2Rad;
                Vector3 rackAt = new Vector3(Mathf.Sin(ra), 0f, Mathf.Cos(ra)) * rackRadius + Vector3.up * (0.45f + (rows - row) * 0.42f);
                GameObject press = kit.Node(rackHolder, "Card " + k, rackAt, new Vector3(0f, rackBearing, 0f));
                kit.Get<BoxCollider>(press).size = new Vector3(1.06f, 0.33f, 0.08f);
                PortalTo(kit, press, arrive, false, post.title);
            }
            GameObject floorShown = kit.Drawn(islands, "Floors", floors.Save("post-floors"), kit.Mat("site-floor"), Vector3.zero);
            kit.Get<MeshCollider>(floorShown).sharedMesh = floorShown.GetComponent<MeshFilter>().sharedMesh;
            GameObject cohostShown = kit.Drawn(islands, "Cohost Floors", cohostFloors.Save("post-floors-cohost"), kit.Mat(kit.Grain("cohost-white", WorldKit.LiftPaving)), Vector3.zero);
            kit.Get<MeshCollider>(cohostShown).sharedMesh = cohostShown.GetComponent<MeshFilter>().sharedMesh;
            kit.Drawn(islands, "Trim", trim.Save("post-trim"), kit.PropMaterial(), Vector3.zero);
            GameObject cardsShown = kit.Drawn(islands, "Cards", postCards.Save("post-cards"), cardSkin, Vector3.zero);
            cardsShown.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObject walls = kit.Node(islands, "Walls");
            kit.Get<MeshCollider>(walls).sharedMesh = fences.Save("post-walls");
        }

        /// <summary>
        /// A post the site prints as a broadsheet (the fake-news theme) is one on its island too:
        /// the floor is newsprint, its front page stands by the lectern in its own words, and
        /// loose pages of it blow across now and then.
        /// </summary>
        /// <summary>Where the review stands to see the broadsheet's island, and what it looks at; set as the blog is built.</summary>
        private static Vector3 _broadsheetView, _broadsheetLook;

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

        /// <summary>The same, for the first post wholly in the cohost era (see Drift).</summary>
        private static Vector3 _cohostView, _cohostLook;

        private static void Broadsheet(WorldKit kit, GameObject islands, Vector3 centre, Quaternion turn, float facing, Newsprint head)
        {
            _broadsheetView = centre + turn * new Vector3(0.3f, 1.6f, 1.9f);
            _broadsheetLook = centre + turn * new Vector3(-1.2f, 1.1f, -0.6f);
            GameObject sheet = kit.Node(islands, "Broadsheet", centre);
            kit.Stone("newsprint-floor", "newsprint", 1f / 6f, "newsprint", WorldKit.LiftLaid);
            kit.Tube(sheet, "Newsprint", "newsprint-floor", new Vector3(0f, 0.005f, 0f), new Vector3(3f, 0.01f, 3f));

            // The front page, on the left as you arrive, turned to the arrival point.
            Vector3 at = turn * new Vector3(-1.75f, 0f, -0.2f);
            Vector3 arrive = turn * Vector3.forward * 0.4f;
            Vector3 look = arrive - at;
            GameObject stand = kit.Node(sheet, "Front Page", at + Vector3.up * 1.25f, Facing(look.x, look.z));
            // Leaning back a little on a leg that reaches up behind its middle.
            kit.Box(stand, "Leg", kit.Grain("newsprint-ink"), new Vector3(0f, -0.5f, 0.08f), new Vector3(0.08f, 1.5f, 0.08f));
            GameObject page = kit.Sign(stand, "Page", new Vector3(0f, 0.25f, 0f), new Vector2(1.25f, 1.75f), new Vector3(8f, 0f, 0f), "newsprint");
            kit.Words(page, "Nameplate", head.paper, new Vector3(0f, 0.68f, -0.03f), 0.11f, "newsprint-ink");
            kit.Words(page, "Motto", head.motto, new Vector3(0f, 0.57f, -0.03f), 0.035f, "newsprint-ink");
            kit.Words(page, "Folio", head.edition + "   " + head.place + "   " + head.date + "   " + head.price, new Vector3(0f, 0.5f, -0.03f), 0.026f, "newsprint-ink");
            kit.Box(page, "Rule", kit.Grain("newsprint-ink", WorldKit.LiftPicture), new Vector3(0f, 0.465f, -0.027f), new Vector3(1.12f, 0.008f, 0.004f));
            kit.Words(page, "Headline", head.headline, new Vector3(0f, 0.35f, -0.03f), 0.12f, "newsprint-ink");
            kit.Words(page, "Deck", head.deck, new Vector3(0f, 0.19f, -0.03f), 0.045f, "newsprint-ink", default, TextAnchor.MiddleCenter, 38);
            kit.Box(page, "Lead Art", kit.Grain("newsprint-shade", WorldKit.LiftPicture), new Vector3(0f, -0.2f, -0.027f), new Vector3(1.05f, 0.52f, 0.004f));
            kit.Words(page, "Byline", head.byline, new Vector3(-0.52f, -0.53f, -0.03f), 0.03f, "newsprint-hot", default, TextAnchor.MiddleLeft);

            // Loose pages, blowing over from upwind every couple of minutes, one after another:
            // two cards back to back, so a page that turns over is still a page.
            Material loosePaper = kit.Lit("newsprint-sheet", WorldArt.Colour("newsprint"), "newsprint", 0f, new Vector2(0.25f, 0.25f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 across = turn * Vector3.right;
                Vector3 from = centre - across * 9f + turn * Vector3.forward * (i - 1) * 1.1f + Vector3.up * (0.6f + i * 0.5f);
                Vector3 to = centre + across * 9f + turn * Vector3.forward * (1 - i) * 0.8f + Vector3.up * (1.6f + i * 0.3f);
                GameObject loose = kit.Node(sheet, "Loose Page " + i);
                GameObject body = kit.Node(loose, "Page", from - centre);
                foreach (float side in new[] { 0f, 180f })
                {
                    GameObject shown = kit.Card(body, side == 0f ? "Front" : "Back", loosePaper, new Vector3(0f, 0f, side == 0f ? -0.001f : 0.001f), new Vector2(0.55f, 0.75f), new Vector3(0f, side, 0f));
                    shown.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                Drift(kit, loose, body.transform, from, to, 140f + i * 23f, 9f + i * 2f, i * 41f, new Vector3(180f + i * 60f, 90f, 240f - i * 50f));
            }
        }

        // ---- the review hall ----

        /// <summary>
        /// The reviews, on a pier east from the blog: each review's card on a stand, placed along
        /// the pier by when it was written, the two sides taking turns; a gate at the turn of each
        /// year with the year on it. Where many reviews share a time (the ones written up in 2018
        /// for what came before), they stand as close as cards can, and time stretches there.
        /// </summary>
        private static void Reviews(WorldKit kit, GameObject world)
        {
            SiteSpec site = ReadSite();
            AtlasSpec atlas = ReadAtlas();
            Material cardSkin = AtlasMaterial(kit, "reviews", "site/reviews", 4096);
            var order = Enumerable.Range(0, site.reviews.Length).OrderBy(i => Day(site.reviews[i].date)).ThenBy(i => site.reviews[i].title, StringComparer.Ordinal).ToArray();
            DateTime start = new DateTime(Day(site.reviews[order[0]].date).Year, 1, 1);
            const float perYear = 22f, gap = 1.55f, firstGate = 2.5f;
            float Time(DateTime day) => firstGate + gap + (float)(day - start).TotalDays / 365.25f * perYear;

            var cards = new Cards();
            var stands = new Shape();
            float west = firstGate, east = firstGate;
            float half = PierWidth * 0.5f;
            var gates = new List<(float x, string year)> { (firstGate, start.Year.ToString(CultureInfo.InvariantCulture)) };
            int year = start.Year;
            foreach (int index in order)
            {
                DateTime day = Day(site.reviews[index].date);
                while (day.Year > year)
                {
                    year++;
                    float gate = Mathf.Max(Time(new DateTime(year, 1, 1)), Mathf.Max(west, east) + gap);
                    gates.Add((gate, year.ToString(CultureInfo.InvariantCulture)));
                    west = east = gate;
                }
                bool north = east <= west;
                float x = Mathf.Max(Time(day), (north ? east : west) + gap);
                if (north) east = x; else west = x;
                float side = north ? 1f : -1f;
                Vector3 at = new Vector3(x, 1.45f, side * (half - 0.7f));
                // Facing the walkway, leaning back a little.
                Quaternion turn = Quaternion.Euler(-10f, north ? 0f : 180f, 0f);
                cards.Add(at + turn * Vector3.back * 0.005f, turn, new Vector2(1.37f, 0.6f), Cell(atlas.reviews, index));
                stands.At(at, new Vector3(-10f, north ? 0f : 180f, 0f));
                stands.Box(new Vector3(0f, 0f, 0.025f), new Vector3(1.45f, 0.68f, 0.04f), "violet");
                stands.Home();
                stands.Box(new Vector3(x, 0.55f, side * (half - 0.62f)), new Vector3(0.08f, 1.1f, 0.08f), "ink");
            }

            float length = Mathf.Max(west, east) + 5f;
            Vector3 origin = BlogAt + new Vector3(BlogRadius - 1f, 0f, 0f);
            GameObject pier = kit.Node(world, "Reviews", origin);

            // The gates: two posts and a lintel across, the year over the middle, both ways.
            Material yearSkin = cardSkin;
            foreach ((float x, string label) in gates)
            {
                int cell = atlas.reviews.count + Array.IndexOf(atlas.reviews.years, label);
                foreach (int side in new[] { -1, 1 })
                    stands.Box(new Vector3(x, 1.9f, side * (half - 0.2f)), new Vector3(0.3f, 3.8f, 0.3f), "lavender");
                stands.Box(new Vector3(x, 3.95f, 0f), new Vector3(0.36f, 0.3f, PierWidth), "glow-lavender", 1f);
                stands.Box(new Vector3(x, 4.65f, 0f), new Vector3(0.12f, 1.1f, 2.5f), "ink");
                if (cell >= atlas.reviews.count)
                {
                    cards.Add(new Vector3(x - 0.065f, 4.65f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector2(2.3f, 1f), Cell(atlas.reviews, cell));
                    cards.Add(new Vector3(x + 0.065f, 4.65f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(2.3f, 1f), Cell(atlas.reviews, cell));
                }
            }

            // The pier: a solid body, its floor, the rims, and the site's grid under it in bays.
            kit.Box(pier, "Body", "site-edge", new Vector3(length * 0.5f, -IslandDepth * 0.5f, 0f), new Vector3(length, IslandDepth, PierWidth), default, true);
            var floor = new Shape();
            floor.Face(new[] { new Vector3(0f, 0f, -half), new Vector3(0f, 0f, half), new Vector3(length, 0f, half), new Vector3(length, 0f, -half) }, Vector3.down, "white");
            kit.Drawn(pier, "Floor", floor.Save("pier-floor"), kit.Mat("site-floor"), Vector3.zero);
            Vector3 up = Vector3.up * 0.06f;
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 a = new Vector3(0.6f, 0f, side * half), b = new Vector3(length, 0f, side * half);
                Vector3 inward = new Vector3(0f, 0f, -side * 0.22f);
                stands.Face(new[] { a + up, b + up, b + up + inward, a + up + inward }, Vector3.down, "panel-strong", 0.35f);
                stands.Face(new[] { a, b, b + up, a + up }, Vector3.zero, "panel-strong", 0.35f);
            }
            float bay = 12f;
            Vector3 down = Vector3.down * IslandDepth;
            for (float x = 0.6f; x + 1f < length; x += bay)
            {
                float x1 = Mathf.Min(length, x + bay);
                Vector3 apex = new Vector3((x + x1) * 0.5f, -IslandDepth - 4.5f, 0f);
                Vector3[] corner = { new Vector3(x, 0f, -half) + down, new Vector3(x, 0f, half) + down, new Vector3(x1, 0f, half) + down, new Vector3(x1, 0f, -half) + down };
                for (int i = 0; i < 4; i++)
                {
                    Strut(stands, corner[i], apex, 0.07f, "glow-cyan");
                    Strut(stands, Vector3.Lerp(corner[i], apex, 0.5f), Vector3.Lerp(corner[(i + 1) % 4], apex, 0.5f), 0.05f, "glow-lavender");
                }
            }
            kit.Drawn(pier, "Stands", stands.Save("pier-stands"), kit.PropMaterial(), Vector3.zero);
            GameObject shown = kit.Drawn(pier, "Cards", cards.Save("pier-cards"), cardSkin, Vector3.zero);
            shown.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Walls nobody sees along the sides and across the end.
            foreach (int side in new[] { -1, 1 })
            {
                GameObject wall = kit.Node(pier, side < 0 ? "Wall South" : "Wall North", new Vector3(length * 0.5f + 0.3f, 0.75f, side * half));
                kit.Get<BoxCollider>(wall).size = new Vector3(length - 0.6f, 1.5f, 0.2f);
            }
            GameObject end = kit.Node(pier, "Wall East", new Vector3(length, 0.75f, 0f));
            kit.Get<BoxCollider>(end).size = new Vector3(0.2f, 1.5f, PierWidth);

            // At the far end, a pad back to the blog.
            var padShape = new Shape();
            padShape.Prism(16, Vector3.zero, 0.7f, 0.7f, 0.04f, "glow-cyan", 1f);
            GameObject pad = kit.Drawn(pier, "Pad", padShape.Save("pier-pad"), kit.PropMaterial(), new Vector3(length - 1.6f, 0f, 0f));
            var trigger = kit.Get<BoxCollider>(pad);
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.size = new Vector3(1.2f, 1f, 1.2f);
            Transform back = Arrival(kit, pier, "Arrive Back", new Vector3(3.2f, 0.05f, 0f), 90f).transform;
            PortalTo(kit, pad, back, true);
        }

        // ---- the theater ----

        /// <summary>The theater: a screen facing rows of seats, south of the Index.</summary>
        private static void Theater(WorldKit kit, GameObject world)
        {
            GameObject theater = Island(kit, world, "Theater", TheaterAt, TheaterRadius, "site-floor", 0f, new[] { 0f });
            Bridge(kit, world, "Bridge Theater", Edge(IndexAt, IndexRadius, 180f), Edge(TheaterAt, TheaterRadius, 0f));

            // The screen, at the south side, facing north.
            GameObject screen = kit.Node(theater, "Screen", new Vector3(0f, 0f, -8.6f));
            kit.Box(screen, "Frame", kit.Grain("ink"), new Vector3(0f, 3.4f, -0.12f), new Vector3(9.8f, 5.7f, 0.2f));
            kit.Box(screen, "Leg West", kit.Grain("violet"), new Vector3(-4.2f, 0.4f, -0.12f), new Vector3(0.3f, 0.8f, 0.3f));
            kit.Box(screen, "Leg East", kit.Grain("violet"), new Vector3(4.2f, 0.4f, -0.12f), new Vector3(0.3f, 0.8f, 0.3f));
            VideoPlayer(kit, theater, screen.transform.localPosition + new Vector3(0f, 3.4f, 0.03f), new Vector2(9.2f, 5.175f));

            Seized(kit, world, theater);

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
                spatial.Far = TheaterRadius * 2.2f;
                spatial.VolumetricRadius = 1.5f;
                EditorUtility.SetDirty(spatial);
            }
            EditorUtility.SetDirty(player);
        }

        // ---- the notice of seizure ----

        /// <summary>Where the seized page floats: far off, low, and joined to nothing.</summary>
        internal static readonly Vector3 SeizedAt = new Vector3(-150f, -24f, -170f);

        /// <summary>
        /// /adam-carpenter/, the page MERX seized: an island in the notice's own dark, its band and
        /// title the page's words, cordoned in tape. A door behind the theater's screen leads there;
        /// nothing leads back, as the page offers no way back. Stepping off is the way out (the
        /// fall ends where everyone arrives).
        /// </summary>
        private static void Seized(WorldKit kit, GameObject world, GameObject theater)
        {
            kit.Stone("seized-floor", "grain", 2f, "night-0", WorldKit.LiftPaving);
            GameObject island = Island(kit, world, "Notice of Seizure", SeizedAt, 9f, "seized-floor", 0f, new[] { 0f, 120f, 240f });

            GameObject notice = kit.Sign(island, "Notice", new Vector3(0f, 2.2f, 4.5f), new Vector2(6.4f, 2.6f), default, "soot");
            kit.Words(notice, "Band", "This domain name has been seized", new Vector3(0f, 0.55f, -0.06f), 0.32f, "brass");
            kit.Words(notice, "Title", "Notice of seizure", new Vector3(0f, -0.3f, -0.06f), 0.5f, "paper");
            kit.Box(island, "Notice Leg West", kit.Grain("soot"), new Vector3(-2.6f, 0.5f, 4.6f), new Vector3(0.16f, 1f, 0.16f));
            kit.Box(island, "Notice Leg East", kit.Grain("soot"), new Vector3(2.6f, 0.5f, 4.6f), new Vector3(0.16f, 1f, 0.16f));

            // Tape round the middle, on posts, in the notice's alert colour.
            var tape = new Shape();
            const int posts = 9;
            for (int i = 0; i < posts; i++)
            {
                float a = i * Mathf.PI * 2f / posts, b = (i + 1) * Mathf.PI * 2f / posts;
                Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 6.5f, q = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * 6.5f;
                tape.Box(p + Vector3.up * 0.5f, new Vector3(0.07f, 1f, 0.07f), "soot");
                Vector3 along = (q - p).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, along) * 0.005f;
                Vector3 h0 = Vector3.up * 0.82f, h1 = Vector3.up * 0.94f;
                tape.Face(new[] { p + h0 + side, q + h0 + side, q + h1 + side, p + h1 + side }, p + h0 - side * 10f, i % 2 == 0 ? "brass" : "soot", 0f, true);
            }
            kit.Drawn(island, "Tape", tape.Save("seized-tape"), kit.PropMaterial(), Vector3.zero);
            Transform arrive = Arrival(kit, island, "Arrive", new Vector3(0f, 0.05f, -2f), 0f).transform;

            // The door, behind the theater's screen, in the dark under its frame.
            GameObject door = kit.Node(theater, "Back Door", new Vector3(0f, 0f, -10.6f));
            kit.Box(door, "Frame", kit.Grain("soot"), new Vector3(0f, 1.1f, 0f), new Vector3(1.3f, 2.2f, 0.12f), default, false);
            kit.Flat("soot");
            kit.Box(door, "Dark", "flat-soot", new Vector3(0f, 1.05f, 0.04f), new Vector3(1f, 2f, 0.08f), default, false);
            var walk = kit.Get<BoxCollider>(door);
            walk.isTrigger = true;
            walk.center = new Vector3(0f, 1f, -0.3f);
            walk.size = new Vector3(1f, 2f, 0.4f);
            PortalTo(kit, door, arrive, true);
        }

        // ---- the webring ----

        /// <summary>
        /// The webring's corner of the Index: Pearsall's 88x31 button (fetched from the site when the
        /// world loads; the world does not carry it) over a portal to the Strange Pear.
        /// </summary>
        private static void Webring(WorldKit kit, GameObject index)
        {
            GameObject ring = kit.Node(index, "Webring", Edge(Vector3.zero, IndexRadius - 3.2f, 225f), new Vector3(0f, 225f, 0f));
            kit.Box(ring, "Post", kit.Grain("violet"), new Vector3(0f, 1.2f, 0.52f), new Vector3(0.14f, 2.4f, 0.14f));
            kit.Box(ring, "Frame", kit.Grain("ink"), new Vector3(0f, 2.55f, 0.45f), new Vector3(1.86f, 0.7f, 0.1f));
            Material button = kit.Pane("webring-pearsall", Color.white, "site/grid-square", (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true, 0f, false, null, null, WorldKit.LiftPicture);
            GameObject shown = kit.Card(ring, "Pearsall", button, new Vector3(0f, 2.55f, 0.395f), new Vector2(1.76f, 0.62f));
            var fetch = kit.Udon<RemoteImage>(shown);
            fetch.url = new VRCUrl("https://raw.githubusercontent.com/CassidyPrather/cassidyprather.github.io/main/static/images/no-relicensing/pearsall-88x31.png");
            fetch.shown = shown.GetComponent<MeshRenderer>();
            fetch.delay = 0f;
            kit.Done(fetch);

            GameObject door = kit.Node(ring, "Strange Pear", new Vector3(0f, 0f, -0.6f), new Vector3(0f, 180f, 0f));
            var portal = kit.Get<VRCPortalMarker>(door);
            portal.roomId = "wrld_4434d5df-75ca-4b41-a0ff-201836ef02e7";
        }
    }
}

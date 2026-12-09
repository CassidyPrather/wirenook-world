using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The world as wirenook.net: every area is a page of the site, and every page is an island
    /// floating in the site's sky. The Index (the home page) is the biggest and the social one, in
    /// the middle; the other pages float round it, joined by bridges. Under each island is the
    /// site's grid cone, in wire; under the Index's middle is a window onto the sky below it.
    ///
    /// Coordinates are world metres: the Index's centre is the origin, +x east, +z north.
    /// </summary>
    public static partial class WorldBuild
    {
        // ---- the map ----

        internal static readonly Vector3 IndexAt = Vector3.zero;
        internal const float IndexRadius = 20f;
        internal const float WindowRadius = 5f;

        /// <summary>/vrchat/: the packages' stalls, west of the Index. Its street runs along z = 0.</summary>
        internal static readonly Vector3 VrchatAt = new Vector3(-54f, 0f, 0f);
        internal static readonly Vector2 VrchatSize = new Vector2(40f, 16f);

        /// <summary>The graphics tests (only in VRChat): the contact lab, the light rooms, the render-queue gallery, east.</summary>
        internal static readonly Vector3 TestsAt = new Vector3(70f, 0f, -1.5f);
        internal static readonly Vector2 TestsSize = new Vector2(72f, 48f);

        /// <summary>The grill, as on the home page: floating up and away to the north-west, reached by stepping stones.</summary>
        internal static readonly Vector3 GrillAt = new Vector3(-40f, 6f, 40f);
        internal const float GrillRadius = 6.5f;

        /// <summary>The height an island's edge runs down to before its wire cone begins.</summary>
        private const float IslandDepth = 0.9f;

        /// <summary>The value the sky windows mark the stencil with (WirenookSkyWindow.shader).</summary>
        private const int WindowStencil = 211;

        // ---- sky and sun ----

        /// <summary>
        /// The sky (Shaders/WirenookSky.shader, by day and by night), the sun, and the behaviour that
        /// turns day to night for each visitor on their own.
        /// </summary>
        private static DayNight SkyAndSun(WorldKit kit, GameObject world)
        {
            // Materials other parts of the world ask for by name.
            kit.Stone("dungeon-wall", "bricks", 0.5f);
            kit.Stone("plaza", "paving", 0.5f, null, WorldKit.LiftPaving);
            kit.Stone("site-floor", "site-dots", 0.5f, "lilac-4", WorldKit.LiftPaving);
            kit.Stone("site-edge", "site-stripes", 1f);
            kit.Stone("site-path", "site-checker", 1f, null, WorldKit.LiftRaised);

            Material sky = kit.Shaded("sky-dome", "Wirenook/World/Sky");
            foreach (string name in sky.GetTexturePropertyNames())
                if (name != "_MoonTex" && name != "_CloudNoise") sky.SetTexture(name, null);
            sky.shaderKeywords = new string[0];
            sky.SetTexture("_CloudNoise", WorldArt.Load("cloud-noise"));
            sky.SetTexture("_MoonTex", WorldArt.Load("moon"));
            sky.SetColor("_Star", WorldArt.Colour("panel-strong"));
            sky.SetFloat("_StarCells", 150f);
            sky.SetFloat("_StarShare", 0.12f);
            // The moon in the north-west, 28 degrees up: clear of the logo, which hangs in the north.
            sky.SetVector("_MoonDir", new Vector4(-Mathf.Sin(50f * Mathf.Deg2Rad) * Mathf.Cos(28f * Mathf.Deg2Rad), Mathf.Sin(28f * Mathf.Deg2Rad), Mathf.Cos(50f * Mathf.Deg2Rad) * Mathf.Cos(28f * Mathf.Deg2Rad), 0f));
            sky.SetFloat("_MoonSize", 4.5f * Mathf.Deg2Rad);
            sky.SetColor("_MoonGlow", WorldArt.Colour("indigo") * 0.35f);
            sky.SetFloat("_SeaDepth", 180f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            GameObject sunNode = kit.Node(world, "Sun", new Vector3(0f, 30f, 0f), new Vector3(50f, 30f, 0f));
            var sun = kit.Get<Light>(sunNode);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.97f, 0.92f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            Color dayAmbient = Color.Lerp(WorldArt.Colour("panel"), WorldArt.Colour("lavender"), 0.4f) * 0.75f;
            RenderSettings.ambientLight = dayAmbient;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = false;

            // Wind, high up, everywhere: from nowhere in particular, quiet enough to talk over.
            kit.Ambience(world, "Wind", WorldArt.Wind(), Vector3.zero, 0.1f, 400f, 600f, false);

            GameObject turning = kit.Node(world, "Day and Night");
            var dayNight = kit.Udon<DayNight>(turning);
            dayNight.sun = sun;
            dayNight.daySun = sun.color;
            dayNight.nightSun = WorldArt.Colour("lavender");
            dayNight.daySunIntensity = 1.1f;
            dayNight.nightSunIntensity = 0.35f;
            dayNight.daySunAngles = new Vector3(50f, 30f, 0f);
            // Its light comes from the moon, in the north-west.
            dayNight.nightSunAngles = new Vector3(40f, 130f, 0f);
            dayNight.dayAmbient = dayAmbient;
            dayNight.nightAmbient = Color.Lerp(WorldArt.Colour("night-1"), WorldArt.Colour("indigo"), 0.35f) * 0.9f;
            dayNight.turn = 1.6f;
            dayNight.nightFrom = 19;
            dayNight.nightUntil = 7;
            dayNight.dayOnly = new GameObject[0];
            dayNight.nightOnly = new GameObject[0];
            kit.Done(dayNight);
            return dayNight;
        }

        // ---- islands ----

        /// <summary>
        /// A round page: a floor of <paramref name="floor"/> (a Stone material, laid by where it is),
        /// an edge in the site's stripes down to the island's depth with a white rim on top, the
        /// site's grid cone under it in wire, and a fence nobody sees round it but where a bridge
        /// leaves (<paramref name="openings"/>, bearings in degrees, 0 north and 90 east). With a
        /// <paramref name="window"/> radius, the middle is a sky window instead of floor.
        /// </summary>
        private static GameObject Island(WorldKit kit, GameObject parent, string name, Vector3 centre, float radius, string floor,
            float window = 0f, float[] openings = null)
        {
            GameObject island = kit.Node(parent, name, centre);
            const int segments = 64;
            var top = new Shape();
            var edge = new Shape();
            var rim = new Shape();
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 da = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), db = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
                Vector3 below = Vector3.down * 10f;
                if (window > 0f) top.Face(new[] { da * window, db * window, db * radius, da * radius }, below, "white");
                else top.Face(new[] { Vector3.zero, db * radius, da * radius }, below, "white");
                // The edge: down the outside, and the underside back in to the cone's foot.
                Vector3 down = Vector3.down * IslandDepth;
                edge.Face(new[] { da * radius, db * radius, db * radius + down, da * radius + down }, Vector3.down * 2f, "white");
                edge.Face(window > 0f
                    ? new[] { da * radius + down, db * radius + down, db * window + down, da * window + down }
                    : new[] { da * radius + down, db * radius + down, down }, Vector3.zero, "white");
                // The rim: a white band six centimetres high round the edge.
                Vector3 up = Vector3.up * 0.06f;
                float r0 = radius - 0.22f;
                rim.Face(new[] { da * r0 + up, db * r0 + up, db * radius + up, da * radius + up }, Vector3.zero, "panel-strong", 0.35f);
                rim.Face(new[] { da * radius, db * radius, db * radius + up, da * radius + up }, Vector3.zero, "panel-strong", 0.35f);
                rim.Face(new[] { db * r0, da * r0, da * r0 + up, db * r0 + up }, (da + db) * radius, "panel-strong", 0.35f);
            }

            string key = Key(name);
            GameObject floorShown = kit.Drawn(island, "Floor", top.Save("island-" + key + "-floor"), kit.Mat(floor), Vector3.zero);
            floorShown.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            kit.Get<MeshCollider>(floorShown).sharedMesh = floorShown.GetComponent<MeshFilter>().sharedMesh;
            kit.Drawn(island, "Edge", edge.Save("island-" + key + "-edge"), kit.Mat("site-edge"), Vector3.zero);
            kit.Drawn(island, "Rim", rim.Save("island-" + key + "-rim"), kit.PropMaterial(), Vector3.zero);

            Cone(kit, island, key, radius, segments: 12);
            Fence(kit, island, radius, openings);
            if (window > 0f) SkyWindow(kit, island, window);
            return island;
        }

        /// <summary>A rectangular page, as <see cref="Island"/>; openings are points on its edge, local, where a bridge arrives.</summary>
        private static GameObject Slab(WorldKit kit, GameObject parent, string name, Vector3 centre, Vector2 size, string floor, Vector3[] openings = null)
        {
            GameObject island = kit.Node(parent, name, centre);
            float hx = size.x * 0.5f, hz = size.y * 0.5f;
            Vector3 down = Vector3.down * IslandDepth;
            var corners = new[] { new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz), new Vector3(hx, 0f, -hz) };
            var top = new Shape();
            top.Face(corners, Vector3.down * 10f, "white");
            var rim = new Shape();
            Vector3 up = Vector3.up * 0.06f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                Vector3 inward = -new Vector3(a.x + b.x, 0f, a.z + b.z).normalized * 0.22f;
                rim.Face(new[] { a + up, b + up, b + up + inward, a + up + inward }, Vector3.zero, "panel-strong", 0.35f);
                rim.Face(new[] { a, b, b + up, a + up }, Vector3.zero, "panel-strong", 0.35f);
            }

            string key = Key(name);
            GameObject floorShown = kit.Drawn(island, "Floor", top.Save("island-" + key + "-floor"), kit.Mat(floor), Vector3.zero);
            floorShown.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            kit.Get<MeshCollider>(floorShown).sharedMesh = floorShown.GetComponent<MeshFilter>().sharedMesh;
            // The body is a box, solid: its top lies under the floor (which is lifted), and it is
            // what stands under the feet of whatever stands on the floor, as the ground did.
            kit.Box(island, "Body", "site-edge", down * 0.5f, new Vector3(size.x, IslandDepth, size.y), default, false);
            kit.Drawn(island, "Rim", rim.Save("island-" + key + "-rim"), kit.PropMaterial(), Vector3.zero);

            // The grid pyramid under it: its four edges, and lines across its faces.
            var wire = new Shape();
            float depth = Mathf.Min(size.x, size.y) * 0.75f;
            Vector3 apex = down + Vector3.down * depth;
            float width = 0.06f + Mathf.Min(size.x, size.y) * 0.003f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i] + down, b = corners[(i + 1) % 4] + down;
                Strut(wire, a, apex, width, "glow-cyan");
                for (int step = 1; step <= 3; step++)
                {
                    float t = step / 4f;
                    Strut(wire, Vector3.Lerp(a, apex, t), Vector3.Lerp(b, apex, t), width * 0.8f, "glow-cyan");
                }
                for (int step = 1; step <= 3; step++)
                {
                    float t = step / 4f;
                    Strut(wire, Vector3.Lerp(a, b, t), apex, width * 0.6f, "glow-lavender");
                }
            }
            kit.Drawn(island, "Cone", wire.Save("island-" + key + "-cone"), kit.PropMaterial(), Vector3.zero);

            // The fence: each side in pieces, left out where a bridge arrives.
            GameObject fence = kit.Node(island, "Fence");
            int piece = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                float length = Vector3.Distance(a, b);
                int count = Mathf.CeilToInt(length / 3f);
                for (int k = 0; k < count; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (k + 0.5f) / count);
                    bool open = false;
                    if (openings != null)
                        foreach (Vector3 opening in openings)
                            if (Vector3.Distance(new Vector3(opening.x, 0f, opening.z), p) < length / count * 0.5f + 1.4f) open = true;
                    if (open) continue;
                    GameObject post = kit.Node(fence, "Piece " + piece++, p + Vector3.up * 0.75f, new Vector3(0f, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, 0f));
                    kit.Get<BoxCollider>(post).size = new Vector3(0.3f, 1.5f, length / count + 0.05f);
                }
            }
            return island;
        }

        private static string Key(string name)
        {
            return name.ToLowerInvariant().Replace(' ', '-').Replace("/", "");
        }

        /// <summary>The site's grid cone, upside down under a round island, in wire that glows a little.</summary>
        private static void Cone(WorldKit kit, GameObject island, string key, float radius, int segments)
        {
            var wire = new Shape();
            Vector3 foot = Vector3.down * IslandDepth;
            Vector3 apex = foot + Vector3.down * radius * 0.9f;
            float width = 0.06f + radius * 0.004f;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 da = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius, db = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * radius;
                Strut(wire, foot + da, apex, width, "glow-cyan");
                for (int ring = 1; ring <= 3; ring++)
                {
                    float t = ring / 4f;
                    Strut(wire, Vector3.Lerp(foot + da, apex, t), Vector3.Lerp(foot + db, apex, t), width * 0.8f, "glow-lavender");
                }
            }
            kit.Drawn(island, "Cone", wire.Save("island-" + key + "-cone"), kit.PropMaterial(), Vector3.zero);
        }

        /// <summary>A square rod from one point to another, its faces coloured and glowing, for wire.</summary>
        private static void Strut(Shape shape, Vector3 from, Vector3 to, float width, string colour, float glow = 1f)
        {
            Vector3 along = (to - from).normalized;
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized * width * 0.5f;
            Vector3 other = Vector3.Cross(along, side).normalized * width * 0.5f;
            Vector3 middle = (from + to) * 0.5f;
            Vector3[] round = { side + other, side - other, -side - other, -side + other };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = round[i], q = round[(i + 1) % 4];
                shape.Face(new[] { from + p, from + q, to + q, to + p }, middle, colour, glow);
            }
        }

        /// <summary>Invisible walls round a round island, but where a bridge leaves.</summary>
        private static void Fence(WorldKit kit, GameObject island, float radius, float[] openings)
        {
            GameObject fence = kit.Node(island, "Fence");
            int count = Mathf.CeilToInt(radius * Mathf.PI * 2f / 2.5f);
            float gap = Mathf.Asin(Mathf.Clamp01(2.2f / radius)) * Mathf.Rad2Deg;
            float piece = radius * Mathf.PI * 2f / count + 0.1f;
            for (int i = 0; i < count; i++)
            {
                float bearing = (i + 0.5f) * 360f / count;
                bool open = false;
                if (openings != null)
                    foreach (float opening in openings)
                        if (Mathf.Abs(Mathf.DeltaAngle(bearing, opening)) < gap) open = true;
                if (open) continue;
                float a = bearing * Mathf.Deg2Rad;
                GameObject post = kit.Node(fence, "Piece " + i, new Vector3(Mathf.Sin(a) * radius, 0.75f, Mathf.Cos(a) * radius), new Vector3(0f, bearing, 0f));
                kit.Get<BoxCollider>(post).size = new Vector3(piece, 1.5f, 0.3f);
            }
        }

        /// <summary>
        /// A window in the floor onto the sky below (Shaders/WirenookSkyWindow.shader and
        /// WirenookAbyss.shader): a disc to stand on that marks the stencil and draws a faint grid,
        /// and a ball round it that draws the sky where the mark is.
        /// </summary>
        private static void SkyWindow(WorldKit kit, GameObject island, float radius)
        {
            Material mark = kit.Shaded("sky-window-mark", "Wirenook/World/SkyWindow");
            mark.SetFloat("_Mark", 1f);
            mark.SetFloat("_Ref", WindowStencil);
            mark.renderQueue = (int)RenderQueue.Geometry + 10;
            EditorUtility.SetDirty(mark);
            Material grid = kit.Shaded("sky-window-grid", "Wirenook/World/SkyWindow");
            grid.SetFloat("_Mark", 0f);
            grid.SetFloat("_Ref", WindowStencil);
            grid.SetColor("_Color", new Color(0.84f, 0.98f, 1f, 0.55f));
            grid.SetFloat("_Cells", 1f);
            grid.SetFloat("_Line", 0.025f);
            grid.renderQueue = (int)RenderQueue.Geometry + 12;
            EditorUtility.SetDirty(grid);
            Material abyss = kit.Shaded("abyss", "Wirenook/World/Abyss");
            abyss.SetFloat("_Ref", WindowStencil);
            abyss.SetTexture("_CloudNoise", WorldArt.Load("cloud-noise"));
            abyss.renderQueue = (int)RenderQueue.Geometry + 11;
            EditorUtility.SetDirty(abyss);

            var disc = new Shape();
            const int segments = 64;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments, b = (i + 1) * Mathf.PI * 2f / segments;
                disc.Face(new[] { Vector3.zero, new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * radius, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius },
                    Vector3.down, "white");
            }
            GameObject window = kit.Drawn(island, "Sky Window", disc.Save("sky-window-" + Mathf.RoundToInt(radius * 10f)), mark, Vector3.zero);
            window.GetComponent<MeshRenderer>().sharedMaterials = new[] { mark, grid };
            kit.Get<MeshCollider>(window).sharedMesh = window.GetComponent<MeshFilter>().sharedMesh;

            GameObject below = kit.Ball(island, "Sky Below", "abyss", Vector3.down * 1f, Vector3.one * (radius * 2f + 4f));
            MeshRenderer shown = below.GetComponent<MeshRenderer>();
            shown.sharedMaterial = abyss;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
        }

        // ---- bridges ----

        /// <summary>A walkway from one point to another (on islands' edges), in the site's checker, with glowing rails and walls nobody sees.</summary>
        private static GameObject Bridge(WorldKit kit, GameObject parent, string name, Vector3 from, Vector3 to, float width = 2.8f)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            float pitch = -Mathf.Asin(along.y / length) * Mathf.Rad2Deg;
            float bearing = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            GameObject bridge = kit.Node(parent, name, (from + to) * 0.5f, new Vector3(pitch, bearing, 0f));
            // Run a little onto each island, a centimetre over its floor and lifted over it.
            kit.Box(bridge, "Deck", "site-path", new Vector3(0f, -0.14f, 0f), new Vector3(width, 0.3f, length + 0.6f));
            kit.Box(bridge, "Underside", "site-edge", new Vector3(0f, -0.5f, 0f), new Vector3(width * 0.7f, 0.4f, length), default, false);
            foreach (int side in new[] { -1, 1 })
            {
                string which = side < 0 ? "West" : "East";
                kit.Box(bridge, "Rail " + which, "glow-lavender", new Vector3(side * (width * 0.5f - 0.05f), 0.95f, 0f), new Vector3(0.07f, 0.07f, length), default, false);
                int posts = Mathf.Max(2, Mathf.CeilToInt(length / 3f) + 1);
                for (int i = 0; i < posts; i++)
                {
                    float z = -length * 0.5f + length * i / (posts - 1);
                    kit.Box(bridge, "Post " + which + " " + i, "panel-strong", new Vector3(side * (width * 0.5f - 0.05f), 0.47f, z), new Vector3(0.12f, 0.94f, 0.12f), default, false);
                }
                GameObject wall = kit.Node(bridge, "Wall " + which, new Vector3(side * (width * 0.5f), 0.75f, 0f));
                kit.Get<BoxCollider>(wall).size = new Vector3(0.2f, 1.5f, length);
            }
            return bridge;
        }

        /// <summary>The point on a round island's edge at that bearing (degrees from north).</summary>
        internal static Vector3 Edge(Vector3 centre, float radius, float bearing)
        {
            float a = bearing * Mathf.Deg2Rad;
            return centre + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
        }

        // ---- the Index ----

        /// <summary>
        /// The home page: the biggest island, a place to meet. A window onto the sky in its middle
        /// with the home page's pylon standing over it (a wire pyramid and a turning icosahedron),
        /// the logo hung in the sky to the north, seats, the campfire, the switch for night. Bridges
        /// leave it for the other pages. Returns the spawn point.
        /// </summary>
        private static GameObject Index(WorldKit kit, GameObject world, DayNight dayNight)
        {
            GameObject index = Island(kit, world, "Index", IndexAt, IndexRadius, "site-floor", WindowRadius, new[] { 0f, 90f, 180f, 270f, 315f });
            Webring(kit, index);

            // The pylon: a wire pyramid standing on the window, the icosahedron turning over it.
            var pyramid = new Shape();
            float half = WindowRadius * 0.62f;
            var apex = new Vector3(0f, 4.2f, 0f);
            Vector3[] foot = { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
            for (int i = 0; i < 4; i++)
            {
                Strut(pyramid, foot[i], apex, 0.07f, "pink", 1.2f);
                Strut(pyramid, foot[i], foot[(i + 1) % 4], 0.07f, "pink", 1.2f);
                for (int step = 1; step <= 3; step++)
                {
                    float t = step / 4f;
                    Strut(pyramid, Vector3.Lerp(foot[i], apex, t), Vector3.Lerp(foot[(i + 1) % 4], apex, t), 0.05f, "pink", 1.2f);
                }
            }
            kit.Drawn(index, "Pylon", pyramid.Save("pylon"), kit.PropMaterial(), Vector3.zero);
            GameObject turning = kit.Node(index, "Pylon Top", new Vector3(0f, 6.1f, 0f));
            kit.Drawn(turning, "Icosahedron", Icosahedron(), kit.PropMaterial(), Vector3.zero);
            var spin = kit.Udon<Spin>(turning);
            spin.degrees = new Vector3(7f, 23f, 0f);
            spin.bob = 0.18f;
            spin.bobRate = 0.7f;
            kit.Done(spin);

            // The logo in the sky to the north, glowing, facing whoever arrives.
            Material logo = kit.Pane("site-logo", Color.white, "site/logo", (int)RenderQueue.Transparent, BlendMode.One, BlendMode.One, false, 0f, true);
            kit.Card(index, "Logo", logo, new Vector3(0f, 12f, 30f), new Vector2(14f, 14f));

            Signposts(kit, index);
            AttendeeGuide(kit, index);

            // The home page's "Index" panel opens on a poem; here it is cut in a tablet at the
            // north-west edge, facing the middle.
            Vector3 tabletAt = Edge(Vector3.zero, IndexRadius - 3f, 335f);
            GameObject tablet = kit.Sign(index, "Ozymandias", tabletAt + Vector3.up * 1.55f, new Vector2(2.3f, 2.3f), new Vector3(-6f, 335f, 0f), "lilac-4");
            kit.Words(tablet, "Poem", Ozymandias, new Vector3(0f, 0.04f, -0.03f), 0.1f, "ink");
            kit.Box(index, "Ozymandias Plinth", kit.Grain("lilac-3"), tabletAt + Vector3.up * 0.2f + Quaternion.Euler(0f, 335f, 0f) * Vector3.forward * 0.15f, new Vector3(2.6f, 0.4f, 0.7f), new Vector3(0f, 335f, 0f));

            // Arriving: on the south side, facing the pylon.
            GameObject spawn = kit.Node(index, "Spawn", new Vector3(0f, 0.05f, -14f));

            // The switch for night, by the spawn: the moon by day, the sun by night.
            GameObject stand = kit.Node(index, "Night Switch", new Vector3(2.6f, 0f, -12.6f), new Vector3(0f, 200f, 0f));
            kit.Tube(stand, "Post", "ink", new Vector3(0f, 0.55f, 0f), new Vector3(0.09f, 1.1f, 0.09f));
            GameObject moon = kit.Card(stand, "Moon", kit.Picture("moon"), new Vector3(0f, 1.35f, -0.02f), new Vector2(0.55f, 0.55f));
            GameObject sun = kit.Facet(stand, "Sun", "glow-warm", new Vector3(0f, 1.35f, 0f), Vector3.one * 0.42f);
            var press = kit.Get<SphereCollider>(stand);
            press.center = new Vector3(0f, 1.35f, 0f);
            press.radius = 0.35f;
            press.isTrigger = false;
            var flip = kit.Udon<NightSwitch>(stand);
            flip.dayNight = dayNight;
            flip.dayFace = moon;
            flip.nightFace = sun;
            sun.SetActive(false);
            kit.Done(flip, "Night");

            // Seats in a ring, between the pylon and the edge, the north pair left out for the view.
            for (int i = 0; i < 6; i++)
            {
                float bearing = 60f + i * 48f, a = bearing * Mathf.Deg2Rad;
                Sofa(kit, index, "Seat " + i, new Vector3(Mathf.Sin(a) * 10.5f, 0f, Mathf.Cos(a) * 10.5f), new Vector3(0f, bearing, 0f));
            }

            return spawn;
        }

        /// <summary>
        /// Beside each bridge's mouth, a button like the home page's rail: indigo, a word, and the
        /// rabbit sticker at one end, the ends taking turns as they do down the rail. The words
        /// are the pages' own names, one each.
        /// </summary>
        private static void Signposts(WorldKit kit, GameObject index)
        {
            GameObject posts = kit.Node(index, "Signposts");
            Material rabbit = kit.Picture("rabbit");
            (string word, float bearing, float aside)[] ways =
            {
                ("Blog", 0f, 9f), ("Tests", 90f, 9f), ("Theater", 180f, 9f), ("VRChat", 270f, 9f), ("Grill", 315f, -9f),
            };
            for (int i = 0; i < ways.Length; i++)
            {
                Vector3 at = Edge(Vector3.zero, IndexRadius - 2.4f, ways[i].bearing + ways[i].aside);
                GameObject post = kit.Node(posts, ways[i].word, at, Facing(-at.x, -at.z));
                kit.Box(post, "Post", kit.Grain("ink"), new Vector3(0f, 0.7f, 0.125f), new Vector3(0.1f, 1.4f, 0.1f));
                GameObject button = kit.Sign(post, "Button", new Vector3(0f, 1.62f, 0f), new Vector2(1.7f, 0.5f), default, "indigo");
                kit.Words(button, "Word", ways[i].word, new Vector3(0.12f * (i % 2 == 0 ? 1f : -1f), 0f, -0.03f), 0.3f, "ice");
                float end = i % 2 == 0 ? -0.86f : 0.86f;
                kit.Card(button, "Rabbit", rabbit, new Vector3(end, 0.08f, -0.035f), new Vector2(0.62f, 0.62f));
            }
        }

        /// <summary>
        /// /attendee-guide/ beside where everyone arrives, opposite the night switch: a big event
        /// arrives here. The page's words, each step a panel; the page's screenshots are VRChat's
        /// and are not carried, so a step that led into one ends with a full stop here.
        /// </summary>
        private static void AttendeeGuide(WorldKit kit, GameObject index)
        {
            string[] steps =
            {
                "All settings are available in the main (expanded) menu.",
                "On the shield tab, set the \"shield level\" to \"normal\".",
                "On the cogwheel (settings) tab, in the Audio & Voice section, set tight limits for earmuffs to make it easier to hear the person you're talking to in noisy rooms.",
                "On the cogwheel (settings) tab, in the Avatar section, set tight limits for Avatar Optimizations and Avatar Culling.",
            };
            GameObject stand = kit.Node(index, "Attendee Guide", new Vector3(-3.4f, 0f, -12.2f), Facing(3.4f, -1.8f));
            foreach (float side in new[] { -0.9f, 0.9f })
                kit.Box(stand, "Leg " + (side < 0f ? "Left" : "Right"), kit.Grain("ink"), new Vector3(side, 0.42f, 0.1f), new Vector3(0.08f, 0.84f, 0.08f));
            GameObject board = kit.Sign(stand, "Board", new Vector3(0f, 1.5f, 0f), new Vector2(2.1f, 1.3f), new Vector3(6f, 0f, 0f), "ice");
            kit.Words(board, "Title", "VRChat Attendee's Guide for Large Events", new Vector3(0f, 0.53f, -0.03f), 0.085f, "ink");
            float[] at = { 0.33f, 0.16f, -0.1f, -0.42f };
            for (int i = 0; i < steps.Length; i++)
                kit.Words(board, "Step " + (i + 1), steps[i], new Vector3(-0.95f, at[i], -0.03f), 0.06f, "ink", default, TextAnchor.MiddleLeft, 56);
        }

        /// <summary>The poem the home page's "Index" panel opens on, as the site gives it (layouts/partials/home/ozymandias.html).</summary>
        private const string Ozymandias =
            "I met a traveller from an antique land\n" +
            "Who said: Two vast and trunkless legs of stone\n" +
            "Stand in the desart. Near them, on the sand,\n" +
            "Half sunk, a shattered visage lies, whose frown,\n" +
            "And wrinkled lip, and sneer of cold command,\n" +
            "Tell that its sculptor well those passions read\n" +
            "Which yet survive, stamped on these lifeless things,\n" +
            "The hand that mocked them and the heart that fed:\n" +
            "And on the pedestal these words appear:\n" +
            "\"My name is Ozymandias, King of Kings:\n" +
            "Look on my works, ye Mighty, and despair!\"\n" +
            "Nothing beside remains. Round the decay\n" +
            "Of that colossal wreck, boundless and bare\n" +
            "The lone and level sands stretch far away.\n" +
            "\n" +
            "\u2014 Percy Shelley, \"Ozymandias\", 1819 edition";

        /// <summary>A bench in the site's colours: a seat for two facing its -Z side (towards the middle, turned so).</summary>
        private static void Sofa(WorldKit kit, GameObject parent, string name, Vector3 at, Vector3 angles)
        {
            GameObject sofa = kit.Node(parent, name, at, angles);
            kit.Box(sofa, "Base", kit.Grain("blue"), new Vector3(0f, 0.2f, 0f), new Vector3(2.2f, 0.4f, 0.8f));
            kit.Box(sofa, "Cushion", kit.Grain("panel"), new Vector3(0f, 0.45f, -0.04f), new Vector3(2.1f, 0.1f, 0.7f), default, false);
            kit.Box(sofa, "Back", kit.Grain("blue"), new Vector3(0f, 0.65f, 0.34f), new Vector3(2.2f, 0.5f, 0.12f));
            for (int side = 0; side < 2; side++)
                Sit(kit, sofa, "Place " + side, new Vector3(side == 0 ? -0.5f : 0.5f, 0.5f, -0.05f), new Vector3(0f, 180f, 0f));
        }

        /// <summary>An icosahedron in pink wire, two metres across, as on the home page's pylon.</summary>
        private static Mesh Icosahedron()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var corners = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var shape = new Shape();
            float edge = 2f / Mathf.Sqrt(1f + t * t);
            for (int i = 0; i < corners.Length; i++)
            for (int j = i + 1; j < corners.Length; j++)
            {
                Vector3 a = corners[i].normalized, b = corners[j].normalized;
                if (Mathf.Abs(Vector3.Distance(a, b) - edge) < 0.01f) Strut(shape, a * 1.5f, b * 1.5f, 0.06f, "pink", 1.3f);
            }
            return shape.Save("icosahedron");
        }

        // ---- what drifts by ----

        /// <summary>
        /// Every now and then something floats by in the sky, drawn as the site draws what floats in
        /// its sky (dithered): the Stanford bunny, the home page's pictures (the grill, Poly Bunyn,
        /// the grid cone and square). Each crosses on a clock of its own, the same for everyone.
        /// </summary>
        private static void Drifters(WorldKit kit, GameObject world)
        {
            GameObject sky = kit.Node(world, "Drifting");
            Material dither = kit.Shaded("dither", "Wirenook/World/Dither");
            dither.SetColor("_Shadow", WorldArt.Colour("indigo"));
            dither.SetColor("_Light", WorldArt.Colour("ice"));
            dither.SetFloat("_Pixel", 2f);
            dither.SetFloat("_Manifold", 0f);
            dither.SetFloat("_Cull", (float)CullMode.Back);
            dither.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(dither);

            // The bunny, the one in the round.
            GameObject bunny = kit.Node(sky, "Stanford Bunny");
            GameObject body = kit.Node(bunny, "Body", new Vector3(-140f, 24f, 60f), default, Vector3.one * 4f);
            kit.Get<MeshFilter>(body).sharedMesh = WorldProps.Get("stanford-bunny");
            MeshRenderer shown = kit.Get<MeshRenderer>(body);
            shown.sharedMaterial = dither;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            Drift(kit, bunny, body.transform, new Vector3(-140f, 24f, 60f), new Vector3(140f, 30f, -20f), 360f, 150f, 0f, new Vector3(0f, 9f, 0f));

            // The site's floating pictures, as cards turning slowly.
            (string picture, Vector2 size, Vector3 from, Vector3 to, float period, float crossing, float offset)[] cards =
            {
                ("site/grill-dithered", new Vector2(15f, 10f), new Vector3(120f, 34f, 110f), new Vector3(-130f, 28f, 90f), 420f, 200f, 90f),
                ("site/poly-bunyn-dithered", new Vector2(9f, 9f), new Vector3(-100f, 18f, -120f), new Vector3(110f, 26f, -90f), 300f, 140f, 200f),
                ("site/grid-cone", new Vector2(14f, 14f), new Vector3(130f, 40f, -60f), new Vector3(-120f, 44f, -110f), 480f, 220f, 30f),
                ("site/grid-square", new Vector2(12f, 12f), new Vector3(-60f, 50f, 140f), new Vector3(70f, 46f, -140f), 540f, 240f, 330f),
            };
            for (int i = 0; i < cards.Length; i++)
            {
                GameObject holder = kit.Node(sky, "Picture " + i);
                Material picture = kit.Pane("drift-" + i, Color.white, cards[i].picture, (int)RenderQueue.AlphaTest, BlendMode.One, BlendMode.Zero, true, 0.5f, true);
                GameObject card = kit.Card(holder, "Body", picture, cards[i].from, cards[i].size);
                Drift(kit, holder, card.transform, cards[i].from, cards[i].to, cards[i].period, cards[i].crossing, cards[i].offset, new Vector3(0f, 4f, 0f));
            }
        }

        private static void Drift(WorldKit kit, GameObject holder, Transform body, Vector3 from, Vector3 to, float period, float crossing, float offset, Vector3 spin)
        {
            var drift = kit.Udon<Drifter>(holder);
            drift.body = body;
            drift.from = from;
            drift.to = to;
            drift.period = period;
            drift.crossing = crossing;
            drift.offset = offset;
            drift.bob = 0.8f;
            drift.spin = spin;
            kit.Done(drift);
        }

        /// <summary>
        /// The winter cabbages: three Calabi–Yau manifolds (degrees 3, 4 and 5) that drift by far out
        /// and high up, where nobody walking reaches, and must not be stared at (WinterCabbage).
        /// Each hums a dial tone that is heard only within a few metres of it.
        /// </summary>
        private static void Cabbages(WorldKit kit, GameObject world)
        {
            GameObject cabbages = kit.Node(world, "Winter Cabbages");
            AudioClip tone = WorldArt.DialTone();
            (int degree, Vector3 from, Vector3 to, float period, float crossing, float offset)[] paths =
            {
                (3, new Vector3(-90f, 38f, -70f), new Vector3(80f, 52f, 95f), 780f, 300f, 0f),
                (4, new Vector3(110f, 46f, 70f), new Vector3(-70f, 34f, -110f), 900f, 320f, 400f),
                (5, new Vector3(-120f, 30f, 120f), new Vector3(120f, 44f, 20f), 1020f, 360f, 700f),
            };
            for (int i = 0; i < paths.Length; i++)
            {
                Material skin = kit.Shaded("cabbage-" + paths[i].degree, "Wirenook/World/Dither");
                skin.SetColor("_Shadow", WorldArt.Colour("violet"));
                skin.SetColor("_Light", WorldArt.Colour("ice"));
                skin.SetFloat("_Pixel", 2f);
                skin.SetFloat("_Manifold", 1f);
                skin.SetFloat("_Turn", 45f);
                skin.SetFloat("_Sway", 40f);
                skin.SetFloat("_Rate", 0.2f + i * 0.05f);
                skin.SetFloat("_Cull", (float)CullMode.Off);
                skin.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(skin);

                GameObject body = kit.Node(cabbages, "Cabbage " + paths[i].degree, paths[i].from, default, Vector3.one * 7f);
                kit.Get<MeshFilter>(body).sharedMesh = WorldArt.Manifold(paths[i].degree, 9, 10);
                MeshRenderer shown = kit.Get<MeshRenderer>(body);
                shown.sharedMaterial = skin;
                shown.shadowCastingMode = ShadowCastingMode.Off;
                shown.receiveShadows = false;
                var touch = kit.Get<SphereCollider>(body);
                touch.isTrigger = true;
                touch.radius = 0.5f;

                var hum = kit.Get<AudioSource>(body);
                hum.clip = tone;
                hum.loop = true;
                hum.playOnAwake = true;
                hum.spatialBlend = 1f;
                hum.rolloffMode = AudioRolloffMode.Linear;
                hum.minDistance = 1.5f;
                hum.maxDistance = 9f;
                hum.volume = 0.35f;
                kit.Heard(hum);

                var cabbage = kit.Udon<WinterCabbage>(body);
                cabbage.body = body.transform;
                cabbage.shown = shown;
                cabbage.touch = touch;
                cabbage.hum = hum;
                cabbage.from = paths[i].from;
                cabbage.to = paths[i].to;
                cabbage.period = paths[i].period;
                cabbage.crossing = paths[i].crossing;
                cabbage.offset = paths[i].offset;
                cabbage.gaze = 7f;
                cabbage.stare = 2.5f;
                cabbage.fade = 1.4f;
                cabbage.touched = null;
                cabbage.touchedEvent = "CabbageTouched";
                kit.Done(cabbage);
            }
        }

        // ---- the grill, and the stones to it ----

        /// <summary>
        /// The grill floats up and away to the north-west, as it floats in the home page's sky.
        /// Stepping stones climb to it from the Index; one of them is only there while it is seen
        /// (Quantum), and without it the gap is too wide to jump. Look at it, and keep looking.
        /// </summary>
        private static void GrillIsland(WorldKit kit, GameObject world)
        {
            GameObject island = Island(kit, world, "Grill Island", GrillAt, GrillRadius, "site-floor", 0f, new[] { 135f });
            Grill(kit, island);

            GameObject stones = kit.Node(world, "Stepping Stones");
            Vector3 from = Edge(IndexAt, IndexRadius, 315f) + new Vector3(-0.8f, 0f, 0.8f);
            Vector3 to = Edge(GrillAt, GrillRadius, 135f) + new Vector3(0.9f, 0f, -0.9f);
            const int count = 14;
            const int missing = 7;
            Vector3 across = Vector3.Cross(Vector3.up, (to - from).normalized);
            Material stone = kit.PropMaterial();
            for (int i = 0; i < count; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, (i + 0.5f) / count) + across * (Shape.Hash((uint)i, 501u) - 0.5f) * 0.6f;
                if (i == missing)
                {
                    GameObject quantum = kit.Node(stones, "Quantum Stone");
                    GameObject places = kit.Node(quantum, "Places");
                    var spots = new List<Transform>
                    {
                        kit.Node(places, "In Line", at).transform,
                        kit.Node(places, "Left", at + across * 4.5f + Vector3.up * 1.5f).transform,
                        kit.Node(places, "Right", at - across * 5f - Vector3.up * 1f).transform,
                        kit.Node(places, "Below", at + Vector3.down * 4f).transform,
                    };
                    GameObject body = kit.Node(quantum, "Stone", at);
                    kit.Prop(body, "Shape", "rock-b", Vector3.down * 0.5f, default, new Vector3(1.1f, 0.6f, 1.1f));
                    var stand = kit.Get<BoxCollider>(body);
                    stand.center = new Vector3(0f, -0.15f, 0f);
                    stand.size = new Vector3(1.4f, 0.3f, 1.4f);
                    MeshRenderer looks = body.transform.Find("Shape").GetComponent<MeshRenderer>();
                    looks.shadowCastingMode = ShadowCastingMode.Off;
                    var q = kit.Udon<Quantum>(quantum);
                    q.body = body.transform;
                    q.shown = looks;
                    q.places = spots.ToArray();
                    q.patience = 1.2f;
                    kit.Done(q);
                    continue;
                }
                GameObject step = kit.Node(stones, "Stone " + i, at);
                kit.Prop(step, "Shape", i % 2 == 0 ? "rock-a" : "rock-c", Vector3.down * 0.5f, new Vector3(0f, i * 47f, 0f), new Vector3(1.1f, 0.6f, 1.1f));
                var box = kit.Get<BoxCollider>(step);
                box.center = new Vector3(0f, -0.15f, 0f);
                box.size = new Vector3(1.4f, 0.3f, 1.4f);
            }
        }

        /// <summary>
        /// A little dithered bunny that is only ever where somebody last saw it: unwatched (by
        /// anyone's eyes, a camera or a mirror), it goes to another island. Keeping it in one place
        /// takes a watcher, or a camera left looking at it.
        /// </summary>
        private static void QuantumBunny(WorldKit kit, GameObject world)
        {
            GameObject holder = kit.Node(world, "Quantum Bunny");
            GameObject places = kit.Node(holder, "Places");
            (string name, Vector3 at, float turn)[] spots =
            {
                ("Index", new Vector3(-7.5f, 0f, 6.5f), 140f),
                ("Blog", BlogAt + new Vector3(5f, 0f, -5f), 200f),
                ("Avatars", AvatarsAt + new Vector3(2.5f, 0f, -9f), 60f),
                ("Theater", TheaterAt + new Vector3(7f, 0f, 3f), 300f),
                ("Grill", GrillAt + new Vector3(-2.5f, 0f, 2.5f), 100f),
                ("Range", RangeAt + new Vector3(14f, 0f, -6f), 0f),
            };
            var spotted = new Transform[spots.Length];
            for (int i = 0; i < spots.Length; i++)
                spotted[i] = kit.Node(places, spots[i].name, spots[i].at, new Vector3(0f, spots[i].turn, 0f)).transform;

            GameObject body = kit.Node(holder, "Body", spots[0].at, new Vector3(0f, spots[0].turn, 0f));
            GameObject figure = kit.Node(body, "Figure", Vector3.zero, default, Vector3.one * 0.25f);
            kit.Get<MeshFilter>(figure).sharedMesh = WorldProps.Get("stanford-bunny");
            MeshRenderer shown = kit.Get<MeshRenderer>(figure);
            shown.sharedMaterial = kit.Shaded("dither", "Wirenook/World/Dither");
            var quantum = kit.Udon<Quantum>(holder);
            quantum.body = body.transform;
            quantum.shown = shown;
            quantum.places = spotted;
            quantum.patience = 1.2f;
            kit.Done(quantum);
        }

        // ---- the other pages ----

        /// <summary>/vrchat/: the street of the packages' stalls, west of the Index.</summary>
        private static void Vrchat(WorldKit kit, GameObject world)
        {
            float east = VrchatAt.x + VrchatSize.x * 0.5f;
            GameObject page = Slab(kit, world, "VRChat", VrchatAt, VrchatSize, "site-floor",
                new[] { new Vector3(VrchatSize.x * 0.5f, 0f, 0f), new Vector3(-VrchatSize.x * 0.5f, 0f, 0f), new Vector3(UtopiyaAt.x - VrchatAt.x, 0f, -VrchatSize.y * 0.5f) });
            // The street is laid from its east end 12 m west of where the stalls' node stands.
            GameObject holder = kit.Node(page, "Street", new Vector3(VrchatSize.x * 0.5f - 0.5f + 12f, 0f, 0f));
            Stalls(kit, holder);
            Lazuli(kit, page);
            Licenses(kit, page);
            Bridge(kit, world, "Bridge VRChat", Edge(IndexAt, IndexRadius, 270f), new Vector3(east, 0f, 0f));
        }

        private const string LicensesOpening = "It is my goal, in everything I make, to maximize the availability of source code.";

        /// <summary>
        /// /licenses/ at the VRChat island's west end, past the last stall: the page's title and
        /// its first sentence, then whose work the world carries and under what terms, read from
        /// CREDITS.md as it is built so the board says what the file says.
        /// </summary>
        private static void Licenses(WorldKit kit, GameObject page)
        {
            List<string> credits = Credits("CREDITS.md");
            // The rest is the world's own, under the repository's licence (CREDITS.md's first line).
            credits.Insert(0, "Source: " + ReadWorld().source + " (AGPL-3.0-or-later)");
            GameObject stand = kit.Node(page, "Licenses", new Vector3(-12f, 0f, -5.6f), Facing(0f, 1f));
            foreach (float side in new[] { -1.1f, 1.1f })
                kit.Box(stand, "Leg " + (side < 0f ? "Left" : "Right"), kit.Grain("ink"), new Vector3(side, 0.35f, 0.1f), new Vector3(0.08f, 0.7f, 0.08f));
            float height = 0.5f + credits.Count * 0.085f;
            GameObject board = kit.Sign(stand, "Board", new Vector3(0f, 0.75f + height * 0.5f, 0f), new Vector2(2.5f, height), default, "ice");
            float top = height * 0.5f;
            kit.Words(board, "Title", "Licenses", new Vector3(0f, top - 0.1f, -0.03f), 0.1f, "ink");
            kit.Words(board, "Opening", LicensesOpening, new Vector3(0f, top - 0.24f, -0.03f), 0.05f, "ink", default, TextAnchor.MiddleCenter, 70);
            for (int i = 0; i < credits.Count; i++)
                kit.Words(board, "Credit " + i, credits[i], new Vector3(-1.15f, top - 0.4f - i * 0.085f, -0.03f), 0.05f, "ink", default, TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// "Author: licence" for each line of CREDITS.md's table that is not Cassidy's own, each once,
        /// in the file's order: links become their text, and parentheses and backticks go.
        /// </summary>
        internal static List<string> Credits(string path)
        {
            string Clean(string text)
            {
                text = System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]*)\]\([^)]*\)", "$1");
                text = text.Replace("**", "").Replace("`", "");
                return System.Text.RegularExpressions.Regex.Replace(text, @"\s*\([^)]*\)", "").Trim();
            }

            var credits = new List<string>();
            foreach (string line in System.IO.File.ReadAllLines(path))
            {
                if (!line.StartsWith("| ", StringComparison.Ordinal) || line.StartsWith("| Asset", StringComparison.Ordinal) || line.StartsWith("| ---", StringComparison.Ordinal)) continue;
                string[] cells = line.Trim().Trim('|').Split(new[] { " | " }, StringSplitOptions.None);
                if (cells.Length < 4) continue;
                string[] authors = cells[cells.Length - 2].Split(';'), licences = cells[cells.Length - 1].Split(';');
                var pairs = authors.Length == licences.Length
                    ? authors.Zip(licences, (author, licence) => (author, licence))
                    : new[] { (author: cells[cells.Length - 2], licence: cells[cells.Length - 1]) };
                foreach ((string author, string licence) in pairs)
                {
                    string who = Clean(author), terms = Clean(licence);
                    if (terms.StartsWith("font ", StringComparison.Ordinal)) terms = terms.Substring(5);
                    if (who == "Cassidy Prather") continue;
                    string credit = who + ": " + terms;
                    if (!credits.Contains(credit)) credits.Add(credit);
                }
            }
            return credits;
        }

        private const string LazuliHello = "Hey there! Been a minute, hasn't it? Wild that anyone still has a link to this webpage.";
        private static readonly (string type, int weight)[] BloodTypes =
        {
            ("A+", 35), ("A-", 6), ("B+", 25), ("B-", 3), ("AB+", 4), ("AB-", 1), ("O+", 25), ("O-", 6),
        };

        /// <summary>
        /// /lazuli-aether/, which the site lists nowhere: behind the north row of stalls, where
        /// only somebody wandering finds it. Its heading, its hello, and its button, which draws a
        /// blood type with the page's own weights for whoever presses it.
        /// </summary>
        private static void Lazuli(WorldKit kit, GameObject page)
        {
            GameObject corner = kit.Node(page, "Lazuli", new Vector3(-6f, 0f, 6.1f), Facing(0f, 1f));
            kit.Box(corner, "Post", kit.Grain("ink"), new Vector3(0f, 0.5f, 0.1f), new Vector3(0.1f, 1f, 0.1f));
            GameObject sheet = kit.Sign(corner, "Sheet", new Vector3(0f, 1.3f, 0f), new Vector2(1.5f, 1.1f), new Vector3(20f, 0f, 0f), "ice");
            kit.Words(sheet, "Title", "Lazuli Calliope (Aether)", new Vector3(0f, 0.42f, -0.03f), 0.09f, "ink");
            kit.Words(sheet, "Hello", LazuliHello, new Vector3(0f, 0.17f, -0.03f), 0.055f, "ink", default, TextAnchor.MiddleCenter, 40);
            kit.Words(sheet, "Button Words", "Weighted random blood type generator :)", new Vector3(0f, -0.12f, -0.03f), 0.045f, "ink");

            GameObject button = kit.Box(sheet, "Button", "glow-magenta", new Vector3(0f, -0.25f, -0.05f), new Vector3(0.2f, 0.08f, 0.06f));
            var draw = kit.Udon<BloodType>(button);
            draw.weights = BloodTypes.Select(each => each.weight).ToArray();
            draw.results = BloodTypes.Select(each =>
            {
                GameObject result = kit.Words(sheet, "Result " + each.type, "Random Blood Type: " + each.type, new Vector3(0f, -0.4f, -0.03f), 0.06f, "violet");
                result.SetActive(false);
                return result;
            }).ToArray();
            kit.Done(draw, "Blood type");
        }

        /// <summary>The graphics tests, east: the contact lab, the light rooms and the render-queue gallery, as they were.</summary>
        private static void Tests(WorldKit kit, GameObject world)
        {
            float west = TestsAt.x - TestsSize.x * 0.5f;
            GameObject page = Slab(kit, world, "Tests", TestsAt, TestsSize, "site-floor",
                new[] { new Vector3(-TestsSize.x * 0.5f, 0f, -TestsAt.z) });
            // The rooms were built round a plaza at their parent's origin; that origin is here.
            GameObject origin = kit.Node(page, "Rooms", new Vector3(2f, 0f, 1.5f));
            Lab(kit, origin);
            Rooms(kit, origin);
            Gallery(kit, origin);
            Bridge(kit, world, "Bridge Tests", Edge(IndexAt, IndexRadius, 90f), new Vector3(west, 0f, 0f));
            Range(kit, world, page);
        }
    }
}

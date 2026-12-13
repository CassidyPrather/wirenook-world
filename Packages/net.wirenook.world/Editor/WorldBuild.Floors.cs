using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// What a room stands on: a round page or a rectangular one, its floor laid in bands of stone, a
    /// rail round its edge, a way out to each gate, and the site's grid in wire underneath.
    /// </summary>
    public static partial class WorldBuild
    {
        /// <summary>The height a room's edge runs down to before its wire cone begins.</summary>
        private const float IslandDepth = 0.9f;

        /// <summary>The value the sky windows mark the stencil with (WirenookSkyWindow.shader). It has no 64 in it: that is the shell's.</summary>
        private const int WindowStencil = 147;

        /// <summary>Half the width of the way out to a gate, and of the gap it leaves in the rail.</summary>
        private const float Out = 3f;

        /// <summary>
        /// A band of a round floor, out to a radius: a surface, and if there is a second the two take
        /// turns round it, so many times.
        /// </summary>
        private struct Band
        {
            public float To;
            public string A, B;
            public int Turns;

            public Band(float to, string a, string b = null, int turns = 0)
            {
                To = to;
                A = a;
                B = b;
                Turns = turns;
            }
        }

        private static string Floor(WorldKit kit, string picture, string tint = null)
        {
            return FloorOf(kit, (picture, tint));
        }

        /// <summary>The bands a round floor is laid in when a room asks for nothing else: its style's own floor and border.</summary>
        private static Band[] Plain(WorldKit kit, Room room)
        {
            Style style = StyleOf(room);
            float r = Mathf.Min(room.Size.x, room.Size.y) * 0.5f;
            string floor = FloorOf(kit, style.Floor), border = FloorOf(kit, style.Border);
            return new[] { new Band(r * 0.16f, border), new Band(r * 0.2f, floor), new Band(r * 0.24f, border), new Band(r * 0.8f, floor), new Band(r * 0.84f, border), new Band(r * 0.92f, floor), new Band(r, border) };
        }

        /// <summary>
        /// A round page filling its tiles: the floor in <paramref name="bands"/>, an edge down to the island's
        /// depth, the grid cone under it, a rail round it but where a gate stands, and a way from the
        /// floor out to each gate. With a <paramref name="window"/> radius, the middle is a sky window.
        /// </summary>
        private static Room Island(WorldKit kit, GameObject page, Band[] bands = null, float window = 0f)
        {
            Room room = Named(page.name);
            Style style = StyleOf(room);
            float radius = Mathf.Min(room.Size.x, room.Size.y) * 0.5f;
            if (bands == null) bands = Plain(kit, room);
            string key = Key(page.name);
            const int segments = 96;
            var batch = new Batch();
            var ground = new Shape();
            Vector3 down = Vector3.down * IslandDepth;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = Round(i / (float)segments), b = Round((i + 1) / (float)segments);
                float from = window;
                foreach (Band band in bands)
                {
                    if (band.To <= from) continue;
                    string surface = band.B != null && i * band.Turns * 2 / segments % 2 == 1 ? band.B : band.A;
                    batch[surface].Face(from > 0f ? new[] { a * from, b * from, b * band.To, a * band.To } : new[] { Vector3.zero, b * band.To, a * band.To }, Vector3.down * 10f, "white");
                    from = band.To;
                }
                ground.Face(window > 0f ? new[] { a * window, b * window, b * radius, a * radius } : new[] { Vector3.zero, b * radius, a * radius }, Vector3.down * 10f, "white");
                batch["site-edge"].Face(new[] { a * radius, b * radius, b * radius + down, a * radius + down }, Vector3.down * 2f, "white");
                batch["site-edge"].Face(window > 0f ? new[] { a * radius + down, b * radius + down, b * window + down, a * window + down } : new[] { a * radius + down, b * radius + down, down }, Vector3.zero, "white");
            }

            // The rail, and the wall nobody sees behind it, in pieces left out where a way goes out.
            GameObject fence = kit.Node(page, "Fence");
            int count = Mathf.CeilToInt(radius * Mathf.PI * 2f / 1.6f);
            for (int i = 0; i < count; i++)
            {
                Vector3 a = Round(i / (float)count) * (radius - 0.2f), b = Round((i + 1) / (float)count) * (radius - 0.2f);
                if (AtGate(room, a) || AtGate(room, b)) continue;
                RailPiece(kit, batch, fence, "Piece " + i, style, a, b);
            }
            foreach ((int side, int slot) gate in room.Gates) WayOut(kit, page, batch, fence, style, room, gate, radius);

            batch.Draw(kit, page, "floor-" + key, true);
            GameObject stand = kit.Node(page, "Ground");
            kit.Get<MeshCollider>(stand).sharedMesh = ground.Save("ground-" + key);
            Cone(kit, page, key, radius, 12);
            if (window > 0f) SkyWindow(kit, page, window);
            return room;
        }

        private static Vector3 Round(float turn)
        {
            return new Vector3(Mathf.Sin(turn * Mathf.PI * 2f), 0f, Mathf.Cos(turn * Mathf.PI * 2f));
        }

        /// <summary>Whether a spot on the edge is in front of one of the room's gates.</summary>
        private static bool AtGate(Room room, Vector3 at, float slack = -0.05f)
        {
            foreach ((int side, int slot) gate in room.Gates)
            {
                Vector3 local = Quaternion.Inverse(Quaternion.Euler(room.GateTurn(gate))) * (at - room.GateAt(gate));
                if (Mathf.Abs(local.x) < Out + slack && local.z > -Islands.Tile * 1.5f) return true;
            }
            return false;
        }

        /// <summary>From a round floor's edge out to a gate on the edge of its tiles: a floor in the border's stone, railed.</summary>
        private static void WayOut(WorldKit kit, GameObject page, Batch batch, GameObject fence, Style style, Room room, (int side, int slot) gate, float radius)
        {
            Vector3 at = room.GateAt(gate);
            Quaternion turn = Quaternion.Euler(room.GateTurn(gate));
            Vector3 local = Quaternion.Inverse(turn) * at; // x: how far along the side; z: how far out
            Vector3 Put(float x, float z, float y = 0f) => turn * new Vector3(x, y, z);
            float Edge(float x) => Mathf.Sqrt(Mathf.Max(0f, radius * radius - x * x));
            const int steps = 8;
            string floor = FloorOf(kit, style.Border);
            float nearest = local.z;
            for (int i = 0; i < steps; i++)
            {
                float a = local.x - Out + Out * 2f * i / steps, b = local.x - Out + Out * 2f * (i + 1) / steps;
                nearest = Mathf.Min(nearest, Mathf.Min(Edge(a), Edge(b)));
                if (Edge(a) >= local.z - 0.001f && Edge(b) >= local.z - 0.001f) continue;
                batch[floor].Face(new[] { Put(a, Edge(a)), Put(a, local.z), Put(b, local.z), Put(b, Edge(b)) }, Put((a + b) * 0.5f, local.z, -10f), "white");
                batch["site-edge"].Face(new[] { Put(a, Edge(a), -IslandDepth), Put(a, local.z, -IslandDepth), Put(b, local.z, -IslandDepth), Put(b, Edge(b), -IslandDepth) }, Put((a + b) * 0.5f, local.z, 10f), "white");
            }
            string name = "Way " + "NESW"[gate.side] + gate.slot;
            float length = local.z - nearest;
            if (length > 0.05f)
            {
                GameObject ground = kit.Node(page, name, Put(local.x, (local.z + nearest) * 0.5f, -IslandDepth * 0.5f), room.GateTurn(gate));
                kit.Get<BoxCollider>(ground).size = new Vector3(Out * 2f, IslandDepth, length);
            }
            batch["site-edge"].Face(new[] { Put(local.x - Out, local.z), Put(local.x + Out, local.z), Put(local.x + Out, local.z, -IslandDepth), Put(local.x - Out, local.z, -IslandDepth) }, Put(local.x, local.z - 1f, -0.4f), "white");
            foreach (int hand in new[] { -1, 1 })
            {
                float x = local.x + hand * Out, from = Edge(x) - 0.15f;
                if (local.z - from < 0.3f) continue;
                batch["site-edge"].Face(new[] { Put(x, from), Put(x, local.z), Put(x, local.z, -IslandDepth), Put(x, from, -IslandDepth) }, Put(local.x, local.z, -0.4f), "white");
                if (local.z - 0.9f - from < 0.1f) continue; // the pier stands where it would
                RailPiece(kit, batch, fence, name + (hand < 0 ? " Left" : " Right"), style, Put(x - hand * 0.15f, from), Put(x - hand * 0.15f, local.z - 0.9f));
            }
        }

        /// <summary>
        /// A length of rail from one spot to another: stone posts with a ball on each, a rounded
        /// handrail, and between the posts two bars with a ring held in them; and a wall nobody sees, higher.
        /// </summary>
        private static void RailPiece(WorldKit kit, Batch batch, GameObject fence, string name, Style style, Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            float length = along.magnitude, bearing = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            if (length < 0.05f) return;
            Shape stone = batch[kit.Surface(style.Wall.picture, style.Wall.tint)], trim = batch["prop"];
            var turn = new Vector3(0f, bearing, 0f);
            trim.Finish(style.Trim == "brass" ? Shape.Metal : Shape.Painted);
            foreach (Shape shape in new[] { stone, trim }) shape.At(a, turn);
            float middle = length * 0.5f;
            stone.Box(new Vector3(0f, 0.11f, middle), new Vector3(0.26f, 0.22f, length), "white", 0f, 0.9f, 0.02f);
            trim.Box(new Vector3(0f, 1.0f, middle), new Vector3(0.12f, 0.07f, length), style.Trim, 0f, 1f, 0.026f);
            const float low = 0.4f, high = 0.84f, round = (high - low) * 0.5f;
            foreach (float y in new[] { low, high }) trim.Box(new Vector3(0f, y, middle), new Vector3(0.026f, 0.026f, length), style.Trim, 0f, 1f, 0.007f);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.6f));
            float bay = length / posts;
            for (int i = 0; i < posts; i++)
            {
                float z = i * bay;
                stone.Box(new Vector3(0f, 0.55f, z), new Vector3(0.19f, 1.1f, 0.19f), "white", 0f, 1f, 0.018f);
                trim.Course(new Vector3(0f, 1.08f, z), 0.095f, 0.095f, 0.018f, new[] { V(0f, 0f), V(0.012f, 0f), V(0.03f, 0.03f), V(0.03f, 0.055f), V(0f, 0.07f) }, style.Trim, true, false, 0f, 1);
                trim.Ball(new Vector3(0f, 1.205f, z), new Vector3(0.14f, 0.13f, 0.14f), style.Trim, 0f, 8);
                if (bay < 0.9f) continue;
                float at = z + bay * 0.5f;
                trim.Tube(Enumerable.Range(0, 14).Select(k => k * Mathf.PI / 7f).Select(k => new Vector3(0f, (low + high) * 0.5f + Mathf.Cos(k) * round, at + Mathf.Sin(k) * round)).ToArray(), 0.012f, style.Trim, 0f, true, 4);
                foreach (float off in new[] { -0.4f, -0.31f, 0.31f, 0.4f })
                    trim.Box(new Vector3(0f, (low + high) * 0.5f, at + off * bay * 0.95f), new Vector3(0.018f, high - low, 0.018f), style.Trim, 0f, 1f, 0f);
            }
            foreach (Shape shape in new[] { stone, trim }) shape.Home();
            trim.Finish();
            GameObject wall = kit.Node(fence, name, (a + b) * 0.5f + Vector3.up * 1.1f, turn);
            kit.Get<BoxCollider>(wall).size = new Vector3(0.3f, 2.2f, length + 0.1f);
        }

        /// <summary>
        /// A rectangular page filling its tiles, as <see cref="Island"/>: a border, a line in the floor, and
        /// the floor, in its style's surfaces or in those given.
        /// </summary>
        private static Room Slab(WorldKit kit, GameObject page, string floor = null, string border = null, bool rails = true)
        {
            Room room = Named(page.name);
            Style style = StyleOf(room);
            if (floor == null) floor = FloorOf(kit, style.Floor);
            if (border == null) border = FloorOf(kit, style.Border);
            float hx = room.Size.x * 0.5f, hz = room.Size.y * 0.5f;
            string key = Key(page.name);
            Vector3 down = Vector3.down * IslandDepth;
            var batch = new Batch();
            float edge = Mathf.Min(1.2f, hx * 0.2f);
            void Frame(string surface, float outer, float inner)
            {
                Level(batch[surface], -hx + outer, hx - outer, hz - inner, hz - outer, 0f);
                Level(batch[surface], -hx + outer, hx - outer, -hz + outer, -hz + inner, 0f);
                Level(batch[surface], -hx + outer, -hx + inner, -hz + inner, hz - inner, 0f);
                Level(batch[surface], hx - inner, hx - outer, -hz + inner, hz - inner, 0f);
            }
            Frame(border, 0f, edge);
            Frame(floor, edge, edge + 0.25f);
            Frame(border, edge + 0.25f, edge + 0.4f);
            Level(batch[floor], -hx + edge + 0.4f, hx - edge - 0.4f, -hz + edge + 0.4f, hz - edge - 0.4f, 0f);

            // The body is a box, solid: its top lies under the floor, which is lifted over it.
            kit.Box(page, "Body", "site-edge", down * 0.5f, new Vector3(hx * 2f, IslandDepth, hz * 2f));

            GameObject fence = kit.Node(page, "Fence");
            var corners = new[] { new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz), new Vector3(hx, 0f, -hz) };
            int piece = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 inward = -new Vector3(corners[i].x + corners[(i + 1) % 4].x, 0f, corners[i].z + corners[(i + 1) % 4].z).normalized * 0.2f;
                Vector3 a = corners[i] + inward, b = corners[(i + 1) % 4] + inward;
                Vector3 along = (b - a).normalized;
                float length = Vector3.Distance(a, b);
                // Where the gates on this side stand, as lengths along it; the rail runs between them.
                var gaps = new List<float>();
                foreach ((int side, int slot) gate in room.Gates)
                {
                    float at = Vector3.Dot(room.GateAt(gate) - a, along);
                    if (Vector3.Distance(a + along * at, room.GateAt(gate)) < 0.5f) gaps.Add(at);
                }
                float from = 0f;
                foreach (float gap in gaps.OrderBy(at => at).Append(length + Out))
                {
                    float to = Mathf.Min(length, gap - Out + 0.1f);
                    if (to - from > 0.2f)
                    {
                        if (rails) RailPiece(kit, batch, fence, "Piece " + piece++, style, a + along * from, a + along * to);
                        else
                        {
                            GameObject wall = kit.Node(fence, "Piece " + piece++, a + along * (from + to) * 0.5f + Vector3.up * 1.1f, new Vector3(0f, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, 0f));
                            kit.Get<BoxCollider>(wall).size = new Vector3(0.3f, 2.2f, to - from + 0.1f);
                        }
                    }
                    from = gap + Out - 0.02f; // its first post stands clear of the pier's side
                }
            }

            // The grid pyramid under it: its four edges, and lines across its faces.
            float depth = Mathf.Min(hx, hz) * 1.5f, width = 0.06f + Mathf.Min(hx, hz) * 0.006f;
            Vector3 apex = down + Vector3.down * depth;
            Shape wire = batch["prop"];
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i] + down, b = corners[(i + 1) % 4] + down;
                Strut(wire, a, apex, width, "glow-cyan");
                for (int step = 1; step <= 3; step++)
                {
                    float t = step / 4f;
                    Strut(wire, Vector3.Lerp(a, apex, t), Vector3.Lerp(b, apex, t), width * 0.8f, "glow-cyan");
                    Strut(wire, Vector3.Lerp(a, b, t), apex, width * 0.6f, "glow-lavender");
                }
            }
            batch.Draw(kit, page, "floor-" + key, true);
            return room;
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
                Vector3 a = Round(i / (float)segments) * radius, b = Round((i + 1) / (float)segments) * radius;
                Strut(wire, foot + a, apex, width, "glow-cyan");
                for (int ring = 1; ring <= 3; ring++)
                {
                    float t = ring / 4f;
                    Strut(wire, Vector3.Lerp(foot + a, apex, t), Vector3.Lerp(foot + b, apex, t), width * 0.8f, "glow-lavender");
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

        /// <summary>The point on a round island's edge at that bearing (degrees from north).</summary>
        internal static Vector3 Edge(Vector3 centre, float radius, float bearing)
        {
            return centre + Round(bearing / 360f) * radius;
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
            UnityEditor.EditorUtility.SetDirty(mark);
            Material grid = kit.Shaded("sky-window-grid", "Wirenook/World/SkyWindow");
            grid.SetFloat("_Mark", 0f);
            grid.SetFloat("_Ref", WindowStencil);
            grid.SetColor("_Color", new Color(0.84f, 0.98f, 1f, 0.55f));
            grid.SetFloat("_Cells", 1f);
            grid.SetFloat("_Line", 0.025f);
            grid.renderQueue = (int)RenderQueue.Geometry + 12;
            UnityEditor.EditorUtility.SetDirty(grid);
            Material abyss = kit.Shaded("abyss", "Wirenook/World/Abyss");
            abyss.SetFloat("_Ref", WindowStencil);
            Skied(abyss);
            abyss.renderQueue = (int)RenderQueue.Geometry + 11;
            UnityEditor.EditorUtility.SetDirty(abyss);

            var disc = new Shape();
            const int segments = 64;
            for (int i = 0; i < segments; i++)
                disc.Face(new[] { Vector3.zero, Round((i + 1) / (float)segments) * radius, Round(i / (float)segments) * radius }, Vector3.down, "white");
            GameObject window = kit.Drawn(island, "Sky Window", disc.Save("sky-window-" + Mathf.RoundToInt(radius * 10f)), mark, Vector3.zero);
            window.GetComponent<MeshRenderer>().sharedMaterials = new[] { mark, grid };
            kit.Get<MeshCollider>(window).sharedMesh = window.GetComponent<MeshFilter>().sharedMesh;

            GameObject below = kit.Ball(island, "Sky Below", "abyss", Vector3.down * 1f, Vector3.one * (radius * 2f + 4f));
            MeshRenderer shown = below.GetComponent<MeshRenderer>();
            shown.sharedMaterial = abyss;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
        }
    }
}

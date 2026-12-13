using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The map: every page that is a room, how big it is in 8 m tiles, where its gates stand, what
    /// sky it is under and what its ways are built of, and which gates are linked when somebody
    /// arrives. <see cref="Islands"/> does the rest, here and in the world; docs/GATES.md says how.
    /// </summary>
    public static partial class WorldBuild
    {
        /// <summary>The sides of a room, as <see cref="Islands"/> numbers them.</summary>
        internal const int N = 0, E = 1, S = 2, W = 3;

        internal sealed class Room
        {
            /// <summary>Its object's name, and its page's path.</summary>
            public string Name, Path;
            /// <summary>Other pages that are in it.</summary>
            public string[] Also = new string[0];
            /// <summary>Its size in tiles, east and north.</summary>
            public int Wide, Deep;
            /// <summary>Where its south-west tile is, from the world's middle tile, if it never moves.</summary>
            public (int x, int z)? Anchor;
            /// <summary>It may be seen from a neighbour that may be seen too.</summary>
            public bool Open;
            /// <summary>No gate leads to it when the world starts, and nothing says it is there.</summary>
            public bool Secret;
            public string Sky = "site", Style = "marble";
            public (int side, int slot)[] Gates;
            public Action<WorldKit, GameObject> Build;

            public GameObject Node;
            public Vector2 Size => new Vector2(Wide, Deep) * Islands.Tile;

            /// <summary>Where a gate stands, from the room's middle, and which way it faces out.</summary>
            public Vector3 GateAt((int side, int slot) gate)
            {
                float along = (gate.slot - ((gate.side == N || gate.side == S ? Wide : Deep) - 1) * 0.5f) * Islands.Tile;
                switch (gate.side)
                {
                    case N: return new Vector3(along, 0f, Size.y * 0.5f);
                    case S: return new Vector3(along, 0f, -Size.y * 0.5f);
                    case E: return new Vector3(Size.x * 0.5f, 0f, along);
                    default: return new Vector3(-Size.x * 0.5f, 0f, along);
                }
            }

            public Vector3 GateTurn((int side, int slot) gate)
            {
                return new Vector3(0f, gate.side * 90f, 0f);
            }
        }

        private static Room[] _rooms;

        /// <summary>Every room. The order is the order they are numbered in.</summary>
        internal static Room[] Plan()
        {
            return new[]
            {
                new Room { Name = "Index", Path = "/", Also = new[] { "/attendee-guide/", "/webring-widget/" }, Wide = 5, Deep = 5, Anchor = (-2, -2),
                    Gates = new[] { (N, 1), (N, 2), (N, 3), (E, 1), (E, 2), (E, 3), (S, 2), (W, 1), (W, 2), (W, 3) }, Build = Index },
                new Room { Name = "Blog", Path = "/blog/", Wide = 5, Deep = 5, Style = "library",
                    Gates = new[] { (S, 2), (N, 2), (E, 1), (E, 3), (W, 1), (W, 3) }, Build = Blog },
                new Room { Name = "Board Games", Path = "/blog/board-games/", Wide = 4, Deep = 3, Style = "library",
                    Gates = new[] { (E, 1), (W, 1), (N, 1), (S, 1) }, Build = BoardGames },
                new Room { Name = "Steam", Path = "/blog/reviews/steam/", Wide = 4, Deep = 3, Style = "library",
                    Gates = new[] { (W, 1), (E, 1), (N, 2), (S, 2) }, Build = Steam },
                new Room { Name = "Goodreads", Path = "/blog/reviews/goodreads/", Also = new[] { "/blog/reviews/" }, Wide = 3, Deep = 3, Style = "library",
                    Gates = new[] { (W, 1), (E, 1), (N, 1), (S, 1) }, Build = Goodreads },
                new Room { Name = "Vndb", Path = "/blog/reviews/vndb/", Wide = 3, Deep = 1, Style = "library",
                    Gates = new[] { (S, 1), (W, 0), (E, 0) }, Build = Vndb },
                new Room { Name = "Moloch", Path = "/blog/moloch/", Wide = 3, Deep = 3, Sky = "texas", Style = "porch",
                    Gates = new[] { (S, 1), (W, 1) }, Build = Moloch },
                new Room { Name = "Notice of Seizure", Path = "/adam-carpenter/", Wide = 3, Deep = 3, Secret = true, Sky = "seized", Style = "seized",
                    Gates = new[] { (S, 1), (N, 1), (E, 1), (W, 1) }, Build = Seized },
                new Room { Name = "Cohost", Path = "/cohost/", Wide = 3, Deep = 3, Sky = "cohost", Style = "cohost",
                    Gates = new[] { (E, 1), (S, 1), (N, 1), (W, 1) }, Build = Cohost },
                new Room { Name = "Style", Path = "/style/", Wide = 3, Deep = 3,
                    Gates = new[] { (W, 1), (N, 1), (S, 1), (E, 1) }, Build = StyleKit },
                new Room { Name = "Games", Path = "/games/", Wide = 3, Deep = 2,
                    Gates = new[] { (S, 1), (W, 0), (E, 0) }, Build = Games },
                new Room { Name = "Guestbook", Path = "/guestbook/", Wide = 3, Deep = 2, Secret = true, Style = "works",
                    Gates = new[] { (S, 1), (N, 1), (E, 0), (W, 0) }, Build = Guestbook },
                new Room { Name = "Licenses", Path = "/licenses/", Wide = 3, Deep = 2,
                    Gates = new[] { (E, 0), (W, 0), (S, 1) }, Build = Licenses },
                new Room { Name = "Theater", Path = "/playlists/", Wide = 3, Deep = 3, Anchor = (-1, -12), Style = "velvet",
                    Gates = new[] { (N, 1), (E, 1) }, Build = Theater },
                new Room { Name = "VRChat", Path = "/vrchat/", Wide = 5, Deep = 3, Open = true,
                    Gates = new[] { (E, 1), (W, 1), (S, 1), (N, 3) }, Build = Vrchat },
                new Room { Name = "Avatars", Path = "/avatars/", Wide = 5, Deep = 5, Open = true,
                    Gates = new[] { (E, 2) }, Build = Avatars },
                new Room { Name = "Tests", Path = "/vrchat/tests/", Wide = 9, Deep = 6, Anchor = (10, -3), Style = "works",
                    Gates = new[] { (W, 2), (N, 0), (N, 4) }, Build = Tests },
                new Room { Name = "Range", Path = "/vrchat/range/", Wide = 4, Deep = 2, Style = "works",
                    Gates = new[] { (S, 2), (W, 0), (E, 0) }, Build = Range },
                new Room { Name = "Utopiya", Path = "/arms-derby/", Also = new[] { "/omninet-elegy/" }, Wide = 3, Deep = 2, Sky = "utopiya", Style = "utopiya",
                    Gates = new[] { (N, 1) }, Build = Utopiya },
                new Room { Name = "Lazuli", Path = "/lazuli-aether/", Wide = 1, Deep = 1, Secret = true, Sky = "lazuli",
                    Gates = new[] { (S, 0), (N, 0) }, Build = Lazuli },
                new Room { Name = "Yard", Path = "/yard/", Wide = 3, Deep = 3, Secret = true, Sky = "seized", Style = "works",
                    Gates = new[] { (S, 1), (W, 1), (E, 1) }, Build = Yard },
                new Room { Name = "Power", Path = "/robots.txt", Wide = 3, Deep = 2, Secret = true, Sky = "under", Style = "works",
                    Gates = new[] { (S, 1), (N, 1), (E, 0), (W, 0) }, Build = Power },
                new Room { Name = "Water", Path = "/blog/feed.xml", Also = new[] { "/blog/index.xml", "/index.xml" }, Wide = 3, Deep = 2, Secret = true, Sky = "under", Style = "works",
                    Gates = new[] { (S, 1), (N, 1), (E, 0), (W, 0) }, Build = Water },
                new Room { Name = "Translation", Path = "/blog/index.json", Wide = 3, Deep = 2, Secret = true, Sky = "under", Style = "works",
                    Gates = new[] { (S, 1), (N, 1), (E, 0), (W, 0) }, Build = Translation },
                new Room { Name = "Coherence", Path = "/llms.txt", Wide = 3, Deep = 3, Secret = true, Sky = "under", Style = "works",
                    Gates = new[] { (S, 1), (N, 1), (E, 1), (W, 1) }, Build = Coherence },
                new Room { Name = "Attention", Path = "/sitemap.xml", Wide = 3, Deep = 3, Secret = true, Sky = "under", Style = "works",
                    Gates = new[] { (S, 1), (N, 1), (E, 1), (W, 1) }, Build = Attention },
            };
        }

        /// <summary>The links everybody arrives to, made in this order: from a room's gate to a page.</summary>
        internal static readonly (string room, int side, int slot, string path)[] Links =
        {
            ("Index", N, 2, "/blog/"), ("Index", W, 2, "/vrchat/"), ("Index", E, 2, "/vrchat/tests/"), ("Index", S, 2, "/playlists/"),
            ("Index", W, 3, "/cohost/"), ("Index", E, 3, "/games/"), ("Index", E, 1, "/style/"), ("Index", W, 1, "/licenses/"),
            ("VRChat", W, 1, "/avatars/"), ("VRChat", S, 1, "/arms-derby/"), ("Tests", N, 0, "/vrchat/range/"),
            ("Blog", N, 2, "/blog/moloch/"), ("Blog", E, 3, "/blog/reviews/steam/"), ("Blog", W, 3, "/blog/board-games/"), ("Steam", E, 1, "/blog/reviews/goodreads/"),
            ("Steam", N, 2, "/blog/reviews/vndb/"),
        };

        internal static Room Named(string name)
        {
            return _rooms.First(room => room.Name == name);
        }

        /// <summary>
        /// Fills in the map and lays it out: after this every room has its node, where it stands.
        /// What is in the rooms comes after, and <see cref="Connect"/> after that.
        /// </summary>
        private static Islands Chart(WorldKit kit, GameObject world, DayNight dayNight)
        {
            _rooms = Plan();
            // A post is in the blog's room, or in cohost's if that is where it was posted, unless it has a room of its own.
            foreach (string era in new[] { "Blog", "Cohost" })
                Named(era).Also = Named(era).Also.Concat(ReadSite().posts.Where(post => post.section == "cohost" == (era == "Cohost"))
                    .Select(post => post.path).Where(path => _rooms.All(room => room.Path != path))).ToArray();
            GameObject holder = kit.Node(world, "Islands");
            var islands = Map(_rooms, kit.Udon<Islands>(holder), out int failed);
            if (failed >= 0) throw new InvalidOperationException($"the map has no way from {Links[failed].room} to {Links[failed].path}\n" + Drawn(islands));
            islands.rooms = new Transform[_rooms.Length];
            for (int i = 0; i < _rooms.Length; i++)
            {
                _rooms[i].Node = kit.Node(world, _rooms[i].Name);
                _rooms[i].Node.transform.localPosition = islands.RoomAt(i);
                islands.rooms[i] = _rooms[i].Node.transform;
            }
            Debug.Log("map:\n" + Drawn(islands));
            return islands;
        }

        /// <summary>Fills in an <see cref="Islands"/>'s map and links it as the world starts. Gives the first link that could not be made, or -1.</summary>
        internal static Islands Map(Room[] rooms, Islands islands, out int failed)
        {
            _rooms = rooms;
            string[] skies = Skies.Select(sky => sky.name).Where(name => name != "night").ToArray();
            islands.paths = rooms.Select(room => room.Path).ToArray();
            islands.alsoPaths = rooms.SelectMany(room => room.Also).ToArray();
            islands.alsoRoom = rooms.SelectMany((room, i) => room.Also.Select(_ => i)).ToArray();
            islands.wide = rooms.Select(room => room.Wide).ToArray();
            islands.deep = rooms.Select(room => room.Deep).ToArray();
            islands.anchored = rooms.Select(room => room.Anchor.HasValue).ToArray();
            islands.open = rooms.Select(room => room.Open).ToArray();
            islands.skyOf = rooms.Select(room => Index(skies, room.Sky, "sky")).ToArray();
            islands.styleOf = rooms.Select(room => Index(Styles.Select(style => style.Name).ToArray(), room.Style, "style")).ToArray();
            islands.gateRoom = rooms.SelectMany((room, i) => room.Gates.Select(_ => i)).ToArray();
            islands.gateSide = rooms.SelectMany(room => room.Gates.Select(gate => gate.side)).ToArray();
            islands.gateSlot = rooms.SelectMany(room => room.Gates.Select(gate => gate.slot)).ToArray();
            var from = new int[rooms.Length + 1];
            for (int i = 0; i < rooms.Length; i++)
            {
                from[i + 1] = from[i] + rooms[i].Gates.Length;
                foreach ((int side, int slot) in rooms[i].Gates)
                    if (slot >= (side == N || side == S ? rooms[i].Wide : rooms[i].Deep))
                        throw new InvalidOperationException($"{rooms[i].Name} has no tile for its gate {side}, {slot}");
            }
            islands.gatesFrom = from;

            // Arrange counts them; the build puts the rooms themselves in after.
            islands.rooms = new Transform[rooms.Length];
            int[] linkGate = Links.Select(link => GateOf(link.room, link.side, link.slot)).ToArray();
            int[] linkRoom = Links.Select(link => Array.FindIndex(rooms, room => room.Path == link.path)).ToArray();
            failed = islands.Arrange(rooms.Select(room => Islands.Middle + (room.Anchor?.x ?? 0)).ToArray(),
                rooms.Select(room => Islands.Middle + (room.Anchor?.z ?? 0)).ToArray(), linkGate, linkRoom);
            return islands;
        }

        private static int Index(string[] names, string name, string what)
        {
            int found = Array.IndexOf(names, name);
            if (found < 0) throw new InvalidOperationException($"no {what} called {name}");
            return found;
        }

        internal static int GateOf(string room, int side, int slot)
        {
            int first = 0;
            foreach (Room each in _rooms)
            {
                if (each.Name == room)
                {
                    int at = Array.IndexOf(each.Gates, (side, slot));
                    if (at < 0) throw new InvalidOperationException($"{room} has no gate at {side}, {slot}");
                    return first + at;
                }
                first += each.Gates.Length;
            }
            throw new InvalidOperationException("no room called " + room);
        }

        /// <summary>The map in letters, north at the top: a letter for a room, a dot for its margin, a hash for a hall.</summary>
        internal static string Drawn(Islands islands)
        {
            islands.Chart();
            int[] map = islands.Tiles();
            int low = Islands.Span, high = 0, left = Islands.Span, right = 0;
            for (int i = 0; i < map.Length; i++)
            {
                if (map[i] == 0) continue;
                int x = i % Islands.Span, z = i / Islands.Span;
                low = Mathf.Min(low, z); high = Mathf.Max(high, z); left = Mathf.Min(left, x); right = Mathf.Max(right, x);
            }
            var lines = new List<string>();
            for (int z = high; z >= low; z--)
            {
                var line = new System.Text.StringBuilder("  ");
                for (int x = left; x <= right; x++)
                {
                    int mark = map[z * Islands.Span + x];
                    if (mark == 0) line.Append(' ');
                    else if (mark >= 1000) line.Append('#');
                    else
                    {
                        int room = mark - 1;
                        bool inside = x >= islands.roomX[room] && x < islands.roomX[room] + islands.wide[room] && z >= islands.roomZ[room] && z < islands.roomZ[room] + islands.deep[room];
                        line.Append(inside ? (char)('A' + room) : '.');
                    }
                }
                lines.Add(line.ToString().TrimEnd());
            }
            lines.Add("  " + string.Join(", ", _rooms.Select((room, i) => $"{(char)('A' + i)} {room.Name}{(islands.Parked(i) ? " (off the map)" : "")}")));
            return string.Join("\n", lines);
        }

        /// <summary>
        /// Once the rooms are built: their gates, the pieces ways are laid from, the shell, what is
        /// behind it all, and the lists of what is drawn for each room.
        /// </summary>
        private static void Connect(WorldKit kit, GameObject world, Islands islands, DayNight dayNight)
        {
            var gates = new List<Gate>();
            foreach (Room room in _rooms)
            {
                GameObject holder = kit.Node(room.Node, "Gates");
                foreach ((int side, int slot) gate in room.Gates) gates.Add(BuildGate(kit, holder, room, gate));
            }
            islands.gates = gates.ToArray();
            islands.pathsOther = _rooms.Select(room => LojbanPath(room.Path)).ToArray();
            Panels(kit, islands);
            islands.pieces = BuildPieces(kit, world);
            islands.ways = kit.Node(world, "Ways").transform;
            islands.dayNight = dayNight;

            GameObject shell = kit.Node(world, "Shell", new Vector3(0f, 20f, 0f), default, new Vector3(72f, 180f, 72f));
            kit.Get<MeshFilter>(shell).sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            MeshRenderer walls = kit.Get<MeshRenderer>(shell);
            walls.sharedMaterials = new[] { ShellCoat(kit, 0), ShellCoat(kit, 1), ShellCoat(kit, 2) };
            walls.shadowCastingMode = ShadowCastingMode.Off;
            walls.receiveShadows = false;
            walls.lightProbeUsage = LightProbeUsage.Off;
            walls.reflectionProbeUsage = ReflectionProbeUsage.Off;
            islands.shell = walls;

            islands.skyThings = SkyThings(kit, world, out GameObject[] skyThingsOf).transform;
            islands.skyThingsOf = skyThingsOf;
            Plants(kit);
            Fog(kit);
            islands.backstage = Backstage(kit, world, islands);

            // What is drawn for each room: everything in it that the build left switched on.
            var shown = new List<Renderer>();
            var lamps = new List<Light>();
            var shownFrom = new List<int> { 0 };
            var lampsFrom = new List<int> { 0 };
            var glows = new List<GameObject>();
            var glowsFrom = new List<int> { 0 };
            foreach (Room room in _rooms)
            {
                // What can be carried goes where it is carried to, so it is left on; away from here the shell hides it.
                shown.AddRange(room.Node.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled && kit.Keeps(renderer) &&
                    renderer.GetComponentInParent<VRC.SDK3.Components.VRCPickup>(true) == null));
                lamps.AddRange(room.Node.GetComponentsInChildren<Light>(true).Where(light => light.enabled && kit.Keeps(light) && light.lightmapBakeType != LightmapBakeType.Baked));
                shownFrom.Add(shown.Count);
                lampsFrom.Add(lamps.Count);
                glows.AddRange(room.Node.GetComponentsInChildren<VRCLightVolumes.PointLightVolumeInstance>(true).Where(kit.Keeps).Select(light => light.gameObject));
                glowsFrom.Add(glows.Count);
            }
            islands.shown = shown.ToArray();
            islands.shownFrom = shownFrom.ToArray();
            islands.lamps = lamps.ToArray();
            islands.lampsFrom = lampsFrom.ToArray();
            islands.glows = glows.ToArray();
            islands.glowsFrom = glowsFrom.ToArray();
            kit.Done(islands);
            EditorUtility.SetDirty(islands);
        }
    }
}

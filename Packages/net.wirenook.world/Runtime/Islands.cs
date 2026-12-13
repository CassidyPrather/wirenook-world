using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// The map: which rooms there are, where each one is now, which gate leads to which, and the
    /// halls between them. See docs/GATES.md.
    ///
    /// The map is a grid of 8 m tiles. What is synced is each room's tile, each gate's partner and
    /// each hall's turns; every client makes the rest from that, and only what it is about to see.
    /// The build calls the same methods (<see cref="Arrange"/>) to lay out the world everybody
    /// arrives in, so there is one set of rules.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class Islands : UdonSharpBehaviour
    {
        public const float Tile = 8f;
        /// <summary>Tiles across the map, and the tile the world's origin is in the middle of.</summary>
        public const int Span = 96, Middle = 48;
        /// <summary>The longest hall, in tiles.</summary>
        public const int Longest = 24;
        /// <summary>Tiles round a room that are its own: one of bridge, one of vestibule.</summary>
        public const int Margin = 2;
        /// <summary>Half the width inside a hall, and how high inside it is.</summary>
        public const float HallHalf = 2.75f, HallHigh = 4.6f;
        /// <summary>Half the width of the passage across a vestibule.</summary>
        public const float Passage = 1.3f;
        /// <summary>How high the rooms nobody has linked are kept, and how far apart.</summary>
        public const float ParkHeight = 400f, ParkGap = 160f;
        /// <summary>What a zone is called when it is neither a room nor a hall.</summary>
        public const int Offstage = -1;
        private const int HallMark = 1000;

        /// <summary>The kinds of piece a way is laid from, in each style's run of <see cref="pieces"/>.</summary>
        public const int Leg = 0, Vestibule = 1, Hall = 2, Corner = 3, Kinds = 4;

        [Header("Rooms")]
        public Transform[] rooms;
        /// <summary>The page each room is, without the host: "/blog/".</summary>
        public string[] paths;
        /// <summary>The same paths, for while nothing is translated (Mains).</summary>
        public string[] pathsOther;
        /// <summary>Other pages that are in a room, and which room.</summary>
        public string[] alsoPaths;
        public int[] alsoRoom;
        public int[] wide, deep;
        /// <summary>Never moved: the home page, and rooms with things in them that physics or the network place.</summary>
        public bool[] anchored;
        /// <summary>May be seen from a neighbour that may be seen too, along a straight bridge.</summary>
        public bool[] open;
        public int[] skyOf, styleOf;
        /// <summary>The renderers and lights that are only on while their room is drawn, room after room.</summary>
        public Renderer[] shown;
        public int[] shownFrom;
        public Light[] lamps;
        public int[] lampsFrom;
        /// <summary>
        /// The rooms' light volumes, which are switched by their objects: one that is off is off the manager's list,
        /// and every avatar's shader has that much less to go through. Switched on, it lights from where it is then.
        /// </summary>
        public GameObject[] glows;
        public int[] glowsFrom;

        [Header("Gates")]
        public Gate[] gates;
        public int[] gateRoom, gateSide, gateSlot;
        public int[] gatesFrom;

        [Header("Ways")]
        public GameObject[] pieces;
        public Transform ways;

        [Header("What is round you")]
        public Renderer shell;
        public Transform skyThings;
        public GameObject[] skyThingsOf;
        public GameObject backstage;
        public DayNight dayNight;

        [UdonSynced] public int[] roomX, roomZ;
        [UdonSynced] public int[] other;
        [UdonSynced] public bool[] began;
        [UdonSynced] public byte[] turns;
        [UdonSynced] public int refusedGate = -1;
        [UdonSynced] public int refusals;

        /// <summary>Where the visitor is: a room's number, <see cref="Offstage"/>, or -2 - g in the hall gate g began.</summary>
        [System.NonSerialized] public int here = -1000;

        /// <summary>Goes up each time the map is laid anew.</summary>
        [System.NonSerialized] public int changes;
        private bool _other;
        private int[] _map, _arms;
        /// <summary>The tiles in front of gates that lead nowhere yet, and whether to leave those clear.</summary>
        private bool[] _keep;
        private bool _polite;
        private int[] _queue, _stamp, _came;

        // A rearrangement being worked out (see Begin). The map in use is put aside while a step
        // of it runs and put back after, so the world goes on meanwhile.
        private bool _solving;
        private int _askGate, _askRoom, _attempt, _at, _dropped, _fewest;
        private bool _progress;
        private int[] _links, _linkTo;
        private int _linkCount;
        private bool[] _made, _keptLink, _pinned, _promised;
        private int _onto = -1;
        private int[] _liveX, _liveZ, _liveOther, _workX, _workZ, _workOther, _bestX, _bestZ, _bestOther;
        private bool[] _liveBegan, _workBegan, _bestBegan;
        private byte[] _liveTurns, _workTurns, _bestTurns;
        private int _run;
        private int _refusalsSeen;
        private bool[] _roomOn;
        private GameObject[] _pool;
        private int[] _poolKind;
        private bool[] _poolUsed;
        private int _poolCount;
        private VRCPlayerApi[] _players;

        private void Start()
        {
            _refusalsSeen = refusals;
            Apply();
        }

        public override void OnDeserialization()
        {
            // Somebody else's map arrived while we were thinking about ours: theirs is the map now.
            if (_solving)
            {
                _solving = false;
                _promised = null;
                _pinned = null;
            }
            Apply();
            if (_refusalsSeen == refusals) return;
            _refusalsSeen = refusals;
            if (refusedGate >= 0) gates[refusedGate].Refuse();
        }

        private void Update()
        {
            VRCPlayerApi player = Networking.LocalPlayer;
            if (player == null) return;
            Look(player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position);
        }

        /// <summary>Draws what there is to see from a place. Every frame, from the visitor's head.</summary>
        public void Look(Vector3 head)
        {
            int zone = Zone(head);
            if (zone != here) Enter(zone);
        }

        // ---- where things are ----

        /// <summary>The middle of a tile, on the ground.</summary>
        public Vector3 TileAt(int x, int z)
        {
            return new Vector3((x - Middle) * Tile, 0f, (z - Middle) * Tile);
        }

        /// <summary>Sides are 0 north (+z), 1 east (+x), 2 south, 3 west.</summary>
        public int StepX(int side)
        {
            return side == 1 ? 1 : side == 3 ? -1 : 0;
        }

        public int StepZ(int side)
        {
            return side == 0 ? 1 : side == 2 ? -1 : 0;
        }

        /// <summary>The tile <paramref name="n"/> out from a gate, if its room's corner were at tile 0.</summary>
        private int RelX(int gate, int n)
        {
            int side = gateSide[gate], room = gateRoom[gate];
            if (side == 1) return wide[room] - 1 + n;
            if (side == 3) return -n;
            return gateSlot[gate];
        }

        private int RelZ(int gate, int n)
        {
            int side = gateSide[gate], room = gateRoom[gate];
            if (side == 0) return deep[room] - 1 + n;
            if (side == 2) return -n;
            return gateSlot[gate];
        }

        public int OutX(int gate, int n)
        {
            return roomX[gateRoom[gate]] + RelX(gate, n);
        }

        public int OutZ(int gate, int n)
        {
            return roomZ[gateRoom[gate]] + RelZ(gate, n);
        }

        public bool Parked(int room)
        {
            return roomX[room] < 0;
        }

        public Vector3 RoomAt(int room)
        {
            if (Parked(room)) return new Vector3(room * ParkGap, ParkHeight, 0f);
            return new Vector3((roomX[room] + (wide[room] - 1) * 0.5f - Middle) * Tile, 0f, (roomZ[room] + (deep[room] - 1) * 0.5f - Middle) * Tile);
        }

        /// <summary>Whether two linked gates are joined by a straight open bridge, with both rooms drawn.</summary>
        public bool Straight(int gate)
        {
            int far = other[gate];
            if (far < 0) return false;
            return open[gateRoom[gate]] && open[gateRoom[far]] && Abut(gate, far);
        }

        /// <summary>Whether two gates face each other with their vestibules back to back, so no hall is needed.</summary>
        private bool Abut(int gate, int far)
        {
            return OutX(gate, 3) == OutX(far, 2) && OutZ(gate, 3) == OutZ(far, 2) && OutX(far, 3) == OutX(gate, 2) && OutZ(far, 3) == OutZ(gate, 2);
        }

        /// <summary>The zone a point is in: a room, a hall, or neither.</summary>
        public int Zone(Vector3 p)
        {
            if (p.y > ParkHeight * 0.5f)
            {
                int parked = Mathf.RoundToInt(p.x / ParkGap);
                return parked >= 0 && parked < rooms.Length && Parked(parked) ? parked : Offstage;
            }

            if (_map == null) Chart();
            int x = Mathf.FloorToInt(p.x / Tile + 0.5f) + Middle, z = Mathf.FloorToInt(p.z / Tile + 0.5f) + Middle;
            if (x < 0 || z < 0 || x >= Span || z >= Span || p.y < -42f || p.y > 90f) return Offstage;
            int at = z * Span + x;
            int mark = _map[at];
            if (mark == 0) return Offstage;
            Vector3 centre = TileAt(x, z);
            float u = p.x - centre.x, v = p.z - centre.z;
            if (mark >= HallMark)
            {
                // Inside the hall's own walls, not only inside its tile.
                if (p.y < -0.5f || p.y > HallHigh) return Offstage;
                int arms = _arms[at];
                bool inU = Mathf.Abs(u) <= HallHalf, inV = Mathf.Abs(v) <= HallHalf;
                bool alongV = inU && (inV || (arms & (v > 0f ? 1 : 4)) != 0);
                bool alongU = inV && (inU || (arms & (u > 0f ? 2 : 8)) != 0);
                return alongU || alongV ? -2 - (mark - HallMark) : Offstage;
            }

            int room = mark - 1;
            // In a vestibule, past its baffle, is the hall.
            for (int g = gatesFrom[room]; g < gatesFrom[room + 1]; g++)
            {
                if (other[g] < 0 || OutX(g, 2) != x || OutZ(g, 2) != z || Straight(g)) continue;
                int side = gateSide[g];
                float along = u * StepX(side) + v * StepZ(side);
                // The way through a vestibule is a passage across it, between two walls: in by the
                // left, out by the right. Halfway along the passage neither end can be seen.
                float right = u * StepZ(side) - v * StepX(side);
                if (along < -Passage || (along < Passage && right < 0f)) return room;
                if (Mathf.Abs(right) > 3.6f || p.y < -0.5f || p.y > HallHigh) return Offstage;
                return -2 - (began[g] ? g : other[g]);
            }
            return room;
        }

        /// <summary>The room a URL is the page of, or -1. Takes it however it is typed.</summary>
        public int RoomOf(string url)
        {
            if (string.IsNullOrEmpty(url)) return -1;
            string path = url.Trim().ToLower();
            int scheme = path.IndexOf("://");
            if (scheme >= 0) path = path.Substring(scheme + 3);
            if (path.StartsWith("www.")) path = path.Substring(4);
            if (path.StartsWith("wirenook.net")) path = path.Substring(12);
            int cut = path.IndexOf("#");
            if (cut >= 0) path = path.Substring(0, cut);
            cut = path.IndexOf("?");
            if (cut >= 0) path = path.Substring(0, cut);
            if (!path.StartsWith("/")) path = "/" + path;
            if (path.EndsWith("index.html")) path = path.Substring(0, path.Length - 10);
            string bare = path.Length > 1 && path.EndsWith("/") ? path.Substring(0, path.Length - 1) : path;
            string closed = bare == "/" ? "/" : bare + "/";
            for (int i = 0; i < paths.Length; i++)
                if (paths[i] == closed || paths[i] == bare) return i;
            // Whoever reads a URL off a gate while nothing is translated can type it as they read it.
            if (pathsOther != null)
                for (int i = 0; i < pathsOther.Length; i++)
                    if (pathsOther[i] == closed || pathsOther[i] == bare) return i;
            for (int i = 0; i < alsoPaths.Length; i++)
                if (alsoPaths[i] == closed || alsoPaths[i] == bare) return alsoRoom[i];
            return -1;
        }

        public string UrlOf(int room)
        {
            return "https://wirenook.net" + (_other ? pathsOther[room] : paths[room]);
        }

        /// <summary>Whether the URLs over the gates are in the language everything falls back to when translation fails.</summary>
        public void Speak(bool otherwise)
        {
            if (_other == otherwise || pathsOther == null || pathsOther.Length != paths.Length) return;
            _other = otherwise;
            for (int g = 0; g < gates.Length; g++)
                if (gates[g] != null && other[g] >= 0) gates[g].Set(true, UrlOf(gateRoom[other[g]]));
        }

        // ---- the chart: what is on each tile ----

        /// <summary>Works out what is on every tile: a room's territory (its number + 1), or a hall (1000 + the gate that began it).</summary>
        public void Chart()
        {
            _map = new int[Span * Span];
            _arms = new int[Span * Span];
            for (int i = 0; i < rooms.Length; i++)
                if (!Parked(i)) Mark(i, roomX[i], roomZ[i], i + 1);
            for (int g = 0; g < other.Length; g++)
                if (other[g] >= 0 && began[g]) MarkHall(g);
            _keep = new bool[Span * Span];
            for (int g = 0; g < other.Length; g++)
                if (other[g] < 0 && !Parked(gateRoom[g])) _keep[OutZ(g, 3) * Span + OutX(g, 3)] = true;
        }

        /// <summary>The chart itself: for the build's drawing of the map, and for the model of it in the attention plant.</summary>
        public int[] Tiles()
        {
            if (_map == null) Chart();
            return _map;
        }

        private void Mark(int room, int cornerX, int cornerZ, int value)
        {
            for (int z = cornerZ - Margin; z < cornerZ + deep[room] + Margin; z++)
                for (int x = cornerX - Margin; x < cornerX + wide[room] + Margin; x++)
                    _map[z * Span + x] = value;
        }

        private bool Free(int room, int cornerX, int cornerZ)
        {
            if (cornerX - Margin < 1 || cornerZ - Margin < 1 || cornerX + wide[room] + Margin >= Span || cornerZ + deep[room] + Margin >= Span) return false;
            // The corners first: most places that are taken are taken there.
            int x0 = cornerX - Margin, x1 = cornerX + wide[room] + Margin - 1, z0 = (cornerZ - Margin) * Span, z1 = (cornerZ + deep[room] + Margin - 1) * Span;
            if (_map[z0 + x0] != 0 || _map[z0 + x1] != 0 || _map[z1 + x0] != 0 || _map[z1 + x1] != 0) return false;
            for (int z = cornerZ - Margin; z < cornerZ + deep[room] + Margin; z++)
                for (int x = cornerX - Margin; x < cornerX + wide[room] + Margin; x++)
                    if (_map[z * Span + x] != 0 || (_polite && _keep[z * Span + x])) return false;
            return true;
        }

        private void MarkHall(int gate)
        {
            int x = OutX(gate, 3), z = OutZ(gate, 3);
            int from = (gateSide[gate] + 2) % 4; // the side it came in by
            for (int k = 0; k < Longest; k++)
            {
                int turn = turns[gate * Longest + k];
                if (turn == 0) return;
                int next = turn - 1; // the side it leaves by
                int at = z * Span + x;
                _map[at] = HallMark + gate;
                _arms[at] = (1 << from) | (1 << next);
                x += StepX(next);
                z += StepZ(next);
                from = (next + 2) % 4;
            }
        }

        // ---- linking ----

        /// <summary>
        /// Somebody typed a URL at a gate's panel. Links the gate to that page's room, moving it or
        /// anything else nobody is in or on the way to. That can take some thought: the gate feels
        /// about while it does, and when there is no way at all it shuts.
        /// </summary>
        public void Dial(int gate, string url)
        {
            if (_solving) return;
            if (Utilities.IsValid(Networking.LocalPlayer)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
            int room = RoomOf(url);
            Chart();
            if (room >= 0 && TryLink(gate, room))
            {
                RequestSerialization();
                Apply();
                return;
            }
            if (room < 0 || !Begin(gate, room))
            {
                Refuse(gate);
                return;
            }
            SendCustomEventDelayedFrames(nameof(Think), 1);
        }

        /// <summary>A little of a rearrangement, each frame until it is done.</summary>
        public void Think()
        {
            if (!_solving) return;
            if (!Step())
            {
                SendCustomEventDelayedFrames(nameof(Think), 1);
                return;
            }
            if (!Finish())
            {
                Refuse(_askGate);
                return;
            }
            RequestSerialization();
            Apply();
        }

        private void Refuse(int gate)
        {
            refusedGate = gate;
            refusals++;
            _refusalsSeen = refusals;
            RequestSerialization();
            gates[gate].Refuse();
        }

        /// <summary>The whole of it at once: what <see cref="Dial"/> does over many frames. For tests and the build.</summary>
        public bool Solve(int gate, int room)
        {
            Chart();
            if (TryLink(gate, room)) return true;
            if (!Begin(gate, room)) return false;
            while (!Step()) { }
            return Finish();
        }

        // ---- rearranging ----

        /// <summary>
        /// Starts working out a new map in which that gate leads to that room: everything nobody is
        /// in or on is taken up, and every way laid again, the new one among them. Four orders are
        /// tried (the new way first or last, the others forwards or backwards) until one loses no
        /// way; failing that the one that loses fewest is kept, if it loses no more than three.
        /// </summary>
        private bool Begin(int gate, int room)
        {
            if (room == gateRoom[gate] || Parked(gateRoom[gate])) return false;
            if (other[gate] >= 0 && WayUsed(gate)) return false;
            _askGate = gate;
            _askRoom = room;
            _pinned = new bool[rooms.Length];
            _keptLink = new bool[other.Length];
            for (int i = 0; i < rooms.Length; i++) _pinned[i] = anchored[i] || Occupied(i);
            _pinned[gateRoom[gate]] = true;
            _links = new int[other.Length];
            _linkTo = new int[other.Length];
            _linkCount = 0;
            for (int g = 0; g < other.Length; g++)
            {
                int far = other[g];
                if (far < 0 || !began[g] || g == gate || far == gate) continue;
                // A way somebody is on stays, and so does one that can be seen along from where somebody is.
                bool used = WayUsed(g) || (Straight(g) && (Occupied(gateRoom[g]) || Occupied(gateRoom[far]) || gateRoom[g] == gateRoom[gate] || gateRoom[far] == gateRoom[gate]));
                if (used)
                {
                    _keptLink[g] = true;
                    _keptLink[far] = true;
                    _pinned[gateRoom[g]] = true;
                    _pinned[gateRoom[far]] = true;
                    continue;
                }
                _links[_linkCount] = g;
                _linkTo[_linkCount] = gateRoom[far];
                _linkCount++;
            }
            _attempt = -1;
            _fewest = 4;
            _solving = true;
            _liveX = roomX;
            _liveZ = roomZ;
            _liveOther = other;
            _liveBegan = began;
            _liveTurns = turns;
            return true;
        }

        private void Working(bool on)
        {
            roomX = on ? _workX : _liveX;
            roomZ = on ? _workZ : _liveZ;
            other = on ? _workOther : _liveOther;
            began = on ? _workBegan : _liveBegan;
            turns = on ? _workTurns : _liveTurns;
        }

        private int[] CopyOf(int[] from)
        {
            int[] copy = new int[from.Length];
            System.Array.Copy(from, copy, from.Length);
            return copy;
        }

        private bool[] CopyOfBools(bool[] from)
        {
            bool[] copy = new bool[from.Length];
            System.Array.Copy(from, copy, from.Length);
            return copy;
        }

        private byte[] CopyOfBytes(byte[] from)
        {
            byte[] copy = new byte[from.Length];
            System.Array.Copy(from, copy, from.Length);
            return copy;
        }

        /// <summary>One piece of the work: an attempt begun, or one way laid. True when there is no more to do.</summary>
        private bool Step()
        {
            int[] map = _map;
            int[] arms = _arms;
            bool[] keep = _keep;
            bool done = _attempt < 0 || _at >= _linkCount ? NextPass() : LayNext();
            Working(false);
            _map = map;
            _arms = arms;
            _keep = keep;
            return done;
        }

        private bool NextPass()
        {
            if (_attempt >= 0)
            {
                if (_progress || _promised[_askGate])
                {
                    // Something new is on the map, so ways that had nothing to start from may have now.
                    if (!_progress)
                    {
                        // Nothing more to lay but the one that was asked for, where there is room left for it.
                        _promised[_askGate] = false;
                        Working(true);
                        Chart();
                        if (!Connect(_askGate, _askRoom)) _at = _linkCount;
                        else _at = 0;
                        return false;
                    }
                    _progress = false;
                    _at = 0;
                    return false;
                }
                _dropped = 0;
                for (int i = 0; i < _linkCount; i++)
                    if (!_made[i]) _dropped++;
                if (_workOther[_askGate] >= 0 && _dropped < _fewest)
                {
                    _fewest = _dropped;
                    _bestX = _workX;
                    _bestZ = _workZ;
                    _bestOther = _workOther;
                    _bestBegan = _workBegan;
                    _bestTurns = _workTurns;
                }
                if (_fewest == 0) return true;
            }

            _attempt++;
            if (_attempt >= 4) return true;
            _workX = CopyOf(_liveX);
            _workZ = CopyOf(_liveZ);
            _workOther = CopyOf(_liveOther);
            _workBegan = CopyOfBools(_liveBegan);
            _workTurns = CopyOfBytes(_liveTurns);
            Working(true);
            _made = new bool[_linkCount];
            _promised = new bool[other.Length];
            for (int g = 0; g < other.Length; g++)
                if (other[g] >= 0 && !_keptLink[g]) Unlink(g);
            for (int i = 0; i < _linkCount; i++) _promised[_links[i]] = true;
            for (int i = 0; i < rooms.Length; i++)
            {
                if (_pinned[i]) continue;
                roomX[i] = -1;
                roomZ[i] = -1;
            }
            Chart();
            _at = 0;
            _progress = false;
            _promised[_askGate] = true;
            if (_attempt >= 2) return false;
            _promised[_askGate] = false;
            if (Connect(_askGate, _askRoom)) return false;
            // Not even alone: no order of the rest will help.
            _attempt = 4;
            return true;
        }

        private bool LayNext()
        {
            int i = _attempt % 2 == 0 ? _at : _linkCount - 1 - _at;
            _at++;
            if (_made[i]) return false;
            int gate = _links[i], room = _linkTo[i], from = gateRoom[gate];
            Working(true);
            if (Parked(from) && Parked(room)) return false;
            Chart();
            bool linked = false;
            if (!Parked(from))
            {
                linked = Connect(gate, room);
            }
            else
            {
                // Its other end is on the map: go from there, and arrive at the gate it belongs to.
                _onto = gate;
                for (int h = gatesFrom[room]; h < gatesFrom[room + 1] && !linked; h++)
                    if (other[h] < 0 && !_promised[h]) linked = Connect(h, from);
                _onto = -1;
            }
            if (!linked) return false;
            _made[i] = true;
            _promised[gate] = false;
            _progress = true;
            return false;
        }

        private bool Finish()
        {
            _solving = false;
            _promised = null;
            _pinned = null;
            if (_fewest >= 4)
            {
                Chart();
                return false;
            }
            roomX = _bestX;
            roomZ = _bestZ;
            other = _bestOther;
            began = _bestBegan;
            turns = _bestTurns;
            Chart();
            return true;
        }

        /// <summary>The link itself. The chart must be up to date.</summary>
        public bool TryLink(int gate, int room)
        {
            int from = gateRoom[gate];
            if (room == from || Parked(from)) return false;
            if (other[gate] >= 0)
            {
                if (gateRoom[other[gate]] == room) return true;
                if (WayUsed(gate)) return false;
                Unlink(gate);
            }
            Idle(room, from);
            Chart();
            return Connect(gate, room);
        }

        /// <summary>Links a free gate to a room, on the chart as it is.</summary>
        private bool Connect(int gate, int room)
        {
            int ax = OutX(gate, 3), az = OutZ(gate, 3);
            if (ax < 1 || az < 1 || ax >= Span - 1 || az >= Span - 1) return false;
            _keep[az * Span + ax] = false;
            // First without standing in front of any other gate; if that cannot be done, anyhow.
            _polite = true;
            bool linked = Reach(gate, room, ax, az);
            _polite = false;
            return linked || Reach(gate, room, ax, az);
        }

        /// <summary>Links a gate to a room, moving the room if it may be moved, or finding a way to where it is.</summary>
        private bool Reach(int gate, int room, int ax, int az)
        {
            bool loose = !Linked(room) && !(_pinned != null ? _pinned[room] : anchored[room] || Occupied(room));
            if (loose)
            {
                // Take it up off the chart, and set it down where the way to it is shortest.
                int wasX = roomX[room], wasZ = roomZ[room];
                if (wasX >= 0) Mark(room, wasX, wasZ, 0);
                if (Place(gate, room, ax, az)) return true;
                roomX[room] = wasX;
                roomZ[room] = wasZ;
                if (wasX >= 0) Mark(room, wasX, wasZ, room + 1);
            }

            if (Parked(room)) return false;
            // It stays where it is: is there a way to one of its free gates?
            int best = -1;
            int shortest = Longest + 1;
            for (int h = gatesFrom[room]; h < gatesFrom[room + 1]; h++)
            {
                if (other[h] >= 0 || !Takes(h)) continue;
                if (Abut(gate, h)) return Join(gate, h, 0);
                int length = Seek(ax, az, OutX(h, 3), OutZ(h, 3), shortest - 1);
                if (length > 0)
                {
                    shortest = length;
                    best = h;
                }
            }
            if (best < 0) return false;
            return Join(gate, best, Seek(ax, az, OutX(best, 3), OutZ(best, 3), Longest));
        }

        /// <summary>Puts a loose room down by a gate, nearest first: back to back, then with a hall of growing length.</summary>
        private bool Place(int gate, int room, int ax, int az)
        {
            int side = gateSide[gate];
            for (int h = gatesFrom[room]; h < gatesFrom[room + 1]; h++)
            {
                if (gateSide[h] != (side + 2) % 4 || !Takes(h)) continue;
                int x = OutX(gate, 2) - RelX(h, 3), z = OutZ(gate, 2) - RelZ(h, 3);
                if (!Free(room, x, z)) continue;
                Settle(room, x, z);
                return Join(gate, h, 0);
            }

            for (int reach = 0; reach <= 14; reach++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        int dz = (reach - Mathf.Abs(dx)) * sign;
                        if (dz == 0 && sign > 0) continue;
                        for (int h = gatesFrom[room]; h < gatesFrom[room + 1]; h++)
                        {
                            if (!Takes(h)) continue;
                            int x = ax + dx - RelX(h, 3), z = az + dz - RelZ(h, 3);
                            if (!Free(room, x, z)) continue;
                            // The hall has to start and end outside the room's own ground.
                            Mark(room, x, z, room + 1);
                            int length = Seek(ax, az, ax + dx, az + dz, reach + 5);
                            if (length == 0)
                            {
                                Mark(room, x, z, 0);
                                continue;
                            }
                            Settle(room, x, z);
                            return Join(gate, h, length);
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>Whether a way may arrive at a gate: not at one that has a way of its own still to be laid.</summary>
        private bool Takes(int gate)
        {
            return _onto >= 0 ? gate == _onto : _promised == null || !_promised[gate];
        }

        private void Settle(int room, int x, int z)
        {
            roomX[room] = x;
            roomZ[room] = z;
            Mark(room, x, z, room + 1);
        }

        private bool Join(int gate, int far, int length)
        {
            other[gate] = far;
            other[far] = gate;
            began[gate] = true;
            began[far] = false;
            for (int k = 0; k < Longest; k++)
            {
                turns[gate * Longest + k] = 0;
                turns[far * Longest + k] = 0;
            }
            if (length <= 0) return true;

            // The search left, on each tile, the side it was entered from; walk back along it.
            int x = OutX(far, 3), z = OutZ(far, 3);
            int leave = (gateSide[far] + 2) % 4;
            for (int k = length - 1; k >= 0; k--)
            {
                turns[gate * Longest + k] = (byte)(leave + 1);
                if (k == 0) break;
                int enter = _came[z * Span + x];
                x += StepX(enter);
                z += StepZ(enter);
                leave = (enter + 2) % 4;
            }
            MarkHall(gate);
            return true;
        }

        public void Unlink(int gate)
        {
            int far = other[gate];
            if (far < 0) return;
            other[gate] = -1;
            other[far] = -1;
            began[gate] = false;
            began[far] = false;
        }

        /// <summary>
        /// Breadth first over free tiles: how many tiles a hall from one to the other takes, both
        /// counted, or 0 if there is none that short. Leaves the way back in <see cref="_came"/>.
        /// </summary>
        private int Seek(int fromX, int fromZ, int toX, int toZ, int most)
        {
            if (most < 1 || fromX < 1 || fromZ < 1 || toX < 1 || toZ < 1 || fromX >= Span - 1 || fromZ >= Span - 1 || toX >= Span - 1 || toZ >= Span - 1) return 0;
            if (Mathf.Abs(fromX - toX) + Mathf.Abs(fromZ - toZ) + 1 > most) return 0;
            int start = fromZ * Span + fromX, goal = toZ * Span + toX;
            if (_map[start] != 0 || _map[goal] != 0) return 0;
            if (start == goal) return 1;
            if (_queue == null)
            {
                _queue = new int[Span * Span];
                _stamp = new int[Span * Span];
                _came = new int[Span * Span];
            }
            _run += Longest + 2; // stamps from this search are _run + distance
            int head = 0, tail = 0;
            _queue[tail++] = start;
            _stamp[start] = _run + 1;
            while (head < tail)
            {
                int at = _queue[head++];
                int steps = _stamp[at] - _run;
                if (steps >= most) return 0;
                int x = at % Span, z = at / Span;
                if (x < 1 || z < 1 || x >= Span - 1 || z >= Span - 1) continue;
                // Straight on first, so that a hall turns no more than it must.
                int ahead = at == start ? 0 : (_came[at] + 2) % 4;
                for (int i = 0; i < 4; i++)
                {
                    int side = (ahead + i) % 4;
                    int next = (z + StepZ(side)) * Span + x + StepX(side);
                    if (_stamp[next] > _run || _map[next] != 0 || (_polite && next != goal && _keep[next])) continue;
                    _stamp[next] = _run + steps + 1;
                    _came[next] = (side + 2) % 4;
                    if (next == goal) return steps + 1;
                    _queue[tail++] = next;
                }
            }
            return 0;
        }

        public bool Linked(int room)
        {
            for (int g = gatesFrom[room]; g < gatesFrom[room + 1]; g++)
                if (other[g] >= 0) return true;
            return false;
        }

        /// <summary>Rooms that lead nowhere and have nobody in them go back off the map, out of the way; but not these two.</summary>
        private void Idle(int wanted, int asking)
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                if (i == wanted || i == asking || anchored[i] || Parked(i) || Linked(i) || Occupied(i)) continue;
                roomX[i] = -1;
                roomZ[i] = -1;
            }
        }

        private int Everyone()
        {
            if (!Utilities.IsValid(Networking.LocalPlayer)) return 0;
            if (_players == null) _players = new VRCPlayerApi[100];
            VRCPlayerApi.GetPlayers(_players);
            return Mathf.Min(_players.Length, VRCPlayerApi.GetPlayerCount());
        }

        public bool Occupied(int room)
        {
            int count = Everyone();
            for (int i = 0; i < count; i++)
                if (Utilities.IsValid(_players[i]) && Zone(_players[i].GetPosition() + Vector3.up * 0.3f) == room) return true;
            return false;
        }

        /// <summary>Whether anybody is on the way from a gate: in its hall or on either bridge.</summary>
        private bool WayUsed(int gate)
        {
            int first = began[gate] ? gate : other[gate];
            int far = other[first];
            int count = Everyone();
            for (int i = 0; i < count; i++)
            {
                if (!Utilities.IsValid(_players[i])) continue;
                Vector3 at = _players[i].GetPosition() + Vector3.up * 0.3f;
                if (Zone(at) == -2 - first || OnLeg(first, at) || OnLeg(far, at)) return true;
            }
            return false;
        }

        private bool OnLeg(int gate, Vector3 at)
        {
            for (int n = 1; n <= Margin; n++)
            {
                Vector3 from = at - TileAt(OutX(gate, n), OutZ(gate, n));
                if (Mathf.Abs(from.x) < Tile * 0.5f && Mathf.Abs(from.z) < Tile * 0.5f && Mathf.Abs(from.y) < 8f) return true;
            }
            return false;
        }

        // ---- showing it ----

        /// <summary>Puts every room where the map says, sets every gate, and draws the visitor's surroundings afresh.</summary>
        public void Apply()
        {
            changes++;
            for (int i = 0; i < rooms.Length; i++) rooms[i].position = RoomAt(i);
            Chart();
            for (int g = 0; g < gates.Length; g++)
            {
                if (gates[g] == null) continue;
                int far = other[g];
                gates[g].Set(far >= 0, far >= 0 ? UrlOf(gateRoom[far]) : "");
            }
            if (here == -1000) return;
            int was = here;
            here = -1000;
            Enter(was);
        }

        /// <summary>Draws a zone: its rooms, the ways that can be seen from it, and the sky round it.</summary>
        public void Enter(int zone)
        {
            here = zone;
            bool[] on = new bool[rooms.Length];
            for (int i = 0; i < _poolCount; i++) _poolUsed[i] = false;

            if (zone >= 0)
            {
                on[zone] = true;
                for (int g = gatesFrom[zone]; g < gatesFrom[zone + 1]; g++)
                {
                    if (other[g] < 0) continue;
                    LayEnd(g);
                    if (!Straight(g)) continue;
                    on[gateRoom[other[g]]] = true;
                    LayEnd(other[g]);
                }
            }
            else if (zone == Offstage)
            {
                // Out of bounds: everything, where it really is.
                for (int i = 0; i < rooms.Length; i++) on[i] = !Parked(i);
                for (int g = 0; g < other.Length; g++)
                {
                    if (other[g] < 0) continue;
                    LayEnd(g);
                    if (began[g]) LayHall(g);
                }
            }
            else
            {
                int g = -2 - zone;
                if (other[g] >= 0)
                {
                    LayEnd(g);
                    LayEnd(other[g]);
                    LayHall(g);
                }
            }

            for (int i = 0; i < _poolCount; i++)
                if (!_poolUsed[i] && _pool[i].activeSelf) _pool[i].SetActive(false);
            for (int i = 0; i < rooms.Length; i++) Show(i, on[i]);
            Surround(zone);
        }

        private void Show(int room, bool on)
        {
            if (_roomOn == null)
            {
                _roomOn = new bool[rooms.Length];
                for (int i = 0; i < _roomOn.Length; i++) _roomOn[i] = true;
            }
            if (_roomOn[room] == on) return;
            _roomOn[room] = on;
            for (int i = shownFrom[room]; i < shownFrom[room + 1]; i++)
                if (shown[i] != null) shown[i].enabled = on;
            for (int i = lampsFrom[room]; i < lampsFrom[room + 1]; i++)
                if (lamps[i] != null) lamps[i].enabled = on;
            for (int i = glowsFrom[room]; i < glowsFrom[room + 1]; i++)
                if (glows[i] != null) glows[i].SetActive(on);
            // The URLs are canvases, not renderers.
            for (int g = gatesFrom[room]; g < gatesFrom[room + 1]; g++)
                if (gates[g] != null && gates[g].label != null) gates[g].label.gameObject.SetActive(on);
        }

        /// <summary>A gate's own end of its way: the bridge out, and the vestibule (or more bridge, when it is straight on).</summary>
        private void LayEnd(int gate)
        {
            int style = styleOf[gateRoom[began[gate] ? gate : other[gate]]];
            float turn = gateSide[gate] * 90f;
            Lay(style, Leg, OutX(gate, 1), OutZ(gate, 1), turn);
            Lay(style, Straight(gate) ? Leg : Vestibule, OutX(gate, 2), OutZ(gate, 2), turn);
        }

        private void LayHall(int gate)
        {
            int style = styleOf[gateRoom[gate]];
            int x = OutX(gate, 3), z = OutZ(gate, 3);
            int from = (gateSide[gate] + 2) % 4;
            for (int k = 0; k < Longest; k++)
            {
                int turn = turns[gate * Longest + k];
                if (turn == 0) return;
                int next = turn - 1;
                if ((from + 2) % 4 == next)
                {
                    Lay(style, Hall, x, z, next * 90f);
                }
                else
                {
                    // The corner piece joins its south and east sides. Turned k quarters it joins
                    // sides 2 + k and 1 + k, so k is one less than the lower of the pair, going round.
                    int lower = (from + 1) % 4 == next ? from : next;
                    Lay(style, Corner, x, z, (lower + 3) % 4 * 90f);
                }
                x += StepX(next);
                z += StepZ(next);
                from = (next + 2) % 4;
            }
        }

        private void Lay(int style, int kind, int x, int z, float turn)
        {
            int which = style * Kinds + kind;
            if (_pool == null)
            {
                _pool = new GameObject[200];
                _poolKind = new int[200];
                _poolUsed = new bool[200];
            }
            int found = -1;
            for (int i = 0; i < _poolCount && found < 0; i++)
                if (!_poolUsed[i] && _poolKind[i] == which) found = i;
            if (found < 0)
            {
                if (_poolCount >= _pool.Length) return;
                found = _poolCount++;
                _pool[found] = Instantiate(pieces[which]);
                _pool[found].transform.SetParent(ways, false);
                _poolKind[found] = which;
            }
            _poolUsed[found] = true;
            GameObject piece = _pool[found];
            piece.transform.SetPositionAndRotation(TileAt(x, z), Quaternion.Euler(0f, turn, 0f));
            Dress(piece.transform, x * 73 + z * 151 + kind * 17);
            piece.SetActive(true);
        }

        /// <summary>
        /// A piece has groups of things it might have ("Pick ..."); one of each group is shown, by
        /// which tile it is on, so every visitor sees the same hall and few halls are alike.
        /// </summary>
        private void Dress(Transform piece, int seed)
        {
            for (int i = 0; i < piece.childCount; i++)
            {
                Transform group = piece.GetChild(i);
                if (!group.name.StartsWith("Pick")) continue;
                int count = group.childCount;
                int pick = (seed * 31 + i * 7919) % 9973 % count;
                for (int c = 0; c < count; c++) group.GetChild(c).gameObject.SetActive(c == pick);
            }
        }

        /// <summary>The shell round the zone, the sky on it, and what floats in that sky.</summary>
        private void Surround(int zone)
        {
            bool off = zone == Offstage;
            if (shell != null) shell.enabled = !off;
            if (backstage != null) backstage.SetActive(off);
            if (off) return;

            float lowX, lowZ, highX, highZ;
            int sky = 0;
            float up = 110f, down = -70f;
            if (zone >= 0)
            {
                sky = skyOf[zone];
                Vector3 at = RoomAt(zone);
                float hx = (wide[zone] * 0.5f + Margin) * Tile, hz = (deep[zone] * 0.5f + Margin) * Tile;
                lowX = at.x - hx;
                highX = at.x + hx;
                lowZ = at.z - hz;
                highZ = at.z + hz;
                up += at.y;
                down += at.y;
                for (int g = gatesFrom[zone]; g < gatesFrom[zone + 1]; g++)
                {
                    if (!Straight(g)) continue;
                    int next = gateRoom[other[g]];
                    Vector3 there = RoomAt(next);
                    float nx = (wide[next] * 0.5f + Margin) * Tile, nz = (deep[next] * 0.5f + Margin) * Tile;
                    lowX = Mathf.Min(lowX, there.x - nx);
                    highX = Mathf.Max(highX, there.x + nx);
                    lowZ = Mathf.Min(lowZ, there.z - nz);
                    highZ = Mathf.Max(highZ, there.z + nz);
                }
            }
            else
            {
                int gate = -2 - zone, far = other[gate];
                if (far < 0) return;
                Vector3 a = TileAt(OutX(gate, 2), OutZ(gate, 2)), b = TileAt(OutX(far, 2), OutZ(far, 2));
                lowX = Mathf.Min(a.x, b.x);
                highX = Mathf.Max(a.x, b.x);
                lowZ = Mathf.Min(a.z, b.z);
                highZ = Mathf.Max(a.z, b.z);
                int x = OutX(gate, 3), z = OutZ(gate, 3);
                for (int k = 0; k < Longest; k++)
                {
                    int turn = turns[gate * Longest + k];
                    if (turn == 0) break;
                    Vector3 t = TileAt(x, z);
                    lowX = Mathf.Min(lowX, t.x);
                    highX = Mathf.Max(highX, t.x);
                    lowZ = Mathf.Min(lowZ, t.z);
                    highZ = Mathf.Max(highZ, t.z);
                    x += StepX(turn - 1);
                    z += StepZ(turn - 1);
                }
                lowX -= 5f;
                lowZ -= 5f;
                highX += 5f;
                highZ += 5f;
            }

            Vector3 middle = new Vector3((lowX + highX) * 0.5f, (up + down) * 0.5f, (lowZ + highZ) * 0.5f);
            if (shell != null)
            {
                shell.transform.position = middle;
                shell.transform.localScale = new Vector3(highX - lowX, up - down, highZ - lowZ);
            }
            if (skyThings != null)
            {
                middle.y = zone >= 0 ? RoomAt(zone).y : 0f;
                skyThings.position = middle;
            }
            if (skyThingsOf != null)
                for (int i = 0; i < skyThingsOf.Length; i++)
                    if (skyThingsOf[i] != null) skyThingsOf[i].SetActive(i == sky);
            if (dayNight != null) dayNight.Under(sky);
        }

        // ---- for the build ----

        /// <summary>
        /// Lays out the world everybody arrives in: anchored rooms where they are given, everything
        /// else off the map, then each link in turn. Returns the index of the first link that could
        /// not be made, or -1. Called by WorldBuild, not at runtime.
        /// </summary>
        public int Arrange(int[] anchorX, int[] anchorZ, int[] linkGate, int[] linkRoom)
        {
            roomX = new int[rooms.Length];
            roomZ = new int[rooms.Length];
            other = new int[gateRoom.Length];
            began = new bool[gateRoom.Length];
            turns = new byte[gateRoom.Length * Longest];
            for (int i = 0; i < roomX.Length; i++)
            {
                roomX[i] = anchored[i] ? anchorX[i] : -1;
                roomZ[i] = anchored[i] ? anchorZ[i] : -1;
            }
            for (int g = 0; g < other.Length; g++) other[g] = -1;
            for (int i = 0; i < linkGate.Length; i++)
            {
                Chart();
                if (!TryLink(linkGate[i], linkRoom[i])) return i;
            }
            return -1;
        }
    }
}

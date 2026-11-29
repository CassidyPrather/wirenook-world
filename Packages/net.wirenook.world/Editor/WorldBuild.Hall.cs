using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        // The avatar hall, west of the market street: a walled, roofless hall of the dungeon's stone,
        // 44 m by 28 m, entered from the street through a gateway. At the door the feature table;
        // down the middle the nave, which is also a catwalk to a mirror at the west end; either side
        // of it bays, one for each family of avatars, with its pedestals at the nave's edge and its
        // menu boards on the bay's back wall. docs/layout/LAYOUT.md has the plan.

        private const float HallWest = -90f, HallEast = -46f, HallSouth = -14f, HallNorth = 14f;
        private const float HallWallHeight = 3.6f, HallFloorTop = 0.06f;

        /// <summary>Where the stage path leaves the tragedian's bay, and where it meets the yard's west gate.</summary>
        private static readonly Vector3 StagePathFrom = new Vector3(-56f, 0f, 14f), StagePathTo = new Vector3(-36f, 0f, 27f);

        [Serializable]
        private sealed class TutorialBoard
        {
            public string bay;
            public string slug;
            public string[] path;
            public string note;
        }

        [Serializable]
        private sealed class TutorialFile
        {
            public TutorialBoard[] boards;
        }

        /// <summary>A bay: which side of the nave, its west and east ends, and how many boards go across a row.</summary>
        private static readonly Dictionary<string, (bool north, float west, float east)> Bays = new Dictionary<string, (bool, float, float)>
        {
            { "tragedian", (true, -66f, -54f) }, { "audience", (true, -72f, -66f) }, { "bot", (true, -78f, -72f) }, { "probe", (true, -84f, -78f) },
            { "cass", (false, -60f, -54f) }, { "adventure", (false, -66f, -60f) }, { "lights", (false, -72f, -66f) },
            { "contacts", (false, -78f, -72f) }, { "gaits", (false, -84f, -78f) },
        };

        private const int BoardColumns = 5, BoardRows = 4;

        private static void Hall(WorldKit kit, GameObject world)
        {
            GameObject hall = kit.Node(world, "Avatar Hall");
            kit.Box(hall, "Floor", "dungeon-floor", new Vector3((HallWest + HallEast) * 0.5f, HallFloorTop * 0.5f, 0f),
                new Vector3(HallEast - HallWest, HallFloorTop, HallNorth - HallSouth), default, false);
            // A quiet room: the night outside, low, and nothing else.
            kit.Ambience(hall, "Room", WorldArt.Recorded("night-crickets-low", true), new Vector3(-68f, 2.5f, 0f), 0.08f, 12f, 24f, false);

            // The walls, each a box standing on the floor: the long ones run past the ends of the
            // short ones, which stop at their inner faces, so no two wall faces lie in one plane.
            float length = HallEast - HallWest + 0.4f, middle = (HallWest + HallEast) * 0.5f;
            HallWall(kit, hall, "Wall South", new Vector3(middle, 0f, HallSouth), new Vector3(length, HallWallHeight, 0.4f));
            // The north wall has the tragedian's door in it, x -57 to -55.
            HallWall(kit, hall, "Wall North West", new Vector3((HallWest - 0.2f - 57f) * 0.5f, 0f, HallNorth), new Vector3(-57f - (HallWest - 0.2f), HallWallHeight, 0.4f));
            HallWall(kit, hall, "Wall North East", new Vector3((-55f + HallEast + 0.2f) * 0.5f, 0f, HallNorth), new Vector3(HallEast + 0.2f + 55f, HallWallHeight, 0.4f));
            kit.Box(hall, "Door Lintel", "dungeon-wall", new Vector3(-56f, 3.05f, HallNorth), new Vector3(2f, 1.1f, 0.4f), default, false);
            HallWall(kit, hall, "Wall West", new Vector3(HallWest, 0f, 0f), new Vector3(0.4f, HallWallHeight, HallNorth - HallSouth - 0.4f));
            // The east wall is the front: a gateway six metres wide between two pillars.
            HallWall(kit, hall, "Wall East South", new Vector3(HallEast, 0f, (HallSouth + 0.2f - 3f) * 0.5f), new Vector3(0.4f, HallWallHeight, -3f - (HallSouth + 0.2f)));
            HallWall(kit, hall, "Wall East North", new Vector3(HallEast, 0f, (3f + HallNorth - 0.2f) * 0.5f), new Vector3(0.4f, HallWallHeight, HallNorth - 0.2f - 3f));
            kit.Prop(hall, "Gate South", "pillar", new Vector3(HallEast, HallFloorTop, -3.6f), default, 0.9f, true);
            kit.Prop(hall, "Gate North", "pillar", new Vector3(HallEast, HallFloorTop, 3.6f), default, 0.9f, true);
            LanternPost(kit, hall, "Lantern Gate South", new Vector3(HallEast + 1.2f, 0f, -4.8f));
            LanternPost(kit, hall, "Lantern Gate North", new Vector3(HallEast + 1.2f, 0f, 4.8f));

            // The bays' partitions: low walls from the nave's edge to the hall's wall.
            foreach (float x in new[] { -54f, -66f, -72f, -78f, -84f })
                kit.Box(hall, "Partition North " + x, kit.Grain("lilac-3"), new Vector3(x, HallFloorTop + 1.3f, 10.1f), new Vector3(0.3f, 2.6f, 7.4f));
            foreach (float x in new[] { -54f, -60f, -66f, -72f, -78f, -84f })
                kit.Box(hall, "Partition South " + x, kit.Grain("lilac-3"), new Vector3(x, HallFloorTop + 1.3f, -10.1f), new Vector3(0.3f, 2.6f, 7.4f));

            FeatureTable(kit, hall);
            HallPedestals(kit, hall);
            MenuBoards(kit, hall);
            BayThings(kit, hall);

            // The west end: one mirror across the nave, off until a visitor switches it on for themself.
            kit.Box(hall, "Mirror Frame", "violet", new Vector3(HallWest + 0.22f, 1.75f, 0f), new Vector3(0.04f, 3.1f, 10.3f), default, false);
            GameObject mirror = Mirror(kit, hall, "Mirror", new Vector3(HallWest + 0.27f, 1.75f, 0f), Facing(1f, 0f), new Vector2(10f, 2.8f));
            GameObject mirrorSwitch = kit.Box(hall, "Mirror Switch", "glow-magenta", new Vector3(HallWest + 0.28f, 1.25f, 5.6f), new Vector3(0.08f, 0.2f, 0.2f));
            var mirrorOn = kit.Udon<LocalSwitch>(mirrorSwitch);
            mirrorOn.targets = new[] { mirror };
            kit.Done(mirrorOn, "Mirror on / off (for you)");

            LongWalk(kit, world);
            StagePath(kit, world);
        }

        private static void HallWall(WorldKit kit, GameObject hall, string name, Vector3 foot, Vector3 size)
        {
            kit.Box(hall, name, "dungeon-wall", foot + new Vector3(0f, size.y * 0.5f, 0f), size);
        }

        /// <summary>
        /// The table at the door: every public avatar against every feature, a picture
        /// scripts/hall-pictures.py draws from what cass-avatar's builds say each one carries.
        /// </summary>
        private static void FeatureTable(WorldKit kit, GameObject hall)
        {
            WorldArt.Composed("feature-table");
            GameObject table = kit.Sign(hall, "Feature Table", new Vector3(-50.6f, 2.75f, 0f), new Vector2(8.3f, 4.2f), Facing(1f, 0f));
            kit.Card(table, "Picture", kit.Picture("feature-table"), new Vector3(0f, 0f, -0.04f), new Vector2(8f, 4f));
            foreach (float z in new[] { -3.4f, 3.4f })
                kit.Box(hall, "Feature Table Leg " + (z < 0f ? "South" : "North"), kit.Grain("ink"), new Vector3(-50.5f, (HallFloorTop + 0.65f) * 0.5f, z), new Vector3(0.18f, 0.65f - HallFloorTop, 0.18f));
        }

        /// <summary>Every avatar of Spec/pedestals.json whose place is a bay, along the nave's edge in front of it, in the file's order.</summary>
        private static void HallPedestals(WorldKit kit, GameObject hall)
        {
            GameObject row = kit.Node(hall, "Pedestals");
            foreach (IGrouping<string, PedestalSpec> bay in ReadPedestals()
                         .Where(pedestal => pedestal.place != null && pedestal.place.StartsWith("hall:", StringComparison.Ordinal))
                         .GroupBy(pedestal => pedestal.place.Substring(5)))
            {
                if (!Bays.TryGetValue(bay.Key, out (bool north, float west, float east) where))
                    throw new InvalidOperationException("Spec/pedestals.json names a bay the hall does not have: " + bay.Key);
                PedestalSpec[] ones = bay.ToArray();
                float spacing = ones.Length > 2 ? Mathf.Min(3f, (where.east - where.west) / ones.Length + 0.25f) : 2.6f;
                float centre = (where.west + where.east) * 0.5f;
                for (int i = 0; i < ones.Length; i++)
                {
                    float x = centre + (i - (ones.Length - 1) * 0.5f) * spacing;
                    // A pedestal's front, where its name is, is its -Z side: towards the nave.
                    Pedestal(kit, row, ones[i], new Vector3(x, HallFloorTop, where.north ? 4.9f : -4.9f), where.north ? default : new Vector3(0f, 180f, 0f));
                }
            }
        }

        /// <summary>
        /// The menu boards on the bays' back walls, one per entry of Spec/tutorials.json, each a quad
        /// cut from the one atlas scripts/hall-pictures.py draws (five boards across, four down).
        /// </summary>
        private static void MenuBoards(WorldKit kit, GameObject hall)
        {
            WorldArt.Composed("menu-boards");
            Material atlas = kit.Picture("menu-boards");
            TutorialBoard[] boards = JsonUtility.FromJson<TutorialFile>(File.ReadAllText(WorldArt.Root + "/Spec/tutorials.json")).boards;
            if (boards.Length > BoardColumns * BoardRows) throw new InvalidOperationException("more menu boards than the atlas holds");

            GameObject holder = kit.Node(hall, "Menu Boards");
            foreach (IGrouping<string, (TutorialBoard board, int index)> bay in boards.Select((board, index) => (board, index)).GroupBy(each => each.board.bay))
            {
                if (!Bays.TryGetValue(bay.Key, out (bool north, float west, float east) where))
                    throw new InvalidOperationException("Spec/tutorials.json names a bay the hall does not have: " + bay.Key);
                (TutorialBoard board, int index)[] ones = bay.ToArray();
                int across = Mathf.Min(ones.Length, 5);
                int rows = (ones.Length + across - 1) / across;
                // The tragedian's bay keeps its east end for the door.
                float centre = bay.Key == "tragedian" ? -62.1f : (where.west + where.east) * 0.5f;
                for (int i = 0; i < ones.Length; i++)
                {
                    int column = i % across, row = i / across;
                    float x = centre + (column - (across - 1) * 0.5f) * 1.45f;
                    float y = rows == 1 ? 1.75f : 2.62f - row * 1.7f;
                    float z = where.north ? HallNorth - 0.27f : HallSouth + 0.27f;
                    GameObject sign = kit.Sign(holder, "Board " + ones[i].index, new Vector3(x, y, z), new Vector2(1.3f, 1.6f), where.north ? default : Facing(0f, 1f));
                    kit.Drawn(sign, "Picture", BoardQuad(ones[i].index), atlas, new Vector3(0f, 0f, -0.04f), default, new Vector3(1.2f, 1.5f, 1f));
                }
            }
        }

        /// <summary>A unit quad facing -Z whose corners take the atlas cell of board <paramref name="index"/>.</summary>
        private static Mesh BoardQuad(int index)
        {
            string path = $"{WorldArt.Root}/Meshes/hall-board-{index}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "hall-board-" + index };
            int column = index % BoardColumns, row = index / BoardColumns;
            float u0 = column / (float)BoardColumns, u1 = (column + 1) / (float)BoardColumns;
            float v1 = 1f - row / (float)BoardRows, v0 = 1f - (row + 1) / (float)BoardRows;
            mesh.Clear();
            mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) });
            mesh.SetNormals(Enumerable.Repeat(Vector3.back, 4).ToList());
            mesh.SetUVs(0, new List<Vector2> { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>What the bays have to try things on.</summary>
        private static void BayThings(WorldKit kit, GameObject hall)
        {
            // The tragedian's: the presence diagram on the bay's east partition, and a fountain, slow
            // and colourful and never a strobe, to switch "Block obnoxious effects" on beside.
            WorldArt.Composed("presence-diagram");
            GameObject diagram = kit.Sign(hall, "Presence Diagram", new Vector3(-54.2f, 1.75f, 10f), new Vector2(3.6f, 2.08f), Facing(-1f, 0f));
            kit.Card(diagram, "Picture", kit.Picture("presence-diagram"), new Vector3(0f, 0f, -0.04f), new Vector2(3.5f, 1.97f));
            GameObject fountain = kit.Node(hall, "Fountain", new Vector3(-61.5f, HallFloorTop, 9.6f));
            kit.Prop(fountain, "Basin", "basin", Vector3.zero, default, 1f, true);
            string[] colours = { "glow-cyan", "glow-magenta", "glow-warm", "glow-lavender" };
            for (int i = 0; i < colours.Length; i++)
                kit.Motes(fountain, "Spray " + i, colours[i], new Vector3(0f, 0.95f, 0f), true, new Vector3(10f + i * 4f, 0.1f, 0f), 3.2f, 1.2f, 0.12f, 30, 6f, 0.15f);
            kit.Ambience(fountain, "Water", WorldArt.Recorded("well-drips", true), new Vector3(0f, 0.6f, 0f), 0.5f, 1f, 7f);

            // The audience's: a short bleacher.
            kit.Prop(hall, "Bleacher", "bleacher", new Vector3(-69f, HallFloorTop, 8.9f), default, 1f, true);

            // The adventurer's: a shelf out of reach, with something on it, and a bench for the stations.
            kit.Box(hall, "High Shelf", kit.Grain("wood-dark"), new Vector3(-61f, 3.05f, HallSouth + 0.5f), new Vector3(1.6f, 0.1f, 0.6f));
            kit.Prop(hall, "High Shelf Crate", "crate", new Vector3(-61f, 3.1f, HallSouth + 0.5f), new Vector3(0f, 20f, 0f), 0.6f, true);
            Bench(kit, hall, "Adventure Bench", new Vector3(-63f, HallFloorTop, -9f), new Vector3(0f, 90f, 0f));

            // The lights': a roof over the bay, so that nothing but what an avatar carries lights it.
            kit.Box(hall, "Dark Bay Roof", kit.Grain("night-4"), new Vector3(-69f, 2.76f, -10f), new Vector3(5.7f, 0.2f, 7.6f));

            // The contacts': targets to shoot at.
            foreach (float x in new[] { -76.6f, -73.4f })
            {
                GameObject target = kit.Node(hall, "Target " + (x < -75f ? "West" : "East"), new Vector3(x, HallFloorTop, -9.2f), Facing(0f, 1f));
                kit.Box(target, "Post", kit.Grain("wood-dark"), new Vector3(0f, 0.6f, 0.08f), new Vector3(0.12f, 1.2f, 0.12f));
                kit.Box(target, "Board", kit.Grain("cream"), new Vector3(0f, 1.45f, 0f), new Vector3(0.9f, 0.9f, 0.06f));
                kit.Card(target, "Mark", kit.Picture("target"), new Vector3(0f, 1.45f, -0.045f), new Vector2(0.8f, 0.8f));
            }
        }

        /// <summary>
        /// North of the hall: a straight lane for Dash with a stripe every five metres, and past its
        /// west end a pillar with a ledge five metres up, to fly to.
        /// </summary>
        private static void LongWalk(WorldKit kit, GameObject world)
        {
            GameObject walk = kit.Node(world, "Long Walk");
            kit.Box(walk, "Lane", "plaza", new Vector3(-72f, 0.02f, 17.5f), new Vector3(36f, 0.04f, 3f), default, false);
            kit.Flat("banana", WorldKit.LiftRaised);
            for (int i = 0; i < 8; i++)
                kit.Box(walk, "Stripe " + i, "flat-banana-over5", new Vector3(-89f + i * 5f, 0.045f, 17.5f), new Vector3(0.25f, 0.01f, 3f), default, false);
            GameObject pillar = kit.Node(walk, "Flight Pillar", new Vector3(-92.6f, 0f, 17.5f));
            kit.Box(pillar, "Column", kit.Grain("lilac-0"), new Vector3(0f, 2.5f, 0f), new Vector3(1.2f, 5f, 1.2f));
            kit.Box(pillar, "Ledge", kit.Grain("lilac-3"), new Vector3(0f, 5.125f, 0f), new Vector3(2.4f, 0.25f, 2.4f));
            LanternPost(kit, walk, "Lantern", new Vector3(-90.4f, 0f, 15.6f));
        }

        /// <summary>From the tragedian's bay out through the hall's north door to the yard, the stage, through a gate in its west wall.</summary>
        private static void StagePath(WorldKit kit, GameObject world)
        {
            Vector3 along = StagePathTo - StagePathFrom;
            float length = new Vector2(along.x, along.z).magnitude;
            float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            Vector3 middle = (StagePathFrom + StagePathTo) * 0.5f;
            kit.Box(world, "Stage Path", "plaza", new Vector3(middle.x, 0.02f, middle.z), new Vector3(2f, 0.04f, length), new Vector3(0f, yaw, 0f), false);
        }
    }
}

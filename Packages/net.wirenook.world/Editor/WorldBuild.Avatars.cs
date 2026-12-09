using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The avatars (the site's /avatars/ page), on an island west of /vrchat/: every public avatar
    /// on a pedestal in a ring, facing the middle, kin beside kin; each family's menu boards
    /// standing behind its pedestals; in the middle, back to back, who sees and hears whom (the
    /// presence diagram) and what each avatar carries (the feature table); at the west edge, a
    /// mirror, off until a visitor switches it on for themself.
    /// </summary>
    public static partial class WorldBuild
    {
        internal static readonly Vector3 AvatarsAt = new Vector3(-108f, 1f, 0f);
        internal const float AvatarsRadius = 17f;

        private const int BoardColumns = 5, BoardRows = 4;

        [Serializable]
        private class TutorialBoard
        {
            public string bay;
        }

        [Serializable]
        private class TutorialFile
        {
            public TutorialBoard[] boards;
        }

        private static void Avatars(WorldKit kit, GameObject world)
        {
            GameObject island = Island(kit, world, "Avatars", AvatarsAt, AvatarsRadius, "site-floor", 0f, new[] { 90f });
            Vector3 west = VrchatAt + new Vector3(-VrchatSize.x * 0.5f, 0f, 0f);
            Bridge(kit, world, "Bridge Avatars", west, Edge(AvatarsAt, AvatarsRadius, 90f));

            // The families, in the file's order, round the ring: clockwise from south of the way
            // in to south of the mirror, then from north of the mirror to north of the way in.
            const float ring = 13.5f, step = 12f, between = 8f;
            const float arcStart = 116f, arcEnd = 244f, secondStart = 296f, secondEnd = 424f;
            List<IGrouping<string, PedestalSpec>> families = ReadPedestals()
                .Where(pedestal => pedestal.place != null && pedestal.place.StartsWith("hall:", StringComparison.Ordinal))
                .GroupBy(pedestal => pedestal.place.Substring(5)).ToList();
            var placed = new Dictionary<string, float>();
            GameObject pedestals = kit.Node(island, "Pedestals");
            float bearing = arcStart;
            bool second = false;
            foreach (IGrouping<string, PedestalSpec> family in families)
            {
                PedestalSpec[] ones = family.ToArray();
                float span = (ones.Length - 1) * step;
                if (!second && bearing + span > arcEnd)
                {
                    second = true;
                    bearing = secondStart;
                }
                if (second && bearing + span > secondEnd)
                    throw new InvalidOperationException("the avatars' ring is full: make the island bigger or the steps smaller");
                for (int i = 0; i < ones.Length; i++)
                {
                    float b = bearing + i * step, a = b * Mathf.Deg2Rad;
                    // A pedestal's front, where its name is, is its -Z side: towards the middle.
                    Pedestal(kit, pedestals, ones[i], new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ring, new Vector3(0f, b, 0f));
                }
                placed[family.Key] = bearing + span * 0.5f;
                bearing += span + step + between;
            }

            // Each family's menu boards, on a frame behind its pedestals, facing the middle.
            WorldArt.Composed("menu-boards");
            Material atlas = kit.Picture("menu-boards");
            TutorialBoard[] boards = JsonUtility.FromJson<TutorialFile>(File.ReadAllText(WorldArt.Root + "/Spec/tutorials.json")).boards;
            if (boards.Length > BoardColumns * BoardRows) throw new InvalidOperationException("more menu boards than the atlas holds");
            var faces = new Cards();
            var frames = new Shape();
            const float boardRing = 15.8f, boardStep = 5.4f;
            foreach (IGrouping<string, (TutorialBoard board, int index)> bay in boards.Select((board, index) => (board, index)).GroupBy(each => each.board.bay))
            {
                if (!placed.TryGetValue(bay.Key, out float middle))
                    throw new InvalidOperationException("Spec/tutorials.json names a family with no pedestal: " + bay.Key);
                (TutorialBoard board, int index)[] ones = bay.ToArray();
                for (int i = 0; i < ones.Length; i++)
                {
                    float b = middle + (i - (ones.Length - 1) * 0.5f) * boardStep, a = b * Mathf.Deg2Rad;
                    Vector3 at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * boardRing;
                    Quaternion turn = Quaternion.Euler(0f, b, 0f);
                    frames.At(at, new Vector3(0f, b, 0f));
                    frames.Box(new Vector3(0f, 1.95f, 0.03f), new Vector3(1.42f, 1.72f, 0.05f), "violet");
                    frames.Box(new Vector3(0f, 0.55f, 0.03f), new Vector3(0.1f, 1.1f, 0.1f), "ink");
                    frames.Home();
                    int column = ones[i].index % BoardColumns, row = ones[i].index / BoardColumns;
                    var cell = Rect.MinMaxRect(column / (float)BoardColumns, 1f - (row + 1) / (float)BoardRows, (column + 1) / (float)BoardColumns, 1f - row / (float)BoardRows);
                    faces.Add(at + Vector3.up * 1.95f + turn * Vector3.back * 0.006f, turn, new Vector2(1.3f, 1.6f), cell);
                }
            }
            kit.Drawn(island, "Board Frames", frames.Save("avatars-board-frames"), kit.PropMaterial(), Vector3.zero);
            kit.Drawn(island, "Boards", faces.Save("avatars-boards"), atlas, Vector3.zero);

            // In the middle: the presence diagram facing the way in, the feature table behind it.
            WorldArt.Composed("presence-diagram");
            WorldArt.Composed("feature-table");
            GameObject middleBoard = kit.Node(island, "Middle");
            kit.Box(middleBoard, "Leg South", kit.Grain("ink"), new Vector3(0f, 0.4f, -3.45f), new Vector3(0.5f, 0.8f, 0.3f));
            kit.Box(middleBoard, "Leg North", kit.Grain("ink"), new Vector3(0f, 0.4f, 3.45f), new Vector3(0.5f, 0.8f, 0.3f));
            GameObject diagram = kit.Sign(middleBoard, "Presence Diagram", new Vector3(0.08f, 2.5f, 0f), new Vector2(7.4f, 4.25f), Facing(1f, 0f));
            kit.Card(diagram, "Picture", kit.Picture("presence-diagram"), new Vector3(0f, 0f, -0.04f), new Vector2(7.2f, 4.05f));
            GameObject table = kit.Sign(middleBoard, "Feature Table", new Vector3(-0.08f, 2.5f, 0f), new Vector2(7.4f, 4.25f), Facing(-1f, 0f));
            kit.Card(table, "Picture", kit.Picture("feature-table"), new Vector3(0f, 0f, -0.04f), new Vector2(7.2f, 3.6f));

            // The mirror at the west edge.
            GameObject glass = kit.Node(island, "Mirror Stand", Edge(Vector3.zero, 15.6f, 270f), new Vector3(0f, 270f, 0f));
            kit.Box(glass, "Frame", "violet", new Vector3(0f, 1.75f, 0.05f), new Vector3(8.3f, 3.1f, 0.04f), default, false);
            GameObject mirror = Mirror(kit, glass, "Mirror", new Vector3(0f, 1.75f, 0f), Vector3.zero, new Vector2(8f, 2.8f));
            mirror.SetActive(false);
            GameObject mirrorSwitch = kit.Box(glass, "Mirror Switch", "glow-magenta", new Vector3(4.6f, 1.25f, -0.02f), new Vector3(0.24f, 0.24f, 0.08f));
            var mirrorOn = kit.Udon<LocalSwitch>(mirrorSwitch);
            mirrorOn.targets = new[] { mirror };
            kit.Done(mirrorOn, "Mirror");
        }
    }
}

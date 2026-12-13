using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using Random = System.Random;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The map without the world: lays the rooms out as a build would, prints it, then plays people
    /// dialling gates at random and reports how often one is refused, checking after every dial that
    /// the map still holds together. Nothing is saved.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldMap.Try
    /// </summary>
    public static class WorldMap
    {
        public static string Try()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            WorldBuild.Room[] rooms = WorldBuild.Plan();
            var report = new StringBuilder();
            Islands islands = WorldBuild.Map(rooms, new GameObject("Map").AddComponent<Islands>(), out int failed);
            report.AppendLine(WorldBuild.Drawn(islands));
            if (failed >= 0) throw new InvalidOperationException($"no way from {WorldBuild.Links[failed].room} to {WorldBuild.Links[failed].path}\n{report}");
            Check(islands, rooms, "as it starts");

            // From the map everybody arrives to: what does each free gate say to each page?
            int asked = 0, refused = 0;
            var shut = new List<string>();
            for (int g = 0; g < islands.other.Length; g++)
            {
                if (islands.Parked(islands.gateRoom[g]) || islands.other[g] >= 0) continue;
                int no = 0;
                for (int room = 0; room < rooms.Length; room++)
                {
                    if (room == islands.gateRoom[g]) continue;
                    Islands copy = Copy(islands);
                    asked++;
                    if (!copy.Solve(g, room)) no++;
                    else Check(copy, rooms, $"{Name(islands, rooms, g)} to {rooms[room].Name}");
                    UnityEngine.Object.DestroyImmediate(copy.gameObject);
                }
                refused += no;
                if (no > 0) shut.Add($"{Name(islands, rooms, g)}: {no} of {rooms.Length - 1}");
            }
            report.AppendLine($"first dials: {refused} of {asked} refused" + (shut.Count > 0 ? "\n  " + string.Join("\n  ", shut) : ""));

            // Evenings of people changing gates one after another, never going back.
            var random = new Random(8831);
            int dials = 0, lost = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int evening = 0; evening < 30; evening++)
            {
                Islands copy = Copy(islands);
                for (int i = 0; i < 40; i++)
                {
                    int[] gates = Enumerable.Range(0, copy.other.Length).Where(g => !copy.Parked(copy.gateRoom[g])).ToArray();
                    int gate = gates[random.Next(gates.Length)], room = random.Next(rooms.Length);
                    if (room == copy.gateRoom[gate]) continue;
                    dials++;
                    if (!copy.Solve(gate, room)) lost++;
                    Check(copy, rooms, $"evening {evening}, dial {i}");
                }
                if (evening == 0) report.AppendLine("after an evening:\n" + WorldBuild.Drawn(copy));
                UnityEngine.Object.DestroyImmediate(copy.gameObject);
            }
            report.AppendLine($"evenings: {lost} of {dials} dials refused, {clock.ElapsedMilliseconds / (float)dials:0.0} ms each");
            return report.ToString();
        }

        private static string Name(Islands islands, WorldBuild.Room[] rooms, int gate)
        {
            return rooms[islands.gateRoom[gate]].Name + " " + "NESW"[islands.gateSide[gate]] + islands.gateSlot[gate];
        }

        private static Islands Copy(Islands islands)
        {
            Islands copy = new GameObject("Copy").AddComponent<Islands>();
            copy.rooms = islands.rooms;
            copy.paths = islands.paths;
            copy.alsoPaths = islands.alsoPaths;
            copy.alsoRoom = islands.alsoRoom;
            copy.wide = islands.wide;
            copy.deep = islands.deep;
            copy.anchored = islands.anchored;
            copy.open = islands.open;
            copy.gateRoom = islands.gateRoom;
            copy.gateSide = islands.gateSide;
            copy.gateSlot = islands.gateSlot;
            copy.gatesFrom = islands.gatesFrom;
            copy.roomX = (int[])islands.roomX.Clone();
            copy.roomZ = (int[])islands.roomZ.Clone();
            copy.other = (int[])islands.other.Clone();
            copy.began = (bool[])islands.began.Clone();
            copy.turns = (byte[])islands.turns.Clone();
            copy.Chart();
            return copy;
        }

        /// <summary>Walks every way from gate to gate, tile by tile, and holds the rooms apart.</summary>
        private static void Check(Islands islands, WorldBuild.Room[] rooms, string when)
        {
            void Wrong(string what) => throw new InvalidOperationException($"{when}: {what}\n{WorldBuild.Drawn(islands)}");
            var taken = new Dictionary<(int, int), string>();
            void Take(int x, int z, string by)
            {
                if (taken.TryGetValue((x, z), out string was)) Wrong($"{by} is on {was}");
                if (x < 0 || z < 0 || x >= Islands.Span || z >= Islands.Span) Wrong(by + " is off the map");
                taken[(x, z)] = by;
            }
            for (int i = 0; i < rooms.Length; i++)
            {
                if (islands.Parked(i)) continue;
                for (int x = -Islands.Margin; x < rooms[i].Wide + Islands.Margin; x++)
                    for (int z = -Islands.Margin; z < rooms[i].Deep + Islands.Margin; z++) Take(islands.roomX[i] + x, islands.roomZ[i] + z, rooms[i].Name);
            }
            for (int g = 0; g < islands.other.Length; g++)
            {
                int far = islands.other[g];
                if (far < 0) continue;
                if (islands.other[far] != g) Wrong($"{Name(islands, rooms, g)} and {Name(islands, rooms, far)} disagree");
                if (islands.began[g] == islands.began[far]) Wrong($"{Name(islands, rooms, g)}'s way has no one beginning");
                if (islands.Parked(islands.gateRoom[g])) Wrong($"{Name(islands, rooms, g)} is linked and off the map");
                if (!islands.began[g]) continue;
                int x = islands.OutX(g, 3), z = islands.OutZ(g, 3), from = (islands.gateSide[g] + 2) % 4, k = 0;
                for (; k < Islands.Longest && islands.turns[g * Islands.Longest + k] != 0; k++)
                {
                    int turn = islands.turns[g * Islands.Longest + k] - 1;
                    if (turn == from) Wrong($"{Name(islands, rooms, g)}'s hall turns back on itself");
                    Take(x, z, $"{Name(islands, rooms, g)}'s hall");
                    x += islands.StepX(turn);
                    z += islands.StepZ(turn);
                    from = (turn + 2) % 4;
                }
                if (x != islands.OutX(far, 2) || z != islands.OutZ(far, 2) || from != islands.gateSide[far])
                    Wrong($"{Name(islands, rooms, g)}'s hall ends at {x}, {z} and not at {Name(islands, rooms, far)}");
            }
        }
    }
}

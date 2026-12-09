using System.Collections.Generic;
using UnityEngine;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>
        /// A torch's own small fire, heard within a few steps of it. Three stretches of the same
        /// recording take turns, so that two torches side by side are not one sound twice over.
        /// </summary>
        private static void Crackle(WorldKit kit, GameObject torch, int which)
        {
            string[] takes = { "torch-a", "torch-b", "torch-c" };
            kit.Ambience(torch, "Crackle", WorldArt.Recorded(takes[which % takes.Length], true), new Vector3(0f, 0.2f, -0.27f), 0.6f, 0.6f, 6f);
        }

        /// <summary>Props that only stand about in a room, each given as what it is, where, which way and how big. Barrels, crates, pillars and shelves are solid.</summary>
        private static void Furnish(WorldKit kit, GameObject dungeon, string room, (string prop, Vector3 at, Vector3 angles, float scale)[] things)
        {
            GameObject holder = kit.Node(dungeon, room + " Things");
            for (int i = 0; i < things.Length; i++)
            {
                string prop = things[i].prop;
                bool solid = prop == "barrel" || prop == "crate" || prop == "pillar" || prop == "shelf" || prop.StartsWith("rock", System.StringComparison.Ordinal);
                GameObject thing = kit.Prop(holder, prop + " " + i, prop, things[i].at, things[i].angles, things[i].scale, solid);
                // Light with no lamp: a glow on the wall behind a torch, on the floor round a crystal.
                if (prop == "torch")
                {
                    kit.Halo(thing, "Glow", "glow-orange", new Vector3(0f, 0.15f, -0.015f), 3f, default, 0.85f);
                    Crackle(kit, thing, i);
                }
                else if (prop.StartsWith("crystal-", System.StringComparison.Ordinal))
                    kit.Halo(thing, "Glow", "glow-" + (prop == "crystal-magenta" ? "magenta" : prop == "crystal-cyan" ? "cyan" : "lavender"), new Vector3(0f, 0.09f, 0f), 2.6f, new Vector3(90f, 0f, 0f), 0.6f);
            }
        }

        private static void Wall(WorldKit kit, GameObject dungeon, string name, float x, float z, float width, float depth)
        {
            kit.Box(dungeon, name, "dungeon-wall", new Vector3(x, 2.1f, z), new Vector3(width, 4.2f, depth));
        }

        /// <summary>A plinth to put a puzzle on, with the sticker shadow. Its front is its -Z side.</summary>
        private static GameObject Stand(WorldKit kit, GameObject parent, string name, Vector3 position, Vector3 angles)
        {
            GameObject stand = kit.Node(parent, name, position, angles);
            kit.Box(stand, "Plinth Shadow", "violet", new Vector3(0.06f, 0.42f, 0.06f), new Vector3(1f, 0.84f, 1f), default, false);
            kit.Box(stand, "Plinth", kit.Grain("lilac-3"), new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 1f));
            kit.Box(stand, "Plinth Trim", "glow-lavender", new Vector3(0f, 0.91f, 0f), new Vector3(1.04f, 0.03f, 1.04f), default, false);
            return stand;
        }

        /// <summary>
        /// A door in the gap of the wall at that depth, which rises when every one of the given
        /// checks is complete and then stays up, and above it a lamp for each. It is itself a check:
        /// one that no contact moves, only the others being complete.
        /// </summary>
        private static SkillCheck Door(WorldKit kit, GameObject dungeon, string name, float z, SkillCheck[] needs, string[] lamps)
        {
            // Planks with their nails, like the boards across the way in; the target stays on it.
            kit.Lit("door-wood", Color.white, "planks", 0f, new Vector2(2f, 2.5f));
            return Door(kit, dungeon, name, new Vector3(0f, 0f, z), default, needs, lamps, "door-wood", true);
        }

        /// <summary>The same door anywhere, turned any way, of any material; <paramref name="marked"/> puts the target on it.</summary>
        private static SkillCheck Door(WorldKit kit, GameObject dungeon, string name, Vector3 position, Vector3 angles, SkillCheck[] needs, string[] lamps,
            string material, bool marked)
        {
            GameObject door = kit.Node(dungeon, name, position, angles);
            var spec = Keyed(new CheckSpec { AdvanceRate = 20f, Latch = true });
            for (int i = 0; i < needs.Length; i++)
            {
                spec.Need(TagGroup.AnyOf("@" + i));
                spec.Signal(SignalSpec.WhenComplete("@" + i));
            }

            // A master key has to be able to reach it: the check sits where the door's handle would be.
            SkillCheck open = kit.Check(kit.Node(door, "Check", new Vector3(0f, 1.3f, -0.3f)), spec, 0.5f, needs);
            GameObject slab = kit.Box(door, "Slab", material, new Vector3(0f, 1.4f, 0f), new Vector3(2.4f, 2.8f, 0.24f));
            if (marked) kit.Card(slab, "Mark", kit.Picture("target"), new Vector3(0f, 0.05f, -0.52f), new Vector2(0.5f, 0.43f));
            var rise = kit.Udon<SkillMotion>(door);
            rise.check = open;
            rise.target = slab.transform;
            rise.turn = rise.size = false;
            rise.move = true;
            rise.fromPosition = new Vector3(0f, 1.4f, 0f);
            rise.toPosition = new Vector3(0f, 4.3f, 0f);
            rise.speed = 0.6f;
            kit.Done(rise);
            // Stone on stone as it goes up, in place of the two notes every other check ends on.
            Voice(kit, open.gameObject, open, false, WorldArt.Recorded("stone-door"));

            for (int i = 0; i < needs.Length; i++)
            {
                var at = new Vector3((i - (needs.Length - 1) * 0.5f) * 0.6f, 3.5f, -0.24f);
                // The switch sits on the socket, not on the lamp: a switch that turned itself off could not turn itself on again.
                GameObject socket = kit.Ball(door, "Socket " + i, "grey-dark", at, Vector3.one * 0.2f);
                GameObject lamp = kit.Ball(door, "Lamp " + i, lamps[i], at + new Vector3(0f, 0f, -0.04f), Vector3.one * 0.3f);
                Shows(kit, socket, needs[i], new[] { lamp }, null);
            }
            return open;
        }
    }
}

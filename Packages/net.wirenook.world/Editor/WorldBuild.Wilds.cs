using UnityEngine;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        private static bool Within(Vector3 at, float west, float east, float south, float north, float margin)
        {
            return at.x > west - margin && at.x < east + margin && at.z > south - margin && at.z < north + margin;
        }

        private static float DistanceToSegment(Vector3 at, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            float t = Mathf.Clamp01(Vector3.Dot(at - from, along) / along.sqrMagnitude);
            Vector3 nearest = from + along * t;
            return new Vector2(at.x - nearest.x, at.z - nearest.z).magnitude;
        }

        /// <summary>A lantern on a post, with its pool of light on the ground under it.</summary>
        private static void LanternPost(WorldKit kit, GameObject parent, string name, Vector3 at)
        {
            GameObject post = kit.Prop(parent, name, "lantern-post", at, default, 1f, true);
            kit.Halo(post, "Pool", "glow-warm", new Vector3(0f, 0.07f, 0f), 6.5f, new Vector3(90f, 0f, 0f), 0.6f);
        }

        /// <summary>On the Index, to the north-east of the pylon.</summary>
        private static readonly Vector3 CampAt = new Vector3(6f, 0f, 10.4f);

        /// <summary>A log to sit on, with two seats. Whoever sits faces its -Z side.</summary>
        private static GameObject Bench(WorldKit kit, GameObject parent, string name, Vector3 at, Vector3 angles)
        {
            GameObject log = kit.Node(parent, name, at, angles);
            kit.Prop(log, "Wood", "log", Vector3.zero, default, 1f, true);
            for (int side = 0; side < 2; side++)
                Sit(kit, log, "Seat " + side, new Vector3(side == 0 ? -0.42f : 0.42f, 0.42f, 0f), new Vector3(0f, 180f, 0f));
            return log;
        }

        /// <summary>
        /// A place to sit on something: a trigger to point at, a VRC Station, and the behaviour whose
        /// Interact uses it. Whoever sits looks along its +Z.
        /// </summary>
        private static GameObject Sit(WorldKit kit, GameObject parent, string name, Vector3 at, Vector3 angles)
        {
            GameObject seat = kit.Node(parent, name, at, angles);
            var touch = kit.Get<BoxCollider>(seat);
            touch.isTrigger = true;
            touch.center = new Vector3(0f, 0.12f, 0f);
            touch.size = new Vector3(0.7f, 0.3f, 0.5f);
            var station = kit.Get<VRCStation>(seat);
            station.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize;
            station.canUseStationFromStation = true;
            station.disableStationExit = false;
            station.seated = true;
            station.stationEnterPlayerLocation = seat.transform;
            station.stationExitPlayerLocation = seat.transform;
            UnityEditor.EditorUtility.SetDirty(station);
            var sit = kit.Udon<Seat>(seat);
            kit.Done(sit, "Sit");
            return seat;
        }

        /// <summary>
        /// Somewhere to sit: a campfire north-west of the plaza, between the stalls and the
        /// dungeon, with six logs round it and two seats on each. The fire carries `Fire` and
        /// `Hot`, so anything that reacts to those (an avatar's marshmallow, a torch that wants
        /// lighting) reacts to it.
        /// </summary>
        private static void Camp(WorldKit kit, GameObject world)
        {
            GameObject camp = kit.Node(world, "Camp", CampAt);
            // Two centimetres high: a centimetre under the plaza's paving, which runs over its edge.
            kit.Tube(camp, "Ground", kit.Grain("night-3", WorldKit.LiftGrass), new Vector3(0f, 0.01f, 0f), new Vector3(9.4f, 0.02f, 9.4f));
            kit.Prop(camp, "Fire", "campfire", Vector3.zero, default, 1.25f);
            kit.Halo(camp, "Firelight", "glow-orange", new Vector3(0f, 0.05f, 0f), 10f, new Vector3(90f, 0f, 0f), 0.95f);
            kit.Sender(kit.Node(camp, "Heat", new Vector3(0f, 0.5f, 0f)), 0.6f, SkillTags.Fire, SkillTags.Hot);
            kit.Motes(camp, "Sparks", "glow-orange", new Vector3(0f, 0.7f, 0f), true, new Vector3(14f, 0.15f, 0f), 2.2f, 1.1f, 0.09f, 24, 7f, 0.25f);
            kit.Motes(camp, "Fireflies", "glow-green", new Vector3(0f, 1.3f, 0f), false, new Vector3(16f, 2.2f, 16f), 7f, 0.15f, 0.11f, 30, 4f, 0.5f);
            kit.Ambience(camp, "Crackle", WorldArt.Recorded("fire", true), new Vector3(0f, 0.4f, 0f), 0.5f, 1.5f, 13f);
            GameObject stop = kit.Node(camp, "Hearth", new Vector3(0f, 0.3f, 0f));
            kit.Get<SphereCollider>(stop).radius = 0.75f;

            for (int i = 0; i < 6; i++)
            {
                float bearing = i * 60f + 30f, angle = bearing * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(angle) * 2.9f, 0f, Mathf.Cos(angle) * 2.9f);
                // Turned so that whoever sits on it faces the fire: its -Z side is the fire's.
                Bench(kit, camp, "Log " + i, at, new Vector3(0f, bearing, 0f));
            }

            kit.Prop(camp, "Wood Pile", "crate", new Vector3(-3.9f, 0f, -2.2f), new Vector3(0f, 35f, 0f), 0.9f, true);
            kit.Prop(camp, "Stump", "barrel", new Vector3(-4.3f, 0f, -1.2f), new Vector3(0f, 10f, 0f), 0.8f, true);
        }
    }
}

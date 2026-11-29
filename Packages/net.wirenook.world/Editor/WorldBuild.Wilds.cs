using UnityEngine;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>
        /// What stands round the edge of the map, so that the world ends in something: a ring of
        /// low-poly mountains against the sky, pines, rocks and bushes thinning out towards them,
        /// lantern posts where the plaza's paths leave it. All of it is props (WorldProps), placed
        /// by arithmetic from fixed seeds, so it is the same wood every time.
        /// </summary>
        private static void Wilds(WorldKit kit, GameObject world)
        {
            GameObject wilds = kit.Node(world, "Wilds");

            // The night itself: crickets, everywhere out of doors, quiet. A bed, not a place: it
            // comes from no direction and thins out towards the mountains.
            // Three of them, each a different length and pitch and centred somewhere else, so that
            // what is heard at any one spot does not come round again for some eight minutes.
            kit.Ambience(wilds, "Night", WorldArt.Recorded("night-crickets", true), new Vector3(0f, 3f, 0f), 0.25f, 30f, 70f, false);
            kit.Ambience(wilds, "Night West", WorldArt.Recorded("night-crickets-low", true), new Vector3(-24f, 3f, 12f), 0.2f, 22f, 60f, false);
            kit.Ambience(wilds, "Night East", WorldArt.Recorded("night-crickets-high", true), new Vector3(20f, 3f, -4f), 0.16f, 22f, 60f, false);
            var centre = new Vector3(0f, 0f, 8f);

            for (uint i = 0; i < 11u; i++)
            {
                float angle = (i * 360f / 11f + Shape.Hash(i, 201u) * 18f) * Mathf.Deg2Rad;
                float reach = 104f + Shape.Hash(i, 202u) * 16f;
                float wide = 62f + Shape.Hash(i, 203u) * 46f;
                // A mountain whose foot reaches what is built (or planned: the hall in the west)
                // goes further out until it does not.
                while (Built(centre + new Vector3(Mathf.Sin(angle) * reach, 0f, Mathf.Cos(angle) * reach), wide * 0.5f + 4f)) reach += 2f;
                GameObject mountain = kit.Prop(wilds, "Mountain " + i, "mountain",
                    centre + new Vector3(Mathf.Sin(angle) * reach, -0.5f, Mathf.Cos(angle) * reach),
                    new Vector3(0f, Shape.Hash(i, 204u) * 360f, 0f),
                    new Vector3(wide, 26f + Shape.Hash(i, 205u) * 30f, wide * (0.8f + Shape.Hash(i, 206u) * 0.4f)));
                // Too far off for its shadow to fall on anything; it would only be drawn into the shadow map.
                mountain.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Fireflies over the grass south of the plaza and by the dungeon's west side.
            kit.Motes(wilds, "Fireflies South", "glow-green", new Vector3(0f, 1.4f, -36f), false, new Vector3(50f, 2.4f, 16f), 8f, 0.15f, 0.12f, 40, 5f, 0.5f);
            kit.Motes(wilds, "Fireflies North", "glow-green", new Vector3(-26.5f, 1.5f, 30f), false, new Vector3(26f, 2.6f, 26f), 8f, 0.15f, 0.12f, 30, 4f, 0.5f);

            // Trees, rocks and bushes: tried at a few hundred places, kept where nothing is built.
            int pines = 0, rocks = 0, bushes = 0, mushrooms = 0;
            string[] stones = { "rock-a", "rock-b", "rock-c" };
            for (uint i = 0; i < 420u; i++)
            {
                float angle = Shape.Hash(i, 211u) * Mathf.PI * 2f;
                float reach = 30f + Mathf.Sqrt(Shape.Hash(i, 212u)) * 62f;
                Vector3 at = centre + new Vector3(Mathf.Sin(angle) * reach, 0f, Mathf.Cos(angle) * reach);
                if (Built(at, 5f)) continue;

                float kind = Shape.Hash(i, 213u), size = Shape.Hash(i, 214u);
                var turn = new Vector3(0f, Shape.Hash(i, 215u) * 360f, 0f);
                if (kind < 0.5f && pines < 80)
                    kit.Prop(wilds, "Pine " + pines++, "pine", at, turn, 1.1f + size * 1.3f);
                else if (kind < 0.72f && rocks < 34)
                    kit.Prop(wilds, "Rock " + rocks++, stones[i % 3u], at, turn, 0.8f + size * 2.2f);
                else if (kind < 0.9f && bushes < 30)
                    kit.Prop(wilds, "Bush " + bushes++, "bush", at, turn, 0.9f + size * 0.9f);
                else if (mushrooms < 16)
                    kit.Prop(wilds, "Mushroom " + mushrooms++, i % 2u == 0u ? "mushroom-magenta" : "mushroom-cyan", at, turn, 1.5f + size * 2.5f);
            }

            // Lanterns where the plaza's paths leave it, and either side of the welcome board.
            float[] bearings = { 55f, 125f, 235f, 305f };
            for (int i = 0; i < bearings.Length; i++)
            {
                float angle = bearings[i] * Mathf.Deg2Rad;
                LanternPost(kit, wilds, "Lantern " + i, new Vector3(Mathf.Sin(angle) * 11.1f, 0f, Mathf.Cos(angle) * 11.1f));
            }

            LanternPost(kit, wilds, "Lantern West", new Vector3(-4.8f, 0f, -11.4f));
            LanternPost(kit, wilds, "Lantern East", new Vector3(4.8f, 0f, -11.4f));
            LanternPost(kit, wilds, "Lantern Camp", new Vector3(-13.6f, 0f, 9.4f));

            // Two benches by where people arrive, looking at the rabbit.
            float[] benches = { 160f, 200f };
            for (int i = 0; i < benches.Length; i++)
            {
                float angle = benches[i] * Mathf.Deg2Rad;
                Bench(kit, wilds, "Bench " + i, new Vector3(Mathf.Sin(angle) * 9.6f, PlazaTop, Mathf.Cos(angle) * 9.6f), new Vector3(0f, benches[i], 0f));
            }

            // A few things nearer to hand, by the dungeon's front.
            kit.Prop(wilds, "Dungeon Rock West", "rock-a", new Vector3(-20.6f, 0f, 19f), new Vector3(0f, 40f, 0f), 1.2f, true);
            kit.Prop(wilds, "Dungeon Rock East", "rock-b", new Vector3(10.6f, 0f, 12f), new Vector3(0f, 200f, 0f), 1.3f, true);
            kit.Prop(wilds, "Dungeon Bush West", "bush", new Vector3(-19.6f, 0f, 19.2f), new Vector3(0f, 80f, 0f), 1f);
            kit.Prop(wilds, "Dungeon Bush East", "bush", new Vector3(8.9f, 0f, 12.2f), new Vector3(0f, 10f, 0f), 1f);
            kit.Prop(wilds, "Dungeon Mushrooms West", "mushroom-magenta", new Vector3(-21.6f, 0f, 19.2f), new Vector3(0f, 30f, 0f), 1.6f);
            kit.Prop(wilds, "Dungeon Mushrooms East", "mushroom-cyan", new Vector3(6.9f, 0f, 12.2f), new Vector3(0f, 140f, 0f), 1.8f);
        }

        /// <summary>Whether a place is inside what the world builds on, or within <paramref name="margin"/> of it.</summary>
        private static bool Built(Vector3 at, float margin)
        {
            // The plaza with everything round it, the package street, the light rooms, the lab and
            // the gallery, as one rectangle; and the dungeon with its wings, north of it.
            bool town = at.x > -42f - margin && at.x < 32f + margin && at.z > -24f - margin && at.z < 14f + margin;
            bool dungeon = at.x > -16f - margin && at.x < 16f + margin && at.z > 12f - margin && at.z < 42.5f + margin;
            bool course = at.x > 16f - margin && at.x < 32f + margin && at.z > 10f - margin && at.z < 20f + margin;
            bool camp = (at - CampAt).magnitude < 6.5f + margin;
            bool yard = Mathf.Abs(at.x - YardAt.x) < 10.5f + margin && Mathf.Abs(at.z - YardAt.z) < 11f + margin;
            // Kept clear for what docs/layout/LAYOUT.md plans: the avatar hall in the west, the long
            // walk and its pillar north of it, the garden, the workshop, the grill's clearing far
            // out in the south-east and the stepping stones to it from the gallery.
            bool hall = Within(at, -90f, -46f, -14f, 14f, margin);
            bool walk = Within(at, -95f, -54f, 14f, 21f, margin);
            bool garden = Within(at, -36f, -13f, -12f, -6f, margin);
            bool workshop = Within(at, 3f, 11f, 9.6f, 13f, margin);
            bool grill = (at - new Vector3(62f, 0f, -58f)).magnitude < 6f + margin;
            bool stones = DistanceToSegment(at, new Vector3(24f, 0f, -21f), new Vector3(58f, 0f, -54f)) < 1.5f + margin;
            return town || dungeon || course || camp || yard || hall || walk || garden || workshop || grill || stones;
        }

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

        private static readonly Vector3 CampAt = new Vector3(-21.5f, 0f, 13.5f);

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

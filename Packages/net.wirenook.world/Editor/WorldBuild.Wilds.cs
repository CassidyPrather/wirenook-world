using UnityEngine;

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
            var centre = new Vector3(0f, 0f, 8f);

            for (uint i = 0; i < 11u; i++)
            {
                float angle = (i * 360f / 11f + Shape.Hash(i, 201u) * 18f) * Mathf.Deg2Rad;
                float reach = 104f + Shape.Hash(i, 202u) * 16f;
                float wide = 62f + Shape.Hash(i, 203u) * 46f;
                kit.Prop(wilds, "Mountain " + i, "mountain",
                    centre + new Vector3(Mathf.Sin(angle) * reach, -0.5f, Mathf.Cos(angle) * reach),
                    new Vector3(0f, Shape.Hash(i, 204u) * 360f, 0f),
                    new Vector3(wide, 26f + Shape.Hash(i, 205u) * 30f, wide * (0.8f + Shape.Hash(i, 206u) * 0.4f)));
            }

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
                kit.Prop(wilds, "Lantern " + i, "lantern-post", new Vector3(Mathf.Sin(angle) * 11.1f, 0f, Mathf.Cos(angle) * 11.1f), default, 1f, true);
            }

            kit.Prop(wilds, "Lantern West", "lantern-post", new Vector3(-4.8f, 0f, -11.4f), default, 1f, true);
            kit.Prop(wilds, "Lantern East", "lantern-post", new Vector3(4.8f, 0f, -11.4f), default, 1f, true);

            // A few things nearer to hand, by the dungeon's front.
            kit.Prop(wilds, "Dungeon Rock West", "rock-a", new Vector3(-10.4f, 0f, 11.8f), new Vector3(0f, 40f, 0f), 1.5f, true);
            kit.Prop(wilds, "Dungeon Rock East", "rock-b", new Vector3(10.6f, 0f, 12f), new Vector3(0f, 200f, 0f), 1.3f, true);
            kit.Prop(wilds, "Dungeon Bush West", "bush", new Vector3(-8.6f, 0f, 12.1f), new Vector3(0f, 80f, 0f), 1.1f);
            kit.Prop(wilds, "Dungeon Bush East", "bush", new Vector3(8.9f, 0f, 12.2f), new Vector3(0f, 10f, 0f), 1f);
            kit.Prop(wilds, "Dungeon Mushrooms West", "mushroom-magenta", new Vector3(-6.4f, 0f, 12.3f), new Vector3(0f, 30f, 0f), 1.6f);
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
            return town || dungeon || course;
        }
    }
}

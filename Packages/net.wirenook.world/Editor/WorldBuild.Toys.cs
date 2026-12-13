using System.Linq;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>Cohost's toys: what spins when it is shoved, and the goat.</summary>
    public static partial class WorldBuild
    {
        /// <summary>Something solid that can be shoved, and what turns when it is.</summary>
        private static Whirl Shoved(WorldKit kit, GameObject parent, string name, string text, Vector3 centre, Vector3 size, Transform[] turns, Vector3[] degrees)
        {
            GameObject node = kit.Node(parent, name, centre);
            kit.Get<BoxCollider>(node).size = size;
            var whirl = kit.Udon<Whirl>(node);
            whirl.turns = turns;
            whirl.degrees = degrees;
            kit.Done(whirl, text);
            return whirl;
        }

        /// <summary>The post called "🔪🐐", as told: a goat, and it has the knife. It looks at you.</summary>
        private static void Goat(WorldKit kit, GameObject page, Vector3 at, float bearing)
        {
            GameObject goat = kit.Node(page, "Goat", at, new Vector3(0f, bearing, 0f), Vector3.one * 1.25f);
            const string coat = "cohost-white", dark = "cohost-plum", horn = "wood-light";
            var body = new Shape();
            // What it stands on: an altar, with a step.
            body.Prism(8, Vector3.zero, 1.05f, 0.98f, 0.18f, "cohost-cherry");
            body.Prism(8, Vector3.up * 0.18f, 0.8f, 0.76f, 0.4f, coat);
            body.Prism(8, Vector3.up * 0.58f, 0.84f, 0.84f, 0.07f, "brass");
            const float floor = 0.65f;
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    // Thigh or shoulder, knee, shin, fetlock, and a hoof in two toes.
                    var foot = new Vector3(x * 0.14f, floor, z * 0.31f);
                    float back = z < 0 ? -0.05f : 0.012f;
                    body.Ball(foot + new Vector3(-x * 0.01f, 0.57f, -z * 0.015f), new Vector3(0.17f, 0.36f, 0.25f), coat, 0f, 18);
                    body.Tube(new[] { foot + new Vector3(0f, 0.52f, 0f), foot + new Vector3(0f, 0.38f, 0.012f), foot + new Vector3(0f, 0.27f, back) }, 0.062f, coat, 0f, false, 14, 0.58f);
                    body.Ball(foot + new Vector3(0f, 0.265f, back), Vector3.one * 0.078f, coat, 0f, 14);
                    body.Tube(new[] { foot + new Vector3(0f, 0.27f, back), foot + new Vector3(0f, 0.14f, back * 0.5f), foot + new Vector3(0f, 0.06f, 0f) }, 0.032f, coat, 0f, false, 12, 0.85f);
                    body.Ball(foot + new Vector3(0f, 0.075f, 0f), new Vector3(0.076f, 0.06f, 0.08f), coat, 0f, 12);
                    foreach (int toe in new[] { -1, 1 })
                    {
                        body.At(foot + new Vector3(toe * 0.02f, 0f, 0.012f), new Vector3(0f, toe * 8f, 0f));
                        body.Lathe(Vector3.zero, new[] { V(0.026f, 0f), V(0.024f, 0.03f), V(0.018f, 0.06f) }, dark, 0f, 10);
                    }
                    body.Home();
                }
            // Barrel, withers, rump, chest; a neck that goes up into the head; a short tail that stands.
            body.Ball(new Vector3(0f, floor + 0.62f, 0f), new Vector3(0.43f, 0.44f, 0.92f), coat, 0f, 26);
            body.Ball(new Vector3(0f, floor + 0.67f, -0.26f), new Vector3(0.37f, 0.4f, 0.44f), coat, 0f, 22);
            body.Ball(new Vector3(0f, floor + 0.68f, 0.27f), new Vector3(0.35f, 0.44f, 0.4f), coat, 0f, 22);
            body.Tube(new[] { new Vector3(0f, floor + 0.64f, 0.28f), new Vector3(0f, floor + 0.76f, 0.4f), new Vector3(0f, floor + 0.9f, 0.48f), new Vector3(0f, floor + 1.06f, 0.55f) }, 0.165f, coat, 0f, false, 18, 0.58f);
            body.Tube(new[] { new Vector3(0f, floor + 0.78f, -0.42f), new Vector3(0f, floor + 0.87f, -0.52f), new Vector3(0f, floor + 0.97f, -0.54f), new Vector3(0f, floor + 1.02f, -0.5f) }, 0.05f, coat, 0f, false, 10, 0.25f);
            Stands(kit, goat, "Body", body, "goat-body");
            Solid(kit, goat, "Solid", new Vector3(0f, 0.8f, 0f), new Vector3(1.3f, 1.6f, 1.3f));

            // The head, made about the top of its neck and looking along +Z.
            var head = new Shape();
            head.Ball(new Vector3(0f, 0.06f, 0.04f), new Vector3(0.225f, 0.25f, 0.27f), coat, 0f, 22);
            // The muzzle, narrowing; a nose, two nostrils, a mouth shut on the knife.
            head.Tube(new[] { new Vector3(0f, 0.045f, 0.08f), new Vector3(0f, 0.02f, 0.18f), new Vector3(0f, -0.012f, 0.28f), new Vector3(0f, -0.022f, 0.315f) }, 0.095f, coat, 0f, false, 18, 0.62f);
            head.Ball(new Vector3(0f, -0.012f, 0.32f), new Vector3(0.1f, 0.085f, 0.07f), coat, 0f, 16);
            head.Ball(new Vector3(0f, 0.012f, 0.338f), new Vector3(0.07f, 0.042f, 0.045f), "cohost-strawberry", 0f, 14);
            foreach (int x in new[] { -1, 1 })
            {
                head.Ball(new Vector3(x * 0.02f, 0.01f, 0.358f), new Vector3(0.014f, 0.01f, 0.01f), dark, 0f, 8);
                // Eyes on the sides, with the pupil lying down.
                head.Ball(new Vector3(x * 0.092f, 0.092f, 0.118f), new Vector3(0.046f, 0.058f, 0.066f), "cohost-mango", 0.5f, 16);
                head.Ball(new Vector3(x * 0.106f, 0.093f, 0.124f), new Vector3(0.026f, 0.016f, 0.046f), dark, 0f, 12);
                head.At(new Vector3(x * 0.095f, 0.12f, 0.112f), new Vector3(0f, 0f, x * -28f));
                head.Ball(Vector3.zero, new Vector3(0.052f, 0.028f, 0.082f), coat, 0f, 12);
                head.At(new Vector3(x * 0.175f, 0.075f, -0.01f), new Vector3(0f, x * 12f, x * -26f));
                head.Ball(Vector3.zero, new Vector3(0.2f, 0.028f, 0.078f), coat, 0f, 14);
                head.Ball(new Vector3(0f, -0.006f, 0.004f), new Vector3(0.15f, 0.024f, 0.05f), "cohost-strawberry", 0f, 12);
                head.Home();
                // Horns, swept back, ringed all the way.
                Vector3 Horn(float s)
                {
                    float a = (14f + s * 132f) * Mathf.Deg2Rad;
                    return new Vector3(x * (0.052f + 0.075f * s), 0.12f + 0.2f * Mathf.Sin(a) * 0.95f - 0.02f, 0.2f * Mathf.Cos(a) - 0.17f);
                }
                head.Tube(Enumerable.Range(0, 15).Select(i => Horn(i / 14f)).ToArray(), 0.034f, horn, 0f, false, 12, 0.18f);
                for (int i = 1; i < 11; i++)
                {
                    float s = i / 12f;
                    Vector3 at_ = Horn(s);
                    head.At(at_, Quaternion.FromToRotation(Vector3.up, Horn(s + 0.03f) - at_).eulerAngles);
                    head.Lathe(Vector3.down * 0.006f, Torus(V(0.03f * (1f - 0.8f * s), 0f), V(0.03f * (1f - 0.8f * s), 0.012f), 1.6f, 4).ToArray(), horn, 0f, 12);
                }
                head.Home();
            }
            head.Tube(new[] { new Vector3(0f, -0.06f, 0.25f), new Vector3(0f, -0.13f, 0.262f), new Vector3(0f, -0.2f, 0.25f), new Vector3(0f, -0.25f, 0.225f) }, 0.034f, coat, 0f, false, 10, 0.15f);
            // The knife, held crosswise.
            head.Box(new Vector3(-0.13f, -0.055f, 0.315f), new Vector3(0.15f, 0.034f, 0.026f), dark);
            head.Box(new Vector3(-0.048f, -0.055f, 0.315f), new Vector3(0.014f, 0.056f, 0.034f), "brass");
            head.Face(new[] { new Vector3(-0.04f, -0.08f, 0.315f), new Vector3(-0.04f, -0.03f, 0.315f), new Vector3(0.24f, -0.03f, 0.315f), new Vector3(0.3f, -0.052f, 0.315f), new Vector3(0.22f, -0.08f, 0.315f) },
                new Vector3(0f, 0f, 1f), "silver", 0.15f, true);
            GameObject turning = Stands(kit, goat, "Head", head, "goat-head", new Vector3(0f, floor + 1.06f, 0.55f));
            var regard = kit.Udon<Regard>(goat);
            regard.head = turning.transform;
            kit.Done(regard);
        }
    }
}

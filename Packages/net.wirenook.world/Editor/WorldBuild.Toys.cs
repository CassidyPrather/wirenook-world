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
                    var hip = new Vector3(x * 0.13f, floor + 0.47f, z * 0.29f);
                    Pipe(body, hip, new Vector3(x * 0.14f, floor + 0.24f, z * 0.31f + 0.02f), 0.055f, coat);
                    Pipe(body, new Vector3(x * 0.14f, floor + 0.26f, z * 0.31f + 0.02f), new Vector3(x * 0.14f, floor + 0.05f, z * 0.31f), 0.034f, coat);
                    body.Prism(6, new Vector3(x * 0.14f, floor, z * 0.31f + 0.01f), 0.048f, 0.036f, 0.07f, dark);
                }
            body.Blob(new Vector3(0f, floor + 0.62f, -0.02f), new Vector3(0.44f, 0.46f, 0.98f), coat, 21u, 0.05f, 0f, coat);
            body.Blob(new Vector3(0f, floor + 0.7f, 0.34f), new Vector3(0.32f, 0.42f, 0.36f), coat, 22u, 0.05f, 0f, coat);
            Pipe(body, new Vector3(0f, floor + 0.72f, 0.36f), new Vector3(0f, floor + 1.02f, 0.54f), 0.105f, coat, 0f, 10);
            Pipe(body, new Vector3(0f, floor + 0.78f, -0.46f), new Vector3(0f, floor + 0.93f, -0.56f), 0.04f, coat, 0f, 6);
            Stands(kit, goat, "Body", body, "goat-body");
            Solid(kit, goat, "Solid", new Vector3(0f, 0.8f, 0f), new Vector3(1.3f, 1.6f, 1.3f));

            // The head, made about the top of its neck and looking along +Z.
            var head = new Shape();
            head.Blob(new Vector3(0f, 0.06f, 0.05f), new Vector3(0.24f, 0.25f, 0.28f), coat, 23u, 0.04f, 0f, coat);
            head.At(new Vector3(0f, 0.0f, 0.2f), new Vector3(14f, 0f, 0f));
            head.Box(Vector3.zero, new Vector3(0.14f, 0.13f, 0.24f), coat, 0f, 0.82f);
            head.Box(new Vector3(0f, 0.02f, 0.122f), new Vector3(0.09f, 0.05f, 0.02f), "cohost-strawberry");
            head.Home();
            foreach (int x in new[] { -1, 1 })
            {
                // Eyes on the sides, with the pupil lying down.
                head.Box(new Vector3(x * 0.112f, 0.085f, 0.115f), new Vector3(0.03f, 0.05f, 0.06f), "cohost-mango", 0.5f);
                head.Box(new Vector3(x * 0.126f, 0.085f, 0.117f), new Vector3(0.012f, 0.014f, 0.044f), dark);
                head.At(new Vector3(x * 0.16f, 0.08f, -0.01f), new Vector3(0f, 0f, x * -24f));
                head.Box(Vector3.zero, new Vector3(0.17f, 0.025f, 0.07f), coat, 0f, 0.7f);
                head.Home();
                Vector3 from = new Vector3(x * 0.06f, 0.16f, 0.02f);
                for (int i = 0; i < 5; i++)
                {
                    float a = (20f + i * 27f) * Mathf.Deg2Rad;
                    Vector3 to = from + new Vector3(x * 0.016f, Mathf.Cos(a), -Mathf.Sin(a)) * 0.075f;
                    Pipe(head, from, to, 0.03f - i * 0.005f, horn, 0f, 6);
                    from = to;
                }
            }
            head.At(new Vector3(0f, -0.13f, 0.22f), new Vector3(180f, 0f, 0f));
            head.Prism(5, Vector3.zero, 0.035f, 0.004f, 0.16f, coat);
            head.Home();
            // The knife, held crosswise.
            head.Box(new Vector3(-0.13f, -0.055f, 0.275f), new Vector3(0.15f, 0.034f, 0.026f), dark);
            head.Box(new Vector3(-0.048f, -0.055f, 0.275f), new Vector3(0.014f, 0.056f, 0.034f), "brass");
            head.Face(new[] { new Vector3(-0.04f, -0.08f, 0.275f), new Vector3(-0.04f, -0.03f, 0.275f), new Vector3(0.24f, -0.03f, 0.275f), new Vector3(0.3f, -0.052f, 0.275f), new Vector3(0.22f, -0.08f, 0.275f) },
                new Vector3(0f, 0f, 1f), "silver", 0.15f, true);
            GameObject turning = Stands(kit, goat, "Head", head, "goat-head", new Vector3(0f, floor + 1.06f, 0.55f));
            var regard = kit.Udon<Regard>(goat);
            regard.head = turning.transform;
            kit.Done(regard);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        // Things to carry that the world's own contacts answer: the torch at the campfire, which
        // fire lights and water puts out. A tool left lying elsewhere goes home after two minutes
        // (HomeTether), and the contact lab's badge is put down on leaving the lab.

        /// <summary>Every trait the world's own checks hear from the world's tools alone.</summary>
        private static readonly string[] WorldTraits = Traits.Concat(new[] { SkillTags.Technician }).ToArray();

        private static void Tools(WorldKit kit, GameObject index)
        {
            // ---- the camp: a stand by the fire, the torch in it, unlit ----
            GameObject camp = index.transform.Find("Camp").gameObject;
            kit.Prop(camp, "Torch Stand", "torch-stand", new Vector3(0f, 0f, 4.3f), default, 1f, true);
            Torch(kit, camp, "Torch", new Vector3(0f, 1.32f, 4.3f));
            ToolBench(kit, index);
        }

        /// <summary>
        /// A bench beyond the fire, with something on it for every panel and every plant, for anybody whose avatar
        /// carries nothing: between them, the torch and a head, they open all there are
        /// (docs/GATES.md). Nothing says so.
        /// </summary>
        private static void ToolBench(WorldKit kit, GameObject index)
        {
            GameObject bench = kit.Node(index, "Tool Bench", new Vector3(11.4f, 0f, 13.2f), new Vector3(0f, 41f, 0f));
            var made = new Shape();
            made.Box(new Vector3(0f, 0.82f, 0f), new Vector3(2.6f, 0.07f, 0.62f), "wood");
            made.Box(new Vector3(0f, 0.3f, 0.02f), new Vector3(2.3f, 0.04f, 0.46f), "wood-dark");
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) made.Box(new Vector3(x * 1.18f, 0.395f, z * 0.22f), new Vector3(0.08f, 0.79f, 0.08f), "wood-dark");
            // What each stands in: a block with a slot, a jar, a glass.
            float[] spots = { -1.05f, -0.62f, -0.2f, 0.2f, 0.6f, 1.02f };
            made.Box(new Vector3(spots[0], 0.885f, 0f), new Vector3(0.24f, 0.06f, 0.24f), "wood-dark");
            made.Prism(10, new Vector3(spots[1], 0.856f, 0f), 0.05f, 0.06f, 0.13f, "ice");
            made.Prism(10, new Vector3(spots[2], 0.856f, 0f), 0.06f, 0.06f, 0.12f, "teal");
            made.Prism(10, new Vector3(spots[3], 0.856f, 0f), 0.07f, 0.06f, 0.14f, "lilac-2");
            made.Box(new Vector3(spots[4], 0.875f, 0f), new Vector3(0.2f, 0.04f, 0.12f), "brass");
            Stands(kit, bench, "Drawn", made, "tool-bench");
            Solid(kit, bench, "Top", new Vector3(0f, 0.43f, 0f), new Vector3(2.6f, 0.85f, 0.62f));

            GameObject Made(string name, float x, float y, string text, Shape shape, Vector3 tip, Vector3 grip, params string[] tags)
            {
                GameObject tool = Tool(kit, bench, name, new Vector3(x, y, 0f), text, tip, grip, tags);
                Stands(kit, tool, "Drawn", shape, "tool-" + Key(name));
                return tool;
            }

            // A croquet mallet, head up.
            var mallet = new Shape();
            mallet.Prism(8, new Vector3(0f, -0.4f, 0f), 0.016f, 0.014f, 0.74f, "wood-light");
            mallet.Prism(8, new Vector3(0f, -0.4f, 0f), 0.021f, 0.021f, 0.24f, "grey-dark");
            Roll(mallet, new Vector3(0f, 0.37f, 0f), 0.27f, 0.055f, "wood", false);
            foreach (int x in new[] { -1, 1 })
            {
                mallet.At(new Vector3(x * 0.09f, 0.37f, 0f), new Vector3(0f, 0f, 90f));
                mallet.Prism(12, Vector3.down * 0.014f, 0.057f, 0.057f, 0.028f, "violet");
                mallet.Home();
            }
            Made("Mallet", spots[0], 1.32f, "Mallet", mallet, new Vector3(0f, 0.37f, 0f), new Vector3(0.28f, 0.85f, 0.12f), SkillTags.Damage, SkillTags.DamageBlunt);

            // A creamsicle, or whatever this orange is called.
            var ice = new Shape();
            ice.Box(new Vector3(0f, -0.06f, 0f), new Vector3(0.018f, 0.14f, 0.006f), "wood-light");
            ice.Box(new Vector3(0f, 0.07f, 0f), new Vector3(0.062f, 0.15f, 0.03f), "orange", 0.1f);
            ice.Box(new Vector3(0f, 0.153f, 0f), new Vector3(0.062f, 0.018f, 0.03f), "orange", 0.1f, 0.6f);
            foreach (int x in new[] { -1, 1 }) ice.Box(new Vector3(x * 0.014f, 0.075f, 0f), new Vector3(0.007f, 0.11f, 0.036f), "peach");
            ice.Box(new Vector3(0.022f, 0.156f, 0f), new Vector3(0.026f, 0.03f, 0.034f), "cream");
            Made("Creamsicle", spots[1], 0.98f, "Creamsicle", ice, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.3f, 0.08f), SkillTags.Cold, SkillTags.Freezer, SkillTags.Consumable, SkillTags.ConsumableFood);

            // Scissors, points up: safer than the other way, in a jar.
            var scissors = new Shape();
            foreach (int x in new[] { -1, 1 })
            {
                scissors.At(Vector3.zero, new Vector3(0f, 0f, x * 5f));
                scissors.Box(new Vector3(x * 0.004f, 0.075f, x * 0.003f), new Vector3(0.018f, 0.15f, 0.004f), "silver", 0f, 0.25f);
                scissors.Box(new Vector3(-x * 0.008f, -0.02f, x * 0.003f), new Vector3(0.016f, 0.05f, 0.008f), "indigo");
                scissors.Home();
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f, b = a + Mathf.PI / 4f;
                    var ring = new Vector3(-x * 0.028f, -0.075f, 0f);
                    Pipe(scissors, ring + new Vector3(Mathf.Cos(a) * 0.022f, Mathf.Sin(a) * 0.03f, 0f), ring + new Vector3(Mathf.Cos(b) * 0.022f, Mathf.Sin(b) * 0.03f, 0f), 0.0065f, "indigo", 0f, 5);
                }
            }
            scissors.Prism(6, new Vector3(0f, -0.004f, 0f), 0.006f, 0.006f, 0.008f, "brass");
            Made("Scissors", spots[2], 1.04f, "Scissors", scissors, new Vector3(0f, 0.13f, 0f), new Vector3(0.12f, 0.28f, 0.08f), SkillTags.DamageSharp);

            // A brush, loaded.
            var brush = new Shape();
            brush.Prism(8, new Vector3(0f, -0.16f, 0f), 0.006f, 0.013f, 0.22f, "wood");
            brush.Prism(8, new Vector3(0f, 0.06f, 0f), 0.015f, 0.018f, 0.04f, "silver");
            brush.Prism(8, new Vector3(0f, 0.1f, 0f), 0.018f, 0.022f, 0.035f, "cream");
            brush.Prism(8, new Vector3(0f, 0.135f, 0f), 0.022f, 0.004f, 0.05f, "magenta", 0.2f);
            Made("Paintbrush", spots[3], 1.06f, "Paintbrush", brush, new Vector3(0f, 0.16f, 0f), new Vector3(0.1f, 0.36f, 0.1f), SkillTags.Brush, SkillTags.Dye);

            // A paper fan, open.
            var fan = new Shape();
            for (int i = 0; i < 12; i++)
            {
                Vector3 Rib(int k, float r) => new Vector3(Mathf.Sin((k - 6f) * 12f * Mathf.Deg2Rad) * r, Mathf.Cos((k - 6f) * 12f * Mathf.Deg2Rad) * r - 0.08f, k % 2 == 0 ? -0.006f : 0.006f);
                fan.Face(new[] { Rib(i, 0.09f), Rib(i, 0.25f), Rib(i + 1, 0.25f), Rib(i + 1, 0.09f) }, new Vector3(0f, 0f, 1f), i % 4 < 2 ? "lavender" : "panel", 0f, true);
                if (i % 2 == 0) Pipe(fan, new Vector3(0f, -0.1f, 0f), Rib(i, 0.25f), 0.003f, "wood-dark", 0f, 4);
            }
            fan.Prism(8, new Vector3(0f, -0.13f, 0f), 0.013f, 0.011f, 0.06f, "wood-dark");
            Made("Fan", spots[4], 1.02f, "Fan", fan, new Vector3(0f, 0.1f, 0f), new Vector3(0.44f, 0.34f, 0.08f), SkillTags.Wind);

            GameObject can = Tool(kit, bench, "Watering Can", new Vector3(spots[5], 1.06f, 0f), "Watering can", new Vector3(0f, 0.08f, -0.42f), new Vector3(0.28f, 0.28f, 0.6f), SkillTags.Water, SkillTags.Wet);
            kit.Prop(can, "Can", "watering-can", Vector3.zero);
        }

        /// <summary>
        /// Something to carry, held at its node: a synced pickup with a grip, the sender of its tags at
        /// <paramref name="tip"/>, and a tether that sends it home after two minutes left elsewhere.
        /// </summary>
        private static GameObject Tool(WorldKit kit, GameObject parent, string name, Vector3 position, string text, Vector3 tip, Vector3 grip, params string[] tags)
        {
            GameObject tool = kit.Node(parent, name, position);
            var box = kit.Get<BoxCollider>(tool);
            box.center = Vector3.zero;
            box.size = grip;
            kit.Pickup(tool, text);
            if (tags.Length > 0) kit.Sender(kit.Node(tool, "Tip", tip), 0.12f, tags);
            Tether(kit, tool);
            return tool;
        }

        private static HomeTether Tether(WorldKit kit, GameObject tool, params SkillCheck[] resets)
        {
            var tether = kit.Udon<HomeTether>(tool);
            tether.pickup = tool.GetComponent<VRCPickup>();
            tether.sync = tool.GetComponent<VRCObjectSync>();
            tether.wait = 120f;
            tether.slack = 1.5f;
            tether.resets = resets;
            kit.Done(tether);
            return tether;
        }

        /// <summary>
        /// A torch, unlit: its wick is a check that `Fire` or `Hot` from the world lights (the
        /// campfire, the lab's fire, another lit torch) and `Water`, `Wet`, `Cold` or `Freezer` puts
        /// out. Only while it burns are its flame and its own `Fire`/`Hot` sender on. Sent home, it
        /// goes out.
        /// </summary>
        private static GameObject Torch(WorldKit kit, GameObject parent, string name, Vector3 position)
        {
            GameObject torch = Tool(kit, parent, name, position, "Torch", Vector3.zero, new Vector3(0.12f, 0.5f, 0.12f));
            kit.Prop(torch, "Torch", "torch-hand", new Vector3(0f, -0.3f, 0f));

            GameObject wick = kit.Node(torch, "Wick", new Vector3(0f, 0.24f, 0f));
            var lighting = Keyed(new CheckSpec { AdvanceRate = 1f / 1.5f, CancelRate = 1f, IdleRate = -1f, CompleteRate = 0f })
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            lighting.CancelTags = Tags(SkillTags.Water, SkillTags.Wet, SkillTags.Cold, SkillTags.Freezer);
            lighting.WorldOnlyTags = WorldTraits;
            SkillCheck lit = kit.Check(wick, lighting, 0.14f);

            GameObject flame = kit.Node(torch, "Flame", new Vector3(0f, 0.3f, 0f));
            kit.Facet(flame, "Outer", "glow-orange", Vector3.zero, new Vector3(0.14f, 0.24f, 0.14f));
            kit.Facet(flame, "Inner", "glow-warm", new Vector3(0f, -0.03f, 0f), new Vector3(0.08f, 0.14f, 0.08f), new Vector3(0f, 40f, 0f));
            kit.Sender(kit.Node(flame, "Heat"), 0.12f, SkillTags.Fire, SkillTags.Hot);
            Shows(kit, wick, lit, new[] { flame }, null);
            Voice(kit, wick, lit, false);

            // Replace the plain tether the tool came with: going home, the torch goes out.
            Tether(kit, torch, lit);
            return torch;
        }

        /// <summary>The lab's gear stays in the lab: whoever leaves its bounds puts down what the kiosk gave them.</summary>
        private static void LabBounds(WorldKit kit, GameObject lab)
        {
            var kiosk = lab.transform.Find("Kiosk").GetComponent<SkillLoadoutKiosk>();
            // x 8.7 to 29.6 and z -8.4 to 12.6 in the world; the lab stands at x 19.
            GameObject bounds = kit.Node(lab, "Bounds", new Vector3(0.15f, 1.5f, 2.1f));
            var box = kit.Get<BoxCollider>(bounds);
            box.isTrigger = true;
            box.size = new Vector3(20.9f, 3f, 21f);
            var putDown = kit.Udon<BadgeBounds>(bounds);
            putDown.kiosk = kiosk;
            putDown.onLeaving = true;
            kit.Done(putDown);
        }
    }
}

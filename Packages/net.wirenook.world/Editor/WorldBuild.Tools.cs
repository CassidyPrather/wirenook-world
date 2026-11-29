using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        // The dungeon's tools live where they belong, not on a bench: the torch at the campfire, the
        // watering can by the garden's well, the paper fan on the gazebo's tea table, the ice lolly in
        // a cart, the wrench and the mallet in a workshop against the dungeon's front. A tool left
        // lying elsewhere goes home after two minutes (HomeTether). The dungeon hears the traits it
        // wants only from the world's own senders (CheckSpec.WorldOnlyTags), so an avatar's tester
        // does not solve it, and the contact lab's badge is put down on leaving the lab.

        /// <summary>Every trait a dungeon check could want, which it hears from the world's tools alone.</summary>
        private static readonly string[] WorldTraits = Traits.Concat(new[] { SkillTags.Technician }).ToArray();

        /// <summary>A dungeon check: the master key works it, and its traits come from the world's tools only.</summary>
        private static CheckSpec Diegetic(CheckSpec spec)
        {
            spec.WorldOnlyTags = WorldTraits;
            return Keyed(spec);
        }

        private static readonly Vector3 GardenAt = new Vector3(-29f, 0f, -9f);
        private static readonly Vector3 WorkshopAt = new Vector3(7f, 0f, 11.2f);
        private static readonly Vector3 IceCartAt = new Vector3(-12f, PlazaTop, -9.4f);

        private static void Tools(WorldKit kit, GameObject world)
        {
            // ---- the camp: a stand by the fire, the torch in it, unlit ----
            GameObject camp = world.transform.Find("Camp").gameObject;
            kit.Prop(camp, "Torch Stand", "torch-stand", new Vector3(0f, 0f, 4.3f), default, 1f, true);
            Torch(kit, camp, "Torch", new Vector3(0f, 1.32f, 4.3f));

            // ---- the garden, south of the market street: beds, a well, a gazebo ----
            GameObject garden = kit.Node(world, "Garden", GardenAt);
            kit.Box(garden, "Ground", kit.Grain("night-3", WorldKit.LiftGrass), new Vector3(0f, 0.01f, 0f), new Vector3(13f, 0.02f, 5.4f), default, false);
            kit.Ambience(garden, "Well Water", WorldArt.Recorded("well-drips", true), new Vector3(-3.6f, 0.8f, 0f), 0.45f, 1f, 4f);
            kit.Prop(garden, "Well", "well", new Vector3(-3.6f, 0.02f, 0f), new Vector3(0f, 90f, 0f), 1f, true);
            kit.Prop(garden, "Bucket", "bucket", new Vector3(-2.3f, 0.02f, -0.9f), new Vector3(0f, 30f, 0f), 1f, true);
            kit.Prop(garden, "Stump", "stump", new Vector3(-2.2f, 0.02f, 0.9f), default, 1f, true);
            GameObject can = Tool(kit, garden, "Watering Can", new Vector3(-2.2f, 0.75f, 0.9f), "Watering can", new Vector3(0f, -0.1f, -0.3f), new Vector3(0.32f, 0.36f, 0.5f), SkillTags.Water, SkillTags.Wet);
            kit.Prop(can, "Can", "watering-can", Vector3.zero);
            kit.Prop(garden, "Gazebo", "gazebo", new Vector3(3.4f, 0.02f, 0f), new Vector3(0f, 90f, 0f), 1f);
            kit.Prop(garden, "Tea Table", "table", new Vector3(3.4f, 0.02f, 0f), default, 0.55f, true);
            GameObject fan = Tool(kit, garden, "Paper Fan", new Vector3(3.4f, 0.52f, 0f), "Paper fan", new Vector3(0f, 0.18f, 0f), new Vector3(0.5f, 0.4f, 0.1f), SkillTags.Wind);
            kit.Prop(fan, "Fan", "fan", Vector3.zero);
            for (int i = 0; i < 3; i++)
                kit.Prop(garden, "Hedge " + i, "hedge", new Vector3(-4.2f + i * 4.2f, 0.02f, -2.35f), new Vector3(0f, 90f, 0f), 1f, true);
            string[] flowers = { "flower-purple", "flower-red" };
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(-0.3f + (i % 3) * 0.55f, 0.02f, 1.6f + (i / 3) * 0.5f);
                kit.Prop(garden, "Flower " + i, flowers[i % 2], at, new Vector3(0f, i * 47f, 0f));
            }
            kit.Prop(garden, "Pot West", "pot", new Vector3(-6.1f, 0.02f, 2.2f), default, 1f, true);
            kit.Prop(garden, "Pot East", "pot", new Vector3(6.1f, 0.02f, 2.2f), default, 1f, true);

            // ---- a cart on the plaza with the ice lolly in it ----
            GameObject cart = kit.Node(world, "Ice Cart", IceCartAt, new Vector3(0f, 200f, 0f));
            kit.Prop(cart, "Cart", "cart", Vector3.zero, default, 1f, true);
            kit.Prop(cart, "Cooler", "cooler", new Vector3(0f, 0.62f, 0.2f), default, 1f);
            GameObject lolly = Tool(kit, cart, "Ice Lolly", new Vector3(0f, 1.32f, 0.2f), "Ice lolly", new Vector3(0f, 0.16f, 0f), new Vector3(0.1f, 0.34f, 0.14f), SkillTags.Cold, SkillTags.Freezer);
            kit.Prop(lolly, "Lolly", "lolly", new Vector3(0f, -0.15f, 0f));

            // ---- the workshop: a lean-to against the dungeon's front, east of its door ----
            GameObject workshop = kit.Node(world, "Workshop", WorkshopAt);
            kit.Box(workshop, "Floor", "plaza", new Vector3(0f, 0.02f, 0f), new Vector3(8f, 0.04f, 3.2f), default, false);
            kit.Box(workshop, "Roof", kit.Grain("wood-dark"), new Vector3(0f, 2.85f, 0.15f), new Vector3(8.2f, 0.12f, 3.3f), new Vector3(-12f, 0f, 0f));
            foreach (float x in new[] { -3.8f, 3.8f })
                kit.Box(workshop, "Post " + (x < 0f ? "West" : "East"), kit.Grain("wood-dark"), new Vector3(x, 1.25f, -1.4f), new Vector3(0.14f, 2.5f, 0.14f));
            kit.Prop(workshop, "Bench", "workbench", new Vector3(-1.8f, 0.04f, 0.8f), new Vector3(0f, 180f, 0f), 1f, true);
            GameObject wrench = Tool(kit, workshop, "Wrench", new Vector3(-1.8f, 1.08f, 0.7f), "Wrench", new Vector3(0f, 0.22f, 0f), new Vector3(0.14f, 0.44f, 0.08f), SkillTags.Technician);
            kit.Prop(wrench, "Wrench", "wrench", new Vector3(0f, -0.2f, 0f));
            kit.Prop(workshop, "Anvil Stump", "stump", new Vector3(1.8f, 0.04f, 0.6f), default, 1.2f, true);
            kit.Prop(workshop, "Anvil", "anvil", new Vector3(1.8f, 0.55f, 0.6f), new Vector3(0f, 90f, 0f), 1f, true);
            GameObject mallet = Tool(kit, workshop, "Mallet", new Vector3(1.8f, 1.18f, 0.6f), "Mallet", new Vector3(0f, 0.22f, 0f), new Vector3(0.3f, 0.5f, 0.2f), SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.Weapon);
            kit.Prop(mallet, "Mallet", "mallet", new Vector3(0f, -0.25f, 0f));
            kit.Prop(workshop, "Planks", "crate", new Vector3(3.3f, 0.04f, 0.8f), new Vector3(0f, 8f, 0f), 0.8f, true);
            kit.Prop(workshop, "Logs", "log-stack", new Vector3(-3.4f, 0.04f, 0.6f), new Vector3(0f, 90f, 0f), 1f, true);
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

        /// <summary>The dungeon's doorway puts the badge down too, for anyone who left the lab some other way.</summary>
        private static void DoorwayPutsDown(WorldKit kit, GameObject world, GameObject dungeon)
        {
            var kiosk = world.transform.Find("Contact Lab/Kiosk").GetComponent<SkillLoadoutKiosk>();
            GameObject doorway = kit.Node(dungeon, "Doorway", new Vector3(0f, 1.5f, 0.6f));
            var box = kit.Get<BoxCollider>(doorway);
            box.isTrigger = true;
            box.size = new Vector3(2.4f, 3f, 1f);
            var putDown = kit.Udon<BadgeBounds>(doorway);
            putDown.kiosk = kiosk;
            putDown.onLeaving = false;
            kit.Done(putDown);
        }
    }
}

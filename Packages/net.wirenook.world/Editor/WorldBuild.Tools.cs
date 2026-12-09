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

        private static void Tools(WorldKit kit, GameObject world)
        {
            // ---- the camp: a stand by the fire, the torch in it, unlit ----
            GameObject camp = world.transform.Find("Camp").gameObject;
            kit.Prop(camp, "Torch Stand", "torch-stand", new Vector3(0f, 0f, 4.3f), default, 1f, true);
            Torch(kit, camp, "Torch", new Vector3(0f, 1.32f, 4.3f));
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

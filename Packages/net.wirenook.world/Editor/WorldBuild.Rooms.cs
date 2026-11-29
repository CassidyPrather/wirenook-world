using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;
using Wirenook.World.Core;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>
        /// Cassidy's grill, far out in the trees to the south-east: a clearing with a kettle grill, a
        /// picnic table and a cool box, found by the thin column of smoke over the trees and the
        /// stepping stones that run out to it from the gallery. It works: fire lights the coals, and
        /// while they burn the patty cooks whether anyone is watching or not, raw, then done, then a
        /// cinder. There is a window in which it is done. Nothing stops it at the end of the window.
        /// </summary>
        private static void Grill(WorldKit kit, GameObject world)
        {
            GameObject grill = kit.Node(world, "Grill", new Vector3(62f, 0f, -58f), new Vector3(0f, 225f, 0f));
            kit.Tube(grill, "Clearing", kit.Grain("night-3", WorldKit.LiftGrass), new Vector3(0f, 0.01f, 0f), new Vector3(6.5f, 0.02f, 6.5f));
            kit.Prop(grill, "Kettle", "grill", Vector3.zero, default, 1f, true);
            FloorShadow(kit, grill, "Shadow", new Vector3(0.07f, 0.023f, 0.07f), 0.5f);
            GameObject coals = kit.Tube(grill, "Coals", "soot", new Vector3(0f, 0.84f, 0f), new Vector3(0.42f, 0.04f, 0.42f));

            // The coals: lit by fire, put out by cold and water, and once lit they stay lit.
            GameObject hearth = kit.Node(grill, "Hearth", new Vector3(0f, 0.86f, 0f));
            var burning = Keyed(new CheckSpec { AdvanceRate = 0.5f, CancelRate = 0.5f, IdleRate = -0.2f, CompleteRate = 0f })
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            burning.CancelTags = Tags(SkillTags.Cold, SkillTags.Freezer, SkillTags.Water, SkillTags.Wet);
            SkillCheck lit = kit.Check(hearth, burning, 0.5f);
            Glow(kit, hearth, lit, "soot", "glow-orange", coals);
            Voice(kit, hearth, lit);
            // While the coals burn there is a sizzle, and a glow on the grass.
            GameObject cooking = kit.Node(grill, "Cooking");
            kit.Ambience(cooking, "Sizzle", WorldArt.Recorded("sizzle", true), new Vector3(0f, 0.95f, 0f), 0.4f, 1f, 8f);
            kit.Halo(cooking, "Glow", "glow-orange", new Vector3(0f, 0.04f, 0f), 3f, new Vector3(90f, 0f, 0f), 0.6f);
            Shows(kit, hearth, lit, new[] { cooking }, null);

            // The patty: nobody touches it. It cooks while the coals are lit, and that is all.
            GameObject patty = kit.Node(grill, "Patty", new Vector3(0f, 0.9f, 0f));
            var cookingSpec = Keyed(new CheckSpec { AdvanceRate = 1f / GrillRules.SecondsToCharcoal, Latch = true })
                .Need(TagGroup.AnyOf("@lit"))
                .Signal(SignalSpec.WhenComplete("@lit"));
            SkillCheck cooked = kit.Check(patty, cookingSpec, 0.3f, lit);
            GameObject raw = kit.Prop(patty, "Raw", "patty-raw", Vector3.zero);
            GameObject done = kit.Prop(patty, "Done", "patty-cooked", Vector3.zero);
            GameObject burnt = kit.Node(patty, "Burnt");
            kit.Prop(burnt, "Cinder", "patty-burnt", Vector3.zero);
            kit.Motes(burnt, "Smoke", "grey-mid", new Vector3(0f, 0.1f, 0f), true, new Vector3(8f, 0.1f, 0f), 2.5f, 0.5f, 0.25f, 16, 5f, 0.2f);

            // No sign says how it is doing: the patty does, pink, then brown, then a cinder under smoke.
            SkillToggle stages = Shows(kit, patty, cooked, null, null);
            stages.rangeMin = GrillRules.DoneFrom;
            stages.rangeMax = GrillRules.DoneUntil;
            stages.belowRange = new[] { raw };
            stages.insideRange = new[] { done };
            stages.aboveRange = new[] { burnt };
            foreach (GameObject later in new[] { done, burnt }) later.SetActive(false);
            kit.Done(stages);

            // The thermometer on the lid, and the bell that serves whatever is on the grill.
            GameObject dial = kit.Node(grill, "Thermometer", new Vector3(0f, 1.12f, 0.62f), new Vector3(-10f, 0f, 0f));
            kit.Tube(dial, "Face", "paper", Vector3.zero, new Vector3(0.12f, 0.01f, 0.12f), new Vector3(90f, 0f, 0f));
            GameObject needle = kit.Node(dial, "Needle", new Vector3(0f, 0f, -0.012f));
            kit.Box(needle, "Hand", "glow-red", new Vector3(0f, 0.04f, 0f), new Vector3(0.012f, 0.08f, 0.008f), default, false);
            var turn = kit.Udon<SkillMotion>(dial);
            turn.check = cooked;
            turn.target = needle.transform;
            turn.move = turn.size = false;
            turn.turn = true;
            turn.fromAngles = new Vector3(0f, 0f, 120f);
            turn.toAngles = new Vector3(0f, 0f, -120f);
            turn.speed = 0f;
            kit.Done(turn);

            GameObject bell = kit.Tube(grill, "Bell", "brass", new Vector3(0.5f, 0.78f, 0f), new Vector3(0.09f, 0.08f, 0.09f), default, true);
            var serve = kit.Udon<SkillButton>(bell);
            serve.checks = new[] { cooked };
            serve.completes = false;
            kit.Done(serve, "Serve it (new patty)");

            // Somewhere to eat it, something to keep the drinks in, and a hook for a spatula that is
            // in the dungeon's vault.
            kit.Prop(grill, "Picnic Table", "picnic-table", new Vector3(-2.6f, 0.02f, 0.4f), new Vector3(0f, 90f, 0f), 1f, true);
            kit.Prop(grill, "Cooler", "cooler", new Vector3(1.6f, 0.02f, -1.2f), new Vector3(0f, 30f, 0f), 1f, true);
            GameObject hook = kit.Node(grill, "Spatula Hook", new Vector3(-0.45f, 0f, 0.35f));
            kit.Box(hook, "Pole", kit.Grain("grey-dark"), new Vector3(0f, 0.7f, 0f), new Vector3(0.04f, 1.4f, 0.04f));
            kit.Box(hook, "Hook", kit.Grain("brass"), new Vector3(0.06f, 1.32f, 0f), new Vector3(0.12f, 0.03f, 0.03f));

            // The fire, heard a few steps off, and smoke above the trees: the only clue it is here.
            kit.Ambience(grill, "Fire", WorldArt.Recorded("torch-b", true), new Vector3(0f, 0.9f, 0f), 0.35f, 1f, 8f);
            kit.Motes(grill, "Smoke Column", "grey-light", new Vector3(0f, 1.2f, 0f), true, new Vector3(5f, 0.2f, 0f), 6f, 2f, 1.1f, 20, 3.4f, 0.3f);
            LanternPost(kit, grill, "Lantern", new Vector3(3.2f, 0f, 2.4f));

            // The way out to it: flat stones from the gallery's south-east corner.
            GameObject stones = kit.Node(world, "Stepping Stones");
            var from = new Vector3(24f, 0f, -21f);
            var to = new Vector3(58f, 0f, -54f);
            int count = Mathf.CeilToInt(Vector3.Distance(from, to) / 1.6f);
            for (int i = 0; i < count; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, (i + 0.5f) / count);
                float sway = (Shape.Hash((uint)i, 401u) - 0.5f) * 0.9f;
                at += new Vector3(-(to - from).normalized.z, 0f, (to - from).normalized.x) * sway;
                kit.Tube(stones, "Stone " + i, kit.Grain("lilac-1"), new Vector3(at.x, 0.03f, at.z), new Vector3(0.42f + Shape.Hash((uint)i, 402u) * 0.12f, 0.06f, 0.38f), new Vector3(0f, Shape.Hash((uint)i, 403u) * 360f, 0f));
            }
        }

        // ---- rooms for looking at light ----

        private static GameObject Room(WorldKit kit, GameObject parent, string name, float x, string wall, string floor, string title, string about)
        {
            GameObject room = kit.Node(parent, name, new Vector3(x, 0f, 0f));
            kit.Box(room, "Floor", floor, new Vector3(0f, 0.03f, 0f), new Vector3(5f, 0.06f, 5f), default, false);
            kit.Box(room, "Ceiling", wall, new Vector3(0f, 3.25f, 0f), new Vector3(5.2f, 0.1f, 5.2f), default, false);
            kit.Box(room, "Wall South", wall, new Vector3(0f, 1.6f, -2.55f), new Vector3(5.2f, 3.2f, 0.1f));
            kit.Box(room, "Wall West", wall, new Vector3(-2.55f, 1.6f, 0f), new Vector3(0.1f, 3.2f, 5f));
            kit.Box(room, "Wall East", wall, new Vector3(2.55f, 1.6f, 0f), new Vector3(0.1f, 3.2f, 5f));
            // The north wall has the door in it.
            kit.Box(room, "Wall North Left", wall, new Vector3(-1.65f, 1.6f, 2.55f), new Vector3(1.9f, 3.2f, 0.1f));
            kit.Box(room, "Wall North Right", wall, new Vector3(1.65f, 1.6f, 2.55f), new Vector3(1.9f, 3.2f, 0.1f));
            kit.Box(room, "Lintel", wall, new Vector3(0f, 2.85f, 2.55f), new Vector3(1.4f, 0.7f, 0.1f));

            // Outside, the room is a stone hut like the rest of the town: a skin a hand's width off
            // its walls and over its roof. Inside nothing changes; the skin takes no part in the bake.
            const float skin = 0.05f, off = 2.635f;
            kit.Box(room, "Stone South", "dungeon-wall", new Vector3(0f, 1.66f, -off), new Vector3(5.32f, 3.32f, skin), default, false);
            kit.Box(room, "Stone West", "dungeon-wall", new Vector3(-off, 1.66f, 0f), new Vector3(skin, 3.32f, 5.32f), default, false);
            kit.Box(room, "Stone East", "dungeon-wall", new Vector3(off, 1.66f, 0f), new Vector3(skin, 3.32f, 5.32f), default, false);
            kit.Box(room, "Stone North Left", "dungeon-wall", new Vector3(-1.68f, 1.66f, off), new Vector3(1.96f, 3.32f, skin), default, false);
            kit.Box(room, "Stone North Right", "dungeon-wall", new Vector3(1.68f, 1.66f, off), new Vector3(1.96f, 3.32f, skin), default, false);
            kit.Box(room, "Stone Lintel", "dungeon-wall", new Vector3(0f, 2.91f, off), new Vector3(1.4f, 0.82f, skin), default, false);
            kit.Box(room, "Stone Roof", "dungeon-wall", new Vector3(0f, 3.345f, 0f), new Vector3(5.32f, skin, 5.32f), default, false);
            for (int i = 0; i < 4; i++)
                kit.Box(room, "Merlon " + i, "dungeon-wall", new Vector3(-2.1f + 1.4f * i, 3.55f, 2.45f), new Vector3(0.7f, 0.4f, 0.36f), default, false);

            GameObject sign = kit.Sign(room, "Sign", new Vector3(0f, 3.75f, 2.72f), new Vector2(3.6f, 0.8f), Facing(0f, 1f), "banana");
            kit.Words(sign, "Title", title, new Vector3(0f, 0.14f, -0.03f), 0.24f, "ink");
            kit.Words(sign, "About", about, new Vector3(0f, -0.2f, -0.03f), 0.11f, "violet");

            foreach (GameObject part in new[] { "Floor", "Ceiling", "Wall South", "Wall West", "Wall East", "Wall North Left", "Wall North Right", "Lintel" }
                         .Select(child => room.transform.Find(child).gameObject))
            {
                GameObjectUtility.SetStaticEditorFlags(part, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
                part.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.Lightmaps;
            }
            return room;
        }

        private static Light Lamp(WorldKit kit, GameObject parent, string name, Vector3 position, string colour, float intensity, float range, LightmapBakeType mode)
        {
            GameObject lamp = kit.Node(parent, name, position);
            var light = kit.Get<Light>(lamp);
            light.type = LightType.Point;
            light.color = WorldArt.Colour(colour);
            light.intensity = intensity;
            light.range = range;
            light.shadows = mode == LightmapBakeType.Baked ? LightShadows.Soft : LightShadows.None;
            light.lightmapBakeType = mode;
            kit.Ball(lamp, "Bulb", colour.StartsWith("glow-") ? colour : "glow-white", Vector3.zero, Vector3.one * 0.12f);
            return light;
        }

        /// <summary>
        /// Five rooms south-west of the plaza for looking at how an avatar takes light: a room
        /// whose baked light is kept in a VRC Light Volume, a photo studio with the same lamps and
        /// only light probes, a darkroom (a volume again), a room of strong coloured realtime
        /// lights, and a hall with a mirror. The baked light is made by WorldLight.Bake, not here;
        /// until it has run the baked rooms are lit by the sky like everything else.
        /// </summary>
        private static void Rooms(WorldKit kit, GameObject world)
        {
            GameObject rooms = kit.Node(world, "Light Rooms", new Vector3(-17f, 0f, -17f));
            kit.Box(rooms, "Path", "plaza", new Vector3(8.5f, 0.02f, 6.2f), new Vector3(3f, 0.04f, 8f), new Vector3(0f, 45f, 0f), false);
            kit.Box(rooms, "Porch", "plaza", new Vector3(-2.75f, 0.02f, 3.6f), new Vector3(27.5f, 0.04f, 2f), default, false);
            LanternPost(kit, rooms, "Lantern West", new Vector3(-16.2f, 0f, 4.9f));
            LanternPost(kit, rooms, "Lantern Middle", new Vector3(-5.5f, 0f, 4.9f));
            LanternPost(kit, rooms, "Lantern East", new Vector3(5.5f, 0f, 4.9f));

            kit.Lit("chrome", Color.white).SetFloat("_Metallic", 1f);
            kit.Mat("chrome").SetFloat("_Glossiness", 0.92f);
            kit.Lit("chalk", WorldArt.Colour("paper")).SetFloat("_Glossiness", 0f);
            Volumed(kit, "volume-chalk", WorldArt.Colour("paper"));

            // 0. The volume room: the studio over again, with its baked light also kept in a light volume.
            //    Whatever reads light volumes (many avatar shaders do) is lit here part by part.
            GameObject volumed = Room(kit, rooms, "Volume Room", -13.75f, "paper", "lilac-4", "VOLUME ROOM", "the studio's baked light, kept in a VRC Light Volume");
            StudioSet(kit, volumed, "They read the room's light volume:\neach part takes the light where it is.");
            kit.Tube(volumed, "Carry Stand", "ink", new Vector3(-1.7f, 0.43f, 1.95f), new Vector3(0.06f, 0.84f, 0.06f));
            GameObject carry = kit.Ball(volumed, "Carry Ball", "volume-chalk", new Vector3(-1.7f, 1.02f, 1.95f), Vector3.one * 0.32f, true);
            kit.Pickup(carry, "Carry it: lit by the volume in here, by light probes outside");

            // 1. The studio: nothing but baked light. What an avatar shows here comes from light probes alone.
            GameObject studio = Room(kit, rooms, "Studio", -8.25f, "paper", "lilac-4", "PHOTO STUDIO", "baked light, light probes, one reflection probe: no light volume");
            StudioSet(kit, studio, "No light volume here. Light probes give\neach of them one light for the whole of it.");

            // 2. The darkroom: black walls and one red lamp, and a light volume.
            GameObject dark = Room(kit, rooms, "Darkroom", -2.75f, "soot", "soot", "DARKROOM", "almost no light: one baked red lamp, in a light volume");
            Lamp(kit, dark, "Safelight", new Vector3(0f, 2.7f, -1.5f), "glow-red", 0.5f, 4f, LightmapBakeType.Baked);
            kit.Box(dark, "Bench", "grey-dark", new Vector3(0f, 0.45f, -2f), new Vector3(3f, 0.9f, 0.7f));
            kit.Box(dark, "Tray A", "silver", new Vector3(-0.8f, 0.93f, -2f), new Vector3(0.5f, 0.05f, 0.4f), default, false);
            kit.Box(dark, "Tray B", "silver", new Vector3(0f, 0.93f, -2f), new Vector3(0.5f, 0.05f, 0.4f), default, false);
            kit.Box(dark, "Tray C", "silver", new Vector3(0.8f, 0.93f, -2f), new Vector3(0.5f, 0.05f, 0.4f), default, false);
            Probe(kit, dark, "Reflection", new Vector3(0f, 1.6f, 0f), new Vector3(5f, 3.2f, 5f));

            // 3. The colour room: three strong realtime lights, so a shader's answer to each can be told apart.
            GameObject colour = Room(kit, rooms, "Colour Room", 2.75f, "grey-dark", "grey-dark", "COLOUR ROOM", "three realtime point lights: magenta, cyan, orange");
            Lamp(kit, colour, "Magenta", new Vector3(-1.8f, 2.2f, -1.6f), "glow-magenta", 3.2f, 5f, LightmapBakeType.Realtime);
            Lamp(kit, colour, "Cyan", new Vector3(1.8f, 2.2f, -1.6f), "glow-cyan", 3.2f, 5f, LightmapBakeType.Realtime);
            Lamp(kit, colour, "Orange", new Vector3(0f, 0.5f, 1.2f), "glow-orange", 3.2f, 5f, LightmapBakeType.Realtime);
            kit.Tube(colour, "Mark", "paper", new Vector3(0f, 0.07f, -0.6f), new Vector3(0.9f, 0.02f, 0.9f));
            kit.Words(colour, "Mark Words", "stand here", new Vector3(0f, 0.1f, -0.6f), 0.1f, "ink", new Vector3(90f, 180f, 0f));

            // 4. The hall of mirrors: one mirror, off until whoever wants it switches it on for themselves.
            GameObject hall = Room(kit, rooms, "Mirror Hall", 8.25f, "ice", "lilac-4", "HALL OF MIRRORS", "a VRChat mirror; the switch is yours alone");
            // On the south wall, looking north into the room: a quad is seen from its -Z side, so it is turned round.
            GameObject mirror = Mirror(kit, hall, "Mirror", new Vector3(0f, 1.6f, -2.4f), new Vector3(0f, 180f, 0f), new Vector2(4f, 2.6f));
            kit.Box(hall, "Mirror Frame", "violet", new Vector3(0f, 1.6f, -2.46f), new Vector3(4.2f, 2.8f, 0.04f), default, false);
            GameObject button = kit.Box(hall, "Mirror Switch", "glow-magenta", new Vector3(2.2f, 1.2f, 1.5f), new Vector3(0.2f, 0.2f, 0.08f), new Vector3(0f, 90f, 0f));
            var flip = kit.Udon<LocalSwitch>(button);
            flip.targets = new[] { mirror };
            kit.Done(flip, "Mirror on / off (for you)");
            kit.Words(hall, "Switch Words", "mirror", new Vector3(2.44f, 1.45f, 1.5f), 0.08f, "ink", Facing(-1f, 0f));

            Probes(kit, world, new[]
            {
                volumed.transform.position, studio.transform.position, dark.transform.position, colour.transform.position, hall.transform.position,
            });
            Volumes(kit, world, volumed, dark);
        }

        /// <summary>
        /// A VRChat mirror, switched off: a mirror draws the world a second time for whoever has
        /// it on, so each visitor turns it on for themselves (LocalSwitch). It is seen, and
        /// reflects, from its -Z side.
        /// </summary>
        internal static GameObject Mirror(WorldKit kit, GameObject parent, string name, Vector3 position, Vector3 angles, Vector2 size)
        {
            GameObject mirror = kit.Node(parent, name, position, angles, new Vector3(size.x, size.y, 1f));
            kit.Get<MeshFilter>(mirror).sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            kit.Get<MeshRenderer>(mirror).sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Packages/com.vrchat.base/Runtime/VRCSDK/Sample Assets/Materials/MirrorReflection.mat");
            kit.Get<VRCMirrorReflection>(mirror);
            kit.Get<BoxCollider>(mirror).size = new Vector3(1f, 1f, 0.02f);
            mirror.layer = 4; // Water: the layer VRChat's mirrors sit on, which they themselves do not draw
            mirror.SetActive(false);
            return mirror;
        }

        /// <summary>
        /// What the studio and the volume room both hold, so that the one difference between them
        /// is the light volume: two baked lamps, a backdrop, a colour chart, two balls in Unity's
        /// Standard shader (which reads light probes and nothing else), and a beam and a post in a
        /// shader that reads light volumes. None of the last four is static.
        /// </summary>
        private static void StudioSet(WorldKit kit, GameObject room, string note)
        {
            Lamp(kit, room, "Key", new Vector3(-1.4f, 2.6f, 0.8f), "glow-warm", 2.2f, 7f, LightmapBakeType.Baked);
            Lamp(kit, room, "Fill", new Vector3(1.6f, 1.8f, -1.2f), "glow-cyan", 1.1f, 6f, LightmapBakeType.Baked);
            kit.Box(room, "Backdrop", "pink", new Vector3(0f, 1.3f, -2.35f), new Vector3(3f, 2.6f, 0.06f), default, false);
            kit.Ball(room, "Chrome Ball", "chrome", new Vector3(-0.8f, 1.2f, -1.2f), Vector3.one * 0.5f);
            kit.Ball(room, "Chalk Ball", "chalk", new Vector3(0.8f, 1.2f, -1.2f), Vector3.one * 0.5f);
            kit.Tube(room, "Stand A", "ink", new Vector3(-0.8f, 0.48f, -1.2f), new Vector3(0.06f, 0.9f, 0.06f));
            kit.Tube(room, "Stand B", "ink", new Vector3(0.8f, 0.48f, -1.2f), new Vector3(0.06f, 0.9f, 0.06f));
            string[] chart = { "orange", "magenta", "cyan", "banana", "violet", "leaf" };
            for (int i = 0; i < chart.Length; i++)
                kit.Box(room, "Chart " + chart[i], chart[i], new Vector3(-1f + i * 0.4f, 2.3f, -2.3f), new Vector3(0.34f, 0.34f, 0.04f), default, false);
            Probe(kit, room, "Reflection", new Vector3(0f, 1.6f, 0f), new Vector3(5f, 3.2f, 5f));

            kit.Box(room, "Beam", "volume-chalk", new Vector3(0f, 2.05f, -0.4f), new Vector3(4.6f, 0.16f, 0.16f), default, false);
            kit.Tube(room, "Post", "volume-chalk", new Vector3(1.95f, 1.3f, 1f), new Vector3(0.16f, 2.6f, 0.16f));
            GameObject sign = kit.Sign(room, "Note", new Vector3(-2.46f, 1.45f, 0.2f), new Vector2(2.3f, 1.1f), Facing(1f, 0f), "banana");
            kit.Words(sign, "Title", "BEAM AND POST", new Vector3(0f, 0.36f, -0.03f), 0.2f, "ink");
            kit.Words(sign, "About", note, new Vector3(0f, 0.06f, -0.03f), 0.11f, "violet");
            kit.Words(sign, "Balls", "The two balls are Unity's Standard shader,\nwhich reads light probes wherever it is.", new Vector3(0f, -0.3f, -0.03f), 0.09f, "ink");
        }

        private static void Probe(WorldKit kit, GameObject parent, string name, Vector3 position, Vector3 size)
        {
            GameObject holder = kit.Node(parent, name, position);
            var probe = kit.Get<ReflectionProbe>(holder);
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = size;
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.importance = 2;
        }

        // ---- the render-queue gallery ----

        /// <summary>
        /// Panes that differ only in when and how they are drawn, south-east of the plaza, standing
        /// free so that an avatar's effects can be held in front of each and behind it. Every pane
        /// says on its foot what it is.
        /// </summary>
        private static void Gallery(WorldKit kit, GameObject world)
        {
            GameObject gallery = kit.Node(world, "Gallery", new Vector3(17f, 0f, -17f));
            // It stops at the backdrop's face: run on under it, its edge lay a hair inside the stone behind.
            kit.Box(gallery, "Floor", "plaza", new Vector3(0f, 0.02f, 0f), new Vector3(20f, 0.04f, 8.7f), default, false);
            kit.Box(gallery, "Path", "plaza", new Vector3(-8.5f, 0.02f, 6.2f), new Vector3(3f, 0.04f, 8f), new Vector3(0f, -45f, 0f), false);
            GameObject title = kit.Sign(gallery, "Title", new Vector3(0f, 3.6f, 4.3f), new Vector2(8.4f, 1f), Facing(0f, 1f), "banana");
            kit.Words(title, "Words", "RENDER QUEUES", new Vector3(0f, 0.15f, -0.03f), 0.38f, "ink");
            kit.Words(title, "About", "the same pane, drawn at different times in different ways. walk round them. hold things behind them.",
                new Vector3(0f, -0.28f, -0.03f), 0.1f, "violet");
            kit.Box(gallery, "Backdrop", "night-4", new Vector3(0f, 1.6f, -4.4f), new Vector3(20f, 3.2f, 0.1f));
            // The backdrop is the test's and stays as it is; what holds it up is the town's.
            kit.Prop(gallery, "Pillar West", "pillar", new Vector3(-10.35f, 0f, -4.4f), default, 0.8f, true);
            kit.Prop(gallery, "Pillar East", "pillar", new Vector3(10.35f, 0f, -4.4f), default, 0.8f, true);
            kit.Box(gallery, "Backdrop Stone", "dungeon-wall", new Vector3(0f, 1.6f, -4.48f), new Vector3(20.2f, 3.3f, 0.05f), default, false);
            LanternPost(kit, gallery, "Lantern West", new Vector3(-10.4f, 0f, 4.2f));
            LanternPost(kit, gallery, "Lantern East", new Vector3(10.4f, 0f, 4.2f));
            kit.Prop(gallery, "Rock", "rock-a", new Vector3(11.4f, 0f, -2.2f), new Vector3(0f, 200f, 0f), 1.1f, true);
            kit.Prop(gallery, "Bush", "bush", new Vector3(-11.3f, 0f, -2.6f), new Vector3(0f, 30f, 0f), 1f);
            kit.Lit("backdrop-stripes", Color.white, "stripes", 0f, new Vector2(40f, 1f));
            kit.Box(gallery, "Backdrop Band", "backdrop-stripes", new Vector3(0f, 1.3f, -4.33f), new Vector3(20f, 0.4f, 0.04f), default, false);

            var tint = new Color(1f, 0.4f, 0f, 0.45f);
            const BlendMode one = BlendMode.One, zero = BlendMode.Zero, alpha = BlendMode.SrcAlpha, inverse = BlendMode.OneMinusSrcAlpha;
            float x = -8.4f;
            const float step = 2.1f;
            Pane(kit, gallery, "Opaque", "queue 2000 (Geometry)\nZWrite on", x, kit.Pane("pane-opaque", new Color(1f, 0.4f, 0f, 1f), null, 2000, one, zero, true, 0f, true));
            Pane(kit, gallery, "Cutout", "queue 2450 (AlphaTest)\nZWrite on, alpha test", x += step, kit.Pane("pane-cutout", new Color(1f, 0.4f, 0f, 1f), "holes", 2450, one, zero, true, 0.5f, true, new Vector2(4f, 6f)));
            Pane(kit, gallery, "Transparent", "queue 3000 (Transparent)\nZWrite off, alpha blend", x += step, kit.Pane("pane-transparent", tint, null, 3000, alpha, inverse, false, 0f, true));
            Pane(kit, gallery, "Transparent ZWrite", "queue 3000\nZWrite ON, alpha blend", x += step, kit.Pane("pane-transparent-zwrite", tint, null, 3000, alpha, inverse, true, 0f, true));
            Pane(kit, gallery, "Early", "queue 2501\nZWrite off, alpha blend", x += step, kit.Pane("pane-early", tint, null, 2501, alpha, inverse, false, 0f, true));
            Pane(kit, gallery, "Late", "queue 3500\nZWrite off, alpha blend", x += step, kit.Pane("pane-late", tint, null, 3500, alpha, inverse, false, 0f, true));
            Pane(kit, gallery, "Additive", "queue 3000\nZWrite off, One One", x += step, kit.Pane("pane-additive", new Color(0.7f, 0.25f, 0f, 1f), null, 3000, one, one, false, 0f, true));
            Pane(kit, gallery, "Overlay", "queue 4000 (Overlay)\nZWrite off, alpha blend", x += step, kit.Pane("pane-overlay", tint, null, 4000, alpha, inverse, false, 0f, true));

            // Water: a transparent plane lying down, with a pattern drifting across it.
            GameObject pool = kit.Node(gallery, "Water", new Vector3(8.6f, 0f, 2.2f));
            kit.Box(pool, "Rim North", "ink", new Vector3(0f, 0.2f, 1.05f), new Vector3(2.2f, 0.4f, 0.1f));
            kit.Box(pool, "Rim South", "ink", new Vector3(0f, 0.2f, -1.05f), new Vector3(2.2f, 0.4f, 0.1f));
            kit.Box(pool, "Rim West", "ink", new Vector3(-1.05f, 0.2f, 0f), new Vector3(0.1f, 0.4f, 2f));
            kit.Box(pool, "Rim East", "ink", new Vector3(1.05f, 0.2f, 0f), new Vector3(0.1f, 0.4f, 2f));
            kit.Box(pool, "Bed", "teal", new Vector3(0f, 0.06f, 0f), new Vector3(2f, 0.02f, 2f), default, false);
            kit.Card(pool, "Surface", kit.Pane("pane-water", new Color(0.45f, 0.96f, 1f, 0.5f), "dots", 3000, alpha, inverse, false, 0f, true, new Vector2(6f, 6f), new Vector2(0.03f, 0.02f)),
                new Vector3(0f, 0.34f, 0f), new Vector2(2f, 2f), new Vector3(90f, 0f, 0f));
            Foot(kit, pool, "Water", "queue 3000, ZWrite off\na lying plane, texture drifting", new Vector3(0f, 0.45f, -1.12f));

            // Particles: Unity's own default particle material, the thing most avatar effects are made of.
            GameObject fountain = kit.Node(gallery, "Particles", new Vector3(8.6f, 0f, -1.8f));
            kit.Tube(fountain, "Base", "ink", new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.4f, 0.8f), default, true);
            GameObject emitter = kit.Node(fountain, "Emitter", new Vector3(0f, 0.45f, 0f), new Vector3(-90f, 0f, 0f));
            var particles = kit.Get<ParticleSystem>(emitter);
            ParticleSystem.MainModule main = particles.main;
            main.startLifetime = 2.2f;
            main.startSpeed = 1.6f;
            main.startSize = 0.25f;
            main.startColor = WorldArt.Colour("glow-magenta");
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 20f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.1f;
            kit.Get<ParticleSystemRenderer>(emitter).sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            Foot(kit, fountain, "Particles", "Unity's Default-Particle\nqueue 3000, alpha blend", new Vector3(0f, 0.5f, -0.5f));
        }

        private static void Pane(WorldKit kit, GameObject gallery, string name, string about, float x, Material material)
        {
            GameObject pane = kit.Node(gallery, "Pane " + name, new Vector3(x, 0f, 0f));
            kit.Box(pane, "Foot", kit.Grain("ink"), new Vector3(0f, 0.15f, 0f), new Vector3(1.5f, 0.3f, 0.4f));
            kit.Tube(pane, "Post Left", "ink", new Vector3(-0.72f, 1.3f, 0f), new Vector3(0.05f, 2f, 0.05f));
            kit.Tube(pane, "Post Right", "ink", new Vector3(0.72f, 1.3f, 0f), new Vector3(0.05f, 2f, 0.05f));
            kit.Card(pane, "Glass", material, new Vector3(0f, 1.35f, 0f), new Vector2(1.4f, 1.9f));
            Foot(kit, pane, name, about, new Vector3(0f, 0.16f, -0.21f));
            Foot(kit, pane, name + " Back", about, new Vector3(0f, 0.16f, 0.21f), true);
        }

        private static void Foot(WorldKit kit, GameObject parent, string name, string about, Vector3 position, bool back = false)
        {
            GameObject words = kit.Node(parent, "Label " + name, position, back ? new Vector3(0f, 180f, 0f) : default);
            kit.Words(words, "Name", name.Replace(" Back", "").ToUpperInvariant(), new Vector3(0f, 0.07f, 0f), 0.085f, "banana");
            kit.Words(words, "About", about, new Vector3(0f, -0.055f, 0f), 0.05f, "ice");
        }
    }
}

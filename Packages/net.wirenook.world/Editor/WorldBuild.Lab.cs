using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;
using Wirenook.ShapeCollector.World.Editor;
using Wirenook.SkillChecks.Editor;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>The nineteen traits VRChat has words for, in the order of the lamp board.</summary>
        public static readonly string[] Traits =
        {
            SkillTags.Fire, SkillTags.Hot, SkillTags.Cold, SkillTags.Freezer, SkillTags.Water, SkillTags.Wet, SkillTags.Wind,
            SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.DamageSharp, SkillTags.Weapon, SkillTags.Projectile, SkillTags.Shield,
            SkillTags.Ammunition, SkillTags.Consumable, SkillTags.ConsumableFood, SkillTags.ConsumableDrink, SkillTags.Brush, SkillTags.Dye,
        };

        /// <summary>What a master key does to every check in the world that takes one: completes it, or resets it if it is complete.</summary>
        private static CheckSpec Keyed(CheckSpec spec)
        {
            spec.CompleteTags = Tags(SkillTags.GameMaster);
            spec.ResetTags = Tags(SkillTags.GameMaster);
            return spec;
        }

        /// <summary>
        /// The contact lab, east of the plaza: along its north side a thing that emits each of the
        /// standard traits; along its south side things that feel them (a board with a lamp per
        /// tag, a dummy, targets); and by its gate the kiosk and the rack of tools.
        /// </summary>
        private static void Lab(WorldKit kit, GameObject world)
        {
            GameObject lab = kit.Node(world, "Contact Lab", new Vector3(19f, 0f, 0f));
            kit.Lit("lab-floor", Color.white, "grid", 0f, new Vector2(18f, 14f));
            kit.Box(lab, "Floor", "lab-floor", new Vector3(0f, 0.02f, 0f), new Vector3(18f, 0.04f, 14f), default, false);
            GameObject title = kit.Sign(lab, "Title", new Vector3(-8.2f, 3.1f, 0f), new Vector2(4.6f, 0.9f), Facing(-1f, 0f), "cyan");
            kit.Words(title, "Words", "CONTACT LAB", new Vector3(0f, 0f, -0.03f), 0.5f, "ink");
            // The grid is the lab's own and stays. What it stands in is the town's: a paved rim,
            // two pillars for a gate, a lantern at each corner.
            kit.Box(lab, "Floor Rim", "plaza", new Vector3(0f, 0.008f, 0f), new Vector3(19.4f, 0.016f, 15.4f), default, false);
            kit.Prop(lab, "Gate Left", "pillar", new Vector3(-8.2f, 0f, -2.75f), default, 0.76f, true);
            kit.Prop(lab, "Gate Right", "pillar", new Vector3(-8.2f, 0f, 2.75f), default, 0.76f, true);
            for (int corner = 0; corner < 4; corner++)
                LanternPost(kit, lab, "Lantern " + corner, new Vector3(corner < 2 ? -9.35f : 9.35f, 0f, corner % 2 == 0 ? -7.35f : 7.35f));

            Emitters(kit, lab);
            Board(kit, lab);
            Range(kit, lab);
            Kiosk(kit, lab);
            Course(kit, lab);
            ToolRack(kit, world);
        }

        /// <summary>
        /// The shape course: a pyramid, a cube and a ball to be taken in that order by walking
        /// into them, and a gate that opens when the ball is taken. The game is built by
        /// ShapeCourse in net.wirenook.contacts, out of skill checks; what is here is where it
        /// stands and what it looks like. (An avatar lays the same game out in any world with the
        /// shape collector of net.wirenook.party-tricks.)
        /// </summary>
        private static void Course(WorldKit kit, GameObject lab)
        {
            GameObject course = kit.Node(lab, "Shape Course", new Vector3(5f, 0f, 10.5f));
            kit.Box(course, "Floor", "plaza", new Vector3(0f, 0.02f, 0f), new Vector3(11.5f, 0.04f, 3.2f), default, false);
            LanternPost(kit, course, "Lantern", new Vector3(-5.4f, 0f, -1.9f));
            kit.Prop(course, "Rock", "rock-c", new Vector3(5.9f, 0f, 2.1f), new Vector3(0f, 50f, 0f), 0.9f, true);
            kit.Prop(course, "Bush", "bush", new Vector3(-6.3f, 0f, 2f), new Vector3(0f, 120f, 0f), 0.9f);
            GameObject sign = kit.Sign(course, "Sign", new Vector3(-4.3f, 2.3f, 1.5f), new Vector2(2.8f, 0.9f), default, "sky");
            kit.Words(sign, "Title", "SHAPE COURSE", new Vector3(0f, 0.2f, -0.03f), 0.24f, "ink");
            kit.Words(sign, "About", "walk into them in order.\nthe next one is the one you can see.", new Vector3(0f, -0.18f, -0.03f), 0.085f, "ink");

            GameObject gate = kit.Node(course, "Gate", new Vector3(4.8f, 0f, 0f));
            kit.Tube(gate, "Post Left", "ink", new Vector3(0f, 1.1f, -1.3f), new Vector3(0.14f, 2.2f, 0.14f));
            kit.Tube(gate, "Post Right", "ink", new Vector3(0f, 1.1f, 1.3f), new Vector3(0.14f, 2.2f, 0.14f));
            GameObject bars = kit.Box(gate, "Bars", "hazard", new Vector3(0f, 1.1f, 0f), new Vector3(0.08f, 1.6f, 2.5f));
            GameObject again = kit.Box(course, "Start Over", "glow-red", new Vector3(-4.3f, 1.2f, 1.45f), new Vector3(0.3f, 0.3f, 0.08f));

            var options = new ShapeCourseOptions
            {
                Gate = new[] { bars },
                GateHolder = gate,
                StartOver = again,
                MasterTags = Tags(SkillTags.GameMaster),
                // The package makes its objects through the kit, so that they are this run's like any other.
                Node = (parent, name) => kit.Node(parent, name),
                Feedback = (feeler, taken) => Voice(kit, feeler, taken, false),
            };
            options.Shapes.Add(new ShapeCourseShape("Pyramid", new Vector3(-2.5f, 0f, 0f),
                shown => kit.Facet(shown, "Solid", "signal-blue", Vector3.zero, new Vector3(0.6f, 0.8f, 0.6f))));
            options.Shapes.Add(new ShapeCourseShape("Cube", new Vector3(0f, 0f, 0f),
                shown => kit.Box(shown, "Solid", "signal-blue", Vector3.zero, Vector3.one * 0.5f, new Vector3(0f, 30f, 0f), false)));
            options.Shapes.Add(new ShapeCourseShape("Ball", new Vector3(2.5f, 0f, 0f),
                shown => kit.Ball(shown, "Solid", "signal-blue", Vector3.zero, Vector3.one * 0.6f)));

            ShapeCourseResult built = ShapeCourse.Build(course, options);
            foreach (Component component in built.Components) kit.Keep(component);
            foreach (GameObject spot in built.Spots)
                kit.Tube(spot, "Mark", "blue", new Vector3(0f, 0.05f, 0f), new Vector3(0.9f, 0.02f, 0.9f));
        }

        // ---- things that emit ----

        private static GameObject Station(WorldKit kit, GameObject parent, string name, float x, string[] tags, float radius = 0.4f)
        {
            GameObject station = kit.Node(parent, name, new Vector3(x, 0f, 0f));
            kit.Box(station, "Plinth Shadow", "violet", new Vector3(0.06f, 0.36f, 0.06f), new Vector3(1f, 0.72f, 1f), default, false);
            kit.Box(station, "Plinth", kit.Grain("night-4"), new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.8f, 1f));
            GameObject sign = kit.Sign(station, "Sign", new Vector3(0f, 0.42f, -0.53f), new Vector2(0.86f, 0.5f));
            kit.Words(sign, "Name", name.ToUpperInvariant(), new Vector3(0f, 0.12f, -0.03f), 0.11f, "ink");
            kit.Words(sign, "Tags", string.Join("\n", tags), new Vector3(0f, -0.09f, -0.03f), 0.065f, "violet");

            GameObject emitter = kit.Node(station, "Emitter", new Vector3(0f, 1.15f, 0f));
            kit.Sender(emitter, radius, tags);
            return station;
        }

        private static void Emitters(WorldKit kit, GameObject lab)
        {
            GameObject row = kit.Node(lab, "Emitters", new Vector3(0f, 0f, 5.6f));
            float x = -7.6f;
            const float step = 1.5f;

            // The campfire is a check in its own right: fire lights it, cold and water put it out,
            // and only while it burns does it emit. It starts lit.
            GameObject fire = Station(kit, row, "Campfire", x, Tags(SkillTags.Fire, SkillTags.Hot));
            kit.Box(fire, "Log A", "wood-dark", new Vector3(0f, 0.88f, 0f), new Vector3(0.7f, 0.14f, 0.14f), new Vector3(0f, 35f, 0f), false);
            kit.Box(fire, "Log B", "wood", new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.14f, 0.14f), new Vector3(0f, -35f, 8f), false);
            GameObject flames = kit.Node(fire, "Flames", new Vector3(0f, 1.05f, 0f));
            kit.Facet(flames, "Outer", "glow-orange", new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.7f, 0.42f));
            kit.Facet(flames, "Inner", "glow-warm", new Vector3(0f, 0.04f, 0f), new Vector3(0.24f, 0.42f, 0.24f), new Vector3(0f, 40f, 0f));
            GameObject hearth = kit.Node(fire, "Hearth", new Vector3(0f, 1.05f, 0f));
            var burning = new CheckSpec { AdvanceRate = 0.5f, CancelRate = 0.6f, IdleRate = -0.15f, CompleteRate = 0f, StartProgress = 1f }
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            burning.CancelTags = Tags(SkillTags.Cold, SkillTags.Freezer, SkillTags.Water, SkillTags.Wet);
            SkillCheck lit = kit.Check(hearth, burning, 0.45f);
            Shows(kit, hearth, lit, new[] { flames, fire.transform.Find("Emitter").gameObject }, null, true);
            Bar(kit, fire, "Bar", lit, new Vector3(0f, 0.74f, -0.53f), 0.8f);
            Voice(kit, hearth, lit);
            x += step;

            GameObject ice = Station(kit, row, "Ice", x, Tags(SkillTags.Cold, SkillTags.Freezer));
            kit.Lit("ice-block", new Color(0.84f, 0.98f, 1f, 1f), null, 0.25f);
            kit.Facet(ice, "Block", "ice-block", new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.7f, 0.6f), new Vector3(10f, 30f, 0f));
            x += step;

            GameObject tap = Station(kit, row, "Tap", x, Tags(SkillTags.Water, SkillTags.Wet));
            kit.Tube(tap, "Pipe", "silver", new Vector3(0f, 1.25f, 0.3f), new Vector3(0.08f, 0.9f, 0.08f));
            kit.Tube(tap, "Spout", "silver", new Vector3(0f, 1.68f, 0.15f), new Vector3(0.08f, 0.36f, 0.08f), new Vector3(90f, 0f, 0f));
            kit.Tube(tap, "Stream", "glow-cyan", new Vector3(0f, 1.25f, 0f), new Vector3(0.05f, 0.8f, 0.05f));
            kit.Tube(tap, "Basin", "teal", new Vector3(0f, 0.84f, 0f), new Vector3(0.7f, 0.08f, 0.7f));
            x += step;

            GameObject fan = Station(kit, row, "Fan", x, Tags(SkillTags.Wind), 0.5f);
            kit.Tube(fan, "Stand", "grey-mid", new Vector3(0f, 1f, 0.2f), new Vector3(0.07f, 0.4f, 0.07f));
            GameObject hubNode = kit.Node(fan, "Blades", new Vector3(0f, 1.3f, 0.2f), new Vector3(90f, 0f, 0f));
            kit.Box(hubNode, "Blade A", "lavender", Vector3.zero, new Vector3(0.7f, 0.02f, 0.12f), default, false);
            kit.Box(hubNode, "Blade B", "lavender", Vector3.zero, new Vector3(0.12f, 0.02f, 0.7f), default, false);
            var spin = kit.Udon<Patrol>(hubNode);
            spin.from = spin.to = hubNode.transform.localPosition;
            spin.period = 0f;
            spin.spin = 400f;
            kit.Done(spin);
            x += step;

            GameObject crate = Station(kit, row, "Ammunition", x, Tags(SkillTags.Ammunition));
            kit.Lit("hazard", Color.white, "stripes", 0f, new Vector2(4f, 4f));
            kit.Box(crate, "Crate", "wood", new Vector3(0f, 1.05f, 0f), new Vector3(0.7f, 0.5f, 0.5f), default, false);
            kit.Box(crate, "Band", "hazard", new Vector3(0f, 1.05f, 0f), new Vector3(0.72f, 0.14f, 0.52f), default, false);
            kit.Words(crate, "Stencil", "AMMO", new Vector3(0f, 1.2f, -0.26f), 0.1f, "ink");
            x += step;

            GameObject snack = Station(kit, row, "Snacks", x, Tags(SkillTags.Consumable, SkillTags.ConsumableFood), 0.3f);
            kit.Tube(snack, "Bowl", "pink", new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 0.16f, 0.5f));
            kit.Facet(snack, "Carrot A", "orange", new Vector3(-0.08f, 1.02f, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0f, 0f, 30f));
            kit.Facet(snack, "Carrot B", "orange", new Vector3(0.1f, 1.02f, 0.04f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(20f, 0f, -35f));
            kit.Facet(snack, "Leaf", "leaf", new Vector3(-0.17f, 1.15f, 0f), new Vector3(0.1f, 0.14f, 0.04f), new Vector3(0f, 0f, 30f));
            x += step;

            GameObject drink = Station(kit, row, "Drink", x, Tags(SkillTags.Consumable, SkillTags.ConsumableDrink), 0.3f);
            kit.Tube(drink, "Cup", "cyan", new Vector3(0f, 0.98f, 0f), new Vector3(0.22f, 0.36f, 0.22f));
            kit.Tube(drink, "Straw", "magenta", new Vector3(0.04f, 1.2f, 0f), new Vector3(0.025f, 0.4f, 0.025f), new Vector3(0f, 0f, -12f));
            x += step;

            GameObject brush = Station(kit, row, "Brush", x, Tags(SkillTags.Brush), 0.3f);
            kit.Tube(brush, "Handle", "wood", new Vector3(0f, 1.05f, 0f), new Vector3(0.06f, 0.5f, 0.06f), new Vector3(0f, 0f, 70f));
            kit.Box(brush, "Bristles", "banana", new Vector3(0.3f, 1.14f, 0f), new Vector3(0.16f, 0.16f, 0.1f), new Vector3(0f, 0f, -20f), false);
            x += step;

            GameObject dye = Station(kit, row, "Paint", x, Tags(SkillTags.Dye), 0.3f);
            kit.Tube(dye, "Pot", "silver", new Vector3(0f, 0.97f, 0f), new Vector3(0.36f, 0.34f, 0.36f));
            kit.Tube(dye, "Paint", "glow-magenta", new Vector3(0f, 1.14f, 0f), new Vector3(0.32f, 0.02f, 0.32f));
            x += step;

            GameObject mallet = Station(kit, row, "Mallet", x, Tags(SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.Weapon), 0.3f);
            kit.Tube(mallet, "Handle", "wood", new Vector3(0f, 1.05f, 0f), new Vector3(0.05f, 0.5f, 0.05f));
            kit.Tube(mallet, "Head", "orange", new Vector3(0f, 1.32f, 0f), new Vector3(0.22f, 0.36f, 0.22f), new Vector3(0f, 0f, 90f));
            x += step;

            GameObject spike = Station(kit, row, "Spike", x, Tags(SkillTags.Damage, SkillTags.DamageSharp, SkillTags.Weapon), 0.3f);
            kit.Facet(spike, "Point", "silver", new Vector3(0f, 1.2f, 0f), new Vector3(0.16f, 0.8f, 0.16f));
            kit.Tube(spike, "Base", "grey-dark", new Vector3(0f, 0.84f, 0f), new Vector3(0.4f, 0.08f, 0.4f));
        }

        // ---- things that feel ----

        /// <summary>The board: a lamp for every trait, lit while that tag touches the plate in front of it.</summary>
        private static void Board(WorldKit kit, GameObject lab)
        {
            GameObject board = kit.Sign(lab, "Board", new Vector3(-3.2f, 1.7f, -6.2f), new Vector2(4.4f, 2.7f), Facing(0f, 1f), "night-4");
            kit.Words(board, "Title", "WHAT TOUCHES THE PLATE", new Vector3(0f, 1.1f, -0.03f), 0.17f, "cyan");

            var lamps = new GameObject[Traits.Length];
            for (int i = 0; i < Traits.Length; i++)
            {
                int column = i / 7, line = i % 7;
                var at = new Vector3(-1.95f + column * 1.45f, 0.75f - line * 0.28f, -0.04f);
                kit.Ball(board, "Socket " + Traits[i], "grey-dark", at, Vector3.one * 0.13f);
                lamps[i] = kit.Ball(board, "Lamp " + Traits[i], column == 0 ? "glow-orange" : column == 1 ? "glow-magenta" : "glow-green", at + new Vector3(0f, 0f, -0.02f), Vector3.one * 0.15f);
                kit.Words(board, "Word " + Traits[i], Traits[i], at + new Vector3(0.13f, 0f, 0f), 0.105f, "ice", default, TextAnchor.MiddleLeft);
                lamps[i].SetActive(false);
            }

            // A receiver carries at most sixteen tags, so the plate is two receivers in one place.
            GameObject plate = kit.Node(board, "Plate", new Vector3(0f, -0.6f, -1f));
            kit.Tube(plate, "Post", "ink", new Vector3(0f, -0.56f, 0f), new Vector3(0.12f, 1.1f, 0.12f), default, true);
            kit.Tube(plate, "Disc", "glow-cyan", Vector3.zero, new Vector3(0.7f, 0.04f, 0.7f));
            kit.Words(plate, "Hint", "hold something over the plate", new Vector3(0f, -0.2f, -0.08f), 0.06f, "ice");
            for (int half = 0; half < 2; half++)
            {
                string[] tags = half == 0 ? Traits.Take(10).ToArray() : Traits.Skip(10).ToArray();
                GameObject feeler = kit.Node(plate, half == 0 ? "Feeler A" : "Feeler B");
                kit.Receiver(feeler, 0.5f, tags);
                var shown = kit.Udon<TagLamps>(feeler);
                shown.tags = tags;
                shown.lamps = half == 0 ? lamps.Take(10).ToArray() : lamps.Skip(10).ToArray();
                kit.Done(shown);
            }
        }

        /// <summary>A thing that falls over when hit and stands up again by itself: a check that completes at a touch and resets after two seconds.</summary>
        private static SkillCheck Tippable(WorldKit kit, GameObject pivot, float radius, Vector3 centre)
        {
            GameObject feeler = kit.Node(pivot, "Feeler", centre);
            var hit = new CheckSpec { AdvanceRate = 50f, Latch = true, ResetAfter = 2f }
                .Need(TagGroup.AnyOf(SkillTags.Projectile, SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.DamageSharp, SkillTags.Weapon));
            SkillCheck check = kit.Check(feeler, hit, radius);
            var motion = kit.Udon<SkillMotion>(pivot);
            motion.check = check;
            motion.target = pivot.transform;
            motion.move = motion.size = false;
            motion.turn = true;
            motion.fromAngles = pivot.transform.localEulerAngles;
            motion.toAngles = pivot.transform.localEulerAngles + new Vector3(80f, 0f, 0f);
            motion.speed = 6f;
            kit.Done(motion);

            GameObject voice = kit.Node(pivot, "Voice");
            var source = kit.Get<AudioSource>(voice);
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.maxDistance = 12f;
            source.rolloffMode = AudioRolloffMode.Linear;
            kit.Heard(source);
            var sound = kit.Udon<SkillSound>(voice);
            sound.check = check;
            sound.loop = null;
            sound.oneShot = source;
            sound.completeClip = WorldArt.Clip("knock");
            sound.incompleteClip = null;
            kit.Done(sound);
            return check;
        }

        /// <summary>The dummy and the targets: what a projectile, a mallet or a spike is tried on.</summary>
        private static void Range(WorldKit kit, GameObject lab)
        {
            GameObject range = kit.Node(lab, "Range", new Vector3(4.2f, 0f, -5.8f), Facing(0f, 1f));
            GameObject sign = kit.Sign(range, "Sign", new Vector3(0f, 2.9f, 0.5f), new Vector2(3.4f, 0.5f), default, "orange");
            kit.Words(sign, "Words", "HIT THESE. THEY GET UP AGAIN.", new Vector3(0f, 0f, -0.03f), 0.17f, "ink");

            GameObject dummy = kit.Node(range, "Dummy", new Vector3(-3.2f, 0f, 0f));
            kit.Tube(dummy, "Foot", "ink", new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.1f, 0.7f));
            GameObject body = kit.Node(dummy, "Body", new Vector3(0f, 0.1f, 0f));
            kit.Tube(body, "Post", "wood", new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f));
            kit.Facet(body, "Torso", "cream", new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.7f, 0.4f));
            kit.Facet(body, "Head", "cream", new Vector3(0f, 1.72f, 0f), new Vector3(0.4f, 0.42f, 0.4f));
            kit.Facet(body, "Ear Left", "cream", new Vector3(-0.12f, 2.1f, 0f), new Vector3(0.12f, 0.5f, 0.1f), new Vector3(0f, 0f, 14f));
            kit.Facet(body, "Ear Right", "cream", new Vector3(0.12f, 2.1f, 0f), new Vector3(0.12f, 0.5f, 0.1f), new Vector3(0f, 0f, -14f));
            Tippable(kit, body, 0.55f, new Vector3(0f, 1.3f, 0f));

            GameObject fixedTarget = kit.Node(range, "Target", new Vector3(-0.8f, 0f, 0f));
            kit.Tube(fixedTarget, "Foot", "ink", new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.1f, 0.6f));
            GameObject face = kit.Node(fixedTarget, "Face", new Vector3(0f, 0.1f, 0f));
            kit.Tube(face, "Post", "ink", new Vector3(0f, 0.6f, 0.03f), new Vector3(0.07f, 1.2f, 0.07f));
            kit.Card(face, "Rings", kit.Picture("target"), new Vector3(0f, 1.55f, 0f), new Vector2(0.9f, 0.9f));
            Tippable(kit, face, 0.45f, new Vector3(0f, 1.55f, 0f));

            // The carrot rides a rail, in the same place for everyone at any moment.
            GameObject rail = kit.Node(range, "Rail", new Vector3(2.2f, 0f, 0f));
            kit.Box(rail, "Track", "ink", new Vector3(0f, 0.06f, 0f), new Vector3(3.2f, 0.12f, 0.2f), default, false);
            GameObject cart = kit.Node(rail, "Cart", new Vector3(-1.3f, 0.12f, 0f));
            var patrol = kit.Udon<Patrol>(cart);
            patrol.from = new Vector3(-1.3f, 0.12f, 0f);
            patrol.to = new Vector3(1.3f, 0.12f, 0f);
            patrol.period = 5f;
            patrol.spin = 0f;
            kit.Done(patrol);
            GameObject carrot = kit.Node(cart, "Carrot");
            kit.Tube(carrot, "Stick", "ink", new Vector3(0f, 0.45f, 0f), new Vector3(0.06f, 0.9f, 0.06f));
            kit.Facet(carrot, "Root", "orange", new Vector3(0f, 1.25f, 0f), new Vector3(0.3f, 0.75f, 0.3f));
            kit.Facet(carrot, "Leaf", "leaf", new Vector3(0f, 1.72f, 0f), new Vector3(0.28f, 0.26f, 0.08f));
            Tippable(kit, carrot, 0.4f, new Vector3(0f, 1.25f, 0f));
        }

        // ---- choosing what to carry ----

        /// <summary>What the kiosk offers: one element and one trade, two tags in all.</summary>
        public static LoadoutSpec Loadout()
        {
            return new LoadoutSpec { Most = 2 }
                .Offer("Element", 1, SkillTags.Fire, SkillTags.Cold, SkillTags.Water, SkillTags.Wind)
                .Offer("Trade", 1, SkillTags.Technician);
        }

        private static void Kiosk(WorldKit kit, GameObject lab)
        {
            LoadoutSpec offer = Loadout();
            string[] colours = { "glow-orange", "glow-cyan", "signal-blue", "glow-lavender", "glow-green" };

            // One badge per player: VRChat copies everything under a VRC Player Object for each
            // person in the instance and hands them the copy.
            GameObject badges = kit.Node(lab, "Loadout Badges", new Vector3(-6.6f, 0f, -3.6f));
            kit.Get<VRCPlayerObject>(badges);
            GameObject badgeObject = kit.Node(badges, "Badge", new Vector3(0f, -3f, 0f));
            var badge = kit.Udon<SkillLoadoutBadge>(badgeObject);
            badge.sender = kit.Sender(badgeObject, 0.12f, offer.Tags[0]);
            badge.sender.enabled = false;
            badge.marks = new GameObject[offer.Tags.Count];
            for (int i = 0; i < offer.Tags.Count; i++)
            {
                float angle = i * Mathf.PI * 2f / offer.Tags.Count;
                badge.marks[i] = kit.Ball(badgeObject, "Mark " + offer.Tags[i], colours[i], new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.09f, Vector3.one * 0.05f);
                badge.marks[i].SetActive(false);
            }
            badge.follows = 0;
            badge.replaces = true;
            SkillCheckBuilder.Loadout(badge, offer);

            GameObject kiosk = kit.Node(lab, "Kiosk", new Vector3(-6.6f, 0f, -3.6f), Facing(-1f, 1f));
            kit.Box(kiosk, "Shadow", "violet", new Vector3(0.08f, 0.6f, 0.1f), new Vector3(2.2f, 1.2f, 0.5f), default, false);
            kit.Box(kiosk, "Body", kit.Grain("ink"), new Vector3(0f, 0.65f, 0f), new Vector3(2.2f, 1.3f, 0.5f));
            GameObject sign = kit.Sign(kiosk, "Sign", new Vector3(0f, 1.95f, 0f), new Vector2(2.2f, 1f), default, "banana");
            kit.Words(sign, "Title", "CARRY A TAG", new Vector3(0f, 0.28f, -0.03f), 0.2f, "ink");
            kit.Words(sign, "Rules", "One element and one trade.\nIt rides on your right hand, for everyone.\nAn avatar with its own contacts needs none of this.",
                new Vector3(0f, -0.15f, -0.03f), 0.075f, "violet");

            var brain = kit.Udon<SkillLoadoutKiosk>(kiosk);
            brain.badge = badge;
            brain.lamps = new GameObject[offer.Tags.Count];
            for (int i = 0; i <= offer.Tags.Count; i++)
            {
                bool clear = i == offer.Tags.Count;
                float x = -0.85f + i * 0.34f;
                string label = clear ? "none" : offer.Tags[i];
                GameObject button = kit.Box(kiosk, "Button " + label, clear ? "grey-mid" : "lilac-4", new Vector3(x, 1.12f, -0.27f), new Vector3(0.28f, 0.28f, 0.06f));
                var press = kit.Udon<SkillLoadoutButton>(button);
                press.kiosk = brain;
                press.index = clear ? -1 : i;
                kit.Done(press, clear ? "Put everything down" : "Carry " + label);
                kit.Words(kiosk, "Word " + label, label, new Vector3(x, 0.9f, -0.26f), 0.06f, "ice");
                if (clear) continue;
                brain.lamps[i] = kit.Ball(kiosk, "Lamp " + label, colours[i], new Vector3(x, 1.12f, -0.31f), Vector3.one * 0.14f);
                brain.lamps[i].SetActive(false);
            }
            kit.Done(brain);
        }

        // ---- tools ----

        private static GameObject Tool(WorldKit kit, GameObject rack, string name, float x, string text, float reach, params string[] tags)
        {
            GameObject tool = kit.Node(rack, name, new Vector3(x, 1.25f, 0f));
            var grip = kit.Get<BoxCollider>(tool);
            grip.center = new Vector3(0f, 0f, 0f);
            grip.size = new Vector3(0.12f, 0.45f, 0.12f);
            kit.Pickup(tool, text);
            GameObject tip = kit.Node(tool, "Tip", new Vector3(0f, reach, 0f));
            kit.Sender(tip, 0.12f, tags);
            kit.Words(rack, "Word " + name, name, new Vector3(x, 0.78f, -0.13f), 0.07f, "ice");
            return tool;
        }

        /// <summary>The rack of things to carry into the dungeon, on the way to its door. Nothing says what they are for.</summary>
        private static void ToolRack(WorldKit kit, GameObject world)
        {
            GameObject rack = kit.Node(world, "Tool Rack", new Vector3(5.2f, 0f, 9.6f), Facing(-1f, -1f));
            kit.Box(rack, "Shadow", "violet", new Vector3(0.08f, 0.4f, 0.1f), new Vector3(3f, 0.8f, 0.5f), default, false);
            kit.Box(rack, "Bench", kit.Grain("wood-dark"), new Vector3(0f, 0.45f, 0f), new Vector3(3f, 0.9f, 0.5f));
            kit.Box(rack, "Top", "wood", new Vector3(0f, 0.93f, 0f), new Vector3(3.1f, 0.06f, 0.6f), default, false);
            GameObject sign = kit.Sign(rack, "Sign", new Vector3(0f, 2.2f, 0.2f), new Vector2(2.2f, 0.45f), default, "pink");
            kit.Words(sign, "Words", "BORROW A TOOL", new Vector3(0f, 0f, -0.03f), 0.2f, "ink");

            GameObject torch = Tool(kit, rack, "Torch", -1.25f, "Torch", 0.3f, SkillTags.Fire, SkillTags.Hot);
            kit.Tube(torch, "Handle", "wood", new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.45f, 0.05f));
            kit.Facet(torch, "Flame", "glow-orange", new Vector3(0f, 0.32f, 0f), new Vector3(0.14f, 0.24f, 0.14f));

            GameObject lolly = Tool(kit, rack, "Ice", -0.75f, "Ice lolly", 0.28f, SkillTags.Cold, SkillTags.Freezer);
            kit.Tube(lolly, "Stick", "cream", new Vector3(0f, -0.08f, 0f), new Vector3(0.03f, 0.3f, 0.03f));
            kit.Box(lolly, "Lolly", "ice-block", new Vector3(0f, 0.22f, 0f), new Vector3(0.14f, 0.3f, 0.07f), default, false);

            GameObject can = Tool(kit, rack, "Water", -0.25f, "Watering can", 0.28f, SkillTags.Water, SkillTags.Wet);
            kit.Tube(can, "Can", "teal", new Vector3(0f, 0f, 0f), new Vector3(0.18f, 0.24f, 0.18f));
            kit.Tube(can, "Spout", "teal", new Vector3(0f, 0.2f, 0f), new Vector3(0.04f, 0.26f, 0.04f));
            kit.Tube(can, "Rose", "silver", new Vector3(0f, 0.33f, 0f), new Vector3(0.1f, 0.03f, 0.1f));

            GameObject handFan = Tool(kit, rack, "Fan", 0.25f, "Paper fan", 0.3f, SkillTags.Wind);
            kit.Tube(handFan, "Handle", "wood", new Vector3(0f, -0.1f, 0f), new Vector3(0.03f, 0.22f, 0.03f));
            kit.Box(handFan, "Leaf", "pink", new Vector3(0f, 0.2f, 0f), new Vector3(0.34f, 0.34f, 0.015f), new Vector3(0f, 0f, 45f), false);

            GameObject wrench = Tool(kit, rack, "Wrench", 0.75f, "Wrench", 0.26f, SkillTags.Technician);
            kit.Box(wrench, "Shaft", "silver", new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.42f, 0.02f), default, false);
            kit.Box(wrench, "Jaw", "silver", new Vector3(0f, 0.25f, 0f), new Vector3(0.14f, 0.1f, 0.02f), default, false);

            // A wooden mallet: a tool, and blunt. The dungeon has a wall for it.
            GameObject mallet = Tool(kit, rack, "Mallet", 1.25f, "Mallet", 0.26f, SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.Weapon);
            kit.Tube(mallet, "Handle", "wood", new Vector3(0f, -0.02f, 0f), new Vector3(0.04f, 0.44f, 0.04f));
            kit.Box(mallet, "Head", "wood-dark", new Vector3(0f, 0.24f, 0f), new Vector3(0.24f, 0.13f, 0.13f), default, false);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>The names of the dungeon's checks, in the order DUNGEON.md solves them. Tests find them by these.</summary>
        public static readonly string[] DungeonChecks =
        {
            "Planks", "Thaw", "Heat", "Temper", "Steady", "Inner Door", "Brazier West", "Brazier East", "Twin", "Repair", "Gather", "Vault Door",
            "Sprout", "Dust", "Lantern Small", "Lantern Middle", "Lantern Large", "Hoard Door", "Cracked Wall",
        };

        /// <summary>
        /// The dungeon, north of the plaza. Its door is boarded up and nothing says why that is not
        /// the end of it. Inside, a room of three puzzles one person can each do alone, then a
        /// hall of three that need more than one, then the vault. Off the first room are two wings
        /// nobody has to enter, a garden and a hall of lanterns; whoever does both finds that the
        /// vault had another door. Every puzzle is a skill check or a few of them, and each shows a
        /// different thing a check can do; docs/DUNGEON.md has the solution.
        ///
        /// It is built of stone: brick walls and flagged floors in pixel textures laid by the
        /// Stone shader, and low-poly props (WorldProps) for everything that stands about.
        /// </summary>
        private static void Dungeon(WorldKit kit, GameObject world)
        {
            GameObject dungeon = kit.Node(world, "Dungeon", new Vector3(0f, 0f, 13f));
            var checks = new List<SkillCheck>();
            kit.Stone("dungeon-wall", "bricks", 0.5f);
            kit.Stone("dungeon-floor", "flags", 0.5f);
            kit.Lit("board-wood", Color.white, "planks", 0f, new Vector2(2f, 1f));

            // ---- the front, and the planks across the door ----
            Wall(kit, dungeon, "Front West", -5.1f, 0f, 7.8f, 0.4f);
            Wall(kit, dungeon, "Front East", 5.1f, 0f, 7.8f, 0.4f);
            kit.Box(dungeon, "Front Lintel", "dungeon-wall", new Vector3(0f, 3.5f, 0f), new Vector3(2.4f, 1.4f, 0.4f));
            kit.Box(dungeon, "Floor", "dungeon-floor", new Vector3(0f, 0.03f, 14.2f), new Vector3(18.4f, 0.06f, 28.8f), default, false);
            // The air of the place: low wind and drips, everywhere inside, fading out a few steps from the door.
            kit.Ambience(dungeon, "Air", WorldArt.Recorded("dungeon-air", true), new Vector3(0f, 2.5f, 13.5f), 0.35f, 9f, 25f, false);

            // Round the corner from the game master's pedestals, on the outside of the garden's south
            // wall: a mirror to see the new avatar in. Off until whoever wants it switches it on.
            kit.Box(dungeon, "Dressing Floor", "plaza", new Vector3(-12.3f, 0.012f, 2.2f), new Vector3(6.2f, 0.024f, 4.4f), default, false);
            kit.Box(dungeon, "Dressing Frame", "violet", new Vector3(-12.3f, 1.65f, 4.385f), new Vector3(4.3f, 2.9f, 0.04f), default, false);
            GameObject dressing = Mirror(kit, dungeon, "Dressing Mirror", new Vector3(-12.3f, 1.65f, 4.35f), default, new Vector2(4.1f, 2.7f));
            GameObject dressingSwitch = kit.Box(dungeon, "Dressing Switch", "glow-magenta", new Vector3(-9.75f, 1.25f, 4.36f), new Vector3(0.2f, 0.2f, 0.08f));
            var dress = kit.Udon<LocalSwitch>(dressingSwitch);
            dress.targets = new[] { dressing };
            kit.Done(dress, "Mirror on / off (for you)");
            kit.Words(dungeon, "Dressing Words", "mirror", new Vector3(-9.75f, 1.5f, 4.37f), 0.08f, "ice");
            GameObject dressingSign = kit.Sign(dungeon, "Dressing Sign", new Vector3(-12.3f, 3.55f, 4.34f), new Vector2(3.4f, 0.6f), default, "lavender");
            kit.Words(dressingSign, "Words", "SEE WHO YOU ARE NOW", new Vector3(0f, 0.05f, -0.03f), 0.2f, "ink");
            kit.Words(dressingSign, "More", "the switch is yours alone", new Vector3(0f, -0.18f, -0.03f), 0.07f, "violet");

            // A runner from the door to the vault, broken where room B's wall stands on it.
            kit.Stone("carpet", "carpet", 0.5f);
            float[][] runs = { new[] { 0.5f, 10.2f }, new[] { 10.6f, 12.4f }, new[] { 17.7f, 22.2f }, new[] { 22.6f, 25.7f } };
            for (int i = 0; i < runs.Length; i++)
                kit.Box(dungeon, "Carpet " + i, "carpet", new Vector3(0f, 0.065f, (runs[i][0] + runs[i][1]) * 0.5f), new Vector3(2f, 0.02f, runs[i][1] - runs[i][0]), default, false);

            // The face it shows the plaza: an arch round the door, pillars, battlements, banners with the rabbit, torches.
            kit.Prop(dungeon, "Front Arch", "arch", new Vector3(0f, 0f, -0.44f));
            for (int side = -1; side <= 1; side += 2)
            {
                string which = side < 0 ? " West" : " East";
                kit.Prop(dungeon, "Front Pillar" + which, "pillar", new Vector3(side * 2.45f, 0f, -0.6f), default, 1f, true);
                GameObject banner = kit.Prop(dungeon, "Front Banner" + which, "banner", new Vector3(side * 3.9f, 3.95f, -0.2f));
                kit.Card(banner, "Rabbit", kit.Picture("rabbit"), new Vector3(0f, -0.62f, -0.06f), new Vector2(0.62f, 0.62f));
                foreach (string torch in new[] { "Front Torch", "Front Torch Far" })
                {
                    GameObject lit = kit.Prop(dungeon, torch + which, "torch", new Vector3(side * (torch.EndsWith("Far", System.StringComparison.Ordinal) ? 8.1f : 5.6f), 2.3f, -0.2f));
                    kit.Halo(lit, "Glow", "glow-orange", new Vector3(0f, 0.15f, -0.015f), 3f, default, 0.85f);
                    Crackle(kit, lit, (side < 0 ? 0 : 1) + (torch.EndsWith("Far", System.StringComparison.Ordinal) ? 1 : 0));
                }
            }

            for (int i = 0; i < 13; i++)
                kit.Box(dungeon, "Merlon " + i, "dungeon-wall", new Vector3(-9f + 1.5f * i, 4.45f, 0f), new Vector3(0.75f, 0.5f, 0.4f), default, false);

            GameObject planks = kit.Node(dungeon, "Planks", new Vector3(0f, 1.4f, -0.05f));
            GameObject boards = kit.Node(planks, "Boards");
            var shownBoards = new List<GameObject>();
            float[] heights = { -0.95f, -0.3f, 0.35f, 1f };
            float[] tilts = { 6f, -9f, 4f, -5f };
            for (int i = 0; i < heights.Length; i++)
                shownBoards.Add(kit.Box(boards, "Board " + i, "board-wood", new Vector3(0f, heights[i], -0.2f), new Vector3(2.9f, 0.42f, 0.08f), new Vector3(0f, 0f, tilts[i]), false));
            GameObject blocker = kit.Node(planks, "Blocker");
            kit.Get<BoxCollider>(blocker).size = new Vector3(2.4f, 2.8f, 0.3f);
            GameObject ash = kit.Node(planks, "Ash", new Vector3(0f, -1.35f, -0.3f));
            kit.Facet(ash, "Heap", "soot", Vector3.zero, new Vector3(1.4f, 0.16f, 0.5f));
            kit.Facet(ash, "Ember", "glow-orange", new Vector3(0.2f, 0.04f, -0.05f), new Vector3(0.2f, 0.1f, 0.16f));

            var burn = Keyed(new CheckSpec { AdvanceRate = 1f / 5f, CancelRate = 0.5f, IdleRate = -0.08f, Latch = true })
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            burn.CancelTags = Tags(SkillTags.Water, SkillTags.Wet);
            SkillCheck burnt = kit.Check(planks, burn, 1.3f);
            checks.Add(burnt);
            Shows(kit, planks, burnt, new[] { ash }, new[] { boards, blocker });
            var charring = kit.Udon<SkillGlow>(boards);
            charring.check = burnt;
            charring.renderers = shownBoards.ConvertAll(board => (Renderer)board.GetComponent<MeshRenderer>()).ToArray();
            charring.emptyColor = Color.white;
            charring.fullColor = new Color(0.12f, 0.08f, 0.08f, 1f);
            charring.showAdvancing = true;
            charring.advancingColor = WorldArt.Colour("glow-orange");
            charring.showRegressing = charring.showComplete = false;
            charring.emission = 0f;
            charring.lamp = null;
            kit.Done(charring);
            Voice(kit, planks, burnt);

            // ---- room A: three puzzles for one person each ----
            for (int side = -1; side <= 1; side += 2)
            {
                // Each side wall has a doorway in it, 6.7 to 8.9 m along, to a wing.
                string which = side < 0 ? "West" : "East";
                Wall(kit, dungeon, "A " + which, side * 9f, 3.35f, 0.4f, 6.7f);
                Wall(kit, dungeon, "A " + which + " Far", side * 9f, 9.65f, 0.4f, 1.5f);
                kit.Box(dungeon, "A " + which + " Lintel", "dungeon-wall", new Vector3(side * 9f, 3.5f, 7.8f), new Vector3(0.4f, 1.4f, 2.2f));
            }
            Wall(kit, dungeon, "A North West", -5.1f, 10.4f, 7.8f, 0.4f);
            Wall(kit, dungeon, "A North East", 5.1f, 10.4f, 7.8f, 0.4f);
            kit.Box(dungeon, "A Lintel", "dungeon-wall", new Vector3(0f, 3.5f, 10.4f), new Vector3(2.4f, 1.4f, 0.4f));

            Hint(kit, dungeon, "Hint Thaw", "FROZEN SOLID", new Vector3(-8.7f, 2.4f, 5f), Facing(1f, 0f));
            Hint(kit, dungeon, "Hint Temper", "NOT TOO HOT.\nNOT TOO COLD.\nHOLD IT THERE.", new Vector3(8.7f, 2.6f, 5f), Facing(-1f, 0f));
            Hint(kit, dungeon, "Hint Steady", "STEADY HANDS", new Vector3(-4.5f, 2.4f, 10.1f), Facing(0f, -1f));
            Hint(kit, dungeon, "Hint Twin", "BOTH. AT ONCE.", new Vector3(0f, 3.3f, 12.4f), Facing(0f, -1f));
            // Over the doorways to the wings, which nothing else points at.
            Hint(kit, dungeon, "Hint West Wing", "A GARDEN, ONCE", new Vector3(-8.75f, 3.45f, 7.8f), Facing(1f, 0f));
            Hint(kit, dungeon, "Hint East Wing", "LIGHTS OUT", new Vector3(8.75f, 3.45f, 7.8f), Facing(-1f, 0f));
            Hint(kit, dungeon, "Hint Repair", "IT RUNS HOT", new Vector3(-5f, 2.5f, 22.1f), Facing(0f, -1f));
            Hint(kit, dungeon, "Hint Gather", "THREE TO STAND", new Vector3(5f, 2.9f, 22.1f), Facing(0f, -1f));

            // Thaw: heat melts it, cold undoes the work, and left alone it slowly refreezes. Once through, it stays.
            GameObject thawStand = Stand(kit, dungeon, "Thaw", new Vector3(-6.5f, 0f, 5f), Facing(1f, 0f));
            kit.Facet(thawStand, "Key", "brass", new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 0.4f, 0.08f));
            GameObject ice = kit.Facet(thawStand, "Ice", "ice-block", new Vector3(0f, 1.25f, 0f), new Vector3(0.8f, 0.9f, 0.8f), new Vector3(0f, 25f, 8f));
            var thawing = Keyed(new CheckSpec { AdvanceRate = 1f / 6f, CancelRate = 0.5f, IdleRate = -0.04f, Latch = true })
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            thawing.CancelTags = Tags(SkillTags.Cold, SkillTags.Freezer);
            SkillCheck thaw = kit.Check(kit.Node(thawStand, "Check", new Vector3(0f, 1.25f, 0f)), thawing, 0.55f);
            checks.Add(thaw);
            var melt = kit.Udon<SkillMotion>(ice);
            melt.check = thaw;
            melt.target = ice.transform;
            melt.move = melt.turn = false;
            melt.size = true;
            melt.fromScale = new Vector3(0.8f, 0.9f, 0.8f);
            melt.toScale = new Vector3(0.05f, 0.05f, 0.05f);
            melt.speed = 0f;
            kit.Done(melt);
            Bar(kit, thawStand, "Bar", thaw, new Vector3(0f, 0.75f, -0.52f), 0.8f, default, "glow-cyan");
            Voice(kit, thaw.gameObject, thaw);

            // Temper: heat a crucible and hold it inside a band, neither under nor over, for four seconds.
            // Two checks: the heat, which nothing latches, and the tempering, which only advances while the heat is in the band.
            GameObject crucible = Stand(kit, dungeon, "Crucible", new Vector3(6.5f, 0f, 5f), Facing(-1f, 0f));
            GameObject bowl = kit.Tube(crucible, "Bowl", "grey-dark", new Vector3(0f, 1.05f, 0f), new Vector3(0.6f, 0.3f, 0.6f));
            GameObject melt2 = kit.Tube(crucible, "Melt", "soot", new Vector3(0f, 1.21f, 0f), new Vector3(0.5f, 0.02f, 0.5f));
            var heating = new CheckSpec { AdvanceRate = 1f / 6f, CancelRate = 0.4f, IdleRate = -0.1f, CompleteRate = -0.1f }
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            heating.CancelTags = Tags(SkillTags.Cold, SkillTags.Freezer, SkillTags.Water, SkillTags.Wet);
            SkillCheck heat = kit.Check(kit.Node(crucible, "Heat", new Vector3(0f, 1.2f, 0f)), heating, 0.5f);
            checks.Add(heat);
            Glow(kit, bowl, heat, "soot", "glow-orange", melt2);
            const float bandFrom = 0.55f, bandUntil = 0.8f;
            var tempering = Keyed(new CheckSpec { AdvanceRate = 1f / 4f, IdleRate = -1f, Latch = true })
                .Need(TagGroup.AnyOf("@band"))
                .Signal(new SignalSpec("@band", bandFrom, bandUntil));
            SkillCheck temper = kit.Check(kit.Node(crucible, "Temper", new Vector3(0f, 1.2f, 0f)), tempering, 0.5f, heat);
            checks.Add(temper);
            Bar(kit, crucible, "Heat Bar", heat, new Vector3(0f, 0.8f, -0.52f), 0.8f);
            kit.Box(crucible, "Band From", "glow-green", new Vector3(-0.4f + 0.8f * bandFrom, 0.8f, -0.54f), new Vector3(0.02f, 0.2f, 0.02f), default, false);
            kit.Box(crucible, "Band Until", "glow-green", new Vector3(-0.4f + 0.8f * bandUntil, 0.8f, -0.54f), new Vector3(0.02f, 0.2f, 0.02f), default, false);
            Bar(kit, crucible, "Temper Bar", temper, new Vector3(0f, 0.58f, -0.52f), 0.8f, default, "glow-green");
            GameObject gem = kit.Facet(crucible, "Gem", "glow-magenta", new Vector3(0f, 1.45f, 0f), new Vector3(0.22f, 0.3f, 0.22f));
            Shows(kit, temper.gameObject, temper, new[] { gem }, null);
            Voice(kit, temper.gameObject, temper);

            // Steady: a small target, and the nearer the middle the tool is held the faster it goes. At the edge it does nothing.
            GameObject lockStand = Stand(kit, dungeon, "Lock", new Vector3(-4.5f, 0f, 9.4f), Facing(0f, -1f));
            kit.Tube(lockStand, "Case", "brass", new Vector3(0f, 1.25f, 0.1f), new Vector3(0.5f, 0.12f, 0.5f), new Vector3(90f, 0f, 0f));
            kit.Ball(lockStand, "Eye", "glow-cyan", new Vector3(0f, 1.25f, 0.02f), Vector3.one * 0.1f);
            var steadying = Keyed(new CheckSpec { AdvanceRate = 1f / 5f, IdleRate = -0.25f, ProximityWeight = 1f, ProximitySteps = 5, Latch = true })
                .Need(TagGroup.AnyOf(SkillTags.Technician));
            SkillCheck steady = kit.Check(kit.Node(lockStand, "Check", new Vector3(0f, 1.25f, -0.05f)), steadying, 0.2f);
            checks.Add(steady);
            GameObject hand = kit.Node(lockStand, "Hand", new Vector3(0f, 1.25f, 0.02f));
            kit.Box(hand, "Pointer", "ink", new Vector3(0f, 0.11f, 0f), new Vector3(0.03f, 0.2f, 0.02f), default, false);
            var turning = kit.Udon<SkillMotion>(hand);
            turning.check = steady;
            turning.target = hand.transform;
            turning.move = turning.size = false;
            turning.turn = true;
            turning.fromAngles = Vector3.zero;
            turning.toAngles = new Vector3(0f, 0f, -360f);
            turning.speed = 0f;
            kit.Done(turning);
            Bar(kit, lockStand, "Bar", steady, new Vector3(0f, 0.75f, -0.52f), 0.8f, default, "glow-cyan");
            Voice(kit, steady.gameObject, steady);

            Furnish(kit, dungeon, "A", new[]
            {
                ("torch", new Vector3(-8.8f, 2.4f, 2.2f), Facing(1f, 0f), 1f),
                ("torch", new Vector3(8.8f, 2.4f, 2.2f), Facing(-1f, 0f), 1f),
                ("pillar", new Vector3(-3f, 0f, 2.7f), Vector3.zero, 1f),
                ("pillar", new Vector3(3f, 0f, 2.7f), Vector3.zero, 1f),
                ("pillar", new Vector3(-3f, 0f, 7.8f), Vector3.zero, 1f),
                ("pillar", new Vector3(3f, 0f, 7.8f), Vector3.zero, 1f),
                ("torch", new Vector3(-2.2f, 2.4f, 10.2f), Facing(0f, -1f), 1f),
                ("torch", new Vector3(2.2f, 2.4f, 10.2f), Facing(0f, -1f), 1f),
                ("shelf", new Vector3(-3.6f, 0f, 0.2f), Facing(0f, 1f), 1f),
                ("barrel", new Vector3(7.95f, 0f, 0.95f), new Vector3(0f, 20f, 0f), 1f),
                ("barrel", new Vector3(8.05f, 0f, 1.75f), new Vector3(0f, 65f, 0f), 0.9f),
                ("crate", new Vector3(7.2f, 0f, 0.85f), new Vector3(0f, 8f, 0f), 1f),
                ("crystal-cyan", new Vector3(-8.2f, 0f, 0.9f), new Vector3(0f, 30f, 0f), 1.2f),
                ("rubble", new Vector3(3.6f, 0f, 9.7f), Vector3.zero, 1f),
                ("mushroom-cyan", new Vector3(-8.3f, 0f, 9.8f), new Vector3(0f, 200f, 0f), 1.4f),
            });

            // The inner door opens when all three are done, and shows which are.
            SkillCheck inner = Door(kit, dungeon, "Inner Door", 10.4f, new[] { thaw, temper, steady }, new[] { "glow-cyan", "glow-magenta", "glow-green" });
            checks.Add(inner);

            // ---- room B: three puzzles that take more than one ----
            Wall(kit, dungeon, "B West", -9f, 16.4f, 0.4f, 12f);
            // The east wall has a stretch that is cracked through, 13.9 to 16.1 m along, and a store behind it.
            Wall(kit, dungeon, "B East", 9f, 12.15f, 0.4f, 3.5f);
            Wall(kit, dungeon, "B East Far", 9f, 19.25f, 0.4f, 6.3f);
            kit.Box(dungeon, "B East Lintel", "dungeon-wall", new Vector3(9f, 3.5f, 15f), new Vector3(0.4f, 1.4f, 2.2f));
            checks.Add(Cracked(kit, dungeon));
            Wall(kit, dungeon, "B North West", -5.1f, 22.4f, 7.8f, 0.4f);
            Wall(kit, dungeon, "B North East", 5.1f, 22.4f, 7.8f, 0.4f);
            kit.Box(dungeon, "B Lintel", "dungeon-wall", new Vector3(0f, 3.5f, 22.4f), new Vector3(2.4f, 1.4f, 0.4f));
            Wall(kit, dungeon, "B Divider", 0f, 15f, 0.4f, 5f);

            // Twin braziers: each lights fast and dies within two seconds of being left, and the two cannot be reached from one place.
            var lighting = new CheckSpec { AdvanceRate = 1f / 1.5f, CancelRate = 1f, IdleRate = -0.6f, CompleteRate = -0.6f }
                .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
            lighting.CancelTags = Tags(SkillTags.Cold, SkillTags.Freezer, SkillTags.Water, SkillTags.Wet);
            SkillCheck west = Brazier(kit, dungeon, "Brazier West", new Vector3(-6.5f, 0f, 15f), lighting);
            SkillCheck east = Brazier(kit, dungeon, "Brazier East", new Vector3(6.5f, 0f, 15f), lighting);
            checks.Add(west);
            checks.Add(east);
            var both = Keyed(new CheckSpec { AdvanceRate = 20f, Latch = true })
                .Need(TagGroup.AnyOf("@west")).Need(TagGroup.AnyOf("@east"))
                .Signal(SignalSpec.WhenComplete("@west")).Signal(SignalSpec.WhenComplete("@east"));
            SkillCheck twin = kit.Check(kit.Node(dungeon, "Twin", new Vector3(0f, 1.4f, 12.3f)), both, 0.4f, west, east);
            checks.Add(twin);
            Voice(kit, twin.gameObject, twin, false);

            // Repair: a technician works on it while somebody else keeps it cool. Two tags, and two sources to bring them.
            GameObject gizmo = Stand(kit, dungeon, "Gizmo", new Vector3(-5f, 0f, 20.6f), Facing(0f, -1f));
            GameObject core = kit.Facet(gizmo, "Core", "glow-red", new Vector3(0f, 1.3f, 0f), new Vector3(0.5f, 0.5f, 0.5f));
            kit.Tube(gizmo, "Ring", "silver", new Vector3(0f, 1.3f, 0f), new Vector3(0.75f, 0.04f, 0.75f), new Vector3(70f, 0f, 20f));
            var repairing = Keyed(new CheckSpec { AdvanceRate = 1f / 8f, IdleRate = -0.15f, Latch = true })
                .Need(TagGroup.AnyOf(SkillTags.Technician))
                .Need(TagGroup.AnyOf(SkillTags.Wind, SkillTags.Cold, SkillTags.Freezer))
                .Need(TagGroup.SourcesOf(2, SkillTags.Technician, SkillTags.Wind, SkillTags.Cold, SkillTags.Freezer));
            SkillCheck repair = kit.Check(kit.Node(gizmo, "Check", new Vector3(0f, 1.3f, 0f)), repairing, 0.7f);
            checks.Add(repair);
            Glow(kit, core, repair, "glow-red", "glow-green", core);
            Bar(kit, gizmo, "Bar", repair, new Vector3(0f, 0.75f, -0.52f), 0.8f, default, "glow-green");
            Voice(kit, repair.gameObject, repair);

            // Gather: three people standing in the ring. Every avatar has a Torso sender; so does the scarecrow.
            GameObject ring = kit.Node(dungeon, "Ring", new Vector3(5f, 0f, 19.6f));
            kit.Card(ring, "Mark", kit.Picture("target"), new Vector3(0f, 0.07f, 0f), new Vector2(3f, 3f), new Vector3(90f, 0f, 0f));
            var gathering = Keyed(new CheckSpec { AdvanceRate = 1f / 3f, IdleRate = -0.5f, Latch = true })
                .Need(TagGroup.SourcesOf(3, SkillTags.Torso));
            SkillCheck gather = kit.Check(kit.Node(ring, "Check", new Vector3(0f, 1.1f, 0f)), gathering, 1.5f);
            checks.Add(gather);
            GameObject ringSign = kit.Node(ring, "Count", new Vector3(0f, 0f, 2.3f), Facing(0f, -1f));
            Bar(kit, ringSign, "Bar", gather, new Vector3(0f, 1.6f, 0f), 1.6f, default, "glow-magenta");
            for (int i = 0; i < 3; i++) kit.Facet(ringSign, "Figure " + i, "lavender", new Vector3(-0.5f + i * 0.5f, 2f, 0f), new Vector3(0.22f, 0.5f, 0.12f));
            Voice(kit, gather.gameObject, gather);

            GameObject scarecrow = kit.Node(dungeon, "Scarecrow", new Vector3(8f, 1.0f, 12.2f));
            kit.Get<BoxCollider>(scarecrow).size = new Vector3(0.4f, 1.6f, 0.4f);
            kit.Pickup(scarecrow, "Scarecrow");
            kit.Tube(scarecrow, "Pole", "wood", new Vector3(0f, -0.2f, 0f), new Vector3(0.06f, 1.5f, 0.06f));
            kit.Box(scarecrow, "Arms", "wood", new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.06f, 0.06f), default, false);
            kit.Facet(scarecrow, "Head", "banana", new Vector3(0f, 0.72f, 0f), new Vector3(0.34f, 0.36f, 0.34f));
            kit.Box(scarecrow, "Shirt", "orange", new Vector3(0f, 0.15f, 0f), new Vector3(0.44f, 0.5f, 0.2f), default, false);
            kit.Sender(kit.Node(scarecrow, "Torso", new Vector3(0f, 0.15f, 0f)), 0.25f, SkillTags.Torso);

            Furnish(kit, dungeon, "B", new[]
            {
                ("torch", new Vector3(-8.8f, 2.4f, 18.4f), Facing(1f, 0f), 1f),
                ("torch", new Vector3(8.8f, 2.4f, 18.4f), Facing(-1f, 0f), 1f),
                ("torch", new Vector3(-2.2f, 2.4f, 22.2f), Facing(0f, -1f), 1f),
                ("torch", new Vector3(2.2f, 2.4f, 22.2f), Facing(0f, -1f), 1f),
                ("crystal-magenta", new Vector3(-8.2f, 0f, 21.6f), new Vector3(0f, 110f, 0f), 1.3f),
                ("crystal-lavender", new Vector3(8.2f, 0f, 21.6f), new Vector3(0f, 250f, 0f), 1.1f),
                ("barrel", new Vector3(-8.05f, 0f, 11.3f), new Vector3(0f, 40f, 0f), 1f),
                ("crate", new Vector3(-7.25f, 0f, 11.25f), new Vector3(0f, -12f, 0f), 1f),
                ("crate", new Vector3(-7.9f, 0f, 12.1f), new Vector3(0f, 31f, 0f), 0.8f),
                ("rubble", new Vector3(-0.9f, 0f, 17.9f), new Vector3(0f, 70f, 0f), 1f),
                ("shelf", new Vector3(0.2f, 0f, 14.2f), Facing(1f, 0f), 1f),
            });

            // ---- the west wing: a garden. Water grows the beanstalk; fire burns it back. ----
            SkillCheck sprout = Garden(kit, dungeon);
            checks.Add(sprout);

            // ---- the east wing: three lanterns that light only in order of size. ----
            SkillCheck[] lanterns = Lanterns(kit, dungeon, out SkillCheck dusted);
            checks.Add(dusted);
            checks.AddRange(lanterns);

            // ---- the vault ----
            SkillCheck vault = Door(kit, dungeon, "Vault Door", 22.4f, new[] { twin, repair, gather }, new[] { "glow-orange", "glow-green", "glow-magenta" });
            checks.Add(vault);
            // Its west wall has a doorway too, walled up with a slab of the same brick: the hoard is behind it.
            Wall(kit, dungeon, "Vault West", -4.2f, 23.5f, 0.4f, 1.8f);
            Wall(kit, dungeon, "Vault West Far", -4.2f, 27.7f, 0.4f, 1.8f);
            kit.Box(dungeon, "Hoard Lintel", "dungeon-wall", new Vector3(-4.2f, 3.5f, 25.6f), new Vector3(0.4f, 1.4f, 2.4f));
            SkillCheck hoard = Door(kit, dungeon, "Hoard Door", new Vector3(-4.2f, 0f, 25.6f), Facing(1f, 0f),
                new[] { sprout, lanterns[2] }, new[] { "glow-green", "glow-warm" }, "dungeon-wall", false);
            checks.Add(hoard);
            Hoard(kit, dungeon, hoard);
            // Beside the wall that is a door, for whoever has noticed its two dark lamps.
            GameObject more = kit.Sign(dungeon, "Hint Hoard", new Vector3(-3.96f, 2.3f, 27.65f), new Vector2(1.5f, 0.46f), Facing(1f, 0f), "lavender");
            kit.Words(more, "Words", "NOT ALL OF IT", new Vector3(0f, 0f, -0.03f), 0.16f, "ink");
            Wall(kit, dungeon, "Vault East", 4.2f, 25.6f, 0.4f, 6f);
            Wall(kit, dungeon, "Vault North", 0f, 28.6f, 8.8f, 0.4f);
            GameObject prize = kit.Node(dungeon, "Prize", new Vector3(0f, 0f, 26.6f));
            kit.Tube(prize, "Plinth Shadow", "violet", new Vector3(0.08f, 0.35f, 0.08f), new Vector3(1.4f, 0.7f, 1.4f));
            kit.Tube(prize, "Plinth", "ice", new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.8f, 1.4f), default, true);
            kit.Lit("gold", WorldArt.Colour("brass"), null, 0.35f).SetFloat("_Metallic", 0.8f);
            // The prize is a prize: it shines, it throws sparks, and it can be carried out of here.
            GameObject spatula = kit.Node(dungeon, "Golden Spatula", new Vector3(0f, 1.45f, 26.6f));
            kit.Get<BoxCollider>(spatula).size = new Vector3(0.5f, 1.3f, 0.12f);
            kit.Pickup(spatula, "The golden spatula");
            kit.Facet(spatula, "Blade", "gold", new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 0.06f));
            kit.Tube(spatula, "Handle", "gold", new Vector3(0f, -0.3f, 0f), new Vector3(0.07f, 0.7f, 0.07f));
            kit.Halo(prize, "Glory", "glow-warm", new Vector3(0f, 1.55f, 0.5f), 3.2f, default, 0.5f);
            kit.Motes(prize, "Sparkle", "glow-warm", new Vector3(0f, 0.9f, 0f), true, new Vector3(22f, 0.35f, 0f), 2.4f, 0.55f, 0.07f, 18, 6f, 0.2f);
            GameObject plaque = kit.Sign(dungeon, "Plaque", new Vector3(0f, 2.3f, 28.3f), new Vector2(4.2f, 1.3f), default, "banana");
            kit.Words(plaque, "Title", "THE GOLDEN SPATULA", new Vector3(0f, 0.32f, -0.03f), 0.26f, "ink");
            kit.Words(plaque, "About", "you got in. well done.\nthe grill has been on this whole time.", new Vector3(0f, -0.18f, -0.03f), 0.13f, "violet");
            Furnish(kit, dungeon, "Vault", new[]
            {
                ("torch", new Vector3(-3.2f, 2.4f, 28.4f), Facing(0f, -1f), 1f),
                ("torch", new Vector3(3.2f, 2.4f, 28.4f), Facing(0f, -1f), 1f),
                ("gold-pile", new Vector3(1.9f, 0f, 27.6f), new Vector3(0f, 40f, 0f), 0.7f),
                ("crystal-lavender", new Vector3(3.3f, 0f, 23.3f), new Vector3(0f, 15f, 0f), 0.9f),
            });

            GameObject lever = kit.Box(dungeon, "Reset Lever", "glow-red", new Vector3(3.4f, 1.2f, 26.6f), new Vector3(0.12f, 0.36f, 0.36f));
            var reset = kit.Udon<SkillButton>(lever);
            reset.checks = checks.ToArray();
            reset.completes = false;
            kit.Done(reset, "Reset the dungeon");
            kit.Words(dungeon, "Lever Words", "start over", new Vector3(3.38f, 1.55f, 26.6f), 0.09f, "ice", Facing(-1f, 0f));

            // The master key: for whoever runs the game. Touch a puzzle with it to solve it; touch a solved one to undo it.
            // It lies behind the listing board at the far end of the market street, where nobody has a reason to look.
            GameObject key = kit.Node(world, "Master Key", new Vector3(-38.2f, 0.3f, 1.2f), new Vector3(0f, 0f, 90f));
            kit.Get<BoxCollider>(key).size = new Vector3(0.12f, 0.5f, 0.12f);
            kit.Pickup(key, "Master key");
            kit.Facet(key, "Carrot", "gold", new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.5f, 0.12f));
            kit.Facet(key, "Leaf", "leaf", new Vector3(0f, 0.3f, 0f), new Vector3(0.14f, 0.14f, 0.04f));
            kit.Sender(kit.Node(key, "Tip", new Vector3(0f, -0.2f, 0f)), 0.12f, SkillTags.GameMaster);
        }

        /// <summary>
        /// A torch's own small fire, heard within a few steps of it. Three stretches of the same
        /// recording take turns, so that two torches side by side are not one sound twice over.
        /// </summary>
        private static void Crackle(WorldKit kit, GameObject torch, int which)
        {
            string[] takes = { "torch-a", "torch-b", "torch-c" };
            kit.Ambience(torch, "Crackle", WorldArt.Recorded(takes[which % takes.Length], true), new Vector3(0f, 0.2f, -0.27f), 0.6f, 0.6f, 6f);
        }

        /// <summary>Props that only stand about in a room, each given as what it is, where, which way and how big. Barrels, crates, pillars and shelves are solid.</summary>
        private static void Furnish(WorldKit kit, GameObject dungeon, string room, (string prop, Vector3 at, Vector3 angles, float scale)[] things)
        {
            GameObject holder = kit.Node(dungeon, room + " Things");
            for (int i = 0; i < things.Length; i++)
            {
                string prop = things[i].prop;
                bool solid = prop == "barrel" || prop == "crate" || prop == "pillar" || prop == "shelf" || prop.StartsWith("rock", System.StringComparison.Ordinal);
                GameObject thing = kit.Prop(holder, prop + " " + i, prop, things[i].at, things[i].angles, things[i].scale, solid);
                // Light with no lamp: a glow on the wall behind a torch, on the floor round a crystal.
                if (prop == "torch")
                {
                    kit.Halo(thing, "Glow", "glow-orange", new Vector3(0f, 0.15f, -0.015f), 3f, default, 0.85f);
                    Crackle(kit, thing, i);
                }
                else if (prop.StartsWith("crystal-", System.StringComparison.Ordinal))
                    kit.Halo(thing, "Glow", "glow-" + (prop == "crystal-magenta" ? "magenta" : prop == "crystal-cyan" ? "cyan" : "lavender"), new Vector3(0f, 0.09f, 0f), 2.6f, new Vector3(90f, 0f, 0f), 0.6f);
            }
        }

        /// <summary>
        /// The west wing: a walled garden gone wild, with a planter in the middle of it. `Water`
        /// or `Wet` grows a beanstalk out of the planter in six seconds; `Fire` or `Hot` burns it
        /// back; left alone it keeps what it has. Grown, it bears a lantern fruit and stays grown.
        /// </summary>
        private static SkillCheck Garden(WorldKit kit, GameObject dungeon)
        {
            Wall(kit, dungeon, "Garden West", -15.2f, 7.8f, 0.4f, 6.8f);
            Wall(kit, dungeon, "Garden South", -12.1f, 4.6f, 6.6f, 0.4f);
            Wall(kit, dungeon, "Garden North", -12.1f, 11f, 6.6f, 0.4f);
            kit.Box(dungeon, "Garden Floor", "dungeon-floor", new Vector3(-12.1f, 0.03f, 7.8f), new Vector3(6.2f, 0.06f, 6.4f), default, false);
            Hint(kit, dungeon, "Hint Sprout", "IT IS THIRSTY", new Vector3(-14.9f, 2.5f, 7.8f), Facing(1f, 0f));

            GameObject garden = kit.Node(dungeon, "Garden", new Vector3(-12.3f, 0f, 7.8f), Facing(1f, 0f));
            kit.Prop(garden, "Planter", "planter", Vector3.zero, default, 1f, true);
            var growing = Keyed(new CheckSpec { AdvanceRate = 1f / 6f, CancelRate = 0.5f, Latch = true })
                .Need(TagGroup.AnyOf(SkillTags.Water, SkillTags.Wet));
            growing.CancelTags = Tags(SkillTags.Fire, SkillTags.Hot);
            SkillCheck sprout = kit.Check(kit.Node(garden, "Sprout", new Vector3(0f, 0.9f, 0f)), growing, 0.75f);

            GameObject stalk = kit.Node(garden, "Stalk", new Vector3(0f, 0.5f, 0f));
            GameObject vine = kit.Prop(stalk, "Vine", "vine", Vector3.zero);
            // Saved as it starts: a shoot. The motion below takes it from there.
            vine.transform.localScale = new Vector3(0.5f, 0.06f, 0.5f);
            var grow = kit.Udon<SkillMotion>(stalk);
            grow.check = sprout;
            grow.target = vine.transform;
            grow.move = grow.turn = false;
            grow.size = true;
            grow.fromScale = new Vector3(0.5f, 0.06f, 0.5f);
            grow.toScale = Vector3.one;
            grow.speed = 0f;
            kit.Done(grow);
            GameObject bud = kit.Prop(stalk, "Bud", "bud", WorldProps.VineTop + new Vector3(0f, 0.12f, 0f));
            Shows(kit, sprout.gameObject, sprout, new[] { bud }, null);
            Bar(kit, garden, "Bar", sprout, new Vector3(0f, 0.72f, -0.98f), 0.8f, default, "glow-green");
            Voice(kit, sprout.gameObject, sprout);

            Furnish(kit, dungeon, "Garden", new[]
            {
                ("torch", new Vector3(-12.1f, 2.4f, 4.8f), Facing(0f, 1f), 1f),
                ("bush", new Vector3(-14.3f, 0f, 5.5f), new Vector3(0f, 30f, 0f), 1f),
                ("bush", new Vector3(-14.4f, 0f, 10.2f), new Vector3(0f, 170f, 0f), 0.8f),
                ("rock-c", new Vector3(-10.2f, 0f, 10.2f), new Vector3(0f, 60f, 0f), 0.8f),
                ("mushroom-magenta", new Vector3(-13.6f, 0f, 9.6f), new Vector3(0f, 10f, 0f), 1.6f),
                ("mushroom-cyan", new Vector3(-10.4f, 0f, 5.4f), new Vector3(0f, 250f, 0f), 1.3f),
                ("mushroom-magenta", new Vector3(-11.2f, 0f, 10.3f), new Vector3(0f, 120f, 0f), 1f),
                ("mushroom-cyan", new Vector3(-14.5f, 0f, 7.1f), new Vector3(0f, 300f, 0f), 1f),
                ("crystal-cyan", new Vector3(-14.4f, 0f, 8.9f), new Vector3(0f, 80f, 0f), 0.7f),
            });
            return sprout;
        }

        /// <summary>
        /// The east wing: three lanterns of three sizes, set out in the wrong order. Each lights
        /// under `Fire` or `Hot` in a second and a half, but only once the next smaller one burns,
        /// which is a check taking another check's completion as one of its requirements. Returns
        /// them smallest first.
        /// </summary>
        private static SkillCheck[] Lanterns(WorldKit kit, GameObject dungeon, out SkillCheck dusted)
        {
            Wall(kit, dungeon, "Lanterns East", 15.2f, 7.8f, 0.4f, 6.8f);
            Wall(kit, dungeon, "Lanterns South", 12.1f, 4.6f, 6.6f, 0.4f);
            Wall(kit, dungeon, "Lanterns North", 12.1f, 11f, 6.6f, 0.4f);
            kit.Box(dungeon, "Lanterns Floor", "dungeon-floor", new Vector3(12.1f, 0.03f, 7.8f), new Vector3(6.2f, 0.06f, 6.4f), default, false);
            Hint(kit, dungeon, "Hint Lanterns", "SMALLEST FIRST", new Vector3(12.1f, 2.6f, 10.7f), Facing(0f, -1f));

            // The hint is there, under years of dust. `Wind` for two seconds blows it off, for good.
            GameObject dust = kit.Node(dungeon, "Dust", new Vector3(12.1f, 2.6f, 10.62f), Facing(0f, -1f));
            GameObject cover = kit.Node(dust, "Cover");
            kit.Box(cover, "Film", kit.Grain("grey-mid"), Vector3.zero, new Vector3(2.7f, 0.74f, 0.05f), default, false);
            kit.Words(cover, "Words", ". . .", new Vector3(0f, 0.04f, -0.035f), 0.2f, "grey-dark");
            for (int i = 0; i < 5; i++)
                kit.Facet(cover, "Clump " + i, "grey-light", new Vector3(-1.1f + i * 0.55f, -0.4f + (i % 2) * 0.06f, -0.02f), new Vector3(0.34f, 0.12f, 0.1f), new Vector3(0f, 0f, i * 23f));
            var blowing = Keyed(new CheckSpec { AdvanceRate = 1f / 2f, IdleRate = -0.3f, Latch = true }).Need(TagGroup.AnyOf(SkillTags.Wind));
            SkillCheck blown = kit.Check(dust, blowing, 0.9f);
            dusted = blown;
            Shows(kit, dust, blown, null, new[] { cover });
            Voice(kit, dust, blown);

            // Along the east wall from south to north: the middle one, the small one, the large one.
            string[] names = { "Lantern Small", "Lantern Middle", "Lantern Large" };
            float[] sizes = { 0.7f, 1f, 1.4f };
            float[] along = { 7.8f, 6f, 9.6f };
            var lanterns = new SkillCheck[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject stand = Stand(kit, dungeon, names[i], new Vector3(13.9f, 0f, along[i]), Facing(-1f, 0f));
                kit.Prop(stand, "Lantern", "lantern", new Vector3(0f, 0.92f, 0f), default, sizes[i]);
                GameObject light = kit.Prop(stand, "Light", "lantern-light", new Vector3(0f, 0.92f, 0f), default, sizes[i]);

                var lighting = Keyed(new CheckSpec { AdvanceRate = 1f / 1.5f, IdleRate = -0.5f, Latch = true })
                    .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
                if (i > 0) lighting.Need(TagGroup.AnyOf("@smaller")).Signal(SignalSpec.WhenComplete("@smaller"));
                GameObject holder = kit.Node(stand, "Check", new Vector3(0f, 0.92f + 0.3f * sizes[i], 0f));
                lanterns[i] = i > 0 ? kit.Check(holder, lighting, 0.4f, lanterns[i - 1]) : kit.Check(holder, lighting, 0.4f);
                Shows(kit, holder, lanterns[i], new[] { light }, null);
                Bar(kit, stand, "Bar", lanterns[i], new Vector3(0f, 0.75f, -0.52f), 0.8f);
                Voice(kit, holder, lanterns[i], false);
            }

            Furnish(kit, dungeon, "Lanterns", new[]
            {
                ("shelf", new Vector3(11.4f, 0f, 4.8f), Facing(0f, 1f), 1f),
                ("shelf", new Vector3(12.9f, 0f, 4.8f), Facing(0f, 1f), 1f),
                ("barrel", new Vector3(9.9f, 0f, 10.3f), new Vector3(0f, 25f, 0f), 1f),
                ("crystal-lavender", new Vector3(14.5f, 0f, 5.3f), new Vector3(0f, 140f, 0f), 0.8f),
                ("rubble", new Vector3(10.2f, 0f, 5.5f), new Vector3(0f, 20f, 0f), 0.9f),
            });
            return lanterns;
        }

        /// <summary>
        /// A stretch of room B's east wall that blunt force brings down: `Damage`, `DamageBlunt`,
        /// `DamageSharp`, `Weapon` or `Projectile` for three seconds in all, and what was done
        /// stays done between blows. Behind it is a store with a second torch in it, which is what
        /// two people need for the braziers. The mallet on the tool rack does it; so does anything
        /// an avatar hits with.
        /// </summary>
        private static SkillCheck Cracked(WorldKit kit, GameObject dungeon)
        {
            Hint(kit, dungeon, "Hint Crack", "IT HAS SEEN BETTER DAYS", new Vector3(8.75f, 3.45f, 15f), Facing(-1f, 0f));

            // Turned so that its front, its -Z side, is the side room B sees.
            GameObject crack = kit.Node(dungeon, "Cracked Wall", new Vector3(9f, 0f, 15f), Facing(-1f, 0f));
            GameObject whole = kit.Node(crack, "Whole");
            kit.Box(whole, "Slab", "dungeon-wall", new Vector3(0f, 1.4f, 0f), new Vector3(2.2f, 2.8f, 0.3f));
            (float x, float y, float turn, float length)[] strokes =
            {
                (-0.1f, 2.3f, 62f, 0.7f), (0.15f, 1.75f, -48f, 0.75f), (-0.12f, 1.2f, 70f, 0.7f), (0.1f, 0.65f, -55f, 0.7f),
                (-0.2f, 0.2f, 80f, 0.45f), (0.5f, 1.9f, 15f, 0.5f), (-0.55f, 1.25f, -20f, 0.55f), (0.48f, 0.5f, 30f, 0.4f),
            };
            for (int i = 0; i < strokes.Length; i++)
                kit.Box(whole, "Crack " + i, "night-0", new Vector3(strokes[i].x, strokes[i].y, -0.153f), new Vector3(strokes[i].length, 0.05f, 0.012f), new Vector3(0f, 0f, strokes[i].turn), false);

            GameObject fallen = kit.Node(crack, "Fallen");
            kit.Prop(fallen, "Rubble West", "rubble", new Vector3(-0.6f, 0f, -0.7f), new Vector3(0f, 20f, 0f), 1.4f);
            kit.Prop(fallen, "Rubble East", "rubble", new Vector3(0.7f, 0f, 0.5f), new Vector3(0f, 140f, 0f), 1.2f);
            kit.Prop(fallen, "Block", "rock-b", new Vector3(0.95f, 0f, -0.6f), new Vector3(0f, 70f, 0f), 0.45f);

            var breaking = Keyed(new CheckSpec { AdvanceRate = 1f / 3f, Latch = true })
                .Need(TagGroup.AnyOf(SkillTags.Damage, SkillTags.DamageBlunt, SkillTags.DamageSharp, SkillTags.Weapon, SkillTags.Projectile));
            SkillCheck broken = kit.Check(kit.Node(crack, "Check", new Vector3(0f, 1.3f, -0.2f)), breaking, 0.8f);
            Shows(kit, broken.gameObject, broken, new[] { fallen }, new[] { whole });
            Voice(kit, broken.gameObject, broken);

            // The store: just room for a plinth with the spare torch on it.
            Wall(kit, dungeon, "Store South", 10.9f, 13.7f, 3.4f, 0.4f);
            Wall(kit, dungeon, "Store North", 10.9f, 16.3f, 3.4f, 0.4f);
            Wall(kit, dungeon, "Store East", 12.4f, 15f, 0.4f, 3f);
            kit.Box(dungeon, "Store Floor", "dungeon-floor", new Vector3(10.8f, 0.03f, 15f), new Vector3(3.2f, 0.06f, 2.6f), default, false);
            GameObject stand = Stand(kit, dungeon, "Store Stand", new Vector3(11.5f, 0f, 15f), Facing(-1f, 0f));
            GameObject spare = kit.Node(stand, "Spare Torch", new Vector3(0f, 1.2f, 0f));
            var grip = kit.Get<BoxCollider>(spare);
            grip.size = new Vector3(0.12f, 0.45f, 0.12f);
            kit.Pickup(spare, "Torch");
            kit.Sender(kit.Node(spare, "Tip", new Vector3(0f, 0.3f, 0f)), 0.12f, SkillTags.Fire, SkillTags.Hot);
            kit.Tube(spare, "Handle", "wood", Vector3.zero, new Vector3(0.05f, 0.45f, 0.05f));
            kit.Facet(spare, "Flame", "glow-orange", new Vector3(0f, 0.32f, 0f), new Vector3(0.14f, 0.24f, 0.14f));
            kit.Words(stand, "Words", "a second flame", new Vector3(0f, 0.72f, -0.52f), 0.08f, "ice");
            Furnish(kit, dungeon, "Store", new[]
            {
                ("torch", new Vector3(10.8f, 2.4f, 16.1f), Facing(0f, -1f), 1f),
                ("barrel", new Vector3(11.9f, 0f, 14.2f), new Vector3(0f, 15f, 0f), 0.9f),
                ("crate", new Vector3(9.9f, 0f, 16f), new Vector3(0f, 8f, 0f), 0.7f),
            });
            return broken;
        }

        /// <summary>
        /// The hoard, west of the vault behind the door that looks like wall: a chest whose lid
        /// lifts as the door does, gold, crystals, and a crown to carry out.
        /// </summary>
        private static void Hoard(WorldKit kit, GameObject dungeon, SkillCheck door)
        {
            Wall(kit, dungeon, "Hoard West", -9f, 25.6f, 0.4f, 6.4f);
            Wall(kit, dungeon, "Hoard North", -6.6f, 28.6f, 5.2f, 0.4f);

            GameObject chest = kit.Node(dungeon, "Chest", new Vector3(-7.6f, 0f, 25.6f), Facing(1f, 0f), Vector3.one * 1.3f);
            kit.Prop(chest, "Base", "chest-base", Vector3.zero, default, 1f, true);
            kit.Prop(chest, "Gold", "gold-pile", new Vector3(0f, 0.3f, 0f), default, 0.55f);
            GameObject hinge = kit.Node(chest, "Hinge", new Vector3(0f, 0.44f, 0.28f));
            GameObject lid = kit.Prop(hinge, "Lid", "chest-lid", Vector3.zero);
            var lift = kit.Udon<SkillMotion>(hinge);
            lift.check = door;
            lift.target = lid.transform;
            lift.move = lift.size = false;
            lift.turn = true;
            lift.fromAngles = Vector3.zero;
            lift.toAngles = new Vector3(68f, 0f, 0f);
            lift.speed = 0.5f;
            kit.Done(lift);

            GameObject plinth = kit.Node(dungeon, "Crown Plinth", new Vector3(-6.7f, 0f, 27.5f));
            kit.Tube(plinth, "Plinth Shadow", "violet", new Vector3(0.06f, 0.3f, 0.06f), new Vector3(0.7f, 0.6f, 0.7f));
            kit.Tube(plinth, "Plinth", "ice", new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.7f, 0.7f), default, true);
            GameObject crown = kit.Prop(dungeon, "Crown", "crown", new Vector3(-6.7f, 0.72f, 27.5f), default, 1.7f, true);
            kit.Pickup(crown, "The carrot crown");
            kit.Sender(kit.Node(crown, "Jewel"), 0.2f, CrownTag);

            GameObject plaque = kit.Sign(dungeon, "Hoard Plaque", new Vector3(-8.7f, 2.5f, 25.6f), new Vector2(3.2f, 1.1f), Facing(1f, 0f), "banana");
            kit.Words(plaque, "Title", "THE HOARD", new Vector3(0f, 0.25f, -0.03f), 0.26f, "ink");
            kit.Words(plaque, "About", "there was more. there is always more.\nthe crown would fit a rabbit.", new Vector3(0f, -0.22f, -0.03f), 0.11f, "violet");

            Furnish(kit, dungeon, "Hoard", new[]
            {
                ("torch", new Vector3(-6.6f, 2.4f, 28.4f), Facing(0f, -1f), 1f),
                ("gold-pile", new Vector3(-8.1f, 0f, 23.4f), new Vector3(0f, 30f, 0f), 1.1f),
                ("gold-pile", new Vector3(-5.4f, 0f, 27.9f), new Vector3(0f, 200f, 0f), 0.8f),
                ("gold-pile", new Vector3(-8.2f, 0f, 27.6f), new Vector3(0f, 100f, 0f), 0.9f),
                ("crystal-cyan", new Vector3(-5.2f, 0f, 23.3f), new Vector3(0f, 10f, 0f), 1f),
                ("crystal-magenta", new Vector3(-8.3f, 0f, 24.4f), new Vector3(0f, 190f, 0f), 0.8f),
                ("barrel", new Vector3(-5.1f, 0f, 26.9f), new Vector3(0f, 50f, 0f), 0.9f),
            });
        }

        /// <summary>A word or three on the wall by a puzzle: what it is, never what to do about it.</summary>
        private static void Hint(WorldKit kit, GameObject dungeon, string name, string text, Vector3 position, Vector3 angles)
        {
            int lines = text.Split('\n').Length;
            GameObject sign = kit.Sign(dungeon, name, position, new Vector2(2.4f, 0.22f + 0.3f * lines), angles, "lavender");
            kit.Words(sign, "Words", text, new Vector3(0f, 0f, -0.03f), 0.22f, "ink");
        }

        private static void Wall(WorldKit kit, GameObject dungeon, string name, float x, float z, float width, float depth)
        {
            kit.Box(dungeon, name, "dungeon-wall", new Vector3(x, 2.1f, z), new Vector3(width, 4.2f, depth));
        }

        /// <summary>A plinth to put a puzzle on, with the sticker shadow. Its front is its -Z side.</summary>
        private static GameObject Stand(WorldKit kit, GameObject parent, string name, Vector3 position, Vector3 angles)
        {
            GameObject stand = kit.Node(parent, name, position, angles);
            kit.Box(stand, "Plinth Shadow", "violet", new Vector3(0.06f, 0.42f, 0.06f), new Vector3(1f, 0.84f, 1f), default, false);
            kit.Box(stand, "Plinth", kit.Grain("lilac-3"), new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 1f));
            kit.Box(stand, "Plinth Trim", "glow-lavender", new Vector3(0f, 0.91f, 0f), new Vector3(1.04f, 0.03f, 1.04f), default, false);
            return stand;
        }

        private static SkillCheck Brazier(WorldKit kit, GameObject dungeon, string name, Vector3 position, CheckSpec spec)
        {
            GameObject brazier = kit.Node(dungeon, name, position);
            kit.Tube(brazier, "Leg", "grey-dark", new Vector3(0f, 0.5f, 0f), new Vector3(0.14f, 1f, 0.14f), default, true);
            kit.Tube(brazier, "Dish", "brass", new Vector3(0f, 1.05f, 0f), new Vector3(0.8f, 0.14f, 0.8f));
            GameObject coals = kit.Tube(brazier, "Coals", "soot", new Vector3(0f, 1.13f, 0f), new Vector3(0.7f, 0.02f, 0.7f));
            GameObject flame = kit.Node(brazier, "Flame", new Vector3(0f, 1.2f, 0f));
            kit.Facet(flame, "Outer", "glow-orange", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.8f, 0.5f));
            kit.Facet(flame, "Inner", "glow-warm", new Vector3(0f, 0.15f, 0f), new Vector3(0.28f, 0.5f, 0.28f), new Vector3(0f, 40f, 0f));
            SkillCheck check = kit.Check(brazier, spec, 0.55f);
            check.receiver.position = new Vector3(0f, 1.25f, 0f);
            Shows(kit, flame, check, new[] { flame.transform.Find("Outer").gameObject, flame.transform.Find("Inner").gameObject }, null);
            Glow(kit, coals, check, "soot", "glow-orange", coals);
            return check;
        }

        /// <summary>
        /// A door in the gap of the wall at that depth, which rises when every one of the given
        /// checks is complete and then stays up, and above it a lamp for each. It is itself a check:
        /// one that no contact moves, only the others being complete.
        /// </summary>
        private static SkillCheck Door(WorldKit kit, GameObject dungeon, string name, float z, SkillCheck[] needs, string[] lamps)
        {
            // Planks with their nails, like the boards across the way in; the target stays on it.
            kit.Lit("door-wood", Color.white, "planks", 0f, new Vector2(2f, 2.5f));
            return Door(kit, dungeon, name, new Vector3(0f, 0f, z), default, needs, lamps, "door-wood", true);
        }

        /// <summary>The same door anywhere, turned any way, of any material; <paramref name="marked"/> puts the target on it.</summary>
        private static SkillCheck Door(WorldKit kit, GameObject dungeon, string name, Vector3 position, Vector3 angles, SkillCheck[] needs, string[] lamps,
            string material, bool marked)
        {
            GameObject door = kit.Node(dungeon, name, position, angles);
            var spec = Keyed(new CheckSpec { AdvanceRate = 20f, Latch = true });
            for (int i = 0; i < needs.Length; i++)
            {
                spec.Need(TagGroup.AnyOf("@" + i));
                spec.Signal(SignalSpec.WhenComplete("@" + i));
            }

            // A master key has to be able to reach it: the check sits where the door's handle would be.
            SkillCheck open = kit.Check(kit.Node(door, "Check", new Vector3(0f, 1.3f, -0.3f)), spec, 0.5f, needs);
            GameObject slab = kit.Box(door, "Slab", material, new Vector3(0f, 1.4f, 0f), new Vector3(2.4f, 2.8f, 0.24f));
            if (marked) kit.Card(slab, "Mark", kit.Picture("target"), new Vector3(0f, 0.05f, -0.52f), new Vector2(0.5f, 0.43f));
            var rise = kit.Udon<SkillMotion>(door);
            rise.check = open;
            rise.target = slab.transform;
            rise.turn = rise.size = false;
            rise.move = true;
            rise.fromPosition = new Vector3(0f, 1.4f, 0f);
            rise.toPosition = new Vector3(0f, 4.3f, 0f);
            rise.speed = 0.6f;
            kit.Done(rise);
            // Stone on stone as it goes up, in place of the two notes every other check ends on.
            Voice(kit, open.gameObject, open, false, WorldArt.Recorded("stone-door"));

            for (int i = 0; i < needs.Length; i++)
            {
                var at = new Vector3((i - (needs.Length - 1) * 0.5f) * 0.6f, 3.5f, -0.24f);
                // The switch sits on the socket, not on the lamp: a switch that turned itself off could not turn itself on again.
                GameObject socket = kit.Ball(door, "Socket " + i, "grey-dark", at, Vector3.one * 0.26f);
                GameObject lamp = kit.Ball(door, "Lamp " + i, lamps[i], at + new Vector3(0f, 0f, -0.04f), Vector3.one * 0.3f);
                Shows(kit, socket, needs[i], new[] { lamp }, null);
            }
            return open;
        }
    }
}

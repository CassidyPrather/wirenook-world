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
        };

        /// <summary>
        /// The dungeon, north of the plaza. Its door is boarded up and nothing says why that is not
        /// the end of it. Inside, a room of three puzzles one person can each do alone, then a
        /// hall of three that need more than one, then the vault. Every puzzle is a skill check or
        /// a few of them, and each shows a different thing a check can do; docs/DUNGEON.md has
        /// the solution.
        /// </summary>
        private static void Dungeon(WorldKit kit, GameObject world)
        {
            GameObject dungeon = kit.Node(world, "Dungeon", new Vector3(0f, 0f, 13f));
            var checks = new List<SkillCheck>();
            kit.Lit("dungeon-wall", Color.white, "contour", 0f, new Vector2(3f, 1.5f));
            kit.Lit("dungeon-floor", Color.white, "dots", 0f, new Vector2(24f, 24f));
            kit.Lit("board-wood", Color.white, "planks", 0f, new Vector2(2f, 1f));

            // ---- the front, and the planks across the door ----
            Wall(kit, dungeon, "Front West", -5.1f, 0f, 7.8f, 0.4f);
            Wall(kit, dungeon, "Front East", 5.1f, 0f, 7.8f, 0.4f);
            kit.Box(dungeon, "Front Lintel", "dungeon-wall", new Vector3(0f, 3.5f, 0f), new Vector3(2.4f, 1.4f, 0.4f));
            kit.Card(dungeon, "Front Rabbit", kit.Picture("rabbit"), new Vector3(0f, 3.5f, -0.22f), new Vector2(1.2f, 1.2f));
            kit.Box(dungeon, "Floor", "dungeon-floor", new Vector3(0f, 0.03f, 14.2f), new Vector3(18.4f, 0.06f, 28.8f), default, false);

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
            Wall(kit, dungeon, "A West", -9f, 5.2f, 0.4f, 10.4f);
            Wall(kit, dungeon, "A East", 9f, 5.2f, 0.4f, 10.4f);
            Wall(kit, dungeon, "A North West", -5.1f, 10.4f, 7.8f, 0.4f);
            Wall(kit, dungeon, "A North East", 5.1f, 10.4f, 7.8f, 0.4f);
            kit.Box(dungeon, "A Lintel", "dungeon-wall", new Vector3(0f, 3.5f, 10.4f), new Vector3(2.4f, 1.4f, 0.4f));

            Hint(kit, dungeon, "Hint Thaw", "FROZEN SOLID", new Vector3(-8.7f, 2.4f, 5f), Facing(1f, 0f));
            Hint(kit, dungeon, "Hint Temper", "NOT TOO HOT.\nNOT TOO COLD.\nHOLD IT THERE.", new Vector3(8.7f, 2.6f, 5f), Facing(-1f, 0f));
            Hint(kit, dungeon, "Hint Steady", "STEADY HANDS", new Vector3(-4.5f, 2.4f, 10.1f), Facing(0f, -1f));
            Hint(kit, dungeon, "Hint Twin", "BOTH. AT ONCE.", new Vector3(0f, 3.3f, 12.4f), Facing(0f, -1f));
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

            // The inner door opens when all three are done, and shows which are.
            SkillCheck inner = Door(kit, dungeon, "Inner Door", 10.4f, new[] { thaw, temper, steady }, new[] { "glow-cyan", "glow-magenta", "glow-green" });
            checks.Add(inner);

            // ---- room B: three puzzles that take more than one ----
            Wall(kit, dungeon, "B West", -9f, 16.4f, 0.4f, 12f);
            Wall(kit, dungeon, "B East", 9f, 16.4f, 0.4f, 12f);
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

            // ---- the vault ----
            SkillCheck vault = Door(kit, dungeon, "Vault Door", 22.4f, new[] { twin, repair, gather }, new[] { "glow-orange", "glow-green", "glow-magenta" });
            checks.Add(vault);
            Wall(kit, dungeon, "Vault West", -4.2f, 25.6f, 0.4f, 6f);
            Wall(kit, dungeon, "Vault East", 4.2f, 25.6f, 0.4f, 6f);
            Wall(kit, dungeon, "Vault North", 0f, 28.6f, 8.8f, 0.4f);
            GameObject prize = kit.Node(dungeon, "Prize", new Vector3(0f, 0f, 26.6f));
            kit.Tube(prize, "Plinth Shadow", "violet", new Vector3(0.08f, 0.35f, 0.08f), new Vector3(1.4f, 0.7f, 1.4f));
            kit.Tube(prize, "Plinth", "ice", new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.8f, 1.4f), default, true);
            kit.Lit("gold", WorldArt.Colour("brass"), null, 0.35f).SetFloat("_Metallic", 0.8f);
            kit.Facet(prize, "Spatula Blade", "gold", new Vector3(0f, 1.75f, 0f), new Vector3(0.5f, 0.6f, 0.06f));
            kit.Tube(prize, "Spatula Handle", "gold", new Vector3(0f, 1.15f, 0f), new Vector3(0.07f, 0.7f, 0.07f));
            GameObject plaque = kit.Sign(dungeon, "Plaque", new Vector3(0f, 2.3f, 28.3f), new Vector2(4.2f, 1.3f), default, "banana");
            kit.Words(plaque, "Title", "THE GOLDEN SPATULA", new Vector3(0f, 0.32f, -0.03f), 0.26f, "ink");
            kit.Words(plaque, "About", "you got in. well done.\nthe grill has been on this whole time.", new Vector3(0f, -0.18f, -0.03f), 0.13f, "violet");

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
            kit.Box(stand, "Plinth", "lilac-3", new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 1f));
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
            GameObject door = kit.Node(dungeon, name, new Vector3(0f, 0f, z));
            var spec = Keyed(new CheckSpec { AdvanceRate = 20f, Latch = true });
            for (int i = 0; i < needs.Length; i++)
            {
                spec.Need(TagGroup.AnyOf("@" + i));
                spec.Signal(SignalSpec.WhenComplete("@" + i));
            }

            // A master key has to be able to reach it: the check sits where the door's handle would be.
            SkillCheck open = kit.Check(kit.Node(door, "Check", new Vector3(0f, 1.3f, -0.3f)), spec, 0.5f, needs);
            GameObject slab = kit.Box(door, "Slab", "violet", new Vector3(0f, 1.4f, 0f), new Vector3(2.4f, 2.8f, 0.24f));
            kit.Card(slab, "Mark", kit.Picture("target"), new Vector3(0f, 0.05f, -0.52f), new Vector2(0.5f, 0.43f));
            var rise = kit.Udon<SkillMotion>(door);
            rise.check = open;
            rise.target = slab.transform;
            rise.turn = rise.size = false;
            rise.move = true;
            rise.fromPosition = new Vector3(0f, 1.4f, 0f);
            rise.toPosition = new Vector3(0f, 4.3f, 0f);
            rise.speed = 0.6f;
            kit.Done(rise);
            Voice(kit, open.gameObject, open, false);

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

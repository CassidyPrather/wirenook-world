using UnityEngine;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>The middle of the yard's floor. The yard is 19 m east to west and 20 m south to north.</summary>
        private static readonly Vector3 YardAt = new Vector3(-26.5f, 0f, 30f);

        // What the yard is cut to fit: the pieces a game master's avatar sets down
        // (Packages/net.wirenook.meta-avatar/Editor/Crypt/CryptPieces.cs in cass-avatar, 27 November 2026).
        // The pendulum hangs from 3.2 m, its housing reaches 3.34 m, its blade 2.62 m down and
        // 1.6 m to either side; the barricade is 2.1 m wide and 1.6 m tall; the chest 0.7 m by
        // 0.45 m; the rift 1.7 m tall, 0.84 m wide, its middle 1.45 m up.
        private const float BeamUnder = 3.36f;
        private const float BarricadeGap = 2.2f;

        /// <summary>
        /// The game master's yard, west of the dungeon and north of the campfire: a place made to
        /// set a game out in, for the avatars on the pedestals round the corner. Everything in it
        /// is there for something those avatars put down, and everything has a collider, because
        /// they are put down by pointing at the world:
        ///
        /// - a lane up the east side, walled in: across its mouth a wall with a gap the barricade's
        ///   width; half way up it a beam at the height the pendulum hangs from, with a walkway
        ///   under it that the blade sweeps; at its end a plinth for the chest;
        /// - behind a screen beside the lane, out of sight of all of that, a ledge to leave the key on;
        /// - a dark, roofed bay in the north-west for the rift to hang in and be walked round;
        /// - open floor in the south with a dais, steps, pillars, a low wall and clutter, because a
        ///   zone marker draws its dashes where things cross the edge of its sphere, and bare
        ///   paving crosses it only in one ring;
        /// - a table with six seats in the south-west, for dice and notices.
        ///
        /// Positions below are metres from the middle of the floor, x east and z north.
        /// </summary>
        private static void Yard(WorldKit kit, GameObject world)
        {
            GameObject yard = kit.Node(world, "Yard", YardAt);
            kit.Box(yard, "Floor", "dungeon-floor", new Vector3(0f, 0.03f, 0f), new Vector3(19f, 0.06f, 20f));
            kit.Stone("yard-dark", "bricks", 0.5f, "grey-mid");
            string block = kit.Grain("grey-mid"), pale = kit.Grain("lilac-0");

            // The way in from the forecourt, past the mirror and the campfire, to the south-east corner.
            kit.Box(world, "Yard Path South", "plaza", new Vector3(-15.9f, 0.012f, 12.2f), new Vector3(5.4f, 0.024f, 2f), default, false);
            kit.Box(world, "Yard Path", "plaza", new Vector3(-17.6f, 0.012f, 16.2f), new Vector3(2f, 0.024f, 8f), default, false);

            // A low wall round it, with a way in at the south-east corner and another towards the campfire.
            YardWall(kit, yard, "Wall South West", -5.75f, -10f, 7.5f, 0.4f, 1.1f);
            YardWall(kit, yard, "Wall South", 3.7f, -10f, 7.4f, 0.4f, 1.1f);
            YardWall(kit, yard, "Wall West", -9.5f, -3f, 0.4f, 14.4f, 1.1f);
            YardWall(kit, yard, "Wall North", 0.3f, 10f, 8.2f, 0.4f, 1.1f);
            YardWall(kit, yard, "Wall East", 9.5f, -4.9f, 0.4f, 10.6f, 1.1f);

            // ---- the lane: barricade, pendulum, chest ----
            const float lane = 7f;
            YardWall(kit, yard, "Lane West", 4.4f, 5.2f, 0.4f, 10f, 2.6f);
            YardWall(kit, yard, "Lane East", 9.5f, 5.2f, 0.4f, 10f, 2.6f);
            YardWall(kit, yard, "Lane End", 6.95f, 10f, 5.5f, 0.4f, 2.6f);
            float half = BarricadeGap * 0.5f;
            YardWall(kit, yard, "Lane Mouth West", (4.2f + lane - half) * 0.5f, 0.4f, lane - half - 4.2f, 0.4f, 2.6f);
            YardWall(kit, yard, "Lane Mouth East", (9.7f + lane + half) * 0.5f, 0.4f, 9.7f - lane - half, 0.4f, 2.6f);

            // The pendulum's gate: two posts and a beam whose underside the housing tucks under.
            const float gate = 4.4f;
            kit.Box(yard, "Gate Post West", pale, new Vector3(4.85f, 1.85f, gate), new Vector3(0.5f, 3.7f, 0.5f));
            kit.Box(yard, "Gate Post East", pale, new Vector3(9.05f, 1.85f, gate), new Vector3(0.5f, 3.7f, 0.5f));
            kit.Box(yard, "Gate Beam", "board-wood", new Vector3(lane, BeamUnder + 0.16f, gate), new Vector3(5.2f, 0.32f, 0.5f));
            // The walkway under it is the only way through: a block either side, low enough for the blade to pass over.
            kit.Box(yard, "Gate Block West", block, new Vector3(5.3f, 0.25f, gate), new Vector3(1.4f, 0.5f, 3.2f));
            kit.Box(yard, "Gate Block East", block, new Vector3(8.7f, 0.25f, gate), new Vector3(1.4f, 0.5f, 3.2f));
            kit.Box(yard, "Gate Mark", "carpet", new Vector3(lane, 0.065f, gate), new Vector3(0.5f, 0.012f, 0.5f), default, false);
            foreach (float x in new[] { 4.85f, 9.05f })
            {
                GameObject torch = kit.Prop(yard, x < lane ? "Gate Torch West" : "Gate Torch East", "torch", new Vector3(x, 2.2f, gate - 0.25f));
                Crackle(kit, torch, x < lane ? 0 : 1);
            }

            // The chest's plinth at the lane's end.
            kit.Box(yard, "Chest Plinth Shadow", "violet", new Vector3(lane + 0.07f, 0.28f, 8.67f), new Vector3(1.4f, 0.56f, 1f), default, false);
            kit.Box(yard, "Chest Plinth", pale, new Vector3(lane, 0.3f, 8.6f), new Vector3(1.4f, 0.6f, 1f));

            // Behind a screen west of the lane: a ledge for the key. Nothing in the lane or on the floor sees it.
            YardWall(kit, yard, "Key Screen", 3.2f, 6.3f, 2f, 0.3f, 1.9f);
            YardWall(kit, yard, "Key Screen Side", 2.05f, 7.2f, 0.3f, 2.1f, 1.9f);
            kit.Box(yard, "Key Ledge", block, new Vector3(3.5f, 0.4f, 8.9f), new Vector3(1.2f, 0.8f, 0.9f));
            kit.Prop(yard, "Key Barrel", "barrel", new Vector3(2.7f, 0f, 7f), new Vector3(0f, 30f, 0f), 0.9f, true);

            // ---- the bay for the rift: dark walls, a roof, room to walk all the way round ----
            GameObject bay = kit.Node(yard, "Bay", new Vector3(-6.55f, 0f, 7f));
            kit.Box(bay, "Wall West", "yard-dark", new Vector3(-2.75f, 1.7f, 0f), new Vector3(0.4f, 3.4f, 6f));
            kit.Box(bay, "Wall East", "yard-dark", new Vector3(2.75f, 1.7f, 0f), new Vector3(0.4f, 3.4f, 6f));
            kit.Box(bay, "Wall North", "yard-dark", new Vector3(0f, 1.7f, 2.8f), new Vector3(5.9f, 3.4f, 0.4f));
            kit.Box(bay, "Roof", "yard-dark", new Vector3(0f, 3.5f, 0f), new Vector3(5.9f, 0.2f, 6f));
            kit.Box(bay, "Floor", "yard-dark", new Vector3(0f, 0.065f, -0.1f), new Vector3(5.1f, 0.012f, 5.4f), default, false);
            kit.Box(bay, "Mark", "carpet", new Vector3(0f, 0.075f, 0f), new Vector3(0.5f, 0.012f, 0.5f), default, false);
            GameObject shard = kit.Prop(bay, "Crystal West", "crystal-lavender", new Vector3(-2.1f, 0f, 2.1f), new Vector3(0f, 40f, 0f), 0.9f);
            kit.Halo(shard, "Glow", "glow-lavender", new Vector3(0f, 0.09f, 0f), 2.6f, new Vector3(90f, 0f, 0f), 0.6f);
            shard = kit.Prop(bay, "Crystal East", "crystal-magenta", new Vector3(2.1f, 0f, 2.2f), new Vector3(0f, 200f, 0f), 0.7f);
            kit.Halo(shard, "Glow", "glow-magenta", new Vector3(0f, 0.09f, 0f), 2.6f, new Vector3(90f, 0f, 0f), 0.6f);

            // ---- open floor: things for a zone's edge to cross ----
            kit.Box(yard, "Dais", block, new Vector3(1.2f, 0.2f, -4.6f), new Vector3(4.2f, 0.4f, 3f));
            kit.Box(yard, "Dais Step", block, new Vector3(1.2f, 0.1f, -6.4f), new Vector3(4.2f, 0.2f, 0.6f));
            kit.Box(yard, "Dais Step West", block, new Vector3(-1.2f, 0.1f, -4.6f), new Vector3(0.6f, 0.2f, 3f));
            kit.Prop(yard, "Pillar West", "pillar", new Vector3(-0.4f, 0.4f, -3.5f), default, 0.8f, true);
            kit.Prop(yard, "Pillar East", "pillar", new Vector3(2.8f, 0.4f, -3.5f), default, 0.8f, true);
            kit.Prop(yard, "Pillar Stump", "pillar", new Vector3(3.2f, 0f, -8.2f), new Vector3(0f, 22f, 0f), new Vector3(0.9f, 0.34f, 0.9f), true);
            YardWall(kit, yard, "Low Wall", 5.2f, -6.5f, 0.4f, 2.6f, 0.9f);
            kit.Prop(yard, "Crate", "crate", new Vector3(0.9f, 0f, -1.6f), new Vector3(0f, 12f, 0f), 1f, true);
            kit.Prop(yard, "Crate Small", "crate", new Vector3(1.7f, 0f, -1.4f), new Vector3(0f, 40f, 0f), 0.7f, true);
            kit.Prop(yard, "Barrel", "barrel", new Vector3(0.3f, 0f, -0.9f), new Vector3(0f, 70f, 0f), 1f, true);
            kit.Prop(yard, "Rubble", "rubble", new Vector3(2.4f, 0f, -8.9f), new Vector3(0f, 80f, 0f), 1.1f);

            // ---- a table for the players ----
            GameObject table = kit.Node(yard, "Table", new Vector3(-6f, 0f, -5.4f));
            kit.Prop(table, "Top", "table", Vector3.zero, default, 1f, true);
            for (int i = 0; i < 6; i++)
            {
                float bearing = i * 60f, angle = bearing * Mathf.Deg2Rad;
                // A stool's seat looks at the table: its own +Z is turned to point inwards.
                GameObject stool = kit.Node(table, "Stool " + i, new Vector3(Mathf.Sin(angle) * 1.65f, 0f, Mathf.Cos(angle) * 1.65f), new Vector3(0f, bearing + 180f, 0f));
                kit.Prop(stool, "Wood", "stool", Vector3.zero, default, 1f, true);
                Sit(kit, stool, "Seat", new Vector3(0f, 0.44f, 0f), default);
            }

            LanternPost(kit, yard, "Lantern Table", new Vector3(-8.7f, 0.06f, -8.9f));
            LanternPost(kit, yard, "Lantern Way In", new Vector3(6.6f, 0.06f, -9.2f));
            LanternPost(kit, yard, "Lantern Floor", new Vector3(-2.6f, 0.06f, 0.6f));
            LanternPost(kit, yard, "Lantern Lane", new Vector3(3.6f, 0.06f, 1.4f));

            LanternPost(kit, yard, "Lantern North", new Vector3(0.2f, 0.06f, 9.2f));
            LanternPost(kit, yard, "Lantern East", new Vector3(9.05f, 0.06f, -4.5f));
            LanternPost(kit, yard, "Lantern Camp Gap", new Vector3(0.6f, 0.06f, -9.3f));
            LanternPost(kit, yard, "Lantern Bay", new Vector3(-9f, 0.06f, 2.9f));

            // The two tall walls that face the open floor carry torches and banners: the lane's
            // west wall, and the bay's east wall from outside. Nothing is lit inside the bay.
            (string name, Vector3 at, Vector3 angles)[] lit =
            {
                ("Torch Lane South", new Vector3(4.19f, 2.25f, 1.6f), Facing(-1f, 0f)),
                ("Torch Lane North", new Vector3(4.19f, 2.25f, 4.6f), Facing(-1f, 0f)),
                ("Torch Bay South", new Vector3(-3.59f, 2.25f, 5.6f), Facing(1f, 0f)),
                ("Torch Bay North", new Vector3(-3.59f, 2.25f, 8.6f), Facing(1f, 0f)),
                ("Torch Mouth West", new Vector3(5.05f, 2.1f, 0.19f), Vector3.zero),
                ("Torch Mouth East", new Vector3(8.9f, 2.1f, 0.19f), Vector3.zero),
            };
            for (int i = 0; i < lit.Length; i++)
            {
                GameObject torch = kit.Prop(yard, lit[i].name, "torch", lit[i].at, lit[i].angles);
                kit.Halo(torch, "Glow", "glow-orange", new Vector3(0f, 0.15f, -0.015f), i < 4 ? 3f : 1.5f, default, 0.85f);
                if (i % 2 == 0) Crackle(kit, torch, i / 2);
            }

            (string name, Vector3 at, Vector3 angles)[] hung =
            {
                ("Banner Lane", new Vector3(4.19f, 2.62f, 3.1f), Facing(-1f, 0f)),
                ("Banner Bay", new Vector3(-3.59f, 3.35f, 6.9f), Facing(1f, 0f)),
            };
            foreach ((string name, Vector3 at, Vector3 angles) in hung)
            {
                GameObject banner = kit.Prop(yard, name, "banner", at, angles);
                kit.Card(banner, "Rabbit", kit.Picture("rabbit"), new Vector3(0f, -0.62f, -0.06f), new Vector2(0.62f, 0.62f));
            }

            // Things at the edges, clear of the open floor.
            kit.Prop(yard, "Edge Shelf", "shelf", new Vector3(-3.59f, 0.06f, 4.6f), Facing(1f, 0f), 1f, true);
            kit.Prop(yard, "Edge Barrel", "barrel", new Vector3(-2.9f, 0.06f, 9.2f), new Vector3(0f, 25f, 0f), 1f, true);
            kit.Prop(yard, "Edge Crate", "crate", new Vector3(-2.2f, 0.06f, 9.3f), new Vector3(0f, 10f, 0f), 0.9f, true);
            kit.Prop(yard, "Edge Crate High", "crate", new Vector3(-2.25f, 0.69f, 9.3f), new Vector3(0f, 32f, 0f), 0.6f, true);
            kit.Prop(yard, "Edge Barrels", "barrel", new Vector3(-8.8f, 0.06f, -0.6f), new Vector3(0f, 60f, 0f), 1f, true);
            kit.Prop(yard, "Edge Barrels B", "barrel", new Vector3(-8.75f, 0.06f, 0.2f), new Vector3(0f, 110f, 0f), 0.85f, true);
            kit.Prop(yard, "Edge Crates", "crate", new Vector3(8.7f, 0.06f, -6.6f), new Vector3(0f, 5f, 0f), 1f, true);
            GameObject glint = kit.Prop(yard, "Edge Crystal", "crystal-cyan", new Vector3(1.6f, 0.06f, 9.2f), new Vector3(0f, 75f, 0f), 0.8f);
            kit.Halo(glint, "Glow", "glow-cyan", new Vector3(0f, 0.09f, 0f), 2.6f, new Vector3(90f, 0f, 0f), 0.6f);
            kit.Prop(yard, "Edge Mushrooms", "mushroom-magenta", new Vector3(-8.9f, 0.06f, -4.2f), new Vector3(0f, 100f, 0f), 1.5f);
            kit.Prop(yard, "Edge Mushrooms B", "mushroom-cyan", new Vector3(8.9f, 0.06f, -8.6f), new Vector3(0f, 200f, 0f), 1.4f);

            // One sign, at the way in.
            GameObject sign = kit.Sign(yard, "Sign", new Vector3(6.2f, 1.9f, -10.3f), new Vector2(1.9f, 0.9f), Facing(0f, -1f), "lavender");
            kit.Words(sign, "Title", "THE YARD", new Vector3(0f, 0.22f, -0.03f), 0.22f, "ink");
            kit.Words(sign, "About", "for setting a game out.\na lane to bar and to swing a blade across,\na dark bay, a table, and a floor with things on it.", new Vector3(0f, -0.16f, -0.03f), 0.065f, "violet");
            kit.Tube(yard, "Sign Post", "ink", new Vector3(6.2f, 0.75f, -10.26f), new Vector3(0.09f, 1.5f, 0.09f));
        }

        /// <summary>A wall of the dungeon's brick standing on the yard's floor, given by its middle, its footprint and its height.</summary>
        private static void YardWall(WorldKit kit, GameObject yard, string name, float x, float z, float width, float depth, float height)
        {
            kit.Box(yard, name, "dungeon-wall", new Vector3(x, 0.06f + height * 0.5f, z), new Vector3(width, height, depth));
        }
    }
}

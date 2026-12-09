using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The range: how the contact tester is used (docs/RANGE.md), shown by ghost hands and the
    /// menu's own icons, with no words. An island of its own, away from everything, reached by a
    /// pad on the Tests island. Five lanes side by side, each played by a RangeLesson.
    /// </summary>
    public static partial class WorldBuild
    {
        internal static readonly Vector3 RangeAt = new Vector3(60f, 2f, -76f);
        internal static readonly Vector2 RangeSize = new Vector2(32f, 16f);

        private static void Range(WorldKit kit, GameObject world, GameObject tests)
        {
            GameObject range = Slab(kit, world, "Range", RangeAt, RangeSize, "site-floor");

            // The way there and back.
            var padShape = new Shape();
            padShape.Prism(16, Vector3.zero, 0.7f, 0.7f, 0.04f, "glow-cyan", 1f);
            Mesh pad = padShape.Save("range-pad");
            Transform arriveRange = Arrival(kit, range, "Arrive", new Vector3(0f, 0.05f, -5.6f), 0f).transform;
            Transform arriveTests = Arrival(kit, tests, "Arrive From Range", new Vector3(-31f, 0.05f, -7.5f), 90f).transform;
            GameObject there = kit.Drawn(tests, "Range Pad", pad, kit.PropMaterial(), new Vector3(-31f, 0f, -10f));
            GameObject back = kit.Drawn(range, "Pad", pad, kit.PropMaterial(), new Vector3(0f, 0f, -7.2f));
            foreach (GameObject each in new[] { there, back })
            {
                var trigger = kit.Get<BoxCollider>(each);
                trigger.isTrigger = true;
                trigger.center = new Vector3(0f, 0.5f, 0f);
                trigger.size = new Vector3(1.2f, 1f, 1.2f);
            }
            PortalTo(kit, there, arriveRange, true);
            PortalTo(kit, back, arriveTests, true);
            Picture(kit, tests, "Range Sign", "range/tester", new Vector3(-31f, 1.6f, -11.2f), 0.7f, new Vector3(0f, 0f, 0f));

            string[][] icons =
            {
                new[] { "contacts", "tester", "tester" },
                new[] { "tester-fire" },
                new[] { "tester-fire" },
                new[] { "trait-ammunition" },
                new[] { "shot-dart", "shot-floater", "shot-lob" },
            };
            Material ghost = kit.PropMaterial();
            Mesh palm = Part("range-palm", s => s.Box(new Vector3(0f, 0f, 0.05f), new Vector3(0.09f, 0.03f, 0.1f), "violet", 0.5f));
            Mesh finger = Part("range-finger", s => s.Box(new Vector3(0f, 0f, 0.04f), new Vector3(0.018f, 0.02f, 0.08f), "violet", 0.5f));
            Mesh thumbShape = Part("range-thumb", s => s.Box(new Vector3(0.03f, 0f, 0.025f), new Vector3(0.02f, 0.015f, 0.06f), "violet", 0.5f));
            Mesh toolShape = Part("range-tool", s =>
            {
                s.Box(new Vector3(0f, 0.035f, 0.05f), new Vector3(0.024f, 0.05f, 0.16f), "lavender");
                s.Box(new Vector3(0f, 0.035f, 0.14f), new Vector3(0.02f, 0.02f, 0.03f), "magenta", 1f);
            });
            Mesh pipShape = Part("range-pip", s => s.Box(Vector3.zero, new Vector3(0.005f, 0.005f, 0.008f), "glow-green", 1f));
            Mesh pouchShape = Part("range-pouch", s => s.Box(Vector3.zero, new Vector3(0.12f, 0.15f, 0.07f), "wood-dark"));
            Mesh dartShape = Part("range-dart", s =>
            {
                s.Box(Vector3.zero, new Vector3(0.025f, 0.025f, 0.14f), "magenta", 1f);
                s.Box(new Vector3(0f, 0f, -0.07f), new Vector3(0.06f, 0.06f, 0.02f), "pink", 0.5f);
            });

            for (int lane = 0; lane < 5; lane++)
            {
                float x = -12f + lane * 6f;
                GameObject holder = kit.Node(range, "Lane " + (lane + 1), new Vector3(x, 0f, 0f));
                kit.Box(holder, "Stripe", kit.Grain("lavender", WorldKit.LiftRaised), new Vector3(0f, 0.01f, 0.5f), new Vector3(0.12f, 0.02f, 13f), default, false);

                // The ghost: a hand four times life size, at eye height, seen from behind, in violet so
                // that it shows against the pale sky behind it; its
                // pouch hangs low enough to reach and clear of the floor.
                GameObject body = kit.Node(holder, "Ghost", new Vector3(-0.6f, 1.65f, -3.5f), default, Vector3.one * 4f);
                GameObject hand = kit.Drawn(body, "Hand", palm, ghost, Vector3.zero);
                var pivots = new Transform[4];
                for (int f = 0; f < 4; f++)
                {
                    GameObject pivot = kit.Node(hand, "Finger " + f, new Vector3(-0.033f + f * 0.022f, 0f, 0.1f));
                    kit.Drawn(pivot, "Bone", finger, ghost, Vector3.zero);
                    pivots[f] = pivot.transform;
                }
                GameObject thumb = kit.Node(hand, "Thumb", new Vector3(-0.054f, 0f, 0.03f), new Vector3(0f, -30f, 0f));
                kit.Drawn(thumb, "Bone", thumbShape, ghost, Vector3.zero);
                // Held between the index and middle fingers, its top in the middle of the hand.
                GameObject tool = kit.Drawn(hand, "Tool", toolShape, ghost, new Vector3(0f, -0.06f, 0.02f));
                var pips = new Renderer[6];
                // The rounds left, two rows of three on the tool's back, below the palm, where
                // someone standing behind the hand sees them.
                for (int p = 0; p < 6; p++)
                    pips[p] = kit.Drawn(tool, "Pip " + p, pipShape, ghost, new Vector3(-0.007f + (p % 3) * 0.007f, 0.038f - (p / 3) * 0.012f, -0.034f)).GetComponent<MeshRenderer>();
                GameObject pouch = kit.Drawn(body, "Pouch", pouchShape, ghost, new Vector3(0.1f, -0.33f, -0.08f));
                Picture(kit, pouch, "Mark", "range/trait-ammunition", new Vector3(0f, 0f, -0.036f), 0.1f, default);
                GameObject dart = kit.Drawn(holder, "Shot", dartShape, ghost, new Vector3(0f, 1.4f, 0f), default, Vector3.one * 2f);
                dart.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                // The target on its backstop, the floater's end, and the lob's ring.
                kit.Box(holder, "Backstop", kit.Grain("lilac-1"), new Vector3(0f, 1.4f, 6.4f), new Vector3(2.6f, 2.8f, 0.3f));
                GameObject board = kit.Card(holder, "Board", kit.Picture("target"), new Vector3(0f, 1.6f, 6.24f), new Vector2(1.2f, 1.2f));
                GameObject floaterEnd = kit.Node(holder, "Floater End", new Vector3(0f, 1.9f, 3.5f));
                GameObject ring = kit.Node(holder, "Ring", new Vector3(0f, 0.06f, 4f));
                var ringShape = new Shape();
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f, b = (i + 1) * Mathf.PI * 2f / 16f;
                    Vector3 da = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), db = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
                    ringShape.Face(new[] { da * 0.55f, db * 0.55f, db * 0.7f, da * 0.7f }, Vector3.down, "magenta", 0.8f);
                }
                kit.Drawn(ring, "Shown", ringShape.Save("range-ring"), kit.PropMaterial(), Vector3.zero);

                // The lesson's icons, on a board to the lane's left, facing the visitor.
                GameObject sign = kit.Node(holder, "Icons", new Vector3(-2.2f, 0f, -2.2f));
                kit.Box(sign, "Post", kit.Grain("violet"), new Vector3(0f, 0.8f, 0.06f), new Vector3(0.1f, 1.6f, 0.1f));
                var lit = new Transform[icons[lane].Length];
                for (int i = 0; i < icons[lane].Length; i++)
                {
                    float across = (i - (icons[lane].Length - 1) * 0.5f) * 0.62f;
                    lit[i] = Picture(kit, sign, "Icon " + i, "range/" + icons[lane][i], new Vector3(across, 1.95f, 0f), 0.55f, default).transform;
                }

                var play = kit.Udon<RangeLesson>(holder);
                play.lesson = lane + 1;
                play.period = lane == 3 ? 8f : 7f;
                play.hand = hand.transform;
                play.fingers = pivots;
                play.thumb = thumb.transform;
                play.tool = tool.transform;
                play.pouch = pouch.transform;
                play.pips = pips;
                play.shot = dart.transform;
                play.board = board.transform;
                play.floaterEnd = floaterEnd.transform;
                play.ring = ring.transform;
                play.icons = lit;
                kit.Done(play);
            }
        }

        private static Mesh Part(string name, System.Action<Shape> build)
        {
            var shape = new Shape();
            build(shape);
            return shape.Save(name);
        }

        /// <summary>A cut-out picture standing upright, facing -Z where it is put, its height given and its width as its own.</summary>
        private static GameObject Picture(WorldKit kit, GameObject parent, string name, string picture, Vector3 at, float height, Vector3 angles, float scale = 1f)
        {
            Texture2D shown = WorldArt.Load(picture);
            float width = shown != null ? height * shown.width / shown.height : height;
            return kit.Card(parent, name, kit.Picture(picture), at, new Vector2(width, height) * scale, angles);
        }
    }
}

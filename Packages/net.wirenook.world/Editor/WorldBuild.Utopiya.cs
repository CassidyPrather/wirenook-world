using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// /arms-derby/ as an island, in its own theme (static/lancer/utopiya.css): the pages' black,
    /// a grid that drifts behind the page as the page's background does, and the page itself: its
    /// crimson heading and the grey block of the invitation, in the page's own words. Off the
    /// VRChat island's south side, as the home page lists the two pages together.
    ///
    /// The back of the wall faces out over nothing, toward the theater: there, in the same theme,
    /// /omninet-elegy/, which the site lists nowhere, has its heading and its first word.
    /// </summary>
    public static partial class WorldBuild
    {
        internal static readonly Vector3 UtopiyaAt = new Vector3(-56f, 0f, -34f);
        internal static readonly Vector2 UtopiyaSize = new Vector2(24f, 16f);

        private const string ArmsDerbyFrom = "From: volunteers@freeomninetdomains.un";
        private const string ArmsDerbyTo = "To: LL3PilotsPlatinumTierMailingList@realuseridforcheap.cc";
        private const string ArmsDerbyGreeting = "Greetings, ${CANDIDATE_NAME}!";
        private const string ArmsDerbyHonour =
            "It is our esteemed honor to inform you that, you, ${CANDIDATE_NAME}, have been personally selected for an all-expenses paid vacation to the KARAKORAM LINE!";
        private const string ArmsDerbySights =
            "While there, you'll see the sights of desert citadels, state-of-the-art metalworks, civilization, and even 100% REAL vegetation, and best of all, you'll be placed in a simulation chamber to test out a brand new line of top secret mech weapons before they hit the open market!";
        private const string ArmsDerbyClose = "${DISCLAIMER_LEGAL} ${SIGNATURE}";

        private static void Utopiya(WorldKit kit, GameObject world)
        {
            kit.Stone("utopiya-floor", "utopiya-grid", 0.25f, null, WorldKit.LiftPaving);
            GameObject island = Slab(kit, world, "Utopiya", UtopiyaAt, UtopiyaSize, "utopiya-floor",
                new[] { new Vector3(0f, 0f, UtopiyaSize.y * 0.5f) });
            Bridge(kit, world, "Bridge Utopiya",
                new Vector3(UtopiyaAt.x, VrchatAt.y, VrchatAt.z - VrchatSize.y * 0.5f),
                new Vector3(UtopiyaAt.x, UtopiyaAt.y, UtopiyaAt.z + UtopiyaSize.y * 0.5f));

            // The wall at the south edge, and on its face the grid, drifting up and to the left as
            // the page's does (600 s for 3000 px there; a few centimetres a second here).
            const float wallZ = -6.6f, wallDepth = 0.3f;
            kit.Box(island, "Wall", kit.Grain("utopiya-black"), new Vector3(0f, 4f, wallZ), new Vector3(20f, 8f, wallDepth));
            Material drifting = kit.Pane("utopiya-drift", Color.white, "utopiya-grid", (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true,
                0f, false, new Vector2(5f, 2f), new Vector2(0.01f, -0.01f));
            kit.Card(island, "Grid", drifting, new Vector3(0f, 4f, wallZ + wallDepth * 0.5f + 0.03f), new Vector2(20f, 8f), new Vector3(0f, 180f, 0f));

            // The page: a black column with the heading across its top and the invitation under it.
            GameObject page = kit.Sign(island, "Arms Derby", new Vector3(0f, 3.6f, -5.4f), new Vector2(8f, 5.4f), new Vector3(0f, 180f, 0f), "utopiya-black");
            Plain(kit, page, "Heading", "utopiya", new Vector3(0f, 2.25f, -0.027f), new Vector3(7.6f, 0.6f, 0.004f));
            kit.Words(page, "Title", "Утопия: Arms Derby", new Vector3(-3.6f, 2.25f, -0.03f), 0.34f, "white", default, TextAnchor.MiddleLeft);
            Plain(kit, page, "Quote", "utopiya-block", new Vector3(0f, -0.35f, -0.027f), new Vector3(7.6f, 4.3f, 0.004f));
            const float left = -3.55f, line = 0.16f;
            kit.Words(page, "From", ArmsDerbyFrom, new Vector3(left, 1.5f, -0.03f), line, "utopiya-ink", default, TextAnchor.MiddleLeft);
            kit.Words(page, "To", ArmsDerbyTo, new Vector3(left, 1.25f, -0.03f), line, "utopiya-ink", default, TextAnchor.MiddleLeft);
            kit.Words(page, "Greeting", ArmsDerbyGreeting, new Vector3(left, 0.85f, -0.03f), line, "utopiya-ink", default, TextAnchor.MiddleLeft);
            kit.Words(page, "Honour", ArmsDerbyHonour, new Vector3(left, 0.35f, -0.03f), line, "utopiya-ink", default, TextAnchor.MiddleLeft, 84);
            kit.Words(page, "Sights", ArmsDerbySights, new Vector3(left, -0.55f, -0.03f), line, "utopiya-ink", default, TextAnchor.MiddleLeft, 84);
            kit.Words(page, "Close", ArmsDerbyClose, new Vector3(left, -1.6f, -0.03f), line, "utopiya-ink", default, TextAnchor.MiddleLeft);
            foreach (float side in new[] { -3.4f, 3.4f })
            {
                kit.Box(island, "Leg " + (side < 0f ? "West" : "East"), kit.Grain("utopiya-black"), new Vector3(side, 0.43f, -5.38f), new Vector3(0.14f, 0.86f, 0.14f));
            }

            // The back of the wall: the elegy, for whoever looks back from far off.
            float back = wallZ - wallDepth * 0.5f;
            Plain(kit, island, "Elegy Heading", "utopiya", new Vector3(0f, 6.4f, back - 0.02f), new Vector3(13f, 1.3f, 0.04f));
            kit.Words(island, "Elegy Title", "Утопия: Omninet Elegy", new Vector3(0f, 6.4f, back - 0.045f), 0.8f, "white");
            kit.Words(island, "Elegy", "Silence...", new Vector3(0f, 4.4f, back - 0.02f), 0.7f, "utopiya-block");
        }

        /// <summary>A panel in one of the page's flat colours, unlit as a page is, laid over what it is on.</summary>
        private static void Plain(WorldKit kit, GameObject parent, string name, string colour, Vector3 position, Vector3 size)
        {
            GameObject panel = kit.Box(parent, name, colour, position, size, default, false);
            panel.GetComponent<MeshRenderer>().sharedMaterial = kit.Flat(colour, WorldKit.LiftPicture);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The world as wirenook.net: every area is a page of the site, and every page is an island
    /// floating in a sky. This part is the home page, the things that drift by, and the pages that
    /// are only a room with something in it. The map of them all is in WorldBuild.Map.cs.
    ///
    /// Coordinates are metres from the middle of the room: +x east, +z north.
    /// </summary>
    public static partial class WorldBuild
    {
        internal const float IndexRadius = 20f;
        internal const float WindowRadius = 5f;

        // ---- the Index ----

        /// <summary>
        /// The home page: the biggest island, a place to meet. A window onto the sky in its middle
        /// with the home page's pylon standing over it (a wire pyramid and a turning icosahedron),
        /// the logo hung in the sky to the north, seats, the campfire, the switch for night, and more
        /// gates than anywhere else.
        /// </summary>
        private static void Index(WorldKit kit, GameObject index)
        {
            string lilac = Floor(kit, "marble-lilac"), navy = Floor(kit, "marble-navy"), white = Floor(kit, "marble"), chips = Floor(kit, "terrazzo", "lilac-0");
            Island(kit, index, new[]
            {
                new Band(5.5f, navy), new Band(6f, white), new Band(8.6f, navy, white, 16), new Band(8.9f, navy), new Band(13.2f, chips), new Band(13.5f, navy),
                new Band(14.3f, lilac, navy, 48), new Band(14.6f, navy), new Band(18.4f, chips), new Band(18.7f, white), new Band(IndexRadius, navy),
            }, WindowRadius);
            Webring(kit, index);
            Camp(kit, index);
            Tools(kit, index);

            // The pylon: a wire pyramid standing on the window, the icosahedron turning over it.
            var pyramid = new Shape();
            float half = WindowRadius * 0.62f;
            var apex = new Vector3(0f, 4.2f, 0f);
            Vector3[] foot = { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
            for (int i = 0; i < 4; i++)
            {
                Strut(pyramid, foot[i], apex, 0.07f, "pink", 1.2f);
                Strut(pyramid, foot[i], foot[(i + 1) % 4], 0.07f, "pink", 1.2f);
                for (int step = 1; step <= 3; step++)
                {
                    float t = step / 4f;
                    Strut(pyramid, Vector3.Lerp(foot[i], apex, t), Vector3.Lerp(foot[(i + 1) % 4], apex, t), 0.05f, "pink", 1.2f);
                }
            }
            kit.Drawn(index, "Pylon", pyramid.Save("pylon"), kit.PropMaterial(), Vector3.zero);
            GameObject turning = kit.Node(index, "Pylon Top", new Vector3(0f, 6.1f, 0f));
            kit.Drawn(turning, "Icosahedron", Icosahedron(), kit.PropMaterial(), Vector3.zero);
            var spin = kit.Udon<Spin>(turning);
            spin.degrees = new Vector3(7f, 23f, 0f);
            spin.bob = 0.18f;
            spin.bobRate = 0.7f;
            kit.Done(spin);

            // The logo in the sky to the north, glowing, facing whoever arrives.
            Material logo = kit.Pane("site-logo", Color.white, "site/logo", (int)RenderQueue.Transparent, BlendMode.One, BlendMode.One, false, 0f, true);
            kit.Card(index, "Logo", logo, new Vector3(0f, 12f, 30f), new Vector2(14f, 14f));

            AttendeeGuide(kit, index);

            // The home page's "Index" panel opens on a poem; here it is cut in a tablet at the
            // north-west edge, facing the middle.
            Vector3 tabletAt = Edge(Vector3.zero, IndexRadius - 3f, 315f);
            GameObject tablet = kit.Sign(index, "Ozymandias", tabletAt + Vector3.up * 1.55f, new Vector2(2.3f, 2.3f), new Vector3(-6f, 315f, 0f), "lilac-4");
            kit.Words(tablet, "Poem", Ozymandias, new Vector3(0f, 0.04f, -0.03f), 0.1f, "ink");
            kit.Box(index, "Ozymandias Plinth", kit.Grain("lilac-3"), tabletAt + Vector3.up * 0.2f + Quaternion.Euler(0f, 315f, 0f) * Vector3.forward * 0.15f, new Vector3(2.6f, 0.4f, 0.7f), new Vector3(0f, 315f, 0f));

            // Arriving: on the south side, facing the pylon.
            kit.Node(index, "Spawn", new Vector3(0f, 0.05f, -12f));

            // The switch for night, by the spawn: the moon by day, the sun by night.
            GameObject stand = kit.Node(index, "Night Switch", new Vector3(2.6f, 0f, -12.6f), new Vector3(0f, 200f, 0f));
            kit.Tube(stand, "Post", "ink", new Vector3(0f, 0.55f, 0f), new Vector3(0.09f, 1.1f, 0.09f));
            GameObject moon = kit.Card(stand, "Moon", kit.Picture("moon"), new Vector3(0f, 1.35f, -0.02f), new Vector2(0.55f, 0.55f));
            GameObject sun = kit.Facet(stand, "Sun", "glow-warm", new Vector3(0f, 1.35f, 0f), Vector3.one * 0.42f);
            var press = kit.Get<SphereCollider>(stand);
            press.center = new Vector3(0f, 1.35f, 0f);
            press.radius = 0.35f;
            press.isTrigger = false;
            var flip = kit.Udon<NightSwitch>(stand);
            flip.dayNight = _dayNight;
            flip.dayFace = moon;
            flip.nightFace = sun;
            sun.SetActive(false);
            kit.Done(flip, "Night");

            // Seats in a ring, between the pylon and the edge, the north pair left out for the view.
            for (int i = 0; i < 6; i++)
            {
                float bearing = 60f + i * 48f, a = bearing * Mathf.Deg2Rad;
                Sofa(kit, index, "Seat " + i, new Vector3(Mathf.Sin(a) * 10.5f, 0f, Mathf.Cos(a) * 10.5f), new Vector3(0f, bearing, 0f));
            }
        }

        /// <summary>The scene's day and night, for what switches it or has to know.</summary>
        private static DayNight _dayNight;

        /// <summary>
        /// /attendee-guide/ beside where everyone arrives, opposite the night switch: a big event
        /// arrives here. The page's words, each step a panel; the page's screenshots are VRChat's
        /// and are not carried, so a step that led into one ends with a full stop here.
        /// </summary>
        private static void AttendeeGuide(WorldKit kit, GameObject index)
        {
            string[] steps =
            {
                "All settings are available in the main (expanded) menu.",
                "On the shield tab, set the \"shield level\" to \"normal\".",
                "On the cogwheel (settings) tab, in the Audio & Voice section, set tight limits for earmuffs to make it easier to hear the person you're talking to in noisy rooms.",
                "On the cogwheel (settings) tab, in the Avatar section, set tight limits for Avatar Optimizations and Avatar Culling.",
            };
            GameObject stand = kit.Node(index, "Attendee Guide", new Vector3(-3.4f, 0f, -12.2f), Facing(3.4f, -1.8f));
            foreach (float side in new[] { -0.9f, 0.9f })
                kit.Box(stand, "Leg " + (side < 0f ? "Left" : "Right"), kit.Grain("ink"), new Vector3(side, 0.42f, 0.1f), new Vector3(0.08f, 0.84f, 0.08f));
            GameObject board = kit.Sign(stand, "Board", new Vector3(0f, 1.5f, 0f), new Vector2(2.1f, 1.3f), new Vector3(6f, 0f, 0f), "ice");
            kit.Words(board, "Title", "VRChat Attendee's Guide for Large Events", new Vector3(0f, 0.53f, -0.03f), 0.085f, "ink");
            float[] at = { 0.33f, 0.16f, -0.1f, -0.42f };
            for (int i = 0; i < steps.Length; i++)
                kit.Words(board, "Step " + (i + 1), steps[i], new Vector3(-0.95f, at[i], -0.03f), 0.06f, "ink", default, TextAnchor.MiddleLeft, 56);
        }

        /// <summary>The poem the home page's "Index" panel opens on, as the site gives it (layouts/partials/home/ozymandias.html).</summary>
        private const string Ozymandias =
            "I met a traveller from an antique land\n" +
            "Who said: Two vast and trunkless legs of stone\n" +
            "Stand in the desart. Near them, on the sand,\n" +
            "Half sunk, a shattered visage lies, whose frown,\n" +
            "And wrinkled lip, and sneer of cold command,\n" +
            "Tell that its sculptor well those passions read\n" +
            "Which yet survive, stamped on these lifeless things,\n" +
            "The hand that mocked them and the heart that fed:\n" +
            "And on the pedestal these words appear:\n" +
            "\"My name is Ozymandias, King of Kings:\n" +
            "Look on my works, ye Mighty, and despair!\"\n" +
            "Nothing beside remains. Round the decay\n" +
            "Of that colossal wreck, boundless and bare\n" +
            "The lone and level sands stretch far away.\n" +
            "\n" +
            "\u2014 Percy Shelley, \"Ozymandias\", 1819 edition";

        /// <summary>A bench in the site's colours: a seat for two facing its -Z side (towards the middle, turned so).</summary>
        private static void Sofa(WorldKit kit, GameObject parent, string name, Vector3 at, Vector3 angles)
        {
            GameObject sofa = kit.Node(parent, name, at, angles);
            kit.Box(sofa, "Base", kit.Grain("blue"), new Vector3(0f, 0.2f, 0f), new Vector3(2.2f, 0.4f, 0.8f));
            kit.Box(sofa, "Cushion", kit.Grain("panel"), new Vector3(0f, 0.45f, -0.04f), new Vector3(2.1f, 0.1f, 0.7f), default, false);
            kit.Box(sofa, "Back", kit.Grain("blue"), new Vector3(0f, 0.65f, 0.34f), new Vector3(2.2f, 0.5f, 0.12f));
            for (int side = 0; side < 2; side++)
                Sit(kit, sofa, "Place " + side, new Vector3(side == 0 ? -0.5f : 0.5f, 0.5f, -0.05f), new Vector3(0f, 180f, 0f));
        }

        /// <summary>An icosahedron in pink wire, two metres across, as on the home page's pylon.</summary>
        private static Mesh Icosahedron()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var corners = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var shape = new Shape();
            float edge = 2f / Mathf.Sqrt(1f + t * t);
            for (int i = 0; i < corners.Length; i++)
            for (int j = i + 1; j < corners.Length; j++)
            {
                Vector3 a = corners[i].normalized, b = corners[j].normalized;
                if (Mathf.Abs(Vector3.Distance(a, b) - edge) < 0.01f) Strut(shape, a * 1.5f, b * 1.5f, 0.06f, "pink", 1.3f);
            }
            return shape.Save("icosahedron");
        }

        // ---- what drifts by ----

        /// <summary>
        /// Every now and then something floats by in the sky, drawn as the site draws what floats in
        /// its sky (dithered): the Stanford bunny, the home page's pictures (the grill, Poly Bunyn,
        /// the grid cone and square). Each crosses on a clock of its own, the same for everyone.
        /// </summary>
        private static void Drifters(WorldKit kit, GameObject things)
        {
            GameObject sky = kit.Node(things, "Drifting");
            Material dither = kit.Shaded("dither", "Wirenook/World/Dither");
            dither.SetColor("_Shadow", WorldArt.Colour("indigo"));
            dither.SetColor("_Light", WorldArt.Colour("ice"));
            dither.SetFloat("_Pixel", 2f);
            dither.SetFloat("_Manifold", 0f);
            dither.SetFloat("_Cull", (float)CullMode.Back);
            dither.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(dither);
            // The same, for what is beyond the shell.
            Material far = kit.Shaded("dither-sky", "Wirenook/World/Dither");
            far.CopyPropertiesFromMaterial(dither);
            InSky(far);

            // The bunny, the one in the round.
            GameObject bunny = kit.Node(sky, "Stanford Bunny");
            GameObject body = kit.Node(bunny, "Body", new Vector3(-140f, 24f, 60f), default, Vector3.one * 4f);
            kit.Get<MeshFilter>(body).sharedMesh = WorldProps.Get("stanford-bunny");
            MeshRenderer shown = kit.Get<MeshRenderer>(body);
            shown.sharedMaterial = far;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            Drift(kit, bunny, body.transform, new Vector3(-140f, 24f, 60f), new Vector3(140f, 30f, -20f), 360f, 150f, 0f, new Vector3(0f, 9f, 0f));

            // The site's floating pictures, as cards turning slowly.
            (string picture, Vector2 size, Vector3 from, Vector3 to, float period, float crossing, float offset)[] cards =
            {
                ("site/grill-dithered", new Vector2(15f, 10f), new Vector3(120f, 34f, 110f), new Vector3(-130f, 28f, 90f), 420f, 200f, 90f),
                ("site/poly-bunyn-dithered", new Vector2(9f, 9f), new Vector3(-100f, 18f, -120f), new Vector3(110f, 26f, -90f), 300f, 140f, 200f),
                ("site/grid-cone", new Vector2(14f, 14f), new Vector3(130f, 40f, -60f), new Vector3(-120f, 44f, -110f), 480f, 220f, 30f),
                ("site/grid-square", new Vector2(12f, 12f), new Vector3(-60f, 50f, 140f), new Vector3(70f, 46f, -140f), 540f, 240f, 330f),
            };
            for (int i = 0; i < cards.Length; i++)
            {
                GameObject holder = kit.Node(sky, "Picture " + i);
                Material picture = kit.Pane("drift-" + i, Color.white, cards[i].picture, (int)RenderQueue.AlphaTest, BlendMode.One, BlendMode.Zero, true, 0.5f, true);
                InSky(picture, 1);
                GameObject card = kit.Card(holder, "Body", picture, cards[i].from, cards[i].size);
                Drift(kit, holder, card.transform, cards[i].from, cards[i].to, cards[i].period, cards[i].crossing, cards[i].offset, new Vector3(0f, 4f, 0f));
            }
        }

        private static void Drift(WorldKit kit, GameObject holder, Transform body, Vector3 from, Vector3 to, float period, float crossing, float offset, Vector3 spin)
        {
            var drift = kit.Udon<Drifter>(holder);
            drift.body = body;
            drift.from = from;
            drift.to = to;
            drift.period = period;
            drift.crossing = crossing;
            drift.offset = offset;
            drift.bob = 0.8f;
            drift.spin = spin;
            kit.Done(drift);
        }

        /// <summary>
        /// The winter cabbages: three Calabi–Yau manifolds (degrees 3, 4 and 5) that drift by far out
        /// and high up, where nobody walking reaches, and must not be stared at (WinterCabbage).
        /// Each hums a dial tone that is heard only within a few metres of it.
        /// </summary>
        private static void Cabbages(WorldKit kit, GameObject things)
        {
            GameObject cabbages = kit.Node(things, "Winter Cabbages");
            AudioClip tone = WorldArt.DialTone();
            (int degree, Vector3 from, Vector3 to, float period, float crossing, float offset)[] paths =
            {
                (3, new Vector3(-90f, 38f, -70f), new Vector3(80f, 52f, 95f), 780f, 300f, 0f),
                (4, new Vector3(110f, 46f, 70f), new Vector3(-70f, 34f, -110f), 900f, 320f, 400f),
                (5, new Vector3(-120f, 30f, 120f), new Vector3(120f, 44f, 20f), 1020f, 360f, 700f),
            };
            for (int i = 0; i < paths.Length; i++)
            {
                Material skin = kit.Shaded("cabbage-" + paths[i].degree, "Wirenook/World/Dither");
                skin.SetColor("_Shadow", WorldArt.Colour("violet"));
                skin.SetColor("_Light", WorldArt.Colour("ice"));
                skin.SetFloat("_Pixel", 2f);
                skin.SetFloat("_Manifold", 1f);
                skin.SetFloat("_Turn", 45f);
                skin.SetFloat("_Sway", 40f);
                skin.SetFloat("_Rate", 0.2f + i * 0.05f);
                skin.SetFloat("_Cull", (float)CullMode.Off);
                InSky(skin, 2);

                GameObject body = kit.Node(cabbages, "Cabbage " + paths[i].degree, paths[i].from, default, Vector3.one * 7f);
                kit.Get<MeshFilter>(body).sharedMesh = WorldArt.Manifold(paths[i].degree, 9, 10);
                MeshRenderer shown = kit.Get<MeshRenderer>(body);
                shown.sharedMaterial = skin;
                shown.shadowCastingMode = ShadowCastingMode.Off;
                shown.receiveShadows = false;
                var touch = kit.Get<SphereCollider>(body);
                touch.isTrigger = true;
                touch.radius = 0.5f;

                var hum = kit.Get<AudioSource>(body);
                hum.clip = tone;
                hum.loop = true;
                hum.playOnAwake = true;
                hum.spatialBlend = 1f;
                hum.rolloffMode = AudioRolloffMode.Linear;
                hum.minDistance = 1.5f;
                hum.maxDistance = 9f;
                hum.volume = 0.35f;
                kit.Heard(hum);

                var cabbage = kit.Udon<WinterCabbage>(body);
                cabbage.body = body.transform;
                cabbage.shown = shown;
                cabbage.touch = touch;
                cabbage.hum = hum;
                cabbage.from = paths[i].from;
                cabbage.to = paths[i].to;
                cabbage.period = paths[i].period;
                cabbage.crossing = paths[i].crossing;
                cabbage.offset = paths[i].offset;
                cabbage.gaze = 7f;
                cabbage.stare = 2.5f;
                cabbage.fade = 1.4f;
                cabbage.touched = null;
                cabbage.touchedEvent = "CabbageTouched";
                kit.Done(cabbage);
            }
        }

        // ---- the other pages ----

        private const string LicensesOpening = "It is my goal, in everything I make, to maximize the availability of source code.";

        /// <summary>
        /// "Author: licence" for each line of CREDITS.md's table that is not Cassidy's own, each once,
        /// in the file's order: links become their text, and parentheses and backticks go.
        /// </summary>
        internal static List<string> Credits(string path)
        {
            string Clean(string text)
            {
                text = System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]*)\]\([^)]*\)", "$1");
                text = text.Replace("**", "").Replace("`", "");
                return System.Text.RegularExpressions.Regex.Replace(text, @"\s*\([^)]*\)", "").Trim();
            }

            var credits = new List<string>();
            foreach (string line in System.IO.File.ReadAllLines(path))
            {
                if (!line.StartsWith("| ", StringComparison.Ordinal) || line.StartsWith("| Asset", StringComparison.Ordinal) || line.StartsWith("| ---", StringComparison.Ordinal)) continue;
                string[] cells = line.Trim().Trim('|').Split(new[] { " | " }, StringSplitOptions.None);
                if (cells.Length < 4) continue;
                string[] authors = cells[cells.Length - 2].Split(';'), licences = cells[cells.Length - 1].Split(';');
                var pairs = authors.Length == licences.Length
                    ? authors.Zip(licences, (author, licence) => (author, licence))
                    : new[] { (author: cells[cells.Length - 2], licence: cells[cells.Length - 1]) };
                foreach ((string author, string licence) in pairs)
                {
                    string who = Clean(author), terms = Clean(licence);
                    if (terms.StartsWith("font ", StringComparison.Ordinal)) terms = terms.Substring(5);
                    if (who == "Cassidy Prather") continue;
                    string credit = who + ": " + terms;
                    if (!credits.Contains(credit)) credits.Add(credit);
                }
            }
            return credits;
        }

        private const string LazuliHello = "Hey there! Been a minute, hasn't it? Wild that anyone still has a link to this webpage.";
        private static readonly (string type, int weight)[] BloodTypes =
        {
            ("A+", 35), ("A-", 6), ("B+", 25), ("B-", 3), ("AB+", 4), ("AB-", 1), ("O+", 25), ("O-", 6),
        };

        /// <summary>
        /// A little dithered bunny that is only ever where somebody last saw it: unwatched (by
        /// anyone's eyes, a camera or a mirror), it goes to another room. Keeping it in one place
        /// takes a watcher, or a camera left looking at it.
        /// </summary>
        private static void QuantumBunny(WorldKit kit, GameObject world, Islands islands)
        {
            (string room, Vector3 at, float turn)[] spots =
            {
                ("Index", new Vector3(-7.5f, 0f, 6.5f), 140f), ("Blog", new Vector3(5f, 0f, -9f), 200f), ("Avatars", new Vector3(2.5f, 0f, -9f), 60f),
                ("Theater", new Vector3(7f, 0f, 3f), 300f), ("Steam", new Vector3(-13.5f, 0f, -9.5f), 40f), ("Range", new Vector3(14f, 0f, -6f), 0f),
                ("Licenses", new Vector3(-9.5f, 0f, 5f), 130f), ("Games", new Vector3(-7f, 0f, -7f), 45f), ("Cohost", new Vector3(7f, 0f, -7f), 315f),
            };
            GameObject holder = kit.Node(world, "Quantum Bunny");
            var spotted = spots.Select(spot => kit.Node(Named(spot.room).Node, "Bunny Spot", spot.at, new Vector3(0f, spot.turn, 0f)).transform).ToArray();
            GameObject body = kit.Node(holder, "Body", spotted[0].position, spotted[0].eulerAngles);
            GameObject figure = kit.Node(body, "Figure", Vector3.zero, default, Vector3.one * 0.25f);
            kit.Get<MeshFilter>(figure).sharedMesh = WorldProps.Get("stanford-bunny");
            MeshRenderer shown = kit.Get<MeshRenderer>(figure);
            shown.sharedMaterial = kit.Shaded("dither", "Wirenook/World/Dither");
            var quantum = kit.Udon<Quantum>(holder);
            quantum.body = body.transform;
            quantum.shown = shown;
            quantum.places = spotted;
            quantum.patience = 1.2f;
            quantum.islands = islands;
            kit.Done(quantum);
        }

        // ---- the other pages ----

        /// <summary>
        /// /vrchat/: the street of the packages' stalls, east to west, with the avatars' hall in
        /// plain sight at the end of it. On its north side is the gate to the apartment, which is
        /// another world: that one is a portal.
        /// </summary>
        private static void Vrchat(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "marble-lilac"), Floor(kit, "marble-navy"));
            // The street is laid from its east end 12 m west of where the stalls' node stands.
            Stalls(kit, kit.Node(page, "Street", new Vector3(19.5f + 12f, 0f, 0f)));

            GameObject apartment = kit.Node(page, "Apartment", new Vector3(-8f, 0f, 11.2f));
            Arch(kit, apartment, StyleOf(Named(page.name)), "https://wirenook.net/apartment/", "https://wirenook.net/vrchat/");
            // Behind the arch, the dark; in it, the portal.
            kit.Box(apartment, "Dark", kit.Grain("night-0"), new Vector3(0f, 1.75f, 0.25f), new Vector3(3.4f, 3.5f, 0.1f));
            var portal = kit.Get<VRCPortalMarker>(kit.Node(apartment, "Portal", new Vector3(0f, 0f, -1.4f), new Vector3(0f, 180f, 0f)));
            portal.roomId = "wrld_6d4d49e1-07ca-4cd1-9f99-a53dc61ab384";
        }

        /// <summary>
        /// The webring's corner of the Index: Pearsall's 88x31 button over a portal to the Strange
        /// Pear. The picture is Pearsall's and not relicensed; the world carries it as wirenook.net does.
        /// </summary>
        private static void Webring(WorldKit kit, GameObject index)
        {
            GameObject ring = kit.Node(index, "Webring", Edge(Vector3.zero, IndexRadius - 3.2f, 225f), new Vector3(0f, 225f, 0f));
            kit.Box(ring, "Post", kit.Grain("violet"), new Vector3(0f, 1.2f, 0.52f), new Vector3(0.14f, 2.4f, 0.14f));
            kit.Box(ring, "Frame", kit.Grain("ink"), new Vector3(0f, 2.55f, 0.45f), new Vector3(1.86f, 0.7f, 0.1f));
            WorldArt.Pixels("site/pearsall-88x31");
            Material button = kit.Pane("webring-pearsall", Color.white, "site/pearsall-88x31", (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true, 0f, false, null, null, WorldKit.LiftPicture);
            kit.Card(ring, "Pearsall", button, new Vector3(0f, 2.55f, 0.395f), new Vector2(1.76f, 0.62f));

            GameObject door = kit.Node(ring, "Strange Pear", new Vector3(0f, 0f, -0.6f), new Vector3(0f, 180f, 0f));
            kit.Get<VRCPortalMarker>(door).roomId = "wrld_4434d5df-75ca-4b41-a0ff-201836ef02e7";
        }

        /// <summary>
        /// /licenses/: the page's title and its first sentence, then whose work everything here
        /// carries and under what terms, a board each for the world (read from CREDITS.md as it is
        /// built, so the board says what the file says), the packages and the avatars.
        /// </summary>
        private static void Licenses(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "checker"));
            List<string> world = Credits("CREDITS.md");
            // The rest is the world's own, under the repository's licence (CREDITS.md's first line).
            world.Insert(0, "Source: " + ReadWorld().source + " (AGPL-3.0-or-later)");
            CreditsBoard(kit, page, "World", new Vector3(0f, 0f, 6.6f), world, true);
        }

        /// <summary>A wall of credits, read from its -Z side: so many to a column, the columns side by side.</summary>
        private static void CreditsBoard(WorldKit kit, GameObject page, string name, Vector3 at, List<string> credits, bool opening, Vector3 angles = default)
        {
            const int perColumn = 22;
            const float line = 0.115f, columnWide = 3.6f;
            int columns = Mathf.Max(1, Mathf.CeilToInt(credits.Count / (float)perColumn));
            float width = columns * columnWide + 0.4f, height = 0.6f + Mathf.Min(credits.Count, perColumn) * line + (opening ? 0.3f : 0f);
            GameObject stand = kit.Node(page, name, at, angles);
            var batch = new Batch();
            batch[kit.Surface("marble")].Box(new Vector3(0f, (height + 0.9f) * 0.5f, 0.28f), new Vector3(width + 0.7f, height + 0.9f, 0.4f), "white");
            batch["prop"].Box(new Vector3(0f, height + 0.96f, 0.28f), new Vector3(width + 0.9f, 0.14f, 0.56f), "brass");
            batch["prop"].Box(new Vector3(0f, 0.12f, 0.28f), new Vector3(width + 0.9f, 0.24f, 0.56f), "brass");
            batch.Draw(kit, stand, "credits-" + Key(name), true);
            Solid(kit, stand, "Wall", new Vector3(0f, (height + 0.9f) * 0.5f, 0.28f), new Vector3(width + 0.7f, height + 0.9f, 0.4f));
            GameObject board = kit.Sign(stand, "Board", new Vector3(0f, 0.55f + height * 0.5f, 0f), new Vector2(width, height), default, "ice");
            float top = height * 0.5f;
            kit.Words(board, "Title", name == "World" ? "Licenses" : name, new Vector3(0f, top - 0.15f, -0.03f), 0.2f, "ink");
            if (opening) kit.Words(board, "Opening", LicensesOpening, new Vector3(0f, top - 0.4f, -0.03f), 0.09f, "ink");
            float first = top - (opening ? 0.68f : 0.42f);
            for (int i = 0; i < credits.Count; i++)
            {
                GameObject words = kit.Words(board, "Credit " + i, credits[i], new Vector3(-width * 0.5f + 0.2f + i / perColumn * columnWide, first - i % perColumn * line, -0.03f), 0.075f, "ink", default, TextAnchor.MiddleLeft);
                Fit(words.GetComponent<TextMesh>(), columnWide - 0.2f);
            }
        }

        /// <summary>
        /// /lazuli-aether/, which the site lists nowhere: a room nobody is told about, in a sky of
        /// its own. Its heading, its hello, and its button, which draws a blood type with the
        /// page's own weights for whoever presses it.
        /// </summary>
        private static void Lazuli(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "onyx-teal"), Floor(kit, "marble-amber"));
            GameObject corner = kit.Node(page, "Lectern", new Vector3(0f, 0f, 0.6f));
            kit.Box(corner, "Post", kit.Grain("ink"), new Vector3(0f, 0.5f, 0.1f), new Vector3(0.1f, 1f, 0.1f));
            GameObject sheet = kit.Sign(corner, "Sheet", new Vector3(0f, 1.3f, 0f), new Vector2(1.5f, 1.1f), new Vector3(20f, 0f, 0f), "ice");
            kit.Words(sheet, "Title", "Lazuli Calliope (Aether)", new Vector3(0f, 0.42f, -0.03f), 0.09f, "ink");
            kit.Words(sheet, "Hello", LazuliHello, new Vector3(0f, 0.17f, -0.03f), 0.055f, "ink", default, TextAnchor.MiddleCenter, 40);
            kit.Words(sheet, "Button Words", "Weighted random blood type generator :)", new Vector3(0f, -0.12f, -0.03f), 0.045f, "ink");

            GameObject button = kit.Box(sheet, "Button", "glow-magenta", new Vector3(0f, -0.25f, -0.05f), new Vector3(0.2f, 0.08f, 0.06f));
            var draw = kit.Udon<BloodType>(button);
            draw.weights = BloodTypes.Select(each => each.weight).ToArray();
            draw.results = BloodTypes.Select(each =>
            {
                GameObject result = kit.Words(sheet, "Result " + each.type, "Random Blood Type: " + each.type, new Vector3(0f, -0.4f, -0.03f), 0.06f, "violet");
                result.SetActive(false);
                return result;
            }).ToArray();
            kit.Done(draw, "Blood type");
        }

        /// <summary>The graphics tests: the contact lab, the light rooms and the render-queue gallery, as they were.</summary>
        private static void Tests(WorldKit kit, GameObject page)
        {
            Slab(kit, page, Floor(kit, "terrazzo-night"), Floor(kit, "tactile"));
            // The rooms were built round a plaza at their parent's origin; that origin is here.
            GameObject origin = kit.Node(page, "Rooms", new Vector3(2f, 0f, 1.5f));
            Lab(kit, origin);
            Rooms(kit, origin);
            Gallery(kit, origin);
        }
    }
}

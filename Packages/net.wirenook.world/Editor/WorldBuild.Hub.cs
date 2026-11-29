using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Components;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        // The data files a person edits: what the world is called, which avatars stand in it, which packages have a stall.

        [Serializable]
        public sealed class WorldSpec
        {
            /// <summary>The world's id on VRChat, made up here once (wrld_ and a GUID, as the SDK does) and never changed.</summary>
            public string id;

            /// <summary>The review still an upload sends as the world's picture, by name without its extension.</summary>
            public string thumbnail;
            public string name;
            public string description;
            public string[] tags;
            public int capacity;
            public int recommendedCapacity;
            public string source;
            public string listing;
        }

        [Serializable]
        public sealed class PedestalSpec
        {
            public string slug;
            public string label;
            public string description;
            public string id;

            /// <summary>Where it stands: nothing for the ring round the rabbit, "dungeon" for the row before the dungeon's front.</summary>
            public string place;
        }

        [Serializable]
        public sealed class StallSpec
        {
            public string repo;
            public string name;
            public string sentence;
            public string pedestal;
        }

        [Serializable]
        private sealed class PedestalFile
        {
            public PedestalSpec[] pedestals;
        }

        [Serializable]
        private sealed class StallFile
        {
            public StallSpec[] stalls;
        }

        public static WorldSpec ReadWorld()
        {
            return JsonUtility.FromJson<WorldSpec>(File.ReadAllText(WorldArt.Root + "/Spec/world.json"));
        }

        public static PedestalSpec[] ReadPedestals()
        {
            return JsonUtility.FromJson<PedestalFile>(File.ReadAllText(WorldArt.Root + "/Spec/pedestals.json")).pedestals;
        }

        public static StallSpec[] ReadStalls()
        {
            return JsonUtility.FromJson<StallFile>(File.ReadAllText(WorldArt.Root + "/Spec/stalls.json")).stalls;
        }

        /// <summary>
        /// How the shadow of a round thing is turned against the thing: a round thing is flat-sided,
        /// and two of them side by side, turned alike, share a flat.
        /// </summary>
        private static readonly Vector3 RoundShadow = new Vector3(0f, 7f, 0f);

        /// <summary>
        /// The height of the plaza's paving, the lowest of the town's paved floors. (The plaza is
        /// 22 m in radius: WorldKit.Tube takes radii.)
        /// </summary>
        internal const float PlazaTop = 0.03f;

        /// <summary>
        /// A hard violet shadow on the floor under something round: a flat disc a few millimetres
        /// over the floor, offset down and to the right, unlit, and lifted, which it may be: it is
        /// nearer than the floor it lies on and behind nothing.
        /// </summary>
        private static void FloorShadow(WorldKit kit, GameObject parent, string name, Vector3 at, float radius)
        {
            kit.Drawn(parent, name, WorldProps.Get("disc"), kit.Flat("violet", WorldKit.LiftLaid), at, default, new Vector3(radius, 1f, radius));
        }

        /// <summary>A collider the shape of a prop (convex), for a round thing a box would overhang.</summary>
        private static void Hull(WorldKit kit, GameObject prop)
        {
            var hull = kit.Get<MeshCollider>(prop);
            hull.sharedMesh = prop.GetComponent<MeshFilter>().sharedMesh;
            hull.convex = true;
        }

        /// <summary>The contact tag the hoard's crown carries, and Poly Bunyn waits for.</summary>
        internal const string CrownTag = "Crown";

        /// <summary>
        /// The plaza people arrive on: Poly Bunyn on a target in the middle, the avatars in a ring
        /// round it, a welcome board behind the spawn. Returns the spawn point.
        /// </summary>
        private static GameObject Hub(WorldKit kit, GameObject world)
        {
            WorldSpec spec = ReadWorld();
            GameObject hub = kit.Node(world, "Hub");

            // The town's floors never lie in one plane with each other. Where two meet they are
            // either edge to edge or a centimetre apart in height, the higher also lifted more
            // (WorldKit's lifts), so the nearer face wins by distance and by lift alike. The plaza
            // is the lowest paving, three centimetres high: the paths and places that run onto it
            // are four, and lie over its edge.
            kit.Stone("plaza", "paving", 0.5f, null, WorldKit.LiftPaving);
            kit.Tube(hub, "Plaza", "plaza", new Vector3(0f, PlazaTop * 0.5f, 0f), new Vector3(22f, PlazaTop, 22f));
            kit.Tube(hub, "Plaza Rim", kit.Grain("lavender", WorldKit.LiftRim), new Vector3(0f, 0.0075f, 0f), new Vector3(23f, 0.015f, 23f));
            kit.Card(hub, "Target", kit.Picture("target"), new Vector3(0f, PlazaTop + 0.004f, 0f), new Vector2(7f, 7f), new Vector3(90f, 0f, 0f));

            // Poly Bunyn: a faceted rabbit on a plinth with a hard violet shadow on the paving.
            kit.Lit("bunyn", Color.white, "dither", 0f, new Vector2(3f, 3f));
            GameObject bunyn = kit.Node(hub, "Poly Bunyn", new Vector3(0f, 0f, 0f));
            Hull(kit, kit.Prop(bunyn, "Plinth", "plinth", Vector3.zero));
            FloorShadow(kit, bunyn, "Plinth Shadow", new Vector3(0.12f, PlazaTop + 0.003f, -0.12f), 2.12f);
            kit.Facet(bunyn, "Body", "bunyn", new Vector3(0f, 1.15f, 0f), new Vector3(1.3f, 1.4f, 1.2f));
            kit.Facet(bunyn, "Head", "bunyn", new Vector3(0f, 2.15f, -0.1f), new Vector3(1.05f, 0.95f, 1f), new Vector3(0f, 20f, 0f));
            kit.Facet(bunyn, "Ear Left", "bunyn", new Vector3(-0.32f, 3.05f, -0.05f), new Vector3(0.34f, 1.25f, 0.3f), new Vector3(0f, 0f, 16f));
            kit.Facet(bunyn, "Ear Right", "bunyn", new Vector3(0.32f, 3.05f, -0.05f), new Vector3(0.34f, 1.25f, 0.3f), new Vector3(0f, 0f, -16f));
            kit.Facet(bunyn, "Tail", "white", new Vector3(0f, 0.85f, 0.65f), new Vector3(0.4f, 0.4f, 0.4f));
            kit.Facet(bunyn, "Foot Left", "bunyn", new Vector3(-0.38f, 0.62f, -0.45f), new Vector3(0.45f, 0.25f, 0.7f));
            kit.Facet(bunyn, "Foot Right", "bunyn", new Vector3(0.38f, 0.62f, -0.45f), new Vector3(0.45f, 0.25f, 0.7f));
            kit.Ball(bunyn, "Eye Left", "ink", new Vector3(-0.22f, 2.22f, -0.52f), Vector3.one * 0.11f);
            kit.Ball(bunyn, "Eye Right", "ink", new Vector3(0.22f, 2.22f, -0.52f), Vector3.one * 0.11f);

            // The dungeon's hoard has a crown in it that can be carried out. Held up to Poly Bunyn,
            // it is his from then on (a master key takes it back off).
            var crowning = Keyed(new CheckSpec { AdvanceRate = 1f, Latch = true }).Need(TagGroup.AnyOf(CrownTag));
            SkillCheck crowned = kit.Check(kit.Node(bunyn, "Crowning", new Vector3(0f, 2.25f, -0.35f)), crowning, 0.85f);
            GameObject worn = kit.Node(bunyn, "Crowned");
            kit.Prop(worn, "Crown", "crown", new Vector3(0f, 2.6f, -0.12f), new Vector3(-8f, 0f, 0f), 3.4f);
            kit.Halo(worn, "Glory", "glow-warm", new Vector3(0f, 2.7f, 0.45f), 4.2f, default, 0.5f);
            Shows(kit, crowned.gameObject, crowned, new[] { worn }, null);
            Voice(kit, crowned.gameObject, crowned, false);

            // The avatars, in a ring that leaves the south open for arriving.
            PedestalSpec[] everyone = ReadPedestals();
            PedestalSpec[] pedestals = everyone.Where(pedestal => string.IsNullOrEmpty(pedestal.place)).ToArray();
            GameObject ring = kit.Node(hub, "Avatars");
            for (int i = 0; i < pedestals.Length; i++)
            {
                float angle = Mathf.Lerp(-140f, 140f, pedestals.Length == 1 ? 0.5f : (float)i / (pedestals.Length - 1)) * Mathf.Deg2Rad;
                var position = new Vector3(Mathf.Sin(angle) * 6.4f, PlazaTop, Mathf.Cos(angle) * 6.4f);
                Pedestal(kit, ring, pedestals[i], position, Facing(-position.x, -position.z));
            }

            // The game master's avatars, in a row on the forecourt before the dungeon's front, west of
            // its door: the first in the file nearest the door.
            kit.Box(hub, "Forecourt", "plaza", new Vector3(-1.2f, 0.02f, 11.3f), new Vector3(24.4f, 0.04f, 3.6f), default, false);
            PedestalSpec[] masters = everyone.Where(pedestal => pedestal.place == "dungeon").ToArray();
            GameObject row = kit.Node(hub, "Game Masters");
            for (int i = 0; i < masters.Length; i++)
                Pedestal(kit, row, masters[i], new Vector3(-3.4f - 2.25f * i, 0.04f, 10.9f), default);

            // Arriving: the board behind the spawn has the rabbit on it, the world's name, and where
            // its source is. Nothing in the world says where anything is or what it is for, the
            // rooms that test how things are drawn excepted: a thing that needs a label wants
            // making again so that it does not.
            GameObject spawn = kit.Node(hub, "Spawn", new Vector3(0f, 0.05f, -8.5f));
            GameObject board = kit.Sign(hub, "Welcome", new Vector3(0f, 1.9f, -12.5f), new Vector2(5.4f, 2.2f), Facing(0f, 1f));
            kit.Card(board, "Rabbit", kit.Picture("rabbit"), new Vector3(-1.85f, 0.05f, -0.04f), new Vector2(1.4f, 1.4f));
            kit.Words(board, "Title", spec.name, new Vector3(0.65f, 0.3f, -0.03f), 0.5f, "ink");
            kit.Words(board, "Source", spec.source, new Vector3(0.65f, -0.5f, -0.03f), 0.15f, "blue");
            return spawn;
        }

        /// <summary>
        /// An avatar on a plinth. With an id, a VRC Avatar Pedestal that changes the visitor into
        /// it; without, the plinth stands empty.
        /// </summary>
        private static void Pedestal(WorldKit kit, GameObject parent, PedestalSpec spec, Vector3 position, Vector3 angles)
        {
            // One closed shape, base and top together, with its shadow on the floor under it rather
            // than a second solid beside it whose sides cross the base's.
            GameObject pedestal = kit.Node(parent, "Pedestal " + spec.slug, position, angles);
            Hull(kit, kit.Prop(pedestal, "Plinth", string.IsNullOrEmpty(spec.id) ? "pedestal-empty" : "pedestal", Vector3.zero));
            FloorShadow(kit, pedestal, "Shadow", new Vector3(0.07f, 0.003f, 0.07f), 1.06f);

            // Its name and no more: what it is like is found out by putting it on.
            GameObject sign = kit.Sign(pedestal, "Sign", new Vector3(0f, 0.42f, -0.72f), new Vector2(1.3f, 0.3f), new Vector3(-28f, 0f, 0f));
            kit.Words(sign, "Label", spec.label, new Vector3(0f, 0f, -0.03f), 0.16f, "ink");

            if (string.IsNullOrEmpty(spec.id)) return;

            GameObject avatar = kit.Node(pedestal, "Avatar", new Vector3(0f, 0.27f, 0f));
            var component = kit.Get<VRCAvatarPedestal>(avatar);
            component.blueprintId = spec.id;
            component.Placement = avatar.transform;
            component.ChangeAvatarsOnUse = true;
            component.scale = 1f;
            EditorUtility.SetDirty(component);
        }

        /// <summary>
        /// The market street west of the plaza: a stall for each package, with its name, and
        /// before it the avatar that shows it off. The address of the listing they are all
        /// installed from stands at the end.
        /// </summary>
        private static void Stalls(WorldKit kit, GameObject world)
        {
            WorldSpec spec = ReadWorld();
            StallSpec[] stalls = ReadStalls();
            Dictionary<string, PedestalSpec> pedestals = ReadPedestals().ToDictionary(pedestal => pedestal.slug);
            string[] awnings = { "orange", "pink", "cyan", "banana", "lavender", "mint" };

            GameObject street = kit.Node(world, "Packages", new Vector3(-12f, 0f, 0f));
            kit.Stone("street", "checker", 0.5f, null, WorldKit.LiftFloor);
            kit.Box(street, "Street", "street", new Vector3(-11.5f, 0.02f, 0f), new Vector3(25f, 0.04f, 6f), default, false);

            for (int i = 0; i < stalls.Length; i++)
            {
                bool north = i % 2 == 0;
                float x = -2.2f - 4.1f * (i / 2);
                GameObject stall = kit.Node(street, "Stall " + stalls[i].repo, new Vector3(x, 0f, north ? 4.3f : -4.3f), north ? default : new Vector3(0f, 180f, 0f));

                string awning = awnings[i % awnings.Length];
                // The pieces butt: the back runs the stall's whole width, over the sides' ends, and
                // the sides stop at its front face, so the faces that touch face each other and are
                // hidden, and from behind a stall is one slab. The counter fits between the sides.
                kit.Box(stall, "Back", kit.Grain("lilac-4"), new Vector3(0f, 1.5f, 1f), new Vector3(3.72f, 3f, 0.15f));
                kit.Box(stall, "Side Left", kit.Grain("lilac-0"), new Vector3(-1.8f, 1.47f, 0.2375f), new Vector3(0.12f, 2.94f, 1.375f));
                kit.Box(stall, "Side Right", kit.Grain("lilac-0"), new Vector3(1.8f, 1.47f, 0.2375f), new Vector3(0.12f, 2.94f, 1.375f));
                kit.Box(stall, "Awning", awning, new Vector3(0f, 3.05f, -0.2f), new Vector3(3.9f, 0.12f, 2.6f), new Vector3(-12f, 0f, 0f), false);
                kit.Box(stall, "Counter", kit.Grain("ink"), new Vector3(0f, 0.45f, -0.2f), new Vector3(3.48f, 0.9f, 0.5f));
                kit.Box(stall, "Counter Top", awning, new Vector3(0f, 0.93f, -0.2f), new Vector3(3.6f, 0.06f, 0.6f), default, false);
                kit.Prop(stall, "Goods", i % 2 == 0 ? "crate" : "barrel", new Vector3(1.42f, 0f, -0.9f), new Vector3(0f, 17f * i, 0f), 0.85f, true);

                // The package's name, and nothing about it: its avatar stands in front. The name
                // hangs from the awning's front edge, where nothing stands in front of it to cut
                // it off from an angle.
                GameObject sign = kit.Sign(stall, "Sign", new Vector3(0f, 2.48f, -1.42f), new Vector2(3.2f, 0.44f));
                kit.Words(sign, "Name", stalls[i].name, new Vector3(0f, 0f, -0.03f), 0.3f, "ink");

                if (!string.IsNullOrEmpty(stalls[i].pedestal) && pedestals.TryGetValue(stalls[i].pedestal, out PedestalSpec shown))
                {
                    GameObject holder = kit.Node(stall, "Shows", new Vector3(0f, 0.04f, -1.6f));
                    Pedestal(kit, holder, shown, Vector3.zero, default);
                }
            }

            // The end of the street: where all of it is installed from.
            GameObject listing = kit.Sign(street, "Listing", new Vector3(-25.5f, 1.9f, 0f), new Vector2(5.6f, 1.3f), Facing(1f, 0f), "banana");
            kit.Card(listing, "Rabbit", kit.Picture("rabbit"), new Vector3(-2.1f, 0f, -0.04f), new Vector2(1f, 1f));
            kit.Words(listing, "Address", spec.listing, new Vector3(0.55f, 0f, -0.03f), 0.2f, "blue");
        }
    }
}

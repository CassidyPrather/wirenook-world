using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Wirenook.Coherence.Editor;
using Wirenook.SkillChecks;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// What the world runs on, where each of it is made, and what is different while it is cut off.
    /// The machines are the Coherence Works kit's (net.wirenook.coherence). See docs/GATES.md.
    /// </summary>
    public static partial class WorldBuild
    {
        /// <summary>The mains, in the order of Mains.cs: what each is called, its line's colour, how thick it is, and the kit's number for its supply.</summary>
        internal static readonly (string name, string colour, float radius, int supply)[] Supplies =
        {
            ("Power", "orange", 0.05f, 1), ("Water", "signal-blue", 0.085f, 2), ("Translation", "mint", 0.045f, 3),
            ("Coherence", "glow-cyan", 0.06f, 0), ("Attention", "magenta", 0.04f, 4),
        };

        private static readonly List<(int main, GameObject thing)> _whenCut = new List<(int, GameObject)>(), _whenWhole = new List<(int, GameObject)>();
        private static readonly SkillCheck[] _broken = new SkillCheck[Wirenook.World.Mains.Count];

        /// <summary>That thing is there only while that main is cut off.</summary>
        internal static GameObject WhenCut(int main, GameObject thing)
        {
            thing.SetActive(false);
            _whenCut.Add((main, thing));
            return thing;
        }

        /// <summary>That thing is there only while that main is not cut off.</summary>
        internal static GameObject WhenWhole(int main, GameObject thing)
        {
            _whenWhole.Add((main, thing));
            return thing;
        }

        private static string Html(string colour)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(WorldArt.Colour(colour));
        }

        // ---- lojban ----

        [Serializable]
        private class Pair
        {
            public string en;
            public string jbo;
        }

        [Serializable]
        private class LojbanSpec
        {
            public Pair[] paths;
            public Pair[] words;
        }

        private static Dictionary<string, string> _lojban, _lojbanPaths;

        private static void StartMains(WorldKit kit)
        {
            _whenCut.Clear();
            _whenWhole.Clear();
            Array.Clear(_broken, 0, _broken.Length);
            var spec = JsonUtility.FromJson<LojbanSpec>(File.ReadAllText(WorldArt.Root + "/Spec/jbo.json"));
            _lojban = spec.words.ToDictionary(pair => pair.en, pair => pair.jbo);
            _lojbanPaths = spec.paths.ToDictionary(pair => pair.en, pair => pair.jbo);
            kit.Otherwise = text => _lojban.TryGetValue(text, out string other) ? other : null;
            kit.Swaps = (words, other) =>
            {
                WhenWhole(Wirenook.World.Mains.Translation, words);
                WhenCut(Wirenook.World.Mains.Translation, other);
            };
        }

        /// <summary>A page's path while nothing is translated: the same one, if nobody has said what it would be.</summary>
        internal static string LojbanPath(string path)
        {
            return _lojbanPaths != null && _lojbanPaths.TryGetValue(path, out string other) ? other : path;
        }

        // ---- the lines ----

        /// <summary>
        /// A style's mains along a path, side by side across <paramref name="across"/>, with a bracket
        /// every couple of metres of the stretches that are said to have them.
        /// </summary>
        private static void RunMains(KitShape lines, Style style, Vector3[] path, Vector3 across, float apart, params int[] bracketed)
        {
            for (int i = 0; i < style.Mains.Length; i++)
            {
                (string _, string colour, float radius, int supply) = Supplies[style.Mains[i]];
                Vector3 aside = across * ((i - (style.Mains.Length - 1) * 0.5f) * apart);
                lines.In(Html(colour));
                lines.Supply = supply;
                lines.Line(path.Select(at => at + aside).ToArray(), radius, 0f, 6);
            }

            lines.Supply = 0;
            lines.In(Html("grey-dark"));
            foreach (int stretch in bracketed)
            {
                Vector3 from = path[stretch], to = path[stretch + 1], along = (to - from).normalized;
                int count = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) / 2f));
                Vector3 size = Vector3.one * 0.22f + Abs(across) * ((style.Mains.Length - 1) * apart) - Abs(along) * 0.16f;
                for (int i = 0; i < count; i++) lines.Box(Vector3.Lerp(from, to, (i + 0.5f) / count), size);
            }
        }

        private static Vector3 Abs(Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        private static GameObject DrawKit(WorldKit kit, GameObject parent, string name, KitShape shape, string mesh, Vector3 position = default, Vector3 angles = default)
        {
            return kit.Drawn(parent, name, shape.Save($"{WorldArt.Root}/Meshes/works-{mesh}.asset"), CoherenceKit.Material(), position, angles);
        }

        /// <summary>One of the kit's machines, solid if it is given a size.</summary>
        private static GameObject Machine(WorldKit kit, GameObject parent, string name, string machine, Vector3 position, float turn = 0f, Vector3? solid = null, float scale = 1f)
        {
            GameObject made = kit.Drawn(parent, name, CoherenceKit.Mesh(machine), CoherenceKit.Material(machine == "rip" || machine == "seep"), position, new Vector3(0f, turn, 0f), Vector3.one * scale);
            if (solid.HasValue) Solid(kit, made, "Solid", Vector3.up * solid.Value.y * 0.5f, solid.Value);
            return made;
        }

        // ---- the plants ----

        /// <summary>
        /// What breaks a plant: a check at its weak spot, that mends itself after a while. Nothing says
        /// what it is; the plant only looks as if it might mind.
        /// </summary>
        private static SkillCheck Weakness(WorldKit kit, GameObject page, int main, Vector3 at, float radius, float seconds, float mends, params string[] tags)
        {
            var spec = Keyed(new CheckSpec { AdvanceRate = 1f / seconds, IdleRate = -0.5f / seconds, Latch = true, ResetAfter = mends }.Need(TagGroup.AnyOf(tags)));
            GameObject spot = kit.Node(page, "Weakness", at);
            SkillCheck check = kit.Check(spot, spec, radius);
            Voice(kit, spot, check, true, WorldArt.Clip("undone"));
            _broken[main] = check;
            return check;
        }

        /// <summary>A plant's hall: its floor, and round it a wall of concrete ribs too far apart to keep anything in.</summary>
        private static Room Works(WorldKit kit, GameObject page)
        {
            Room room = Slab(kit, page, kit.Surface("concrete", "lilac-0", 0.8f, WorldKit.LiftPaving, "glow-lavender", 0.75f));
            var batch = new Batch();
            Shape stone = batch[kit.Surface("concrete", null, 0.6f, 0f, "glow-lavender", 0.7f)], trim = batch["prop"];
            float hx = room.Size.x * 0.5f - 0.75f, hz = room.Size.y * 0.5f - 0.75f;
            GameObject ribs = kit.Node(page, "Ribs");
            int count = 0;
            for (int side = 0; side < 4; side++)
            {
                bool along = side % 2 == 0; // the north and south sides run along x
                float length = (along ? hx : hz) * 2f;
                int steps = Mathf.RoundToInt(length / 2.6f);
                for (int i = 0; i <= steps; i++)
                {
                    if (!along && (i == 0 || i == steps)) continue; // the corners are the other sides'
                    float t = -length * 0.5f + length * i / steps;
                    Vector3 at = along ? new Vector3(t, 0f, side == 0 ? hz : -hz) : new Vector3(side == 1 ? hx : -hx, 0f, t);
                    if (AtGate(room, at, 0.6f)) continue;
                    stone.Box(at + Vector3.up * 2.6f, new Vector3(0.5f, 5.2f, 0.5f), "white");
                    trim.Box(at + Vector3.up * 5.3f, new Vector3(0.62f, 0.2f, 0.62f), "orange");
                    trim.Box(at + Vector3.up * 0.14f, new Vector3(0.6f, 0.28f, 0.6f), "grey-dark");
                    Vector3 inward = along ? Vector3.back * Mathf.Sign(at.z) : Vector3.left * Mathf.Sign(at.x);
                    trim.Box(at + inward * 0.27f + Vector3.up * 3.4f, Vector3.one * 0.06f + Vector3.up * 1.2f, "glow-lavender", 1f);
                    Solid(kit, ribs, "Rib " + count++, at + Vector3.up * 2.6f, new Vector3(0.5f, 5.2f, 0.5f));
                }
            }
            batch.Draw(kit, ribs, "ribs-" + Key(page.name), true);
            return room;
        }

        /// <summary>A plant's own main, from the machine out through the floor at each side, so that it plainly goes somewhere.</summary>
        private static void Outgoing(WorldKit kit, GameObject page, int main, params Vector3[][] paths)
        {
            var lines = new KitShape();
            (string _, string colour, float radius, int supply) = Supplies[main];
            foreach (Vector3[] path in paths)
            {
                lines.In(Html(colour));
                lines.Supply = supply;
                lines.Line(path, radius * 2f);
                lines.Supply = 0;
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    float length = Vector3.Distance(path[i], path[i + 1]);
                    Vector3 along = (path[i + 1] - path[i]).normalized;
                    if (Mathf.Abs(along.y) > 0.5f) continue;
                    lines.In(Html("grey-dark"));
                    for (float d = 0.8f; d < length; d += 2f)
                    {
                        Vector3 at = path[i] + along * d;
                        lines.Box(new Vector3(at.x, at.y * 0.5f, at.z), new Vector3(0.3f, at.y, 0.3f));
                        lines.Box(at, Vector3.one * (radius * 4f + 0.12f) - Abs(along) * (radius * 4f));
                    }
                }
            }

            DrawKit(kit, page, "Outgoing", lines, "outgoing-" + Key(page.name));
        }

        private static string[] _wires = { "orange", "glow-orange", "brass" };

        /// <summary>
        /// /robots.txt, power: two dynamos on a bed, their shafts in one line, transformers with fins,
        /// and a switchboard with its doors open. The switchboard does not care for water.
        /// </summary>
        private static void Power(WorldKit kit, GameObject page)
        {
            Works(kit, page);
            var shape = new KitShape();
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -3.2f : 3.2f;
                var axle = new Vector3(x, 1.7f, 0f);
                shape.In(Html("night-0")).Box(new Vector3(x, 0.2f, 0f), new Vector3(5.6f, 0.4f, 3f));
                shape.In(Html("night-4"));
                foreach (int end in new[] { -1, 1 })
                {
                    shape.Box(new Vector3(x + end * 2.3f, 1f, 0f), new Vector3(0.5f, 1.4f, 1.2f), 0.7f);
                    shape.At(new Vector3(x + end * 1.55f, 1.7f, 0f), new Vector3(0f, 0f, 90f));
                    shape.In(Html("grey-mid")).Hoop(20, Vector3.zero, 0.5f, 1.35f, 0.3f);
                    shape.In(Html("orange")).Hoop(20, Vector3.zero, 1.35f, 1.42f, 0.16f);
                    shape.Home();
                    shape.In(Html("night-4"));
                }

                // The turning part: a shaft, a drum of copper bars, a fan at each end.
                shape.Turning(axle, Vector3.right, i == 0 ? 0.7f : -0.7f);
                shape.At(axle, new Vector3(0f, 0f, 90f));
                shape.In(Html("tin")).Prism(8, Vector3.down * 2.7f, 0.12f, 0.12f, 5.4f, 0f, true);
                for (int bar = 0; bar < 12; bar++)
                {
                    float a = bar * Mathf.PI / 6f;
                    shape.In(Html(bar % 3 == 0 ? "glow-orange" : "brass"), bar % 3 == 0 ? 0.8f : 0f).Box(new Vector3(Mathf.Sin(a) * 0.95f, 0f, Mathf.Cos(a) * 0.95f), new Vector3(0.26f, 2.6f, 0.26f));
                }
                for (int blade = 0; blade < 6; blade++)
                {
                    shape.At(axle + Vector3.right * 2.02f, new Vector3(blade * 60f, 0f, 0f));
                    shape.In(Html("grey-light")).Box(new Vector3(0f, 0.45f, 0f), new Vector3(0.08f, 0.7f, 0.22f));
                }
                shape.Home();
                shape.Still();
            }

            // Transformers, two each side at the back, with their hushes; wires from one to the next.
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(i < 2 ? -9f + i * 2.4f : 4.2f + i * 2.4f - 2.4f, 0f, 5.2f);
                shape.In(Html("night-4")).Box(at + Vector3.up * 0.9f, new Vector3(1.5f, 1.8f, 1.1f));
                for (int fin = 0; fin < 7; fin++) shape.In(Html("night-3")).Box(at + new Vector3(-0.6f + fin * 0.2f, 0.9f, -0.63f), new Vector3(0.06f, 1.4f, 0.16f));
                shape.In(Html("orange")).Box(at + Vector3.up * 1.84f, new Vector3(1.6f, 0.08f, 1.2f));
                foreach (float x in new[] { -0.4f, 0.4f })
                {
                    for (int disc = 0; disc < 4; disc++) shape.In(Html(disc % 2 == 0 ? "lilac-0" : "ice")).Prism(8, at + new Vector3(x, 1.9f + disc * 0.15f, 0f), 0.16f, 0.1f, 0.1f);
                    shape.In(Html("glow-orange"), 1f).Ball(at + new Vector3(x, 2.56f, 0f), 0.07f);
                }
            }

            shape.Supply = 1;
            shape.In(Html("orange"));
            shape.Line(Sag(new Vector3(-8.6f, 2.56f, 5.2f), new Vector3(-7f, 2.56f, 5.2f), 0.2f), 0.025f, 0f, 5);
            shape.Line(Sag(new Vector3(-6.2f, 2.56f, 5.2f), new Vector3(6.2f, 2.56f, 5.2f), -1.6f), 0.025f, 0f, 5);
            shape.Line(Sag(new Vector3(7f, 2.56f, 5.2f), new Vector3(8.6f, 2.56f, 5.2f), 0.2f), 0.025f, 0f, 5);
            shape.Supply = 0;

            // The switchboard: a row of cabinets, one with its door hanging open and its insides to be seen.
            var board = new Vector3(-8.2f, 0f, -4.6f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = board + Vector3.right * i * 1.05f;
                bool open = i == 2;
                shape.In(Html(open ? "night-0" : "grey-light")).Box(at + Vector3.up * 1.05f, new Vector3(1f, 2.1f, open ? 0.3f : 0.6f));
                if (!open)
                {
                    for (int lamp = 0; lamp < 3; lamp++) shape.In(Html(lamp == i ? "glow-green" : "glow-orange"), 1f).Box(at + new Vector3(-0.25f + lamp * 0.25f, 1.75f, 0.31f), new Vector3(0.09f, 0.09f, 0.03f));
                    shape.In(Html("grey-dark")).Box(at + new Vector3(0f, 1.2f, 0.33f), new Vector3(0.12f, 0.5f, 0.06f));
                    continue;
                }
                for (int bus = 0; bus < 5; bus++)
                {
                    shape.In(Html(_wires[bus % 3]), bus % 3 == 1 ? 0.9f : 0f).Box(at + new Vector3(-0.32f + bus * 0.16f, 1.15f, 0.19f), new Vector3(0.07f, 1.5f, 0.05f));
                    shape.In(Html("lilac-0")).Box(at + new Vector3(0f, 0.55f + bus * 0.28f, 0.22f), new Vector3(0.84f, 0.05f, 0.04f));
                }
                shape.At(at + new Vector3(0.5f, 1.05f, 0.2f), new Vector3(0f, -65f, 0f));
                shape.In(Html("grey-light")).Box(new Vector3(0.48f, 0f, 0f), new Vector3(0.96f, 2.05f, 0.05f));
                shape.Home();
            }

            DrawKit(kit, page, "Machines", shape, "power");
            foreach (float x in new[] { -3.2f, 3.2f }) Solid(kit, page, "Dynamo Solid " + x, new Vector3(x, 1.5f, 0f), new Vector3(5.6f, 3f, 3f));
            Solid(kit, page, "Board Solid", board + new Vector3(1.57f, 1.05f, 0f), new Vector3(4.2f, 2.1f, 0.6f));
            foreach (float x in new[] { -7.8f, 7.8f }) Solid(kit, page, "Transformers Solid " + x, new Vector3(x, 1.3f, 5.2f), new Vector3(4f, 2.6f, 1.2f));
            Weakness(kit, page, Wirenook.World.Mains.Power, board + new Vector3(2.1f, 1.2f, 0.3f), 0.6f, 1f, 75f, SkillTags.Water, SkillTags.Wet);
            GameObject sparks = WhenCut(Wirenook.World.Mains.Power, kit.Node(page, "Sparks", board + new Vector3(2.1f, 1.2f, 0.4f)));
            kit.Motes(sparks, "Motes", "glow-orange", Vector3.zero, true, new Vector3(40f, 0.15f, 0f), 0.7f, 2.4f, 0.12f, 40, 45f, 0.6f);
            Outgoing(kit, page, Wirenook.World.Mains.Power,
                new[] { new Vector3(-7.8f, 0.3f, 4.5f), new Vector3(-7.8f, 0.3f, 2.6f), new Vector3(-10.6f, 0.3f, 2.6f), new Vector3(-10.6f, -1.4f, 2.6f) },
                new[] { new Vector3(7.8f, 0.3f, 4.5f), new Vector3(7.8f, 0.3f, 2.6f), new Vector3(10.6f, 0.3f, 2.6f), new Vector3(10.6f, -1.4f, 2.6f) });
        }

        /// <summary>A wire between two places, hanging down that far in the middle (or up, if that is less than nothing).</summary>
        private static Vector3[] Sag(Vector3 from, Vector3 to, float by, int steps = 8)
        {
            return Enumerable.Range(0, steps + 1).Select(i => Vector3.Lerp(from, to, i / (float)steps) + Vector3.down * (by * 4f * i / steps * (1f - i / (float)steps))).ToArray();
        }

        /// <summary>
        /// /blog/feed.xml, water: a round tank with the water in plain sight, two pumps nodding, and a
        /// bank of valves. The exposed pipe between them has been patched before: it would not stand freezing.
        /// </summary>
        private static void Water(WorldKit kit, GameObject page)
        {
            Works(kit, page);
            var shape = new KitShape();
            var tank = new Vector3(0f, 0f, 2.2f);
            shape.In(Html("night-0")).Prism(20, tank, 3f, 2.9f, 0.4f);
            shape.In(Html("harbour")).Prism(20, tank + Vector3.up * 0.4f, 2.5f, 2.5f, 0.5f);
            shape.In(Html("signal-blue"), 0.35f).Prism(20, tank + Vector3.up * 0.9f, 2.42f, 2.42f, 2f);
            for (int band = 0; band < 4; band++) shape.In(Html(band % 3 == 0 ? "orange" : "tin")).Hoop(20, tank + Vector3.up * (0.95f + band * 0.66f), 2.42f, 2.56f, 0.12f);
            shape.In(Html("harbour")).Prism(20, tank + Vector3.up * 2.9f, 2.5f, 1f, 0.9f);
            shape.In(Html("tin")).Prism(10, tank + Vector3.up * 3.8f, 0.4f, 0.4f, 0.5f);
            for (int i = 0; i < 10; i++) shape.In(Html("tin")).Strut(tank + Ring(i * 36f, 2.55f, 0.4f), tank + Ring(i * 36f, 2.55f, 2.95f), 0.09f);

            foreach (int side in new[] { -1, 1 })
            {
                // A pump: a motor, its wheel, a beam that the wheel would work.
                var at = new Vector3(side * 6.4f, 0f, 2.2f);
                shape.In(Html("night-0")).Box(at + Vector3.up * 0.15f, new Vector3(2.4f, 0.3f, 2f));
                shape.In(Html("night-4")).Prism(10, at + Vector3.up * 0.3f, 0.7f, 0.6f, 1.4f);
                shape.In(Html("signal-blue")).Prism(10, at + Vector3.up * 1.7f, 0.66f, 0.3f, 0.4f);
                var hub = at + new Vector3(0f, 1.1f, -0.95f);
                shape.In(Html("tin")).Box(hub + Vector3.forward * 0.2f, new Vector3(0.14f, 0.14f, 0.4f));
                shape.Turning(hub, Vector3.forward, side * 0.45f);
                shape.At(hub, new Vector3(90f, 0f, 0f));
                shape.In(Html("orange")).Hoop(18, Vector3.zero, 0.62f, 0.75f, 0.14f);
                shape.Home();
                for (int spoke = 0; spoke < 5; spoke++) shape.In(Html("brass")).Strut(hub, hub + Quaternion.Euler(0f, 0f, spoke * 72f) * Vector3.up * 0.63f, 0.07f);
                shape.Still();
                shape.Supply = 2;
                shape.In(Html("signal-blue")).Line(new[] { new Vector3(side * 5.7f, 0.8f, 2.2f), new Vector3(side * 2.4f, 0.8f, 2.2f) }, 0.2f);
                shape.Supply = 0;
            }

            // The bank of valves, and the pipe that has been patched.
            shape.Supply = 2;
            for (int i = 0; i < 5; i++)
            {
                float x = -4f + i * 2f;
                if (i == 2) continue; // the way in
                shape.In(Html("signal-blue")).Line(new[] { new Vector3(x, -0.2f, -4.6f), new Vector3(x, 1.5f, -4.6f), new Vector3(x, 1.9f, -4.2f), new Vector3(x, 1.9f, -0.6f), new Vector3(x * 0.35f, 1.9f, 0.4f) }, 0.12f);
            }
            shape.Supply = 0;
            foreach (float x in new[] { -4f, -2f, 2f, 4f })
            {
                var hub = new Vector3(x, 1f, -4.85f);
                shape.In(Html("grey-dark")).Box(new Vector3(x, 1f, -4.6f), new Vector3(0.34f, 0.3f, 0.34f));
                shape.At(hub, new Vector3(90f, 0f, 0f));
                shape.In(Html("glow-red"), 0.3f).Hoop(10, Vector3.zero, 0.2f, 0.25f, 0.05f);
                shape.Home();
                for (int spoke = 0; spoke < 3; spoke++) shape.In(Html("glow-red"), 0.3f).Strut(hub + Quaternion.Euler(0f, 0f, spoke * 60f) * Vector3.up * 0.2f, hub - Quaternion.Euler(0f, 0f, spoke * 60f) * Vector3.up * 0.2f, 0.035f);
            }
            foreach (float z in new[] { -2.9f, -2.55f, -2.2f }) // tape
            {
                shape.At(new Vector3(-2f, 1.9f, z), new Vector3(90f, z * 40f, 0f));
                shape.In(Html("ice")).Hoop(8, Vector3.zero, 0.1f, 0.16f, 0.2f);
                shape.Home();
            }

            DrawKit(kit, page, "Machines", shape, "water");
            Solid(kit, page, "Tank Solid", tank + Vector3.up * 2f, new Vector3(4.6f, 4f, 4.6f));
            foreach (float x in new[] { -6.4f, 6.4f }) Solid(kit, page, "Pump Solid " + x, new Vector3(x, 1f, 2.2f), new Vector3(2.4f, 2f, 2f));
            Weakness(kit, page, Wirenook.World.Mains.Water, new Vector3(-2f, 1.8f, -2.55f), 0.55f, 2f, 90f, SkillTags.Cold, SkillTags.Freezer);
            GameObject burst = WhenCut(Wirenook.World.Mains.Water, kit.Node(page, "Burst", new Vector3(-2f, 1.85f, -2.55f), new Vector3(180f, 0f, 0f)));
            kit.Motes(burst, "Motes", "glow-cyan", Vector3.zero, true, new Vector3(25f, 0.1f, 0f), 0.8f, 3f, 0.16f, 60, 70f, 0.1f);
            Outgoing(kit, page, Wirenook.World.Mains.Water,
                new[] { new Vector3(-7.4f, 0.4f, 2.2f), new Vector3(-9.4f, 0.4f, 2.2f), new Vector3(-9.4f, 0.4f, 5.6f), new Vector3(-9.4f, -1.4f, 5.6f) },
                new[] { new Vector3(7.4f, 0.4f, 2.2f), new Vector3(9.4f, 0.4f, 2.2f), new Vector3(9.4f, 0.4f, 5.6f), new Vector3(9.4f, -1.4f, 5.6f) });
        }

        private static Vector3 Ring(float degrees, float radius, float y = 0f)
        {
            return new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * radius, y, Mathf.Cos(degrees * Mathf.Deg2Rad) * radius);
        }

        /// <summary>
        /// /blog/index.json, translation: a tower of type. Drums of letters, each a different height,
        /// turn against each other, so that some row of them always says something; presses at the sides
        /// take an impression and hang it up to dry. The sheets are paper, and the ink is only ink.
        /// </summary>
        private static void Translation(WorldKit kit, GameObject page)
        {
            Works(kit, page);
            var shape = new KitShape();
            var middle = new Vector3(0f, 0f, 1.4f);
            shape.In(Html("night-0")).Prism(12, middle, 2.4f, 2.2f, 0.35f);
            shape.In(Html("brass")).Prism(8, middle, 0.18f, 0.18f, 5.4f);
            float up = 0.55f;
            for (int drum = 0; drum < 6; drum++)
            {
                float radius = 1.9f - drum * 0.22f, tall = 0.62f;
                shape.Turning(middle, Vector3.up, (drum % 2 == 0 ? 1f : -1f) * (0.012f + drum * 0.006f));
                shape.In(Html(drum % 2 == 0 ? "wood" : "wood-dark")).Prism(18, middle + Vector3.up * up, radius, radius, tall, 0f, true);
                shape.In(Html("brass")).Hoop(18, middle + Vector3.up * (up + 0.03f), radius, radius + 0.05f, 0.06f);
                shape.Hoop(18, middle + Vector3.up * (up + tall - 0.03f), radius, radius + 0.05f, 0.06f);
                // Letters of no alphabet: three or four strokes each, from a grid of three by five.
                for (int i = 0; i < 18; i++)
                {
                    shape.At(middle + Vector3.up * (up + 0.1f), new Vector3(0f, i * 20f + 10f, 0f));
                    Glyph(shape, new Vector3(0f, 0f, radius * Mathf.Cos(Mathf.PI / 18f) + 0.01f), 0.078f, (uint)(drum * 37 + i), "mint", 0.8f);
                    shape.Home();
                }
                up += tall + 0.14f;
            }
            shape.Still();
            shape.In(Html("mint"), 1f).Ball(middle + Vector3.up * 5.5f, 0.22f);

            // Presses, and lines of what they printed.
            foreach (int side in new[] { -1, 1 })
            {
                var at = new Vector3(side * 6.2f, 0f, 2f);
                shape.In(Html("night-4")).Box(at + Vector3.up * 0.45f, new Vector3(2f, 0.9f, 1.4f));
                shape.In(Html("paper")).Box(at + Vector3.up * 0.93f, new Vector3(1.3f, 0.03f, 0.9f));
                foreach (float x in new[] { -0.9f, 0.9f }) shape.In(Html("grey-dark")).Box(at + new Vector3(x, 1.6f, 0f), new Vector3(0.16f, 1.5f, 0.4f));
                shape.In(Html("grey-dark")).Box(at + Vector3.up * 2.35f, new Vector3(2.1f, 0.2f, 0.5f));
                shape.In(Html("brass")).Prism(8, at + Vector3.up * 1.5f, 0.1f, 0.1f, 1.3f);
                shape.In(Html("night-0")).Box(at + Vector3.up * 1.45f, new Vector3(1.4f, 0.14f, 1f));
                shape.In(Html("brass")).Strut(at + new Vector3(-0.7f, 2.75f, 0f), at + new Vector3(0.7f, 2.75f, 0f), 0.08f);
                shape.In(Html("wood")).Strut(new Vector3(side * 4.4f, 2.6f, -4.4f), new Vector3(side * 10f, 2.6f, -4.4f), 0.04f);
                foreach (float x in new[] { 4.4f, 10f }) shape.In(Html("wood-dark")).Strut(new Vector3(side * x, 0f, -4.4f), new Vector3(side * x, 2.7f, -4.4f), 0.1f);
                for (int sheet = 0; sheet < 5; sheet++)
                {
                    var hung = new Vector3(side * (5f + sheet * 1.1f), 2.58f, -4.4f);
                    shape.At(hung, new Vector3(4f * Mathf.Sin(sheet * 2.1f), 3f * Mathf.Cos(sheet * 4f), 0f));
                    shape.In(Html(sheet % 2 == 0 ? "paper" : "cream")).Box(new Vector3(0f, -0.55f, 0f), new Vector3(0.8f, 1.1f, 0.012f));
                    foreach (int face in new[] { -1, 1 })
                    {
                        for (int line = 0; line < 4; line++)
                        {
                            for (int letter = 0; letter < 5; letter++)
                            {
                                shape.At(hung + new Vector3(0f, -0.28f - line * 0.23f, 0f), new Vector3(0f, face < 0 ? 180f : 0f, 0f));
                                Glyph(shape, new Vector3(-0.28f + letter * 0.14f, 0f, 0.008f), 0.028f, (uint)(sheet * 100 + line * 10 + letter + (side + 1) * 500), "ink", 0f);
                            }
                        }
                    }
                    shape.Home();
                }
            }

            DrawKit(kit, page, "Machines", shape, "translation");
            Solid(kit, page, "Tower Solid", middle + Vector3.up * 2.7f, new Vector3(3.6f, 5.4f, 3.6f));
            foreach (float x in new[] { -6.2f, 6.2f }) Solid(kit, page, "Press Solid " + x, new Vector3(x, 1.2f, 2f), new Vector3(2f, 2.4f, 1.4f));
            Weakness(kit, page, Wirenook.World.Mains.Translation, middle + new Vector3(0f, 1.3f, -1.9f), 1f, 2f, 120f, SkillTags.Brush, SkillTags.Dye, SkillTags.Fire);
            Outgoing(kit, page, Wirenook.World.Mains.Translation,
                new[] { new Vector3(-2.2f, 0.3f, 3.4f), new Vector3(-9.6f, 0.3f, 3.4f), new Vector3(-9.6f, 0.3f, 5.6f), new Vector3(-9.6f, -1.4f, 5.6f) },
                new[] { new Vector3(2.2f, 0.3f, 3.4f), new Vector3(9.6f, 0.3f, 3.4f), new Vector3(9.6f, 0.3f, 5.6f), new Vector3(9.6f, -1.4f, 5.6f) });
        }

        /// <summary>A letter nobody reads: strokes on a grid three wide and five high, proud of the face at <paramref name="foot"/>, towards +Z.</summary>
        private static void Glyph(KitShape shape, Vector3 foot, float cell, uint seed, string colour, float glow)
        {
            shape.In(Html(colour), glow);
            int strokes = 2 + (int)(Shape.Hash(seed, 1u) * 3f);
            for (int i = 0; i < strokes; i++)
            {
                bool tall = Shape.Hash(seed, 10u + (uint)i) > 0.45f;
                float x = (int)(Shape.Hash(seed, 20u + (uint)i) * 2.99f) - 1f, y = (int)(Shape.Hash(seed, 30u + (uint)i) * 2.99f) * 2f;
                Vector3 size = tall ? new Vector3(0.7f, 4.7f, 0.3f) : new Vector3(2.7f, 0.7f, 0.3f);
                Vector3 at = tall ? new Vector3(x, 2.4f, i * 0.06f) : new Vector3(0f, 0.4f + y, i * 0.06f);
                shape.Box(foot + at * cell, size * cell);
            }
        }

        /// <summary>
        /// /llms.txt, coherence: the Quorum, and everything of the kit round it: keeps against the walls,
        /// pylons carrying the line out, a moderator on each side to step it down, ushers to hand it on,
        /// a dial to read it by. A witness stands apart with its eye on the Quorum. Come between them.
        /// </summary>
        private static void Coherence(WorldKit kit, GameObject page)
        {
            Works(kit, page);
            Machine(kit, page, "Quorum", "quorum", new Vector3(0f, 0f, 0f), 0f, new Vector3(3f, 3.4f, 3f), 1.3f);
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -8.6f : 8.6f, z = i % 2 == 0 ? 8.6f : -8.6f;
                for (int k = 0; k < 3; k++)
                    Machine(kit, page, $"Keep {i}{k}", "keep", new Vector3(x + (k == 1 ? -Mathf.Sign(x) * 1.5f : 0f), 0f, z - (k == 2 ? Mathf.Sign(z) * 1.5f : 0f)), k * 40f, new Vector3(1f, 1.9f, 1f));
            }
            foreach (int side in new[] { -1, 1 })
            {
                string which = side < 0 ? "West" : "East";
                Machine(kit, page, "Moderator " + which, "moderator", new Vector3(side * 6f, 0f, 4.4f), 90f, new Vector3(2.1f, 2.4f, 1.5f));
                Machine(kit, page, "Usher " + which, "usher", new Vector3(side * 6f, 0f, -4.4f), 0f, new Vector3(0.9f, 1.7f, 0.9f));
                Machine(kit, page, "Pylon " + which, "pylon", new Vector3(side * 5f, 0f, 9.4f), 90f, new Vector3(1f, 3f, 1f));
            }
            Machine(kit, page, "Concordometer", "concordometer", new Vector3(2.6f, 0f, -3.2f), 0f, new Vector3(0.4f, 1.2f, 0.4f));
            Machine(kit, page, "Hatch", "hatch", new Vector3(-3.4f, 0f, 6.8f));

            // The witness looks at the Quorum from the south; its gaze is the weak spot.
            Machine(kit, page, "Witness", "witness", new Vector3(-2.6f, 0f, -5.4f), 206f, new Vector3(0.6f, 1.5f, 0.6f));
            SkillCheck broken = Weakness(kit, page, Wirenook.World.Mains.Coherence, new Vector3(-2.3f, 1.42f, -4.8f), 0.4f, 4f, 90f, SkillTags.Hand, SkillTags.Head, SkillTags.Shield);

            var lines = new KitShape();
            lines.In(Html("glow-cyan"));
            foreach (int side in new[] { -1, 1 })
            {
                // From the Quorum's foot to the moderator, over the pylons and away; and to the usher.
                float end = lines.Line(new[] { new Vector3(side * 2.1f, 0.2f, 0.9f), new Vector3(side * 3.6f, 0.2f, 0.9f), new Vector3(side * 3.6f, 0.2f, 3.8f), new Vector3(side * 4.9f, 0.2f, 3.8f) }, 0.09f);
                lines.Line(new[] { new Vector3(side * 6f, 2.45f, 5f), new Vector3(side * 6f, 4.6f, 7f), new Vector3(side * 6f, 4.6f, 8.6f), new Vector3(side * 6f, 4.6f, 9.4f) }, 0.06f, end);
                lines.Line(new[] { new Vector3(side * 2.1f, 0.2f, -0.9f), new Vector3(side * 6f, 0.2f, -0.9f), new Vector3(side * 6f, 0.2f, -3.9f) }, 0.09f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 way = Ring(side * (60f + i * 60f), 1f);
                    lines.Line(new[] { new Vector3(side * 6f, 0.4f, -4.4f) + way * 0.4f, new Vector3(side * 6f, 0.1f, -4.4f) + way * 0.9f, new Vector3(side * 6f, 0.1f, -4.4f) + way * 2.2f, new Vector3(side * 6f, -0.4f, -4.4f) + way * 2.4f }, 0.045f);
                }
            }
            lines.Line(Sag(new Vector3(-6f, 4.6f, 9.4f), new Vector3(6f, 4.6f, 9.4f), 0.5f, 12), 0.06f);
            DrawKit(kit, page, "Lines", lines, "coherence");

            // When they no longer agree: tears where the lines were, and what seeps out of them.
            GameObject wrong = WhenCut(Wirenook.World.Mains.Coherence, kit.Node(page, "Wrong"));
            for (int i = 0; i < 5; i++) Machine(kit, wrong, "Rip " + i, "rip", Ring(i * 72f + 20f, 3.4f, 0.4f + 0.3f * (i % 3)), i * 50f, null, 0.8f + 0.25f * (i % 3));
            for (int i = 0; i < 6; i++) Machine(kit, wrong, "Seep " + i, "seep", Ring(i * 60f + 50f, 5.2f + i % 2), i * 80f, null, 0.8f + 0.3f * (i % 2));
            Shows(kit, kit.Node(page, "Witness Lamp", new Vector3(-2.6f, 1.75f, -5.4f)), broken,
                new[] { kit.Ball(page, "Witness Doubts", "glow-magenta", new Vector3(-2.6f, 1.72f, -5.4f), Vector3.one * 0.1f) },
                new[] { kit.Ball(page, "Witness Is Sure", "glow-cyan", new Vector3(-2.6f, 1.72f, -5.4f), Vector3.one * 0.1f) });
        }

        /// <summary>
        /// /sitemap.xml, attention: the world as a model on a table, looked at for ever by a ring of
        /// marble bunnies, which is what keeps it going; or they look at you. They can be bribed.
        /// </summary>
        private static void Attention(WorldKit kit, GameObject page)
        {
            Works(kit, page);
            Islands islands = page.transform.parent.GetComponentInChildren<Islands>(true);
            const float tile = 0.1f, top = 0.95f;
            var shape = new KitShape();
            shape.In(Html("night-0")).Prism(12, Vector3.zero, 3.7f, 3.5f, 0.2f);
            shape.In(Html("night-4")).Prism(12, Vector3.up * 0.2f, 1.2f, 1f, 0.55f);
            shape.In(Html("night-1")).Prism(12, Vector3.up * 0.75f, 3f, 3.3f, 0.15f, 0f, true);
            shape.In(Html("magenta"), 0.8f).Hoop(12, Vector3.up * 0.88f, 3.24f, 3.34f, 0.08f);
            for (int i = -4; i <= 4; i++) // a grid in the table
            {
                float reach = Mathf.Sqrt(Mathf.Max(0f, 9.6f - i * i * 0.64f)) - 0.1f;
                shape.In(Html("violet"), 0.5f).Box(new Vector3(i * 0.8f, 0.902f, 0f), new Vector3(0.012f, 0.008f, reach * 2f));
                shape.Box(new Vector3(0f, 0.902f, i * 0.8f), new Vector3(reach * 2f, 0.008f, 0.012f));
            }
            DrawKit(kit, page, "Table", shape, "attention");
            Solid(kit, page, "Table Solid", Vector3.up * 0.45f, new Vector3(5.4f, 0.9f, 5.4f));

            GameObject model = kit.Node(page, "Model", Vector3.up * top);
            var map = kit.Udon<MapModel>(model);
            map.islands = islands;
            map.room = Array.IndexOf(_rooms, Named(page.name));
            map.scale = tile;
            map.rack = new Vector3(-2.2f, 0.25f, -3.2f);
            map.rackGap = 0.45f;
            string[] tints = { "glow-cyan", "lavender", "mint", "orange", "pink", "signal-blue", "banana" };
            int parked = 0;
            map.blocks = _rooms.Select((room, i) =>
            {
                GameObject block = kit.Node(model, "Block " + room.Name, islands.Parked(i) ? map.rack + Vector3.right * (map.rackGap * parked++) : Vector3.Scale(islands.RoomAt(i), new Vector3(tile / Islands.Tile, 0f, tile / Islands.Tile)));
                kit.Box(block, "Slab", tints[room.Style.Length * 3 % tints.Length], Vector3.zero, new Vector3(room.Wide * tile - 0.02f, 0.06f, room.Deep * tile - 0.02f), default, false);
                kit.Box(block, "Top", "ice", Vector3.up * 0.045f, new Vector3(room.Wide * tile - 0.06f, 0.03f, room.Deep * tile - 0.06f), default, false);
                return block.transform;
            }).ToArray();
            map.beads = Enumerable.Range(0, 90).Select(i =>
            {
                GameObject bead = kit.Box(model, "Bead " + i, "glow-magenta", Vector3.zero, new Vector3(tile * 0.45f, 0.035f, tile * 0.45f), default, false);
                bead.SetActive(false);
                return bead.transform;
            }).ToArray();
            map.marker = kit.Facet(model, "You", "glow-orange", Vector3.up * 0.16f, new Vector3(0.1f, -0.14f, 0.1f)).transform;
            kit.Done(map);

            Material marble = Watching(kit);
            for (int i = 0; i < 10; i++)
            {
                if (i % 5 == 0) continue; // the ways in from the north and south
                Vector3 at = Ring(i * 36f, 6.4f);
                kit.Box(page, "Plinth " + i, kit.Surface("marble-navy"), at + Vector3.up * PlinthHigh * 0.5f, new Vector3(1f, PlinthHigh, 1f), new Vector3(0f, i * 36f, 0f));
                kit.Box(page, "Plinth Cap " + i, "brass", at + Vector3.up * PlinthHigh, new Vector3(1.1f, 0.06f, 1.1f), new Vector3(0f, i * 36f, 0f), false);
                GameObject bunny = kit.Drawn(page, "Watcher " + i, WorldProps.Get("stanford-bunny"), marble, at + Vector3.up * (PlinthHigh + 0.03f), default, Vector3.one * 0.42f);
                bunny.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            // The dish before the nearest: whatever is eaten is enough of a distraction.
            kit.Tube(page, "Dish", "brass", new Vector3(0f, 0.06f, -5f), new Vector3(0.7f, 0.04f, 0.7f));
            kit.Tube(page, "Dish Foot", "wood-dark", new Vector3(0f, 0.02f, -5f), new Vector3(0.4f, 0.04f, 0.4f));
            Weakness(kit, page, Wirenook.World.Mains.Attention, new Vector3(0f, 0.3f, -5f), 0.6f, 1.5f, 75f, SkillTags.Consumable, SkillTags.ConsumableFood, SkillTags.ConsumableDrink);
            Outgoing(kit, page, Wirenook.World.Mains.Attention,
                new[] { new Vector3(-3.4f, 0.2f, 1.6f), new Vector3(-8.8f, 0.2f, 1.6f), new Vector3(-8.8f, 0.2f, 8.8f), new Vector3(-8.8f, -1.4f, 8.8f) },
                new[] { new Vector3(3.4f, 0.2f, 1.6f), new Vector3(8.8f, 0.2f, 1.6f), new Vector3(8.8f, 0.2f, 8.8f), new Vector3(8.8f, -1.4f, 8.8f) });
        }

        private const float PlinthHigh = 0.9f;

        /// <summary>Marble that turns to face whoever looks at it, for as long as it has any attention to pay.</summary>
        private static Material Watching(WorldKit kit)
        {
            string name = kit.Surface("marble", "lilac-4", 1f, 0f, "glow-lavender", 0.25f);
            Material marble = kit.Copy(name, name + "-watching");
            marble.SetFloat("_Regards", 1f);
            return marble;
        }

        // ---- all of it together ----

        /// <summary>Once every room is built: the behaviour that follows the plants, and what is wrong everywhere when one fails.</summary>
        private static void FinishMains(WorldKit kit, GameObject world, Islands islands)
        {
            GameObject holder = kit.Node(world, "Mains");
            // With nothing to keep the picture together: its colours come apart.
            PostProcessProfile apart = Profile("incoherent", profile =>
            {
                ChromaticAberration colours = Setting<ChromaticAberration>(profile);
                colours.intensity.Override(0.7f);
                colours.fastMode.Override(true);
                ColorGrading grading = Setting<ColorGrading>(profile);
                grading.saturation.Override(22f);
                grading.hueShift.Override(-9f);
            });
            GameObject looks = world.transform.Find("Post Processing").gameObject;
            GameObject volume = Volume(kit, looks, "Incoherent", apart);
            volume.GetComponent<PostProcessVolume>().priority = 10f;
            WhenCut(Wirenook.World.Mains.Coherence, volume);

            // Tears in the air, in rooms people are likely to be in. Never where a gate is.
            (string room, Vector3 at, float turn)[] rips =
            {
                ("Index", new Vector3(6.5f, 0.6f, -7.5f), 30f), ("Index", new Vector3(-8.5f, 1.4f, 2.5f), 100f), ("Index", new Vector3(3f, 2.6f, 8f), 200f),
                ("Blog", new Vector3(-6f, 1f, 5f), 60f), ("Blog", new Vector3(7f, 0.4f, -4f), 340f), ("Steam", new Vector3(0f, 1f, 2f), 20f),
                ("Cohost", new Vector3(4f, 1.6f, 5f), 80f), ("Moloch", new Vector3(5f, 0.5f, -5f), 130f), ("VRChat", new Vector3(10f, 1f, 4f), 45f),
                ("Avatars", new Vector3(-4f, 1.2f, 8f), 10f), ("Theater", new Vector3(-6f, 1f, 2f), 75f), ("Tests", new Vector3(-20f, 0.8f, -8f), 60f), ("Games", new Vector3(2f, 1f, 3f), 0f),
            };
            for (int i = 0; i < rips.Length; i++)
            {
                GameObject rip = Machine(kit, Named(rips[i].room).Node, "Rip " + i, "rip", rips[i].at, rips[i].turn, null, 0.9f + 0.3f * (i % 3));
                WhenCut(Wirenook.World.Mains.Coherence, rip);
                WhenCut(Wirenook.World.Mains.Coherence, Machine(kit, Named(rips[i].room).Node, "Seep " + i, "seep", Vector3.Scale(rips[i].at, new Vector3(1f, 0f, 1f)), i * 70f));
            }

            var mains = kit.Udon<Mains>(holder);
            for (int i = 0; i < _broken.Length; i++)
                if (_broken[i] == null) throw new InvalidOperationException("nothing can break " + Supplies[i].name);
            mains.broken = _broken.ToArray();
            mains.islands = islands;
            mains.whenCut = _whenCut.Select(each => each.thing).ToArray();
            mains.whenCutOf = _whenCut.Select(each => each.main).ToArray();
            mains.whenWhole = _whenWhole.Select(each => each.thing).ToArray();
            mains.whenWholeOf = _whenWhole.Select(each => each.main).ToArray();
            kit.Done(mains);
        }
    }
}

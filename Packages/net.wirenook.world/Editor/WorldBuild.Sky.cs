using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The skies: the site's by day and by night, and those of the rooms that have their own; the
    /// shell that shows them round each room; and what floats in them.
    /// </summary>
    public static partial class WorldBuild
    {
        internal sealed class Look
        {
            public string name;
            /// <summary>Overhead, part of the way up, the horizon, below it; a cloud's lit side and its shaded one.</summary>
            public string zenith, middle, horizon, deep, top, shade;
            public string ambient, sun;
            public float ambientStrength = 1f, sunStrength = 1f, nightness, cloudiness = 1f;
            public Vector3 sunAngles;
        }

        /// <summary>Where the day's sun is: the clouds are drawn lit from there (WorldClouds).</summary>
        internal static readonly Vector3 DaySun = new Vector3(40f, 30f, 0f);

        /// <summary>The site's day, its night, then the rooms' own (docs/GATES.md). The order is the one <see cref="DayNight"/> counts in.</summary>
        internal static readonly Look[] Skies =
        {
            new Look { name = "site", zenith = "#2f86d8", middle = "#8ccdf2", horizon = "#e6eeff", deep = "#3a63d0", top = "#ffffff", shade = "#a7a3f0",
                ambient = "#b6c6ea", ambientStrength = 0.85f, sun = "#fff4e2", sunStrength = 1.15f, sunAngles = DaySun },
            new Look { name = "night", zenith = "#0b0c25", middle = "#15173f", horizon = "#4a37a8", deep = "#0b0c25", top = "#8f86d8", shade = "#1d1a4c",
                ambient = "#2a2768", ambientStrength = 0.9f, sun = "#b9a8ff", sunStrength = 0.35f, nightness = 1f, sunAngles = new Vector3(40f, 130f, 0f) },
            // A morning on a porch in Texas: low sun, gold near the ground.
            new Look { name = "texas", zenith = "#5d9fd6", middle = "#bcd9e6", horizon = "#ffe3b0", deep = "#c9a877", top = "#fff0d2", shade = "#d3a6a0", cloudiness = 0.75f,
                ambient = "#c9b8a8", ambientStrength = 0.75f, sun = "#ffd08a", sunStrength = 1.35f, sunAngles = new Vector3(14f, 250f, 0f) },
            // The notice's own dark.
            new Look { name = "seized", zenith = "#050510", middle = "#0a0a1c", horizon = "#1c1a33", deep = "#030308", top = "#2c2a4a", shade = "#0a0a16", cloudiness = 0.6f,
                ambient = "#5a5680", ambientStrength = 0.85f, sun = "#8d8bb8", sunStrength = 0.3f, nightness = 1f, sunAngles = new Vector3(60f, 20f, 0f) },
            // cohost's page: cream, and an evening that does not want to end.
            new Look { name = "cohost", zenith = "#83254f", middle = "#e56b6f", horizon = "#ffd9a8", deep = "#a33f62", top = "#fff9f2", shade = "#d0596e",
                ambient = "#f0c8b8", ambientStrength = 0.75f, sun = "#ffc28a", sunStrength = 1.05f, nightness = 0.15f, sunAngles = new Vector3(18f, 215f, 0f) },
            new Look { name = "utopiya", zenith = "#0b0b0c", middle = "#241316", horizon = "#991e2a", deep = "#0b0b0c", top = "#7d3038", shade = "#170c0e",
                ambient = "#6a5a5c", ambientStrength = 0.7f, sun = "#ffb0a0", sunStrength = 0.6f, nightness = 0.6f, sunAngles = new Vector3(22f, 160f, 0f) },
            new Look { name = "lazuli", zenith = "#15086a", middle = "#2746b8", horizon = "#e0b65a", deep = "#0d1450", top = "#f3dca0", shade = "#26379c",
                ambient = "#6f7cc8", ambientStrength = 0.8f, sun = "#ffe0a0", sunStrength = 0.8f, nightness = 0.7f, sunAngles = new Vector3(16f, 70f, 0f) },
            // Under everything, where the plants are: the sky is whatever leaks out of the pipes.
            new Look { name = "under", zenith = "#0d0f33", middle = "#171a55", horizon = "#1f7f9c", deep = "#0a0b22", top = "#57c9d8", shade = "#1a1c58", cloudiness = 0.8f,
                ambient = "#4a5a90", ambientStrength = 0.8f, sun = "#9fe8ff", sunStrength = 0.45f, nightness = 0.8f, sunAngles = new Vector3(70f, 300f, 0f) },
        };

        private static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color colour)) throw new ArgumentException("not a colour: " + hex);
            return colour;
        }

        /// <summary>The sky, the sun, and the behaviour that turns day to night and takes each room's sky up as you enter it.</summary>
        private static DayNight SkyAndSun(WorldKit kit, GameObject world)
        {
            // Materials other parts of the world ask for by name.
            kit.Stone("dungeon-wall", "bricks", 0.5f);
            kit.Stone("plaza", "paving", 0.5f, null, WorldKit.LiftPaving);
            kit.Stone("site-edge", "site-stripes", 1f);

            Material sky = kit.Shaded("sky-dome", "Wirenook/World/Sky");
            Skied(sky);
            RenderSettings.skybox = sky;
            Material pane = kit.Shaded("sky-pane", "Wirenook/World/Shell");
            Skied(pane);
            pane.SetFloat("_Coat", 0f);
            pane.SetFloat("_Mark", 0f);
            pane.SetFloat("_Where", (float)CompareFunction.Always);
            pane.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
            pane.SetFloat("_Cull", (float)CullMode.Back);
            pane.SetFloat("_ColorMask", 15f);
            pane.renderQueue = (int)RenderQueue.Geometry + 20;

            GameObject sunNode = kit.Node(world, "Sun", new Vector3(0f, 30f, 0f), DaySun);
            var sun = kit.Get<Light>(sunNode);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = false;

            // Wind, high up, everywhere: from nowhere in particular, quiet enough to talk over.
            kit.Ambience(world, "Wind", WorldArt.Wind(), Vector3.zero, 0.1f, 400f, 600f, false);

            var dayNight = kit.Udon<DayNight>(kit.Node(world, "Day and Night"));
            dayNight.sun = sun;
            dayNight.colours = Skies.SelectMany(look => new[]
            {
                Hex(look.zenith).linear, Hex(look.middle).linear, Hex(look.horizon).linear, Hex(look.deep).linear, Hex(look.top).linear, Hex(look.shade).linear,
                Hex(look.ambient) * look.ambientStrength, Hex(look.sun),
            }).ToArray();
            dayNight.sunAngles = Skies.Select(look => look.sunAngles).ToArray();
            dayNight.sunIntensity = Skies.Select(look => look.sunStrength).ToArray();
            dayNight.nightness = Skies.Select(look => look.nightness).ToArray();
            dayNight.cloudiness = Skies.Select(look => look.cloudiness).ToArray();
            dayNight.turn = 1.6f;
            dayNight.nightFrom = 19;
            dayNight.nightUntil = 7;
            dayNight.dayOnly = new GameObject[0];
            dayNight.nightOnly = new GameObject[0];
            kit.Done(dayNight);

            // The scene is saved as the site's day.
            sun.color = Hex(Skies[0].sun);
            sun.intensity = Skies[0].sunStrength;
            RenderSettings.ambientLight = Hex(Skies[0].ambient) * Skies[0].ambientStrength;
            return dayNight;
        }

        /// <summary>The sky's pictures and the numbers of its moon and stars, for any material that draws it.</summary>
        private static void Skied(Material sky)
        {
            sky.SetTexture("_CloudNoise", WorldArt.Load("cloud-noise"));
            sky.SetTexture("_CloudPanorama", WorldClouds.Import());
            if (!sky.HasProperty("_MoonTex")) return;
            sky.SetTexture("_MoonTex", WorldArt.Load("moon"));
            sky.SetColor("_Star", WorldArt.Colour("panel-strong"));
            sky.SetFloat("_StarCells", 150f);
            sky.SetFloat("_StarShare", 0.12f);
            // The moon in the north-west, 28 degrees up: clear of the logo, which hangs in the north.
            sky.SetVector("_MoonDir", new Vector4(-Mathf.Sin(50f * Mathf.Deg2Rad) * Mathf.Cos(28f * Mathf.Deg2Rad), Mathf.Sin(28f * Mathf.Deg2Rad), Mathf.Cos(50f * Mathf.Deg2Rad) * Mathf.Cos(28f * Mathf.Deg2Rad), 0f));
            sky.SetFloat("_MoonSize", 4.5f * Mathf.Deg2Rad);
            sky.SetColor("_MoonGlow", WorldArt.Colour("indigo") * 0.35f);
            EditorUtility.SetDirty(sky);
        }

        /// <summary>The queue the shell's sky is drawn in; the clear coat follows, then the sky's things, then the keep coat. All of it before 2500, where see-through things begin.</summary>
        internal const int ShellQueue = 2460, SkyThingQueue = 2470;

        /// <summary>One of the shell's three coats (Shaders/WirenookShell.shader).</summary>
        private static Material ShellCoat(WorldKit kit, int coat)
        {
            Material material = kit.Shaded(new[] { "shell-sky", "shell-clear", "shell-keep" }[coat], "Wirenook/World/Shell");
            Skied(material);
            material.SetFloat("_Coat", coat);
            material.SetFloat("_Mark", 64f);
            material.SetFloat("_Where", (float)(coat == 0 ? CompareFunction.Always : CompareFunction.Equal));
            material.SetFloat("_ZTest", (float)(coat == 0 ? CompareFunction.LessEqual : CompareFunction.Always));
            material.SetFloat("_Cull", (float)CullMode.Front);
            material.SetFloat("_ColorMask", coat == 0 ? 15f : 0f);
            material.renderQueue = coat == 2 ? 2495 : ShellQueue + coat;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Makes a material one of the sky's: drawn only where the shell is, at its true distance behind it.</summary>
        private static Material InSky(Material material, int order = 0)
        {
            if (!material.HasProperty("_Where")) throw new InvalidOperationException(material.shader.name + " can't be drawn in the sky");
            material.SetFloat("_Where", (float)CompareFunction.Equal);
            material.renderQueue = SkyThingQueue + order;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>What floats in each sky. All of it hangs round whoever is looking, wherever their room is.</summary>
        private static GameObject SkyThings(WorldKit kit, GameObject world, out GameObject[] ofSky)
        {
            GameObject things = kit.Node(world, "Sky Things");
            ofSky = Skies.Where(look => look.name != "night").Select(look => kit.Node(things, look.name)).ToArray();
            Drifters(kit, ofSky[0]);
            Cabbages(kit, ofSky[0]);
            LooseCabbages(kit, things);
            Monoliths(kit, things);
            return things;
        }
    }
}

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRCLightVolumes;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>How finely a room's volume measures its light: samples per metre, each way.</summary>
        private const float VoxelsPerMetre = 4f;

        /// <summary>
        /// VRC Light Volumes (red.sim.lightvolumes) over the rooms given: baked light kept as a
        /// grid of samples through the air of each room, which a shader that knows about light
        /// volumes reads at every pixel. Light probes give a moving thing one answer for the whole
        /// of it; a volume gives each part of it its own. What is in the volumes is measured by
        /// WorldLight.Bake, with the lightmaps; until it has run they are empty and unused.
        ///
        /// The package would make and register these itself from its menus and from the editor's
        /// update loop, neither of which a batch run reaches; and an object it made would be swept
        /// away as something this run did not ask for. So the manager and the volumes are the
        /// kit's, and the registry is written here: the manager's list of volumes, and each
        /// volume's manager and place in that list.
        /// </summary>
        private static void Volumes(WorldKit kit, GameObject world, params GameObject[] rooms)
        {
            GameObject holder = kit.Node(world, "Light Volume Manager");
            var manager = kit.Udon<LightVolumeManager>(holder);
            manager.BakingMode = 0; // Unity's progressive lightmapper
            manager.LightProbesBlending = true; // at a volume's edge, fade to light probes instead of to black
            manager.SharpBounds = true;
            // For a build the package rewrites a shader include of its own to leave out what the
            // scene does not use, and puts it back from the editor's update loop afterwards. A
            // batch build never gets that far, and the next run's stills would be drawn with the
            // leftovers. The volumes' shader is on three objects; it can keep everything.
            manager.ShaderStripping = false;

            var volumes = new LightVolumeInstance[rooms.Length];
            for (int i = 0; i < rooms.Length; i++)
            {
                // Just inside the walls, floor and ceiling: a sample on a surface is half in shadow.
                // Named for its room: the package saves a volume's textures under its object's name alone.
                GameObject node = kit.Node(rooms[i], rooms[i].name + " Light Volume", new Vector3(0f, 1.63f, 0f), default, new Vector3(4.8f, 3.04f, 4.8f));
                var volume = kit.Udon<LightVolumeInstance>(node);
                volume.Bake = true;
                volume.AdaptiveResolution = true;
                volume.VoxelsPerUnit = VoxelsPerMetre;
                volume.SmoothBlending = 0.25f;
                volume.IsDynamic = false;
                volume.IsAdditive = false;
                volume.LightVolumeManager = manager;
                volume.RegistryOrder = i;
                LightVolumeTools.ApplyRuntimeState(volume, false);
                kit.Done(volume);
                volumes[i] = volume;
            }

            manager.LightVolumeInstances = volumes;
            kit.Done(manager);
        }

        /// <summary>
        /// Point light volumes at the fires: warm light that reaches avatars whose shaders read
        /// light volumes (lilToon, Poiyomi and others), which a baked light cannot. They do nothing
        /// for anything else. Brightness at a distance d is about Intensity x size^2 / d^2, so a
        /// fire a quarter-metre across at 30 is bright at arm's length and gone by ten metres.
        ///
        /// The package fills in a light's derived numbers (its reach, its colour times its
        /// intensity) from its editor, through PointLightVolumeEditorUtility.Sync, which is
        /// internal: it is called by name here, as the package's own tests call it. At runtime
        /// each light also registers itself with the manager as it is enabled.
        /// </summary>
        private static void FireLights(WorldKit kit, GameObject world)
        {
            var manager = world.GetComponentInChildren<LightVolumeManager>(true);
            if (manager == null) throw new InvalidOperationException("no light volume manager to give the fires' lights to");
            (string at, Vector3 offset, string colour, float intensity, float size)[] fires =
            {
                ("Index/Camp", new Vector3(0f, 0.45f, 0f), "glow-warm", 30f, 0.25f),
                // And what glows in the rooms, so that it falls on whoever stands by it.
                ("Theater", new Vector3(-4.5f, 0.4f, 8f), "magenta", 16f, 0.3f), ("Theater", new Vector3(4.5f, 0.4f, 8f), "indigo", 26f, 0.3f),
                ("Games", new Vector3(-4.5f, 2.9f, 2.5f), "magenta", 14f, 0.3f), ("Games", new Vector3(0f, 2.9f, 5f), "cyan", 12f, 0.3f), ("Games", new Vector3(4.5f, 2.9f, 2.5f), "orange", 16f, 0.3f),
                ("Cohost", new Vector3(0f, 1.6f, 0f), "cohost-mango", 12f, 0.5f), ("Lazuli", new Vector3(0f, 0.3f, 1.5f), "blue", 18f, 0.3f),
                ("Notice of Seizure", new Vector3(0f, 2.4f, 2f), "signal-blue", 22f, 0.3f), ("Notice of Seizure", new Vector3(0f, 1.2f, -4f), "glow-red", 8f, 0.3f),
                ("Power", new Vector3(0f, 1.6f, 1f), "glow-orange", 26f, 0.35f), ("Water", new Vector3(0f, 1.6f, 1f), "signal-blue", 26f, 0.35f),
                ("Translation", new Vector3(0f, 1.8f, 1f), "mint", 18f, 0.35f), ("Coherence", new Vector3(0f, 2f, 0f), "glow-cyan", 30f, 0.4f), ("Attention", new Vector3(0f, 1.3f, 0f), "magenta", 22f, 0.35f),
                ("Steam", new Vector3(2.6f, 1f, 0.8f), "glow-orange", 12f, 0.3f),
            };
            MethodInfo sync = typeof(LightVolumeTools).Assembly.GetType("VRCLightVolumes.PointLightVolumeEditorUtility")
                ?.GetMethod("Sync", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (sync == null) throw new InvalidOperationException("Light Volumes no longer has PointLightVolumeEditorUtility.Sync");

            var lights = new PointLightVolumeInstance[fires.Length];
            for (int i = 0; i < fires.Length; i++)
            {
                Transform parent = world.transform.Find(fires[i].at);
                if (parent == null) throw new InvalidOperationException("no " + fires[i].at + " for its fire's light");
                GameObject node = kit.Node(parent.gameObject, i == 0 ? "Fire Light" : "Glow Light " + i, fires[i].offset);
                var light = kit.Udon<PointLightVolumeInstance>(node);
                light.IsDynamic = false; // a room is only ever moved while its lights are off
                light.LightType = 0; // point
                light.ProjectionMode = 0; // parametric
                light.Projection = 0;
                light.Color = WorldArt.Colour(fires[i].colour);
                light.Intensity = fires[i].intensity;
                light.LightSourceSize = fires[i].size;
                light.ShadingStrength = 1f;
                light.LightVolumeManager = manager;
                light.RegistryOrder = i;
                sync.Invoke(null, new object[] { light, false, false, false });
                kit.Done(light);
                lights[i] = light;
            }
            manager.PointLightVolumeInstances = lights;
            kit.Done(manager);
        }

        /// <summary>
        /// A surface whose shader reads light volumes (the package's own sample shader), for
        /// things in the world that are not static. Outside every volume it is lit by light probes.
        /// </summary>
        internal static Material Volumed(WorldKit kit, string name, Color colour, float smoothness = 0.1f)
        {
            Material material = kit.Shaded(name, "Light Volume Samples/Light Volume PBR");
            material.color = colour;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Speculars", 0f);
            material.DisableKeyword("_SPECULARS_ON");
            material.SetColor("_EmissionColor", Color.black);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}

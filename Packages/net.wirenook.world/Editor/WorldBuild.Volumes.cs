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

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Post-processing (PPv2), on PC only (VRChat does not run it on Android): a day look and a
    /// night look, two global volumes on their own layer, each switched on by DayNight with its
    /// half of the day. Day is a little bloom and nothing else; night blooms the glowing things
    /// more, cools and darkens the edges of the view, the press kit's night stage.
    /// </summary>
    public static partial class WorldBuild
    {
        /// <summary>The layer the volumes are on, which the reference camera's layer looks at. Named here (ProjectSettings/TagManager.asset).</summary>
        private const int PostLayer = 22;

        private static void PostProcessing(WorldKit kit, GameObject world, GameObject referenceCamera, DayNight dayNight)
        {
            NameLayer(PostLayer, "PostProcessing");

            var layer = kit.Get<PostProcessLayer>(referenceCamera);
            var resources = AssetDatabase.LoadAssetAtPath<PostProcessResources>("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
            if (resources != null) layer.Init(resources);
            layer.volumeLayer = 1 << PostLayer;
            layer.volumeTrigger = referenceCamera.transform;
            layer.antialiasingMode = PostProcessLayer.Antialiasing.None;
            layer.stopNaNPropagation = true;
            EditorUtility.SetDirty(layer);

            PostProcessProfile day = Profile("day", profile =>
            {
                Bloom bloom = Setting<Bloom>(profile);
                bloom.intensity.Override(1.1f);
                bloom.threshold.Override(1.05f);
                bloom.softKnee.Override(0.5f);
                bloom.diffusion.Override(6f);
                ColorGrading grading = Setting<ColorGrading>(profile);
                grading.saturation.Override(6f);
                grading.contrast.Override(4f);
                Vignette vignette = Setting<Vignette>(profile);
                vignette.intensity.Override(0.14f);
                vignette.smoothness.Override(0.4f);
                vignette.color.Override(WorldArt.Colour("blue"));
            });
            PostProcessProfile night = Profile("night", profile =>
            {
                Bloom bloom = Setting<Bloom>(profile);
                bloom.intensity.Override(2.6f);
                bloom.threshold.Override(0.8f);
                bloom.softKnee.Override(0.6f);
                bloom.diffusion.Override(7f);
                bloom.color.Override(WorldArt.Colour("lavender"));
                ColorGrading grading = Setting<ColorGrading>(profile);
                grading.temperature.Override(-14f);
                grading.tint.Override(8f);
                grading.saturation.Override(-4f);
                grading.contrast.Override(8f);
                Vignette vignette = Setting<Vignette>(profile);
                vignette.intensity.Override(0.32f);
                vignette.smoothness.Override(0.45f);
                vignette.color.Override(WorldArt.Colour("night-0"));
            });

            GameObject looks = kit.Node(world, "Post Processing");
            GameObject dayVolume = Volume(kit, looks, "Day", day);
            GameObject nightVolume = Volume(kit, looks, "Night", night);
            nightVolume.SetActive(false);
            dayNight.dayOnly = new[] { dayVolume };
            dayNight.nightOnly = new[] { nightVolume };
            kit.Done(dayNight);
            PostSwitch(kit, world, looks);
        }

        /// <summary>
        /// In the hall of mirrors, under the mirror's switch: post-processing off and on again, for
        /// whoever presses it, to compare an avatar with and without it. The rooms are built
        /// before this, so the hall is found by name.
        /// </summary>
        private static void PostSwitch(WorldKit kit, GameObject world, GameObject looks)
        {
            Transform hall = null;
            foreach (Transform each in world.GetComponentsInChildren<Transform>(true))
            {
                if (each.name == "Mirror Hall") { hall = each; break; }
            }
            if (hall == null) throw new System.InvalidOperationException("post switch: no Mirror Hall to put it in");
            GameObject button = kit.Box(hall.gameObject, "Post Switch", "glow-cyan", new Vector3(2.2f, 1.2f, 0.9f), new Vector3(0.2f, 0.2f, 0.08f), new Vector3(0f, 90f, 0f));
            var flip = kit.Udon<LocalSwitch>(button);
            flip.targets = new[] { looks };
            kit.Done(flip, "Post-processing on / off (for you)");
            kit.Words(hall.gameObject, "Post Switch Words", "post", new Vector3(2.44f, 1.45f, 0.9f), 0.08f, "ink", Facing(-1f, 0f));
        }

        private static GameObject Volume(WorldKit kit, GameObject parent, string name, PostProcessProfile profile)
        {
            GameObject holder = kit.Node(parent, name);
            holder.layer = PostLayer;
            var volume = kit.Get<PostProcessVolume>(holder);
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);
            return holder;
        }

        private static PostProcessProfile Profile(string name, System.Action<PostProcessProfile> set)
        {
            string folder = WorldArt.Root + "/Post";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<PostProcessProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            set(profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>The profile's settings of that kind, added (and kept in the profile's file) if it has none.</summary>
        private static T Setting<T>(PostProcessProfile profile) where T : PostProcessEffectSettings
        {
            if (profile.TryGetSettings(out T found)) return found;
            T made = profile.AddSettings<T>();
            made.name = typeof(T).Name;
            made.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(made, profile);
            return made;
        }

        private static void NameLayer(int index, string name)
        {
            Object[] managers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (managers.Length == 0) return;
            var tags = new SerializedObject(managers[0]);
            SerializedProperty slot = tags.FindProperty("layers").GetArrayElementAtIndex(index);
            if (slot.stringValue == name) return;
            slot.stringValue = name;
            tags.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

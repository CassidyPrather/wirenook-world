using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UdonSharp;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.SDK3.ClientSim.Editor;
using VRC.SDK3.Components;
using VRC.SDKBase;
using Wirenook.SkillChecks;
using Wirenook.SkillChecks.Editor;
using Object = UnityEngine.Object;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Generates the world: the pictures, sounds and materials, the UdonSharp program assets, then
    /// the scene. Nothing here is edited by hand afterwards; change the code and run it again.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldBuild.Rebuild
    ///
    /// The scene is edited in place, never recreated (see <see cref="WorldKit"/>), so a run that
    /// changes nothing leaves no diff, and ids a build stored in the scene survive.
    ///
    /// The areas are in the other parts of this class, one file each: the hub and its stalls, the
    /// contact lab, the grill, the lighting rooms, the render-queue gallery, the dungeon.
    /// </summary>
    public static partial class WorldBuild
    {
        public const string ScenePath = "Assets/Scenes/Wirenook.unity";

        private const string RuntimeFolder = WorldArt.Root + "/Runtime";
        private const string SerializedPrograms = "Assets/SerializedUdonPrograms";

        /// <summary>The world's own UdonSharp behaviours. The skill checks bring theirs.</summary>
        private static readonly Type[] Behaviours = { typeof(TagLamps), typeof(Patrol), typeof(LocalSwitch), typeof(Seat), typeof(Walking) };

        [MenuItem("Tools/Wirenook/Rebuild World")]
        private static void RebuildFromMenu()
        {
            Debug.Log(Rebuild());
        }

        /// <summary>
        /// Proves the project compiles: reaching this method at all means every C# assembly did, and
        /// this compiles every UdonSharp program on top. Changes nothing.
        /// </summary>
        public static string Compile()
        {
            UdonPrograms.Compile();
            UdonPrograms.ThrowOnErrors();
            int assemblies = UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length;
            int programs = UdonSharpProgramAsset.GetAllUdonSharpPrograms().Length;
            return $"compile: {assemblies} script assemblies and {programs} UdonSharp programs, no errors";
        }

        public static string Rebuild()
        {
            var report = new List<string>();

            EnsureProject(report);
            EnsurePrograms(report);
            WorldArt.Textures();
            WorldArt.Sounds();
            BuildScene(report);
            AllowSerializedPrograms();

            AssetDatabase.SaveAssets();
            return string.Join("\n", report);
        }

        // ---- project ----

        private const int InputHandlerBoth = 2;

        /// <summary>
        /// What the SDK's control panel and ClientSim's settings window offer as buttons, and do not
        /// work without.
        /// </summary>
        private static void EnsureProject(List<string> report)
        {
            if (!UpdateLayers.AreLayersSetup())
            {
                UpdateLayers.SetupEditorLayers();
                report.Add("project: set up the VRChat layers");
            }

            if (!UpdateLayers.IsCollisionLayerMatrixSetup())
            {
                UpdateLayers.SetupCollisionLayerMatrix();
                report.Add("project: set up the VRChat collision matrix");
            }

            if (!ClientSimProjectSettingsSetup.IsUsingCorrectInputAxesSettings())
            {
                ClientSimProjectSettingsSetup.ApplyClientSimInputAxes();
                report.Add("project: took ClientSim's input axes");
            }

            if (!ClientSimProjectSettingsSetup.IsUsingCorrectAudioSettings())
            {
                ClientSimProjectSettingsSetup.SetAudioSettings();
                report.Add("project: set the audio spatializer to OculusSpatializer");
            }

            // VRChat and ClientSim read both the old Input Manager and the Input System package.
            // With the old one alone ClientSim's player has no input object and throws every frame.
            // ClientSim's own check accepts that setting and its fix chooses the new one alone, so
            // this is set here. Unity applies it when the editor next starts.
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/ProjectSettings.asset"));
            SerializedProperty input = settings.FindProperty("activeInputHandler");
            if (input.intValue != InputHandlerBoth)
            {
                input.intValue = InputHandlerBoth;
                settings.ApplyModifiedPropertiesWithoutUndo();
                report.Add("project: set Active Input Handling to Both; it takes effect on the next editor start");
            }
        }

        // ---- UdonSharp ----

        private static IEnumerable<UdonSharpProgramAsset> Programs()
        {
            foreach (Type behaviour in SkillCheckBuilder.Behaviours)
                yield return AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(UdonPrograms.ProgramPath(behaviour, SkillCheckBuilder.WorldFolder));
            foreach (Type behaviour in Behaviours)
                yield return AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(UdonPrograms.ProgramPath(behaviour, RuntimeFolder));
        }

        private static void EnsurePrograms(List<string> report)
        {
            // Let the compile UdonSharp starts by itself on load finish before creating anything.
            UdonPrograms.Compile();

            SkillCheckBuilder.EnsurePrograms(report);
            UdonPrograms.EnsureAssembly(RuntimeFolder + "/Wirenook.World.Runtime.asmdef", RuntimeFolder + "/Wirenook.World.Runtime.asset", report);
            foreach (Type behaviour in Behaviours) UdonPrograms.EnsureProgram(behaviour, RuntimeFolder, report);
            AssetDatabase.SaveAssets();

            UdonPrograms.Compile();
            UdonPrograms.ThrowOnErrors();
            foreach (UdonSharpProgramAsset program in Programs())
            {
                if (program == null || program.SerializedProgramAsset == null || program.SerializedProgramAsset.RetrieveProgram() == null)
                    throw new InvalidOperationException("UdonSharp left a behaviour without a program");
            }

            ClearProgramSignatures();
            report.Add($"udon: compiled {Programs().Count()} behaviours");
        }

        internal static void CompileUdon()
        {
            UdonPrograms.Compile();
        }

        internal static void ClearProgramSignatures()
        {
            foreach (UdonSharpProgramAsset program in Programs()) UdonPrograms.ClearSignature(program);
        }

        /// <summary>
        /// Assets/SerializedUdonPrograms is a cache the SDK fills with one compiled program per
        /// program asset in the project, its own samples included, each under a GUID of that machine.
        /// Ours and the skill checks' are committed so the scene's references to them hold on every
        /// machine; the rest is ignored. The folder's .gitignore is rewritten here to say which is which.
        /// </summary>
        private static void AllowSerializedPrograms()
        {
            var text = new StringBuilder();
            text.Append("# Written by WorldBuild.Rebuild. The SDK compiles every Udon program in the project into this\n");
            text.Append("# folder; only the programs of our own behaviours are kept in git.\n");
            text.Append("/*\n!/.gitignore\n");
            foreach (UdonSharpProgramAsset program in Programs().OrderBy(asset => asset.name, StringComparer.Ordinal))
            {
                string name = Path.GetFileName(UdonPrograms.SerializedPath(program));
                text.Append($"# {program.name}\n!/{name}\n!/{name}.meta\n");
            }

            string file = SerializedPrograms + "/.gitignore";
            if (!File.Exists(file) || File.ReadAllText(file) != text.ToString())
                File.WriteAllText(file, text.ToString(), new UTF8Encoding(false));
        }

        // ---- scene ----

        private static void BuildScene(List<string> report)
        {
            bool existed = File.Exists(ScenePath);
            Scene scene = existed
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var kit = new WorldKit(scene);
            GameObject world = kit.Node(null, "World");

            Surroundings(kit, world);
            GameObject spawn = Hub(kit, world);
            Stalls(kit, world);
            Lab(kit, world);
            Grill(kit, world);
            Rooms(kit, world);
            Gallery(kit, world);
            Dungeon(kit, world);
            Wilds(kit, world);
            Camp(kit, world);
            Yard(kit, world);
            Review(kit, world);

            var descriptor = kit.Get<VRCSceneDescriptor>(world);
            descriptor.spawns = new[] { spawn.transform };
            descriptor.spawnOrder = VRC_SceneDescriptor.SpawnOrder.Random;
            descriptor.spawnRadius = 1.5f;
            descriptor.RespawnHeightY = -20f;
            descriptor.ReferenceCamera = null;
            // The descriptor brings a Pipeline Manager with it, and the world's id lives there. It
            // comes from Spec/world.json, so a scene made afresh is still the same world on VRChat.
            var pipeline = kit.Get<VRC.Core.PipelineManager>(world);
            string id = ReadWorld().id;
            if (!string.IsNullOrEmpty(id) && pipeline.blueprintId != id)
            {
                pipeline.contentType = VRC.Core.PipelineManager.ContentType.world;
                pipeline.blueprintId = id;
                EditorUtility.SetDirty(pipeline);
            }

            EditorUtility.SetDirty(descriptor);

            // VRChat gives nobody a jump unless the world does, as each player arrives.
            var walking = kit.Udon<Walking>(world);
            walking.jump = 3f;
            walking.walk = 2f;
            walking.run = 4f;
            walking.strafe = 2f;
            kit.Done(walking);

            int count = kit.Count;
            int removed = kit.Sweep();

            EditorSceneManager.MarkSceneDirty(scene);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("could not save " + ScenePath);

            report.Add($"scene: {(existed ? "updated" : "created")} {ScenePath}, {count} objects" +
                       (removed > 0 ? $", {removed} removed" : ""));
        }

        /// <summary>The ground, the night sky with the rabbit's moon in the north, and the light everything outdoors is seen by.</summary>
        private static void Surroundings(WorldKit kit, GameObject world)
        {
            // The town's stone, for whichever part of the world asks first.
            kit.Stone("dungeon-wall", "bricks", 0.5f);

            // Out to the mountains (WorldBuild.Wilds): two metres to a tile, a metre to a square.
            kit.Lit("ground", Color.white, "checker-night", 0f, new Vector2(140f, 140f));
            kit.Box(world, "Ground", "ground", new Vector3(0f, -0.25f, 8f), new Vector3(280f, 0.5f, 280f));

            GameObject moonlight = kit.Node(world, "Moonlight", new Vector3(0f, 20f, 0f), new Vector3(52f, 24f, 0f));
            var light = kit.Get<Light>(moonlight);
            light.type = LightType.Directional;
            light.color = WorldArt.Colour("panel-strong");
            light.intensity = 0.85f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.6f;
            light.lightmapBakeType = LightmapBakeType.Realtime;

            // Not "sky.mat": that is the palette colour of the same name, which the kit makes a lit
            // material for whenever something is painted with it. The two shared a file once, and
            // the world had a Standard material for a sky, which is black.
            string path = WorldArt.Root + "/Materials/night-sky.mat";
            Shader panorama = Shader.Find("Skybox/Panoramic");
            if (panorama == null) throw new InvalidOperationException("Unity has no Skybox/Panoramic shader");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(panorama) { name = "night-sky" };
                AssetDatabase.CreateAsset(sky, path);
            }
            if (sky.shader != panorama) sky.shader = panorama;
            sky.SetTexture("_MainTex", WorldArt.Load("sky"));
            sky.SetFloat("_Mapping", 1f);
            sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
            sky.SetFloat("_ImageType", 0f);
            sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            sky.SetFloat("_Rotation", 90f);
            sky.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(WorldArt.Colour("lilac-1"), WorldArt.Colour("lavender"), 0.5f) * 0.9f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = false;
        }

        // ---- shared pieces ----

        /// <summary>The angles that turn something made to be read from the south so that it is read from that direction instead.</summary>
        private static Vector3 Facing(float x, float z)
        {
            return new Vector3(0f, Mathf.Atan2(-x, -z) * Mathf.Rad2Deg, 0f);
        }

        /// <summary>A bar that fills from left to right with a check, on a dark back.</summary>
        private static void Bar(WorldKit kit, GameObject parent, string name, SkillCheck check, Vector3 position, float width, Vector3 angles = default, string fill = "glow-orange")
        {
            // The back stands three centimetres proud of where the bar is put, and the fill as far
            // again proud of the back: nearer than that and they flicker from across a room.
            GameObject bar = kit.Node(parent, name, position, angles);
            kit.Box(bar, "Back", "ink", Vector3.zero, new Vector3(width + 0.06f, 0.14f, 0.06f), default, false);
            GameObject filling = kit.Box(bar, "Fill", fill, new Vector3(0f, 0f, -0.05f), new Vector3(width, 0.08f, 0.03f), default, false);
            var motion = kit.Udon<SkillMotion>(bar);
            motion.check = check;
            motion.target = filling.transform;
            motion.move = true;
            motion.fromPosition = new Vector3(-width * 0.5f, 0f, -0.05f);
            motion.toPosition = new Vector3(0f, 0f, -0.05f);
            motion.size = true;
            motion.fromScale = new Vector3(0.001f, 0.08f, 0.03f);
            motion.toScale = new Vector3(width, 0.08f, 0.03f);
            kit.Done(motion);
        }

        /// <summary>The sounds of a check, from the object it is on: loops while it moves, a note when it completes or is undone.</summary>
        private static void Voice(WorldKit kit, GameObject target, SkillCheck check, bool loops = true, AudioClip complete = null)
        {
            GameObject voice = kit.Node(target, "Voice");
            var source = kit.Get<AudioSource>(voice);
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1f;
            source.maxDistance = 9f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = 0.5f;
            source.clip = null;
            kit.Heard(source);

            var sound = kit.Udon<SkillSound>(voice);
            sound.check = check;
            sound.loop = loops ? source : null;
            sound.advancingLoop = WorldArt.Clip("advance");
            sound.regressingLoop = WorldArt.Clip("regress");
            sound.oneShot = source;
            sound.completeClip = complete != null ? complete : WorldArt.Clip("complete");
            sound.incompleteClip = WorldArt.Clip("undone");
            kit.Done(sound);
        }

        /// <summary>Colours renderers from a check: one colour empty, another full.</summary>
        private static void Glow(WorldKit kit, GameObject holder, SkillCheck check, string empty, string full, params GameObject[] shown)
        {
            var glow = kit.Udon<SkillGlow>(holder);
            glow.check = check;
            glow.renderers = shown.Select(target => (Renderer)target.GetComponent<MeshRenderer>()).ToArray();
            glow.emptyColor = WorldArt.Colour(empty);
            glow.fullColor = WorldArt.Colour(full);
            glow.emission = full.StartsWith("glow-", StringComparison.Ordinal) ? 1.2f : 0f;
            glow.showAdvancing = glow.showRegressing = glow.showComplete = false;
            glow.lamp = null;
            kit.Done(glow);
        }

        /// <summary>Things shown while a check is complete, and things shown while it is not.</summary>
        private static SkillToggle Shows(WorldKit kit, GameObject holder, SkillCheck check, GameObject[] whenComplete, GameObject[] whenIncomplete, bool startsComplete = false)
        {
            // The scene is saved the way the check starts, so that nothing flickers in the first frame.
            foreach (GameObject shown in whenComplete ?? new GameObject[0]) shown.SetActive(startsComplete);
            foreach (GameObject shown in whenIncomplete ?? new GameObject[0]) shown.SetActive(!startsComplete);
            var toggle = kit.Udon<SkillToggle>(holder);
            toggle.check = check;
            toggle.whenComplete = whenComplete ?? new GameObject[0];
            toggle.whenIncomplete = whenIncomplete ?? new GameObject[0];
            toggle.whenAdvancing = new GameObject[0];
            toggle.whenRegressing = new GameObject[0];
            toggle.rangeMin = 0f;
            toggle.rangeMax = 1f;
            toggle.insideRange = new GameObject[0];
            toggle.belowRange = new GameObject[0];
            toggle.aboveRange = new GameObject[0];
            kit.Done(toggle);
            return toggle;
        }

        private static string[] Tags(params string[] tags)
        {
            return tags;
        }
    }
}

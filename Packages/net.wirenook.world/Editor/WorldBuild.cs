using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UdonSharp;
using UdonSharp.Compiler;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Dynamics;
using VRC.SDK3.ClientSim.Editor;
using VRC.SDK3.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDKBase;
using VRC.Udon;
using Object = UnityEngine.Object;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Generates the world: the UdonSharp program assets, then the scene. Nothing here is edited by
    /// hand afterwards; change this file and run it again.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldBuild.Rebuild
    ///
    /// The scene is edited in place, never recreated: every object is found by its path or made,
    /// every component found or added, and whatever this file no longer mentions is removed. An
    /// object therefore keeps its id inside the scene file from one run to the next, and a run that
    /// changes nothing leaves no diff.
    /// </summary>
    public static class WorldBuild
    {
        public const string ScenePath = "Assets/Scenes/Wirenook.unity";

        private const string RuntimeFolder = "Packages/net.wirenook.world/Runtime";
        private const string RuntimeAssembly = RuntimeFolder + "/Wirenook.World.Runtime.asmdef";
        private const string UdonAssembly = RuntimeFolder + "/Wirenook.World.Runtime.asset";
        private const string SerializedPrograms = "Assets/SerializedUdonPrograms";

        /// <summary>The UdonSharp behaviours of the world. Each gets a program asset beside its script.</summary>
        private static readonly Type[] Behaviours = { typeof(ToggleCube), typeof(FireCounter) };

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
            CompileUdon();
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
                throw new InvalidOperationException("UdonSharp did not compile; its errors are in the log");

            int assemblies = UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length;
            int programs = UdonSharpProgramAsset.GetAllUdonSharpPrograms().Length;
            return $"compile: {assemblies} script assemblies and {programs} UdonSharp programs, no errors";
        }

        public static string Rebuild()
        {
            var report = new List<string>();

            EnsureProject(report);
            EnsurePrograms(report);
            BuildScene(report);
            AllowSerializedPrograms();

            AssetDatabase.SaveAssets();
            return string.Join("\n", report);
        }

        // ---- project ----

        /// <summary>
        /// What the SDK's control panel offers as "Setup Layers" and "Set Collision Matrix" buttons,
        /// and refuses to build a world without.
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

            // What ClientSim's settings window offers to fix, and does not run without.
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

        private const int InputHandlerBoth = 2;

        // ---- UdonSharp ----

        private static void EnsurePrograms(List<string> report)
        {
            // UdonSharp starts a compile of its own when the editor loads and finds a changed script.
            // It runs on another thread and reads the caches the assets below invalidate, so let it
            // finish before creating anything.
            CompileUdon();

            // UdonSharp only compiles scripts of Assembly-CSharp and of assemblies that have one of
            // these assets pointing at their asmdef.
            var assembly = AssetDatabase.LoadAssetAtPath<UdonSharpAssemblyDefinition>(UdonAssembly);
            var definition = AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>(RuntimeAssembly);
            if (definition == null) throw new InvalidOperationException("no assembly definition at " + RuntimeAssembly);
            if (assembly == null)
            {
                assembly = ScriptableObject.CreateInstance<UdonSharpAssemblyDefinition>();
                assembly.sourceAssembly = definition;
                AssetDatabase.CreateAsset(assembly, UdonAssembly);
                UdonSharpEditorUtility.ResetAssemblyCaches();
                report.Add("udon: created " + UdonAssembly);
            }
            else if (assembly.sourceAssembly != definition)
            {
                assembly.sourceAssembly = definition;
                EditorUtility.SetDirty(assembly);
                UdonSharpEditorUtility.ResetAssemblyCaches();
            }

            foreach (Type behaviour in Behaviours)
            {
                string scriptPath = RuntimeFolder + "/" + behaviour.Name + ".cs";
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
                if (script == null || script.GetClass() != behaviour)
                    throw new InvalidOperationException($"{behaviour.Name} must be the class in {scriptPath}");

                string programPath = RuntimeFolder + "/" + behaviour.Name + ".asset";
                var program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(programPath);
                if (program == null)
                {
                    program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
                    program.sourceCsScript = script;
                    AssetDatabase.CreateAsset(program, programPath);
                    report.Add("udon: created " + programPath);
                }
                else if (program.sourceCsScript != script)
                {
                    program.sourceCsScript = script;
                    EditorUtility.SetDirty(program);
                }

                // A new asset is "version unknown" until UdonSharp's upgrader has looked at its script
                // for syntax from before 1.0, which it does from the editor's update loop. Until then
                // UdonSharp refuses to copy values into the behaviour. Our scripts are written for
                // this version; say so.
                program.ScriptVersion = UdonSharpProgramVersion.CurrentVersion;
            }

            AssetDatabase.SaveAssets();

            CompileUdon();
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
                throw new InvalidOperationException("UdonSharp did not compile; its errors are in the log");

            foreach (Type behaviour in Behaviours)
            {
                var program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(RuntimeFolder + "/" + behaviour.Name + ".asset");
                if (program.SerializedProgramAsset == null || program.SerializedProgramAsset.RetrieveProgram() == null)
                    throw new InvalidOperationException($"UdonSharp left no program for {behaviour.Name}");
            }

            ClearProgramSignatures();
            report.Add($"udon: compiled {Behaviours.Length} behaviours");
        }

        /// <summary>
        /// The SDK's exporter signs every compiled program with a key it makes for that one build
        /// and leaves the signature in the asset. It means nothing afterwards and differs every
        /// time, so the committed programs carry none.
        /// </summary>
        internal static void ClearProgramSignatures()
        {
            foreach (Type behaviour in Behaviours)
            {
                var program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(RuntimeFolder + "/" + behaviour.Name + ".asset");
                if (program == null || program.SerializedProgramAsset == null) continue;

                var serialized = new SerializedObject(program.SerializedProgramAsset);
                SerializedProperty signature = serialized.FindProperty("serializedSignature");
                if (signature == null || !signature.isArray || signature.arraySize == 0) continue;

                signature.ClearArray(); // a byte array; the scene file shows it as hex
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// In the editor UdonSharp compiles on a background task and picks the result up from the
        /// editor's update loop, which a batch run never reaches. CompileSync waits for a compile
        /// already under way, starts one and waits for that.
        /// </summary>
        internal static void CompileUdon()
        {
            UdonSharpCompilerV1.CompileSync(new UdonSharpCompileOptions { IsEditorBuild = true });
        }

        /// <summary>
        /// Assets/SerializedUdonPrograms is a cache the SDK fills with one compiled program per
        /// program asset in the project, its own samples included, each under a GUID of that machine.
        /// Ours are committed so the scene's references to them hold on every machine; the rest is
        /// ignored. The folder's .gitignore is rewritten here to say which is which.
        /// </summary>
        private static void AllowSerializedPrograms()
        {
            var text = new StringBuilder();
            text.Append("# Written by WorldBuild.Rebuild. The SDK compiles every Udon program in the project into this\n");
            text.Append("# folder; only the programs of our own behaviours are kept in git.\n");
            text.Append("/*\n!/.gitignore\n");
            foreach (Type behaviour in Behaviours.OrderBy(type => type.Name, StringComparer.Ordinal))
            {
                var program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(RuntimeFolder + "/" + behaviour.Name + ".asset");
                string path = AssetDatabase.GetAssetPath(program.SerializedProgramAsset);
                string name = Path.GetFileName(path);
                text.Append($"# {behaviour.Name}\n!/{name}\n!/{name}.meta\n");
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

            var kept = new HashSet<GameObject>();

            // The world itself: the descriptor VRChat looks for, and where people arrive.
            GameObject world = Find(scene, null, "World", kept);
            GameObject spawn = Find(scene, world, "Spawn", kept);
            Place(spawn, new Vector3(0f, 0f, -2f));

            var descriptor = Component<VRCSceneDescriptor>(world);
            descriptor.spawns = new[] { spawn.transform };
            descriptor.spawnOrder = VRC_SceneDescriptor.SpawnOrder.First;
            descriptor.RespawnHeightY = -20f;
            descriptor.ReferenceCamera = null;
            // The descriptor brings a Pipeline Manager with it; the world's id lives there once a
            // person has uploaded it. Never set one here.
            Component<VRC.Core.PipelineManager>(world);
            EditorUtility.SetDirty(descriptor);

            GameObject sun = Find(scene, world, "Sun", kept);
            Place(sun, new Vector3(0f, 5f, 0f), Quaternion.Euler(50f, -30f, 0f));
            var light = Component<Light>(sun);
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.shadows = LightShadows.Soft;

            GameObject floor = Find(scene, world, "Floor", kept);
            Place(floor, Vector3.zero, Quaternion.identity, new Vector3(2f, 1f, 2f));
            Shape(floor, "Plane.fbx");
            Component<MeshCollider>(floor).sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;

            // A cube that shows and hides a lamp for everyone.
            GameObject cube = Find(scene, world, "ToggleCube", kept);
            Place(cube, new Vector3(-1f, 1f, 0f), Quaternion.identity, Vector3.one * 0.3f);
            Shape(cube, "Cube.fbx");
            Component<BoxCollider>(cube);

            GameObject lamp = Find(scene, cube, "Lamp", kept);
            Place(lamp, new Vector3(0f, 1.5f, 0f), Quaternion.identity, Vector3.one * 0.5f);
            Shape(lamp, "Sphere.fbx");
            lamp.SetActive(false);

            var toggle = Behaviour<ToggleCube>(cube);
            toggle.target = lamp;
            toggle.shown = false;
            UdonSharpEditorUtility.CopyProxyToUdon(toggle);
            // What the player reads when aiming at it. Kept by the UdonBehaviour, not the C# component.
            UdonSharpEditorUtility.GetBackingUdonBehaviour(toggle).InteractionText = "Toggle";

            // A basin that counts the fire brought to it.
            GameObject basin = Find(scene, world, "FireBasin", kept);
            Place(basin, new Vector3(1f, 1f, 0f));

            var receiver = Component<VRCContactReceiver>(basin);
            receiver.shapeType = ContactBase.ShapeType.Sphere;
            receiver.radius = 0.25f;
            receiver.collisionTags = new List<string> { FireCounter.FireTag };
            receiver.contentTypes = DynamicsUsageFlags.Everything;
            receiver.allowSelf = true;
            receiver.allowOthers = true;
            receiver.localOnly = false;
            receiver.receiverType = ContactReceiver.ReceiverType.Constant;
            EditorUtility.SetDirty(receiver);

            GameObject gauge = Find(scene, basin, "Gauge", kept);
            Place(gauge, new Vector3(0f, 0.4f, 0f), Quaternion.identity, new Vector3(0.05f, 0f, 0.05f));
            Shape(gauge, "Cube.fbx");

            var counter = Behaviour<FireCounter>(basin);
            counter.goal = 3;
            counter.gauge = gauge.transform;
            counter.count = 0;
            counter.progress = 0f;
            UdonSharpEditorUtility.CopyProxyToUdon(counter);

            // Something of the world's own that carries fire, to pick up and bring to the basin.
            GameObject ember = Find(scene, world, "Ember", kept);
            Place(ember, new Vector3(0f, 1f, 0.5f), Quaternion.identity, Vector3.one * 0.1f);
            Shape(ember, "Sphere.fbx");
            Component<SphereCollider>(ember);
            var body = Component<Rigidbody>(ember);
            body.useGravity = false;
            body.isKinematic = true;
            Component<VRCPickup>(ember);
            Component<VRCObjectSync>(ember);

            var sender = Component<VRCContactSender>(ember);
            sender.shapeType = ContactBase.ShapeType.Sphere;
            sender.radius = 0.5f; // in the ember's own scale: its surface
            sender.collisionTags = new List<string> { FireCounter.FireTag };
            sender.contentTypes = DynamicsUsageFlags.Everything;
            EditorUtility.SetDirty(sender);

            int removed = RemoveOthers(scene, kept);

            EditorSceneManager.MarkSceneDirty(scene);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("could not save " + ScenePath);

            report.Add($"scene: {(existed ? "updated" : "created")} {ScenePath}, {kept.Count} objects" +
                       (removed > 0 ? $", {removed} removed" : ""));
        }

        /// <summary>The child of that name, made if it is not there. A null parent means a root object.</summary>
        private static GameObject Find(Scene scene, GameObject parent, string name, HashSet<GameObject> kept)
        {
            GameObject found = null;
            if (parent == null)
            {
                found = scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            }
            else
            {
                Transform child = parent.transform.Find(name);
                if (child != null) found = child.gameObject;
            }

            if (found == null)
            {
                found = new GameObject(name);
                if (parent != null) found.transform.SetParent(parent.transform, false);
                else SceneManager.MoveGameObjectToScene(found, scene);
            }

            found.SetActive(true);
            kept.Add(found);
            return found;
        }

        private static void Place(GameObject target, Vector3 position)
        {
            Place(target, position, Quaternion.identity, Vector3.one);
        }

        private static void Place(GameObject target, Vector3 position, Quaternion rotation)
        {
            Place(target, position, rotation, Vector3.one);
        }

        private static void Place(GameObject target, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            target.transform.localPosition = position;
            target.transform.localRotation = rotation;
            target.transform.localScale = scale;
        }

        private static T Component<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        /// <summary>
        /// An UdonSharp behaviour and the UdonBehaviour behind it. Set its fields, then call
        /// UdonSharpEditorUtility.CopyProxyToUdon: the values a world runs with are the ones stored
        /// in the UdonBehaviour, not the ones on the C# component.
        /// </summary>
        private static T Behaviour<T>(GameObject target) where T : UdonSharpBehaviour
        {
            T behaviour = target.GetComponent<T>();
            if (behaviour == null) behaviour = target.AddUdonSharpComponent<T>();

            UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(behaviour);
            if (backing == null || backing.programSource == null)
                throw new InvalidOperationException($"{typeof(T).Name} on {target.name} has no Udon program behind it");
            return behaviour;
        }

        /// <summary>One of Unity's built-in primitive meshes with the default material.</summary>
        private static void Shape(GameObject target, string mesh)
        {
            Component<MeshFilter>(target).sharedMesh = Resources.GetBuiltinResource<Mesh>(mesh);
            Component<MeshRenderer>(target).sharedMaterial =
                AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
        }

        private static int RemoveOthers(Scene scene, HashSet<GameObject> kept)
        {
            var doomed = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!kept.Contains(transform.gameObject)) doomed.Add(transform.gameObject);
                }
            }

            int removed = 0;
            foreach (GameObject target in doomed)
            {
                if (target == null) continue; // went with its parent
                Object.DestroyImmediate(target);
                removed++;
            }
            return removed;
        }
    }
}

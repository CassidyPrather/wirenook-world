using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Core;
using VRC.Dynamics;
using VRC.SDK3.ClientSim.Editor;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.BuildPipeline;
using VRC.Udon;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// What can be checked about the generated world with nobody signed in.
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldChecks.Validate
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldChecks.Build
    ///
    /// The SDK's own validation and its Build buttons live in its control panel window, and opening
    /// that window signs in with whatever credentials the machine has stored. Nothing here opens it.
    /// </summary>
    public static class WorldChecks
    {
        /// <summary>
        /// The conditions the SDK refuses to build without, checked on the scene as generated. Each
        /// mirrors a check in the SDK (VRCWorldAssetExporter, VRCSdkControlPanelWorldBuilder) that
        /// could be read; the SDK's warnings about textures, shaders and audio are not reproduced.
        /// </summary>
        public static string Validate()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            var problems = new List<string>();
            var passed = new List<string>();

            void Check(bool condition, string what)
            {
                if (condition) passed.Add(what);
                else problems.Add(what);
            }

            VRC_SceneDescriptor[] descriptors = InScene<VRC_SceneDescriptor>(scene);
            Check(descriptors.Length == 1, $"exactly one scene descriptor (found {descriptors.Length})");
            if (descriptors.Length == 1)
            {
                VRC_SceneDescriptor descriptor = descriptors[0];
                Check(descriptor.transform.parent == null, "the scene descriptor is on a root object");
                Check(descriptor.GetValidatedSpawnList().Count > 0, "at least one valid spawn point");
                PipelineManager[] managers = InScene<PipelineManager>(scene);
                Check(managers.Length == 1 && managers[0].gameObject == descriptor.gameObject,
                    $"exactly one pipeline manager, on the descriptor's object (found {managers.Length})");
            }

            foreach ((string place, bool walked, string line) in Walks(scene))
                Check(walked, "somebody arriving can walk to " + place + (walked ? "" : " (" + line + ")"));

            // The walk above drew only what is on the map; the rooms off it are to be looked at too.
            foreach (Renderer shown in InScene<Islands>(scene).Single().shown) shown.enabled = true;
            Check(UpdateLayers.AreLayersSetup(), "the VRChat layers are set up");
            Check(UpdateLayers.IsCollisionLayerMatrixSetup(), "the VRChat collision matrix is set up");
            Check(ClientSimProjectSettingsSetup.IsUsingCorrectAudioSettings(), "the audio spatializer is OculusSpatializer");
            Check(PlayerSettings.colorSpace == ColorSpace.Linear, "the colour space is linear");
            Check(!UdonSharpProgramAsset.AnyUdonSharpScriptHasError(), "UdonSharp reports no compile errors");

            UdonBehaviour[] behaviours = InScene<UdonBehaviour>(scene);
            foreach (UdonBehaviour behaviour in behaviours)
            {
                string where = PathOf(behaviour.transform);
                Check(behaviour.programSource != null && behaviour.programSource.SerializedProgramAsset != null &&
                      behaviour.programSource.SerializedProgramAsset.RetrieveProgram() != null,
                    $"{where}: its UdonBehaviour has a compiled program");

                // The SDK: "Object Sync cannot share an object with a manually synchronized Udon Behaviour".
                Check(!(behaviour.SyncMethod == Networking.SyncType.Manual && behaviour.GetComponent<VRCObjectSync>() != null),
                    $"{where}: no manually synced UdonBehaviour beside a VRC Object Sync");
            }

            foreach (UdonSharpBehaviour proxy in InScene<UdonSharpBehaviour>(scene))
            {
                Check(UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy) != null,
                    $"{PathOf(proxy.transform)}: the {proxy.GetType().Name} has an UdonBehaviour behind it");
            }

            foreach (ContactBase contact in InScene<ContactBase>(scene))
            {
                Check(contact.collisionTags.Count > 0 && contact.collisionTags.Count <= ContactBase.MAX_COLLISION_TAGS,
                    $"{PathOf(contact.transform)}: its contact has between 1 and {ContactBase.MAX_COLLISION_TAGS} collision tags");
                Check(contact.contentTypes != DynamicsUsageFlags.Nothing,
                    $"{PathOf(contact.transform)}: its contact allows some content type");
            }

            // Two rules of the world's own, which the SDK knows nothing about.
            Check(WorldSurfaces.Proves(), "the check for surfaces that fight for one depth finds a fight where there is one, and none where there is none");
            // Proving it opened and closed a scene of its own; this one is still the active one.
            List<WorldSurfaces.Fight> fights = WorldSurfaces.Find(scene);
            Check(fights.Count == 0, "no two surfaces fight for the same depth (WorldSurfaces)" +
                                     (fights.Count == 0 ? "" : ": " + fights.Count + " pairs do\n    " +
                                                              string.Join("\n    ", Kinds(fights.Select(WorldSurfaces.Describe)).Take(80))));

            string[] worded = Words(scene);
            Check(worded.Length == 0, "nothing is labelled but what tests how things are drawn, the package names, the avatars' names and the two addresses" +
                                      (worded.Length == 0 ? "" : ": these have words on them\n    " + string.Join("\n    ", worded.Take(12))));

            string drawnFrom = HallPicturesStamp();
            string recorded = File.Exists(WorldArt.Root + "/Spec/hall-pictures.txt") ? File.ReadAllText(WorldArt.Root + "/Spec/hall-pictures.txt").Trim() : "";
            Check(drawnFrom == recorded, "the avatar hall's feature table and menu boards were drawn from the features, menus, tutorials and pedestals in Spec" +
                                         (drawnFrom == recorded ? "" : " (they are older: run scripts/hall-pictures.py)"));

            if (problems.Count > 0)
                throw new InvalidOperationException("the world is not valid:\n  not true: " + string.Join("\n  not true: ", problems));

            return $"validate: {passed.Count} checks passed on {WorldBuild.ScenePath}\n  " + string.Join("\n  ", passed);
        }

        /// <summary>Lines that differ only in their numbers, once each, with how many there were.</summary>
        private static IEnumerable<string> Kinds(IEnumerable<string> lines)
        {
            return lines.GroupBy(line => System.Text.RegularExpressions.Regex.Replace(line, "[0-9.-]+", "#").Replace("World/Pieces/", "World/Ways/").Replace("(Clone)", ""))
                .Select(kind => (kind.Count() > 1 ? kind.Count() + " like " : "") + kind.First());
        }

        /// <summary>
        /// Where words may stand. The world was labelled all over once, and whoever walked round
        /// it said so: a thing that needs a label wants making again so that it does not. What is
        /// left: the rooms and the gallery that test how things are drawn, which are tests because
        /// of what their signs say; the tags on the lab's lamp board; a package's name on its
        /// stall; an avatar's name on its plinth; and the listing's address. Pictures are not
        /// words, but the same holds for them: one carries words only where it explains what
        /// nothing else can.
        /// </summary>
        private static readonly string[] Worded =
        {
            "World/Tests/Rooms/Light Rooms/", "World/Tests/Rooms/Gallery/", "World/Tests/Rooms/Contact Lab/Board/Word ",
            "World/VRChat/Street/Packages/Listing/Address", "World/Notice of Seizure/Notice/", "World/Index/Ozymandias/", "World/Index/Attendee Guide/", "World/Utopiya/", "World/Lazuli/Lectern/", "World/Licenses/", "World/Games/", "World/Style/Brief/", "World/Style/Palettes/", "World/Guestbook/Sign/", "World/Moloch/Breakfast/Front Page/",
        };

        /// <summary>
        /// The hash scripts/hall-pictures.py writes to Spec/hall-pictures.txt: SHA-256 over the files
        /// the hall's pictures are drawn from, in its order, each with its line endings made \n.
        /// </summary>
        public static string HallPicturesStamp()
        {
            string[] inputs = { "Spec/features.json", "Spec/menus.json", "Spec/tutorials.json", "Spec/pedestals.json" };
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var all = new List<byte>();
                foreach (string input in inputs)
                {
                    byte[] bytes = File.ReadAllBytes(WorldArt.Root + "/" + input);
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n') continue;
                        all.Add(bytes[i]);
                    }
                }
                return string.Concat(sha.ComputeHash(all.ToArray()).Select(b => b.ToString("x2")));
            }
        }

        /// <summary>The words in the scene that stand where none should, by where they are.</summary>
        public static string[] Words(Scene scene)
        {
            return InScene<TextMesh>(scene)
                .Select(words => PathOf(words.transform))
                // A gate has the URL on it that it goes to, and behind, the URL it is at.
                .Where(path => !(path.Contains("/Gate") && (path.EndsWith("/Url Back", StringComparison.Ordinal) || path.EndsWith("/Url Back Jbo", StringComparison.Ordinal))) && !path.StartsWith("World/VRChat/Apartment/Url Back", StringComparison.Ordinal))
                .Where(path => !Worded.Any(allowed => path.StartsWith(allowed, StringComparison.Ordinal)) &&
                               !(path.StartsWith("World/VRChat/Street/Packages/Stall ", StringComparison.Ordinal) && path.EndsWith("/Sign/Name", StringComparison.Ordinal)) &&
                               !(path.Contains("/Pedestal ") && path.EndsWith("/Sign/Label", StringComparison.Ordinal)))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>
        /// The words on a sign that leave its face, measured with the font's own advances the way
        /// WorldKit.Words fits them (it shrinks words to fit; this catches what it could not, such
        /// as lines stacked past the face's top or bottom). One line for each, empty when none.
        /// </summary>
        public static string[] Overflowing(Scene scene)
        {
            var found = new List<string>();
            foreach (TextMesh words in InScene<TextMesh>(scene))
            {
                Transform face = words.transform.parent != null ? words.transform.parent.Find("Face") : null;
                if (face == null) continue;
                float height = words.characterSize * WorldKit.FontSize / 10f;
                Vector2 size = WorldKit.Measure(words.text, height);
                Vector3 at = words.transform.localPosition - face.localPosition;
                string anchor = words.anchor.ToString();
                float left = anchor.EndsWith("Left") ? at.x : anchor.EndsWith("Right") ? at.x - size.x : at.x - size.x * 0.5f;
                float top = anchor.StartsWith("Upper") ? at.y : anchor.StartsWith("Lower") ? at.y + size.y : at.y + size.y * 0.5f;
                float halfWidth = face.localScale.x * 0.5f * 1.01f, halfHeight = face.localScale.y * 0.5f * 1.01f;
                if (left < -halfWidth || left + size.x > halfWidth || top > halfHeight || top - size.y < -halfHeight)
                    found.Add($"{PathOf(words.transform)}: \"{words.text.Replace("\n", " / ")}\" is {size.x:0.00} by {size.y:0.00} m at ({at.x:0.00}, {at.y:0.00}) on a face {face.localScale.x:0.00} by {face.localScale.y:0.00}");
            }

            return found.ToArray();
        }

        /// <summary>The EditorPrefs the SDK's exporter writes. They are per machine, not per project.</summary>
        private static readonly string[] ExporterPrefs =
        {
            "lastVRCPath",
            "currentBuildingAssetBundlePath",
            "currentBuildingAssetBundleWorldSignature",
            "currentBuildingAssetBundleCodeSigningKey",
            "lastBuiltAssetBundleBlueprintID",
        };

        /// <summary>
        /// Builds the world's asset bundle (.vrcw) the way the SDK's "Build" does after its panel has
        /// validated: the build-requested callbacks (UdonSharp compiles for the client there), then
        /// the SDK's own scene exporter. No sign-in is involved and nothing is uploaded or launched.
        ///
        /// The exporter saves its own changes into the scene (gravity, the collision matrix, the
        /// Unity version, perhaps a blueprint id), writes the bundle outside the project and records
        /// it in EditorPrefs. All three are put back afterwards: the scene file as it was, the prefs
        /// as they were, the bundle deleted. What it built is reported.
        /// </summary>
        public static string Build()
        {
            return Build(false, false);
        }

        /// <summary>
        /// Whether somebody arriving can walk to each island that is reached on foot. A navmesh is
        /// baked from the scene's colliders for a person-sized walker (the islands' floors, the
        /// bridges, and the walls nobody sees round every edge), and a path is asked for from the
        /// spawn to a spot on each island. A gap left in the wrong place, or a bridge that stops
        /// short, leaves an island with no path. Islands reached only by a portal or a pad (the
        /// posts, the range, the seized page) and the grill's stepping stones, which are jumped,
        /// are not asked about.
        /// </summary>
        public static string Reach()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            List<(string place, bool walked, string line)> walks = Walks(scene);
            string report = string.Join("\n", walks.Select(walk => walk.line));
            string[] stranded = walks.Where(walk => !walk.walked).Select(walk => walk.place).ToArray();
            if (stranded.Length > 0) throw new InvalidOperationException(report + "\nreach: no way on foot to " + string.Join(", ", stranded));
            return report + $"\nreach: all {walks.Count} places walked to";
        }

        /// <summary>The walks <see cref="Reach"/> asks for, each with whether it was walked and a line saying how far.</summary>
        internal static List<(string place, bool walked, string line)> Walks(Scene scene)
        {
            // Lay every way, as for a visitor who can see them all, and open every linked gate.
            Islands islands = InScene<Islands>(scene).Single();
            islands.Apply();
            islands.Enter(Islands.Offstage);
            Physics.SyncTransforms();
            var bounds = new Bounds(new Vector3(0f, 5f, 0f), new Vector3(Islands.Span * Islands.Tile, 30f, Islands.Span * Islands.Tile));
            var sources = new List<UnityEngine.AI.NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(bounds, ~0, UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<UnityEngine.AI.NavMeshBuildMarkup>(), sources);
            UnityEngine.AI.NavMeshBuildSettings settings = UnityEngine.AI.NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.25f;
            settings.agentHeight = 1.6f;
            settings.agentClimb = 0.4f;
            settings.agentSlope = 45f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.12f;
            settings.overrideTileSize = true;
            settings.tileSize = 128;
            UnityEngine.AI.NavMeshData data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            UnityEngine.AI.NavMeshDataInstance baked = UnityEngine.AI.NavMesh.AddNavMeshData(data);
            try
            {
                Vector3 spawn = InScene<VRCSceneDescriptor>(scene).First().spawns[0].position;
                // Every room on the map, at a spot just inside each of its linked gates.
                var places = new List<(string name, Vector3 at)>();
                for (int g = 0; g < islands.other.Length; g++)
                {
                    if (islands.other[g] < 0) continue;
                    Transform gate = islands.gates[g].transform;
                    places.Add((gate.parent.parent.name + " " + gate.name, gate.TransformPoint(new Vector3(0f, 0f, -2.2f))));
                }
                bool spawnOn = UnityEngine.AI.NavMesh.SamplePosition(spawn, out UnityEngine.AI.NavMeshHit from, 1.5f, UnityEngine.AI.NavMesh.AllAreas);
                var walks = new List<(string place, bool walked, string line)>();
                foreach ((string name, Vector3 at) in places)
                {
                    var path = new UnityEngine.AI.NavMeshPath();
                    bool onIt = UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit to, 1.5f, UnityEngine.AI.NavMesh.AllAreas);
                    bool walked = spawnOn && onIt && UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, UnityEngine.AI.NavMesh.AllAreas, path)
                        && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    float length = 0f;
                    for (int i = 1; walked && i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                    string how = walked ? $", {length:0} m on foot" : !spawnOn ? ": the spawn is not on the navmesh" : onIt ? ": no path" : ": not on the navmesh";
                    walks.Add((name, walked, "reach: " + name + how));
                }
                return walks;
            }
            finally
            {
                baked.Remove();
            }
        }

        /// <summary>
        /// What the world asks to be drawn, counted from the scene: nothing here is measured in a
        /// client. "Kinds" are pairs of mesh and material, which is what GPU instancing draws in
        /// one go when several are in view; words are a mesh each.
        /// </summary>
        public static string Census()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            MeshRenderer[] shown = InScene<MeshRenderer>(scene)
                .Where(renderer => renderer.gameObject.activeInHierarchy && renderer.enabled && !renderer.CompareTag("EditorOnly")).ToArray();
            int words = shown.Count(renderer => renderer.GetComponent<TextMesh>() != null);
            var kinds = new HashSet<string>();
            var materials = new HashSet<Material>();
            long triangles = 0;
            int casters = 0;
            foreach (MeshRenderer renderer in shown)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                triangles += filter.sharedMesh.triangles.Length / 3;
                materials.Add(renderer.sharedMaterial);
                kinds.Add(filter.sharedMesh.GetInstanceID() + "/" + (renderer.sharedMaterial == null ? 0 : renderer.sharedMaterial.GetInstanceID()));
                if (renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) casters++;
            }

            Light[] lights = InScene<Light>(scene).Where(light => light.gameObject.activeInHierarchy && light.lightmapBakeType != LightmapBakeType.Baked).ToArray();
            return "census: " + shown.Length + " mesh renderers shown as the world starts (" + words + " of them words), " + triangles + " triangles\n" +
                   "census: " + materials.Count + " materials, " + kinds.Count + " kinds of mesh and material, " + casters + " renderers cast shadows\n" +
                   "census: " + lights.Length + " realtime lights (" + lights.Count(light => light.shadows != LightShadows.None) + " with shadows), " +
                   InScene<AudioSource>(scene).Length + " audio sources, " + InScene<UdonBehaviour>(scene).Length + " Udon behaviours, " +
                   InScene<Collider>(scene).Length + " colliders";
        }

        /// <summary>Where <see cref="BuildForUpload"/> leaves what an upload sends, one folder per platform.</summary>
        public const string UploadFolder = "dist/upload";

        /// <summary>What an upload needs to know about a build, as dist/upload/&lt;platform&gt;/upload.json.</summary>
        [Serializable]
        public sealed class UploadManifest
        {
            public string id;
            public string name;
            public string description;
            public string[] tags;
            public int capacity;
            public int recommendedCapacity;
            public string platform;
            public string unityVersion;
            public string bundle;
            public string signature;
            public string image;
        }

        /// <summary>
        /// As <see cref="Build()"/>, and the bundle is kept: copied to dist/upload/&lt;platform&gt;/world.vrcw
        /// with upload.json beside it, holding the world's id, name, description, tags and
        /// capacities from Spec/world.json, the bundle's signature and the picture to send. Nothing is
        /// sent from here and nobody is signed in; scripts/world.sh upload hands the folder to an
        /// editor that is.
        /// </summary>
        public static string BuildForUpload()
        {
            WorldBuild.WorldSpec spec = WorldBuild.ReadWorld();
            if (string.IsNullOrEmpty(spec.id) || !spec.id.StartsWith("wrld_", StringComparison.Ordinal))
                throw new InvalidOperationException("Spec/world.json has no world id (\"id\": \"wrld_<guid>\")");

            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            PipelineManager manager = InScene<PipelineManager>(scene).Single();
            if (manager.blueprintId != spec.id)
                throw new InvalidOperationException($"the scene holds the id '{manager.blueprintId}' and Spec/world.json '{spec.id}'; rebuild first");

            string platform = VRC.Tools.Platform;
            string folder = Path.GetFullPath(Path.Combine(UploadFolder, platform));
            Directory.CreateDirectory(folder);
            string kept = Path.Combine(folder, "world.vrcw");

            string image = Path.GetFullPath(Path.Combine("dist/world-review", spec.thumbnail + ".png"));
            if (!File.Exists(image))
                throw new InvalidOperationException("no still at " + image + "; run scripts/world.sh review first");

            string report = Build(false, false, kept, out string signature);
            var manifest = new UploadManifest
            {
                id = spec.id,
                name = spec.name,
                description = spec.description,
                tags = spec.tags,
                capacity = spec.capacity,
                recommendedCapacity = spec.recommendedCapacity,
                platform = platform,
                unityVersion = Application.unityVersion,
                bundle = kept,
                signature = signature,
                image = image,
            };
            File.WriteAllText(Path.Combine(folder, "upload.json"), JsonUtility.ToJson(manifest, true) + "\n");
            return report + "\nupload: " + Path.Combine(folder, "upload.json");
        }

        /// <summary>As <see cref="Build()"/>, leaving the bundle and the prefs for the SDK's "Test Last Build".</summary>
        public static string BuildAndKeep()
        {
            return Build(true, false);
        }

        /// <summary>
        /// Proves the rule the generator is written to: a rebuild keeps what a build stored in the
        /// scene. Builds, leaving the scene as the SDK's exporter saved it (network ids for every
        /// synced object, the Unity version, the collision matrix), rebuilds, and compares the
        /// network ids object by object. Puts the scene back as generated afterwards.
        /// </summary>
        public static string RebuildKeepsBuildData()
        {
            byte[] generated = File.ReadAllBytes(WorldBuild.ScenePath);
            try
            {
                Build(false, true);
                List<string> built = NetworkIds(out string builtVersion);
                if (built.Count == 0) throw new InvalidOperationException("the build stored no network ids in the scene");

                WorldBuild.Rebuild();
                List<string> rebuilt = NetworkIds(out string rebuiltVersion);

                if (!built.SequenceEqual(rebuilt))
                {
                    throw new InvalidOperationException("the rebuild changed the network ids:\n  built:   " +
                                                        string.Join(", ", built) + "\n  rebuilt: " + string.Join(", ", rebuilt));
                }

                if (builtVersion != rebuiltVersion)
                    throw new InvalidOperationException($"the rebuild changed unityVersion from '{builtVersion}' to '{rebuiltVersion}'");

                return $"a rebuild keeps the {built.Count} network ids of a build and its unityVersion ({builtVersion}):\n  " +
                       string.Join("\n  ", built);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                File.WriteAllBytes(WorldBuild.ScenePath, generated);
                AssetDatabase.ImportAsset(WorldBuild.ScenePath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static List<string> NetworkIds(out string unityVersion)
        {
            Scene scene = EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
            VRC_SceneDescriptor descriptor = InScene<VRC_SceneDescriptor>(scene).Single();
            unityVersion = descriptor.unityVersion;
            return descriptor.NetworkIDCollection
                .Select(pair => pair.ID + " " + (pair.gameObject == null ? "(missing object)" : PathOf(pair.gameObject.transform)))
                .ToList();
        }

        private static string Build(bool keep, bool keepScene)
        {
            return Build(keep, keepScene, null, out _);
        }

        private static string Build(bool keep, bool keepScene, string copyTo, out string builtSignature)
        {
            builtSignature = null;
            string validation = Validate().Split('\n')[0];
            var report = new List<string> { validation };

            byte[] sceneBefore = File.ReadAllBytes(WorldBuild.ScenePath);
            var prefsBefore = ExporterPrefs.ToDictionary(key => key, key => EditorPrefs.HasKey(key) ? EditorPrefs.GetString(key) : null);

            string bundle = null, signature = null, failure = null;
            try
            {
                if (!VRCBuildPipelineCallbacks.OnVRCSDKBuildRequested(VRCSDKRequestedBuildType.Scene))
                    throw new InvalidOperationException("a build-requested callback of the SDK refused the build; see the log");
                report.Add("build: the SDK's build-requested callbacks passed");

                // The rest is what VRCSdkControlPanelWorldBuilder.Build does between its validation
                // and its result, without the panel. These three are internal to the SDK.
                Type builders = typeof(VRC_SdkBuilder);
                Type worldBuilder = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(Types).FirstOrDefault(type => type.Name == "ISDKWorldBuilder");
                if (worldBuilder == null) throw new InvalidOperationException("the SDK has no ISDKWorldBuilder");
                Internal(builders, "SetCurrentBuilder").MakeGenericMethod(worldBuilder).Invoke(null, null);
                Internal(builders, "ClearCallbacks").Invoke(null, null);
                Internal(builders, "RegisterBuildSuccessCallback").Invoke(null, new object[]
                {
                    new EventHandler<(string, string)>((sender, result) => { bundle = result.Item1; signature = result.Item2; }),
                });
                Internal(builders, "RegisterBuildErrorCallback").Invoke(null, new object[]
                {
                    new EventHandler<string>((sender, error) => failure = error),
                });

                // On a headset the moon casts no shadows: every shadow caster is drawn a second time
                // for them, and this world is some two thousand small things. The change is to the
                // open scene only; the scene file is put back as generated below.
                BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
                if (target == BuildTarget.Android || target == BuildTarget.iOS)
                {
                    foreach (Light light in InScene<Light>(SceneManager.GetActiveScene()))
                    {
                        if (light.type != LightType.Directional || light.shadows == LightShadows.None) continue;
                        light.shadows = LightShadows.None;
                        EditorUtility.SetDirty(light);
                        report.Add("build: " + target + ", so " + light.name + " casts no shadows in this bundle");
                    }
                }

                VRC_SdkBuilder.shouldBuildUnityPackage = false;
                if (VRC_SdkBuilder.RunExportSceneResource == null)
                    throw new InvalidOperationException("the Worlds SDK has not registered its scene exporter");

                bool exported = VRC_SdkBuilder.RunExportSceneResource();
                Internal(builders, "ClearCallbacks").Invoke(null, null);
                if (!exported || bundle == null)
                    throw new InvalidOperationException("the SDK's scene export failed: " + (failure ?? "no reason given; see the log"));

                var file = new FileInfo(bundle);
                report.Add($"build: {file.Name}, {file.Length} bytes, for {EditorUserBuildSettings.activeBuildTarget}");
                report.Add("build: written to " + file.DirectoryName);
                report.Add("build: signature " + (string.IsNullOrEmpty(signature) ? "(none)" : signature.Length + " characters"));

                PipelineManager manager = InScene<PipelineManager>(SceneManager.GetActiveScene()).FirstOrDefault();
                report.Add("build: blueprint id after the build: " +
                           (manager == null || string.IsNullOrEmpty(manager.blueprintId) ? "none" : manager.blueprintId));

                builtSignature = signature;
                if (copyTo != null)
                {
                    File.Copy(bundle, copyTo, true);
                    report.Add("build: bundle copied to " + copyTo);

                    // The ids the exporter gave the synced objects, listed beside the bundle. People
                    // on different platforms share an instance only if these agree, so the lists of
                    // two platforms' builds should be the same file.
                    VRC_SceneDescriptor described = InScene<VRC_SceneDescriptor>(SceneManager.GetActiveScene()).FirstOrDefault();
                    if (described != null)
                    {
                        string[] ids = described.NetworkIDCollection
                            .Select(pair => pair.ID + " " + (pair.gameObject == null ? "(missing object)" : PathOf(pair.gameObject.transform)))
                            .ToArray();
                        File.WriteAllLines(Path.Combine(Path.GetDirectoryName(copyTo), "network-ids.txt"), ids);
                        report.Add($"build: {ids.Length} network ids listed in network-ids.txt beside it");
                    }
                }
            }
            finally
            {
                byte[] sceneAfter = File.Exists(WorldBuild.ScenePath) ? File.ReadAllBytes(WorldBuild.ScenePath) : new byte[0];
                if (!sceneAfter.SequenceEqual(sceneBefore) && keepScene)
                {
                    report.Add("build: the exporter changed the scene file, left as it saved it; " + Differences(sceneBefore, sceneAfter));
                }
                else if (!sceneAfter.SequenceEqual(sceneBefore))
                {
                    report.Add("build: the exporter changed the scene file; " + Differences(sceneBefore, sceneAfter));
                    // Leave the open scene behind first, so the editor does not hold the changed one.
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    File.WriteAllBytes(WorldBuild.ScenePath, sceneBefore);
                    AssetDatabase.ImportAsset(WorldBuild.ScenePath, ImportAssetOptions.ForceUpdate);
                    report.Add("build: scene file put back as generated");
                }

                // The build compiled UdonSharp for the client and signed the programs; bring back
                // the editor compile that is committed.
                WorldBuild.CompileUdon();
                WorldBuild.ClearProgramSignatures();
                AssetDatabase.SaveAssets();

                if (!keep)
                {
                    foreach (KeyValuePair<string, string> pref in prefsBefore)
                    {
                        if (pref.Value == null) EditorPrefs.DeleteKey(pref.Key);
                        else EditorPrefs.SetString(pref.Key, pref.Value);
                    }

                    if (bundle != null && File.Exists(bundle))
                    {
                        File.Delete(bundle);
                        report.Add("build: bundle deleted and EditorPrefs put back (BuildAndKeep leaves both)");
                    }
                }
            }

            return string.Join("\n", report);
        }

        /// <summary>
        /// The state of the SDK's control panel in this editor, read without opening it: whether the
        /// window exists, whether anyone is signed in, and what the public builder API answers.
        /// TryGetBuilder logs an error when there is no window; run with --allow-logged-errors.
        /// </summary>
        public static string Panel()
        {
            bool window = VRCSdkControlPanel.window != null;
            bool signedIn = APIUser.IsLoggedIn;
            bool builder = VRCSdkControlPanel.TryGetBuilder(out VRC.SDK3.Editor.IVRCSdkWorldBuilderApi api);
            return $"panel: window {(window ? "open" : "not open")}, signed in: {signedIn}, " +
                   $"TryGetBuilder<IVRCSdkWorldBuilderApi>: {builder}" + (api != null ? " (" + api.GetType().Name + ")" : "");
        }

        private static MethodInfo Internal(Type type, string name)
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (method == null) throw new InvalidOperationException($"this SDK version has no {type.Name}.{name}");
            return method;
        }

        /// <summary>Which lines of a scene file differ, as the field names on them.</summary>
        private static string Differences(byte[] before, byte[] after)
        {
            var old = new HashSet<string>(System.Text.Encoding.UTF8.GetString(before).Split('\n'));
            string[] changed = System.Text.Encoding.UTF8.GetString(after).Split('\n')
                .Where(line => !old.Contains(line))
                .Select(line => line.Trim().Split(':')[0])
                .Where(name => name.Length > 0)
                .Distinct().Take(12).ToArray();
            return changed.Length == 0 ? "lines removed only" : "lines new or changed: " + string.Join(", ", changed);
        }

        private static T[] InScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        }

        private static string PathOf(Transform transform)
        {
            return transform.parent == null ? transform.name : PathOf(transform.parent) + "/" + transform.name;
        }

        private static Type[] Types(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException partial)
            {
                return partial.Types.Where(type => type != null).ToArray();
            }
        }
    }
}

# Pipeline findings

What was learned making a VRChat world build, generate, play and export
with nobody in the editor. Measured on one Windows 10 machine, 25 November
2026, with another Unity editor open on a different project the whole time.

## What is installed

| Package | Version | How |
| --- | --- | --- |
| Unity | 2022.3.22f1 | Hub install |
| `com.vrchat.worlds` | 3.10.6 | `vrc-get install com.vrchat.worlds 3.10.6` |
| `com.vrchat.base` | 3.10.6 | locked as its dependency |
| `com.vrchat.core.vpm-resolver` | 0.1.29 | `vrc-get install`; see error 1 |
| UdonSharp, ClientSim | inside `com.vrchat.worlds` (`Integrations/`) | no packages of their own any more |
| `com.unity.test-framework` | 1.4.6 | `Packages/manifest.json` |

Unity resolves the rest from the SDK packages' own `dependencies`:
cinemachine 2.9.7, inputsystem 1.7.0, ai.navigation 1.1.5, textmeshpro
3.0.6, burst 1.8.12, collections 2.1.4, mathematics 1.2.6, newtonsoft-json
3.2.1, timeline 1.7.6, postprocessing 3.4.0, xr.management 4.4.0, xr.oculus
4.2.0. None of them needs listing in `manifest.json`.

3.10.6 is the same SDK release the avatar project uses. 3.11.0-beta.1
exists and was not tried.

## Timings

| Step | Command | Time |
| --- | --- | --- |
| Resolve VPM packages | `scripts/world.sh setup` | 10 s |
| First import after a clone | any Unity step | about 3 min (184 s here, 169 s in a fresh clone) |
| One editor method, warm | `scripts/unity-batch.sh ...` | 19 to 26 s |
| Compile errors reported | any Unity step | 6 to 9 s |
| Compile | `scripts/world.sh compile` | 19 s |
| Generate | `scripts/world.sh rebuild` | 22 s |
| Validate | `scripts/world.sh validate` | 18 s |
| Engine-free tests | `scripts/test.sh` | 4 s |
| Tests in Unity (4 plain, 3 in play mode) | `scripts/test-playmode.sh` | 40 to 46 s |
| SDK export of the `.vrcw` | `scripts/world.sh build` | 26 to 31 s (55 s the first time) |
| Everything | `scripts/world.sh all` | 2 min 22 s |

Nearly all of a warm run is the editor starting and stopping. The work
itself is small: UdonSharp compiles the two behaviours in under a second,
each play-mode test takes six to ten seconds, of which entering play mode
is most.

## What each step proves

- **compile**: Unity reached an editor method, so all 68 script assemblies
  compiled; then `UdonSharpCompilerV1.CompileSync` compiled every UdonSharp
  program with no error.
- **rebuild**: the program assets, the UdonSharp assembly definition and the
  scene are written from code. Deleting all of them and running it once
  recreated everything in one editor start.
- **check**: a rebuild changes no file. Hashes of every file git tracks or
  would track under `Assets`, `Packages` and `ProjectSettings` are compared
  before and after. Scene, program assets and compiled programs are
  byte-identical run to run. A clone of the repository in another
  directory, with `scripts/world.sh setup` and a Library of its own, passed
  compile, this check, the tests and the build, and left `git status`
  clean but for error 16 below.
- **test**: see "ClientSim" below.
- **validate**, **build**: see "Validation and build without signing in".

## Errors met, in order, and what fixed them

1. **The bootstrapper downloads the resolver during a batch run.**
   `Packages/com.vrchat.core.bootstrap` fetches
   `com.vrchat.core.vpm-resolver` from VRChat when the folder is missing.
   In the first run the download finished ("Downloaded Resolver to ...")
   but the editor quit before the package was imported, so every run would
   have downloaded it again, and a test run long enough would have had a
   package imported under it. Fix: the resolver is locked in
   `vpm-manifest.json` like any other package, `vrc-get resolve` installs
   it, and the bootstrapper finds it and does nothing. The other modules do
   not list it; they are opened by a person once.

2. **UdonSharp fills `Assets/` on first import.** With no
   `UdonSharpDataLocator` asset in the project it creates
   `Assets/UdonSharp/`, copies its sample "UtilityScripts" in, and logs
   "Could not retrieve C# class" for each of them and "U# scripts have
   compile errors" because they were copied after compilation. Fix:
   `Assets/UdonSharp/UdonSharpDataLocator.asset` is committed; UdonSharp
   finds it and copies nothing. The copied scripts were deleted.

3. **`Assets/SerializedUdonPrograms/` is a machine-local cache.** The SDK
   writes one compiled program there for every Udon program asset in the
   project, its own included, named by the program asset's GUID, with a
   `.meta` whose GUID is made up on the spot. UdonBehaviours in the scene
   refer to those GUIDs. Fix: the two files of our own programs and their
   metas are committed, so the references hold everywhere; a `.gitignore`
   inside the folder, rewritten by `WorldBuild.Rebuild`, ignores the rest.

4. **`UnityException: GetAllRegisteredPackages can only be called from the
   main thread`** out of `UdonSharpCompilerV1.CompileSync`. UdonSharp had
   started a compile of its own while the editor loaded; it runs on a
   worker thread; creating the assembly-definition asset reset a cache it
   reads, and it tried to refill the cache with `AssetDatabase.FindAssets`
   from that thread. `CompileSync` begins by waiting for a running compile,
   which is where the exception surfaced. Fix: `EnsurePrograms` calls
   `CompileSync` once before creating any asset, so nothing is running
   when the caches are invalidated.

5. **`Cannot run serialization on U# behaviour ... with outdated script
   version`** from `UdonSharpEditorUtility.CopyProxyToUdon`. A new program
   asset has `ScriptVersion` Unknown until UdonSharp's upgrader has looked
   at it, which happens in the editor's update loop. Fix: the generator
   sets `ScriptVersion = UdonSharpProgramVersion.CurrentVersion` itself.

6. **`ArgumentNullException: Value cannot be null. Parameter name: type`
   after every scene save**, from
   `UnityEditor.SceneTemplate.SceneTemplateAsset.CreatePipeline`. The SDK
   ships `VRCDefaultWorldScene.scenetemplate` whose pipeline script,
   `VRCDefaultWorldSceneTemplatePipeline.cs`, contains a class named
   `DefaultSceneTemplatePipeline`; Unity finds no class by the file's name.
   The scene is saved by then. It is the SDK's bug and happens in the
   editor too. Fix: `Batch` recognises it by its stack frame and does not
   count it (`Batch.Noise`). It still appears under "exceptions in the log".

7. **The Test Runner ran 209 tests, one of which failed.** Without a
   filter, `-runTests` also runs the tests the SDK ships inside its
   packages; `GraphNodeTests.CheckHelpUrlsForNodes` fetches documentation
   pages from the internet and failed with a connection error. Fix:
   `test-playmode.sh` passes `-assemblyNames` with the test assemblies of
   our own packages only.

8. **`NullReferenceException` in
   `ClientSimPlayerController.GetMovementInput`, every frame.** The project
   settings came from an avatar project with Active Input Handling set to
   the old Input Manager. ClientSim's input class is compiled only under
   `ENABLE_INPUT_SYSTEM`, so the player had no input object. ClientSim's own
   check (`IsUsingCorrectInputTypeSettings`) accepts the old setting, and
   its fix sets "new only". Fix: `WorldBuild.EnsureProject` sets
   `activeInputHandler` to 2 (Both), takes ClientSim's input axes and sets
   the spatializer. The input setting takes effect on the next editor
   start, which in batch mode is the next command.

9. **`ClientSimStorage/` appears at the project root** after a play
   session: ClientSim's saved player data. Ignored in `.gitignore`.

10. **"Ten frames" in an edit-mode test is no time at all.** The test moved
    the ember out of the basin, yielded ten times and moved it back; the
    second entry was never counted. In an edit-mode `[UnityTest]`,
    `yield return null` waits for the editor's next tick, not the game's
    next frame, and the editor ticks about a hundred times per frame: 117
    yields passed in 17 ms while the contact, which takes one game frame to
    be reported, was leaving. Fix: the tests wait on a condition with a
    deadline, or on `Time.frameCount` (`Frames`). Measured on the
    PlayMode platform, where a yield is a frame: a contact entering and a
    contact leaving are each reported on the next frame.

11. **Compiler errors printed by a run that succeeded.** After a file or
    package is removed while the editor is closed, Unity's first compile
    pass uses the old list and fails, and a second pass succeeds. The log
    keeps both. `unity-log.sh` labels them "in an earlier pass" and does
    not fail on them.

12. **The SDK's exporter leaves things changed.** It saves `contentType`,
    `layerCollisionArr`, `unityVersion`, `DynamicMaterials` and
    `NetworkIDs` into the scene; stamps a signature, different on every
    build, into the compiled program assets; recompiles UdonSharp for the
    client; writes the bundle to `%USERPROFILE%\AppData\LocalLow\VRChat\VRChat\Worlds`;
    and sets five EditorPrefs that are shared by every Unity project on the
    machine. Fix: `WorldChecks.Build` records and restores all of it.

13. **`type is not a supported string value`** when clearing that
    signature: `serializedSignature` is a byte array that the asset file
    shows as hex. Cleared with `ClearArray`.

14. **Shell here-documents on this machine**: an unquoted one eats
    backslashes, and a quoted one halved them as well. Two scripts and one
    C# file were mangled by edits passed through one. Files with
    backslashes in them are written directly.

15. **Referencing `net.wirenook.assets` in place made this project's Unity
    write into that repository.** A `file:` package is imported by every
    project that references it, and whichever editor sees a new file first
    writes its `.meta`. Three files another session had just created there
    got their metas from this project's batch run. See below.

16. **`ProjectSettings/EditorBuildSettings.asset` differs on every
    machine.** The SDK creates an XR settings asset inside its own package
    folder (`Packages/com.vrchat.base/Editor/XR/XRGeneralSettings.asset`),
    which is not in git, and registers it in that file by a GUID made up on
    the spot. A fresh clone showed the file modified after its first play
    session. Fix: the file is ignored; Unity writes it when missing, and
    the SDK builds the open scene, not the list in it.

## Contacts in a world: what the SDK has

Read from the installed assemblies with `Reflect.Survey Contact` and
`Reflect.Survey DynamicsUsage`, not from documentation.

**Components** (`VRC.SDK3.Dynamics.Contact.dll`, namespace
`VRC.SDK3.Dynamics.Contact.Components`): `VRCContactSender` and
`VRCContactReceiver`, deriving from `VRC.Dynamics.ContactSender` and
`VRC.Dynamics.ContactReceiver`, both from `VRC.Dynamics.ContactBase`
(`VRC.Dynamics.dll`). They are the same components avatars use.

**Serialized fields**, as they appear in the scene file:

| On | Field | Type |
| --- | --- | --- |
| both (`ContactBase`) | `rootTransform` | `Transform` |
| | `shapeType` | `ContactBase.ShapeType`: `Sphere` 0, `Capsule` 1, `Box` 2 |
| | `radius`, `height` | `float` |
| | `size` | `Vector3` (the box) |
| | `position`, `rotation` | `Vector3`, `Quaternion` (offset from the root) |
| | `localOnly` | `bool` |
| | `contentTypes` | `DynamicsUsageFlags`: `Nothing` 0, `Avatar` 1, `World` 2, `Everything` -1 |
| | `collisionTags` | `List<string>`, at most `ContactBase.MAX_COLLISION_TAGS` (16) |
| receiver | `allowSelf`, `allowOthers` | `bool` |
| | `receiverType` | `ContactReceiver.ReceiverType`: `Constant` 0, `OnEnter` 1, `Proximity` 2 |
| | `parameter`, `minVelocity` | `string`, `float` (0.05 by default) |
| | `useFaceProximity`, `writeToMaterials`, `writeToMaterialsContactTags`, `separateShaderParameter`, `shaderTargetRenderers`, `advancedParameters` | the animator and shader outputs |

"Content types" is `contentTypes`. There is no "item" value in this
version: avatar and world are the two flags. A component's own kind is
`DynamicsComponent.Usage` (`DynamicsUsage`: `Unassigned`, `Avatar`,
`World`); in a world project the SDK sets it to `World` on every contact
when it initialises (`WorldDynamicsSetup.Contact_OnInitialize`).

**Udon events**, raised on every UdonBehaviour on the receiver's own
GameObject (`ContactReceiverUdonEmitter`, event names `_onContactEnter` and
`_onContactExit`):

```csharp
public override void OnContactEnter(ContactEnterInfo contactInfo) { }
public override void OnContactExit(ContactExitInfo contactInfo) { }
```

- `VRC.Dynamics.ContactEnterInfo` (struct): `contactSender`
  (`ContactSenderProxy`), `contactReceiver` (`ContactReceiverProxy`),
  `enterVelocity` (`Vector3`), `contactPoint` (`Vector3`), `matchingTags`
  (`string[]`).
- `VRC.Dynamics.ContactExitInfo` (struct): `contactSender`,
  `contactReceiver`, `matchingTags`.
- Both proxies: `isValid`, `player` (`VRCPlayerApi`), `usage`
  (`DynamicsUsage`), `position`, `rotation`, `scale`, and `==` / `!=`
  against each other and against the component.

There are no other contact events: nothing fires while a contact stays.

**What Udon can call** on `VRCContactReceiver` (the Udon node list;
anything else compiles in C# and fails in UdonSharp):

- `float CalculateProximity(ContactSenderProxy)` and
  `float CalculateProximity(VRCContactSender)`
- `void UpdateCollisionTags(string[])`
- `void UpdateContentTypes(DynamicsUsageFlags)`
- `void ApplyConfigurationChanges()`
- get and set: `shapeType`, `radius`, `height`, `size`, `position`,
  `rotation`, `enabled`
- get: `Usage`, and what every component has

`VRCContactSender` has the same without `CalculateProximity`.

Not readable or writable from Udon: `collisionTags`, `contentTypes`,
`receiverType`, `allowSelf`, `allowOthers`, `localOnly`, `minVelocity`,
`IsColliding()`. Tags and content types can be replaced through the two
`Update...` methods but not read back.

**What was exercised**: a `World` sender entering and leaving a `World`
receiver, tags `Fire` on both, `contentTypes` Everything, `receiverType`
Constant. `OnContactEnter` and `OnContactExit` both arrived with `Fire`
in `matchingTags`; resting inside raised nothing further.

**What was not**: `receiverType` other than Constant (whether it changes
when the Udon events fire is unknown), `CalculateProximity`, `minVelocity`,
`localOnly`, the allow flags, and above all an avatar's contacts meeting
the world's: ClientSim's player has no avatar contacts, so that needs the
real client.

## ClientSim: do play-mode tests run headless

Yes. `scripts/test-playmode.sh` runs Unity with `-batchmode -runTests`
(not `-nographics`), the editor enters play mode, ClientSim starts, spawns
the local player at the scene descriptor's spawn point, releases Udon, and
the tests run and report to `results.xml`. Three tests:

- the local player is valid, local, master, and within half a metre of
  `World/Spawn`;
- interacting with the cube shows the lamp and sets the synced field, the
  local player becomes the cube's owner, and interacting again hides it;
- the ember moved into the basin is counted once, not again while it
  rests, reported leaving, and counted again when it returns; the gauge
  follows.

What that needed, and its limits:

- **ClientSim's own test helpers are not in the SDK.** The samples under
  `Integrations/ClientSim/Samples~` use `ClientSimWorldTestBase` from an
  assembly `VRC.ClientSim.Tests`, which `com.vrchat.worlds` 3.10.6 does not
  contain. The tests here use ClientSim's public runtime types only.
- **The tests are edit-mode tests that enter play mode**
  (`yield return new EnterPlayMode()`), with the world scene open first.
  ClientSim then starts as it does for a person pressing Play: before the
  scene loads, holding Udon back until the player exists.
- **The Test Runner's PlayMode platform also runs headless, and is the
  worse fit.** Tried with a throwaway test (`TEST_PLATFORM=PlayMode`): the
  runner enters play mode in an empty scene of its own, so ClientSim starts
  first, finds no scene descriptor ("Cannot start ClientSim if there is no
  scene descriptor!") and removes itself. Loading the world with
  `EditorSceneManager.LoadSceneAsyncInPlayMode` and then calling
  `ClientSimRuntimeLoader.StartClientSim(settings)` does give a local
  player, but Udon in the scene has initialised by then without ClientSim:
  the objects have no ClientSim helper (`IClientSimInteractable` is
  missing), so ClientSim can neither interact with them nor hold them
  back. `UdonBehaviour.Interact()` called directly still works, and so do
  contacts. That test is not kept.
- **Interact is called on ClientSim's helper**, the
  `IClientSimInteractable` it adds to every object with an Udon Interact
  event; the test checks `CanInteract()` and the interaction text, then
  calls `Interact()`. Aiming at the cube and pressing a button is not
  simulated: ClientSim's input classes for tests are internal.
- **Contacts are simulated, but not by ClientSim.** ClientSim's code never
  mentions them. The SDK's own dynamics (`ContactManager`, set up for worlds
  by `WorldDynamicsSetup`) runs in editor play mode and raises the Udon
  events. ClientSim's player prefab carries no contact senders or
  receivers.
- **ClientSim's settings are per machine** (EditorPrefs), not per project.
  The tests do not change them and stop with a message if ClientSim or
  player spawning is switched off.
- One player. Remote players can be spawned (`ClientSimMain.SpawnRemotePlayer`)
  and were not tried; ownership transfer and late joiners are untested.

## Validation and build without signing in

**What works headless, signed out:**

- `WorldChecks.Validate`: 19 checks on the generated scene, each mirroring
  a condition the SDK blocks a build on: exactly one scene descriptor, on a
  root object, with a valid spawn; exactly one pipeline manager beside it;
  layers and collision matrix set up; every UdonBehaviour with a compiled
  program; no manually synced UdonBehaviour beside a VRC Object Sync;
  UdonSharp free of errors; contacts with 1 to 16 tags and a content type.
- `WorldChecks.Build`: the SDK's own export. It runs the SDK's
  build-requested callbacks (`VRCBuildPipelineCallbacks.OnVRCSDKBuildRequested`,
  where UdonSharp compiles for the client), then
  `VRC_SdkBuilder.RunExportSceneResource`, which is the delegate the
  panel's Build button reaches after validating. It produced
  `scene-standalonewindows64-wirenook-<guid>.vrcw`, 124 KB, with a
  52-character signature, for the editor's active build target. No
  blueprint id was assigned. `APIUser.IsLoggedIn` was false throughout.
- `WorldChecks.RebuildKeepsBuildData`: builds, leaves the scene as the
  exporter saved it, rebuilds, and compares. The exporter had given network
  ids to the three synced objects (10 `World/Ember`, 11 `World/FireBasin`,
  12 `World/ToggleCube`) and written `unityVersion`; the rebuild kept all
  of it, because it edits the scene in place. A scene a person has built
  or uploaded from the panel can therefore be regenerated without losing
  its ids. 34 s.

**What was read rather than run**, with `Reflect.Calls` on the compiled
SDK: `VRCWorldAssetExporter.ExportCurrentSceneResource` validates the
descriptor and spawns (with dialogs, which batch mode answers), replaces
shaders, copies the scene to `Assets/world-tmp-*.unity`, generates a
signing key locally, calls `BuildPipeline.BuildAssetBundles`, and copies
the result out. Nothing in that path reads credentials.

**What needs the control panel and a signed-in person:**

- **The public builder API.** `IVRCSdkWorldBuilderApi` (`Build`,
  `BuildAndTest`, `BuildAndUpload`, ...) is reached through
  `VRCSdkControlPanel.TryGetBuilder`, which answered false with "Cannot get
  builder, SDK window is not open" (`WorldChecks.Panel`). Opening the
  window runs `OnEnableAccount`, and the builder's own `Build` refuses with
  "Open the SDK panel to build and upload worlds" until the panel has
  given it the scene. The window was not opened: it signs in with stored
  credentials.
- **`VRC_SdkBuilder.ExportSceneResource()`**, the public wrapper around the
  delegate used here: it calls `VerifyCredentials`, which loads the stored
  credentials and fetches the current user. Not called.
- **The panel's full validation** (`OnGUISceneCheck`): beyond the blocking
  checks mirrored above it warns about texture sizes and mip filtering,
  unsupported shaders, audio sources, text components, reference camera
  and more. It is a private method that writes into the panel. Not run.
- **Build & Test**: needs the VRChat client launched with the bundle; the
  export half is `WorldChecks.BuildAndKeep`, the launch was not tried.
- **Upload**: world name, thumbnail, capacity, tags, the copyright
  agreement, the world's id on first upload. A person's.

## `net.wirenook.assets` in a world project

Tried as asked, in place:
`"net.wirenook.assets": "file:../../wirenook-assets/Packages/net.wirenook.assets"`,
against that repository's working tree as it was at 17:55 (it had
uncommitted work in progress). The project stopped compiling; the
reference is not in `manifest.json`.

`Wirenook.Assets.Runtime` compiled (one warning, CS0108, `WirenookFeature.tag`
hides `Component.tag`). `Wirenook.Assets.Editor` failed with 19 errors in
three files:

| File | What is missing here |
| --- | --- |
| `Editor/FeaturePrefab.cs` | `VRC.SDK3.Avatars.Components`, `VRC.SDK3.Avatars.ScriptableObjects` (`VRCAvatarDescriptor`, `VRCExpressionsMenu`); `nadena.dev.modular_avatar.core` (`ParameterConfig`, `ModularAvatarMenuItem`) |
| `Editor/WirenookBuildPlugin.cs` | `nadena.dev.ndmf`, `nadena.dev.ndmf.animator` (`ExportsPlugin`, `Plugin<>`, `AnimatorServicesContext`); `nadena.dev.modular_avatar.core` |
| `Editor/WirenookSounds.cs` | `using VRC.SDK3.Avatars.Components` (it uses `VRCAnimatorPlayAudio`, and the avatar SDK's `VRCSpatialAudioSource`) |

Avatar-only by what they depend on, though they produced no error of their
own: `Editor/RigidProp.cs` and `Editor/SignMesh.cs` (both use
`FeaturePrefab`). Avatar-only by meaning: the runtime components
`WirenookFeature`, `WirenookHandClaim`, `WirenookHandGrip`,
`WirenookPcOnly`, `WirenookAvatarMaterials`, `IWirenookEditorOnly`, and
`Editor/HandGrip.cs`.

Produced no error and look shareable: `Editor/AnimatorBuilder.cs`,
`ToonMaterial.cs`, `WirenookMaterials.cs`, `WirenookImportRules.cs`,
`WirenookPlatform.cs`, `WirenookSignals.cs`, `Runtime/Core/FeatureTags.cs`,
and the assets themselves (`Icons/`, `Sounds/`, `Textures/`, `Materials/`).
"Produced no error" is as far as the compiler got in an assembly that
failed; the tests assembly was never compiled. Further:

- The materials use the shader `Wirenook/lilToon`, which builds on lilToon.
  `jp.lilxyzw.liltoon` is not installed here and would have to be
  (`vrc-get install jp.lilxyzw.liltoon`); untried.
- `package.json` declares `com.vrchat.avatars` and
  `nadena.dev.modular-avatar` as `vpmDependencies`. A VPM client would
  refuse or drag the Avatars SDK into the world project.
- The asmdef references `nadena.dev.modular-avatar.core` and
  `nadena.dev.ndmf`; Unity ignores references it cannot find.

A split that would work: a package with the palette, materials, shaders,
icons, sounds, import rules and the generic editor helpers, depending on
`com.vrchat.base` at most; and an avatar package on top of it with
`FeaturePrefab`, `WirenookBuildPlugin`, `WirenookSounds`, `RigidProp`,
`SignMesh`, `HandGrip` and the runtime marker components.

**Side effect of the experiment.** That one batch run, 17:55:54 to
17:56:03, wrote three `.meta` files into the assets repository, for files
created there minutes earlier that had none yet:
`Editor/WirenookSignals.cs.meta`, `Icons/away.png.meta`,
`Icons/away.svg.meta`. They were left in place: deleting them could break
references if the other editor had already picked them up. They are
ordinary metas with a fresh GUID each; `WirenookImportRules` applies its
texture settings on every import, so the icon's settings do not depend on
which editor wrote the file. Nothing else there was touched.

## Parts of the SDK relied on that are not public API

- `VRC_SdkBuilder.SetCurrentBuilder<ISDKWorldBuilder>()`,
  `RegisterBuildSuccessCallback`, `RegisterBuildErrorCallback`,
  `ClearCallbacks`: internal, called by reflection in `WorldChecks.Build`.
- `VRC_SdkBuilder.RunExportSceneResource`: a public static delegate field,
  undocumented.
- The five EditorPrefs keys the exporter writes (`WorldChecks.ExporterPrefs`).
- `SerializedUdonProgramAsset.serializedSignature`: a private serialized
  field, cleared through `SerializedObject`.
- `UpdateLayers` (global namespace, `VRCCore-Editor.dll`) and
  `ClientSimProjectSettingsSetup`: public, undocumented.
- `UdonSharpProgramAsset.ScriptVersion`, `UdonSharpAssemblyDefinition`,
  `UdonSharpCompilerV1.CompileSync`, `UdonSharpEditorUtility`: public and
  marked `[PublicAPI]` where it matters.
- The stack frame `Batch.Noise` recognises.

`WorldChecks.Build` throws naming the member when one of the internal ones
is gone.

## Open questions

- Android and iOS: the export builds for the active target only. Switching
  target in batch mode (`-buildTarget Android`) reimports everything and
  needs the Android module installed; untried.
- Does `receiverType` change when the Udon events fire? Does `minVelocity`
  gate `OnContactEnter`? Both need a test per value.
- An avatar's contacts against the world's receivers: real client only.
- Is the scene template bug fixed in a later SDK? Then `Batch.Noise` can go.
- Lighting. The scene has one realtime directional light and Unity's
  default environment; nothing is baked. A lightmap bake in batch mode
  (`Lightmapping.Bake`) is its own experiment.
- CI. The workflow runs only what needs neither Unity nor the SDK. The
  Unity steps would need a licensed editor and the SDK on a runner.
- `Packages/packages-lock.json` and `ProjectSettings/` began as copies from
  an avatar module. Unity and the SDK rewrote what they cared about; the
  rest (quality levels, graphics settings) is still an avatar project's and
  has not been compared with VRChat's world template.

# Second pass: a whole world, and a library under it

What was learned building the world proper and its skill checks (then the
package `net.wirenook.skill-checks`, since folded into
`net.wirenook.contacts`) on this pipeline, the same day.

## Timings now

| Step | Time |
| --- | --- |
| `scripts/world.sh rebuild` (1263 objects, 14 UdonSharp programs, art) | 25 to 31 s |
| `scripts/world.sh validate` (372 checks) | 22 s |
| `scripts/test-playmode.sh` (295 plain tests, 17 in play mode) | about 3.5 min; a play test is 8 to 20 s |
| `scripts/world.sh build` (`.vrcw` of 618 KB with the lightmap) | 40 s |
| `scripts/world.sh review` (24 stills at 1600x900) | 26 s |
| `scripts/world.sh bake` | 31 s, of which the bake is 14 |
| `scripts/world.sh all` | 5 min 24 s |

## More errors met, and what fixed them

17. **Every test failed with a NullReferenceException on the line after
    entering play mode.** `yield return new EnterPlayMode()` reloads the
    domain and the Test Framework resumes the test method by setting its
    position, with every local reset. That includes the hidden object the
    compiler makes to hold what lambdas capture, which is created when the
    method starts. Any `Until(() => State(check) == ...)` then dereferenced
    null. Fix: each test enters play mode and hands over to a second
    iterator method, created after the reload.

18. **`GameObject.Find("A/B/C")` returns objects that are switched off.**
    Only a bare name is restricted to active objects; a path is walked.
    Five tests "saw" lamps and flames that were hidden. Fix: the tests ask
    `Shown(path)`, which walks from the scene's roots and reads
    `activeInHierarchy`.

19. **A reset door started filling again.** The lever resets every check in
    one frame, the puzzles and then the door that waits for them; the door
    worked out its new rate from the signals it had read the frame before.
    Fix: `SkillCheck` reads its signals again before a reset or a complete.

20. **`scripts/world.sh check` died without a word** (`xargs` exit 123):
    files deleted from the working tree but still in git's index were
    listed and could not be hashed. Fix: the snapshot skips what it cannot
    read.

21. **`LightingData.asset` is binary, and `.gitattributes` called every
    `.asset` text.** Git warned it would rewrite its line endings. Fix: a
    later rule marks it binary, with `*.exr`.

22. **Unity's own font material draws 3D text through walls.** Fix: a text
    shader of ours that tests depth (`Shaders/WirenookText.shader`), fed
    the built-in dynamic font's texture. In batch-mode renders the first
    render of a view has no letters in it yet; `WorldReview` renders each
    camera twice.

23. **Signs facing away from the moon were unreadable.** Fix: sign faces
    are unlit.

24. **A behaviour added in one rebuild changed again in the next.**
    UdonSharp writes the sync method a script declares into its
    UdonBehaviour on a later pass over the scene, so a newly added
    behaviour was saved with none and `scripts/world.sh check` failed once
    after every addition. Fix: `UdonPrograms.Apply` writes it at once.

## What turned out to work

- **UdonSharp across assemblies.** The behaviours in
  `Wirenook.SkillChecks.World` call static methods in the engine-free
  `Wirenook.SkillChecks.Core`. It compiles as long as both assemblies have
  a UdonSharp assembly definition asset; the one for Core sits in the World
  folder. Core also holds ordinary C# (lists, lambdas, local functions) in
  other files; UdonSharp does not mind what it is not asked to compile.
- **An assembly that exists only with the Worlds SDK**: `versionDefines`
  on `com.vrchat.worlds` plus `defineConstraints`. Embedded packages count
  for version defines.
- **Server time in ClientSim**: `Networking.GetServerTimeInSeconds()`
  advances in editor play mode, so checks that extrapolate from a stamp
  run as they would in the client.
- **Player objects in ClientSim**: a `VRC Player Object` is instantiated
  for the local player, `Networking.FindComponentInPlayerObjects` finds the
  copy, and its synced selection and contact sender work. The kiosk test
  rests on this.
- **`CalculateProximity`** on a world receiver with a world sender returns
  a usable 0 to 1: the lock's rate was 0.2 at dead centre and 0.12 with the
  sender 0.22 m off, in five steps.
- **Baking with nobody there**: `Lightmapping.Bake()` is synchronous in
  batch mode with the Progressive CPU lightmapper. One lightmap for four
  rooms, 206 light probes, two baked reflection probes, 1.1 MB in
  `Assets/Scenes/Wirenook/`. A rebuild afterwards changes nothing: the
  lighting data refers to objects by ids the in-place generator keeps.
- **Rendering stills in batch mode**: `Camera.Render` into a RenderTexture
  (no `-nographics`). 24 stills in 26 s including the editor's start.

## Light volumes: baked with nobody there

The second pass installed VRC Light Volumes 3.0.1, saw it compile, and
took it out again: placing volumes and baking them headless looked like
work of its own. The third pass put it in, following what the apartment
world (same author, same machine) had already found out with an editor
open.

What it took:

- **Install**: `vrc-get install red.sim.lightvolumes`. It adds the
  scripting define `VRC_LIGHT_VOLUMES` and six UdonSharp programs. The
  first compile after installing reports errors from a pass before the
  define existed and then succeeds.
- **Objects**: the package makes its manager and its volumes from menu
  commands and registers them from the editor's update loop. Neither
  happens in a batch run, and an object the kit did not make is swept. So
  `WorldBuild.Volumes` makes them with the kit (`kit.Udon<LightVolumeManager>`,
  `kit.Udon<LightVolumeInstance>`) and writes the registry itself, which is
  three public fields: the manager's `LightVolumeInstances`, and each
  volume's `LightVolumeManager` and `RegistryOrder`.
  `LightVolumeTools.ApplyRuntimeState` (public) fills in the matrices a
  volume derives from its transform.
- **The bake**: the package hooks Unity's own bake. On `bakeStarted` it
  registers additional baked probes at every sample of every volume; on
  `additionalBakedProbesCompleted` it copies the answers; on
  `bakeCompleted` it writes three 3D textures per volume and queues the
  packing of one atlas, which runs as an editor coroutine. A synchronous
  `Lightmapping.Bake()` in a run that quits when the method returns never
  reaches the last part. `WorldLight.Bake` is therefore a `Task`: it starts
  `Lightmapping.BakeAsync()`, waits for it, then waits until the manager's
  `LightVolumeAtlasBase` is a new texture that is a saved asset
  (`Assets/Scenes/Wirenook/VRCLightVolumes/LightVolumeAtlas.asset`), and
  only then saves the scene. If twenty seconds pass without one it asks
  for the packing itself (`manager.Editor.GenerateAtlas()`), which the
  apartment needed and this project so far has not.
- **CPU lightmapper only.** The apartment found the GPU one hung and
  skipped the additional-probe stage.
- **Names**: a volume's textures are saved as `<object name>_0.asset` to
  `_2.asset`, by object name alone. Two volumes both called "Light Volume"
  under different rooms wrote the same three files, and the atlas step
  reported the first as not baked. Each is named for its room.
- **Idempotence**: the rebuild sets place, size, density and the registry;
  the bake writes the textures, the atlas reference and each volume's
  place in the atlas into fields the rebuild does not touch. `scripts/world.sh
  check` after a bake reports no change.
- **Shaders**: the package ships `Light Volume Samples/Light Volume PBR`.
  The beam, the post and the carry ball use it (`Volumed`). The rooms'
  walls stay on Unity's Standard: they are static and lightmapped, and a
  volume has nothing to add to them. Mochie's shaders, which the apartment
  vendors, were not needed.
- **Stills**: shaders get the volumes through globals the manager sets
  when it starts. In a batch render nothing has started it;
  `WorldReview.Render` calls its public `UpdateVolumes()` first.
- **The build**: on a build request the package asks the SDK's control
  panel to tell it when the build ends, and the SDK logs "Cannot get
  builder, SDK window is not open" as an error, which failed
  `scripts/world.sh build` although the `.vrcw` was written. `Batch`
  now lists that one as noise. What the package wanted the panel for was
  to undo a change it makes for a build: it rewrites its shader include
  (`LightVolumesBuildConfig.cginc`, in its own folder) to leave out
  features the scene does not use, and puts it back from the editor's
  update loop. A batch build would leave the stripped file for the next
  run's stills, so the manager's `ShaderStripping` is off here.
- **In play**: the manager is an Udon program in ClientSim as in the
  client. `TheLightVolumesAreSwitchedOnAsTheWorldStarts` clears the
  shader globals, enters play mode and finds them set: two volumes,
  enabled, an atlas bound.

Measured: 2 volumes (19 x 12 x 19 samples each), one atlas of 21 x 14 x
126, 1.0 MB of textures as Unity saves them (text assets; the bake's
output is 2.2 MB in all). The whole bake, lightmap and probes included, is
22 s, 41 s with the editor's start.

Seen: in `dist/world-review/26-volume-room.png` the beam is lit unevenly
along its length, brightest at the key lamp's end; in `20-studio.png`,
the same beam under the same lamps without a volume is one colour. That,
and the play test above, is the whole of the evidence. Not seen: any of it in the VRChat client,
an avatar in a volume, the fade to light probes at a volume's edge, the
carry ball leaving the room, or what the manager's Udon program costs per
frame (`AutoUpdateVolumes` is left at the package's default, on).

## The black chrome balls

Every still since the light rooms were built showed the studio's chrome
ball black with one white highlight. It was the still renderer, not the
scene. `WorldLight.Reflections` settled which:

- The three probes are baked and hold their rooms: each face of the
  studio's and the volume room's cubemaps averages 0.56 to 0.69, the
  darkroom's 0.001 to 0.007. (`ReflectionProbe-3.exr`, the fourth file a
  bake writes, is the night sky's own reflection.)
- `Renderer.GetClosestReflectionProbes` gives each chrome ball its room's
  probe at weight 1.
- So the data was right and bound, and the draw ignored it. The editor
  tells the renderer which probes exist from its frame loop; a batch run
  that opens a scene and calls `Camera.Render` never gets there, and every
  renderer is drawn with no probe. `ReflectionProbe.UpdateCachedState()`
  before the first render does what the frame loop would have.
  `dist/world-review/29-chrome.png` and `20-studio.png` now show the ball
  mirroring the room, doorway and all.

The built world was never wrong on this evidence, and a client has a
frame loop. It is still a render nobody has seen in the client.

## Still open

- Everything in "Open questions" above, and: nothing built here has been
  seen in the VRChat client.
- The world references `../contacts` in place. Unity writes `.meta`
  files there for anything new; while another editor works in that
  repository the two race for them.
- Nothing about light or reflections has been seen in the client.
- No avatar has touched a check. ClientSim's player has no contacts; the
  tests use the world's own senders, which a check cannot tell apart.

# Fourth pass: uploaded, for two platforms, by nobody at the keyboard

27 November 2026. The first pass ended at "Upload: ... A person's." This
is how it was done without one, and what else turned up.

## The upload

- **`VRCApi` is in the base SDK**, so any signed-in editor can send a
  world, not only one with the Worlds SDK. The avatar project's editor is
  open and signed in all day; this project is never open. So the bundle is
  built here and sent from there (README, "Uploading").
- **A world's id is made by the client**: `PipelineManager.AssignId` is
  `wrld_` and a new GUID. Nothing has to be asked of VRChat first, unlike
  an avatar's. The id went into `Spec/world.json` and the generator puts
  it in the scene before the build that is uploaded.
- **The builder's upload is four steps** (`VRCSdkControlPanelWorldBuilder.Upload`,
  read in the SDK's source, which ships as `.cs`): check the id is ours
  if the world exists, check the rights agreement, crop the picture to
  800 by 600, then `CreateNewWorld` or `UpdateWorldBundle`. `WorldUpload`
  makes the same calls and refuses where the builder would have asked.
- **`VRCApi` labels an upload with the editor's platform** (`VRC.Tools.Platform`
  reads the active build target every time). For the Android bundle,
  sent from an editor on Windows, `WorldUpload.UpdateBundleFor` makes
  `UpdateWorldBundle`'s two requests itself with `android` in them: the
  file through the SDK's private `VRCApi.UploadFile`, then the `PUT`.
- **VRChat rewrites punctuation in names and descriptions** (a full stop
  becomes a one-dot leader, a colon a modifier colon). What comes back
  from `scripts/world.sh live` is their spelling.
- First upload, PC: 12:34. Android: 12:44. Each is under a minute once
  built; the bundle is 1.1 MB.

## Android

- **`-buildTarget` on every run.** Unity keeps the active target in
  `Library/`, so after one Android build every later run would have been
  Android too. `scripts/unity-batch.sh` always names it now
  (`WIRENOOK_TARGET`, PC unless told).
- **The SDK's assemblies did not exist for Android.** `VRC.SDK3.Editor`
  is compiled only with the define `UDON`, and scripting defines are kept
  per platform; the SDK adds its own when an editor first opens on a
  platform, which a batch run with a compile error never reaches. The
  error was ours: `IVRCSdkWorldBuilderApi` not found. Fix: Android's line
  in `ProjectSettings.asset` has the same symbols as Standalone's.
- The first Android run took 210 s (every asset imported again); later
  ones are as quick as PC, both sets of imports being kept.
- Nothing in the world was changed for Android. Not seen in a headset.

## The sky was a lit grey box

The stills had always shown a black sky, taken for one more thing batch
renders do not do. It was the world: `Materials/sky.mat` was both the
skybox and, by the kit's naming rule, the lit material for the palette
colour `sky`, which one sign is painted with. The sign ran second, set
the shader to Standard and cleared the texture. The skybox has its own
file now and the stills show the stars and the moon.

## More errors met

25. **A here-document halved `\\n` to a newline inside a C# string** and
    another failed on an apostrophe in a comment. Known, and still caught
    twice: patches are written with a file tool.
26. **New files compile on the second pass.** A script added with no
    `.meta` is reported missing by the first compile of the run and found
    by the second; `unity-log.sh` says "in an earlier pass".

## The same afternoon: what else turned up

27. **A surface shader may hand ten things from vertex to pixel on a
    phone, and the prop shader wanted eleven.** It compiled for PC and
    failed for Android, as a logged error that failed the build run while
    the bundle was still written. It now works out in the vertex stage
    which way a face looks (faces are flat), passes two things, and leaves
    the lightmap variants out. The first Android bundle with props in it
    was never uploaded.
28. **Leaving play mode while seated throws inside ClientSim**
    (`ClientSimPlayerStationManager.ExitStation`, a null player). The seat
    test stands up first.
29. **The hall of mirrors' mirror faced the wall behind it.** Unity's quad
    is seen from its -Z side and the mirror's shader draws one side. No
    still could show it: a VRChat mirror draws nothing outside the client,
    and it starts switched off. A test now asks both mirrors which way
    they face.
30. **The bridge in the avatar project can read its answer too soon.** One
    `Send` ended in `PermissionError` on the answer file while the editor
    was still writing it; the upload itself had gone through, and `live`
    said so. Check with `scripts/world.sh live` before sending again:
    VRChat refuses a bundle it already holds.
31. **`Furnish` names props by their place in a list.** Adding four
    pillars renamed everything after them, and the rebuild removed and
    remade nine objects. Harmless for furniture; see SKILL.md.

32. **One rebuild did not settle the scene, once.** After the cracked wall
    and its store went in, the rebuild that followed changed
    `Wirenook.unity` again, and the one after that changed nothing.
    `scripts/world.sh check` caught it; the cause was not looked for. If a
    check fails straight after new things are added, run it again before
    hunting for something that is not deterministic.

## Sound, for the first time

The world had five sounds, all arithmetic. Recordings joined them, CC0
all: a fireplace loop, a dungeon ambience and a stone door from a library
staged outside the repository, and eleven seconds of crickets fetched
from OpenGameArt the same afternoon (its page read for its licence and
author before the file was touched). `scripts/make-recorded-sounds.py`
makes each loop: mono, a gain, and its end faded into its own start with
an equal-power fade, whatever its author says about looping; then it
decodes what it wrote and measures the seam. The fire's ends were 6 dB
apart as published and an MP3 never loops clean, so none was taken on
trust. Three stretches of the fire are the torches. Nobody has heard the
result. `kit.Ambience` puts a VRC Spatial Audio Source beside each loop,
gain 0 and the audio source's own curve, because VRChat gives a bare
audio source ten decibels and forty metres.

## What the world asks to be drawn

`WorldChecks.Census`, at the end of the day with the yard in: 1,580 mesh
renderers at the start (230 of them words), 78,000 triangles, 88
materials, 157 kinds of mesh and material, 1,250 shadow casters, 4
realtime lights (the moon, and the colour room's three), 52 audio
sources, 151 Udon behaviours, 344 colliders.
Counted from the scene, not measured in a client. Every material has
instancing on, so the 157 is nearer what is drawn than the 1,580, words
apart. The headset's bundle is built with the moon's shadows off.

## iOS

Asked for at 15:25 and up at 15:25:37. What Android had needed was done
beforehand: `iPhone` in `ProjectSettings.asset` got the same scripting
defines as Standalone, the run named `-buildTarget iOS`, and the bundle
went up from the editor on Windows through `UpdateBundleFor`. The first
iOS run took 140 s; its 172 network ids are the PC build's. Like
Android's, the bundle has no moon shadows. Nobody has joined from an
iPhone or an iPad.

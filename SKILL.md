---
name: wirenook-world
description: The wirenook.net VRChat world as a headless pipeline — a Unity world project whose scene and UdonSharp programs are generated from code, compiled, played in ClientSim and exported by scripts, with no person in the editor
---

# wirenook-world

Unity 2022.3 project at the repository root with the VRChat Worlds SDK
3.10.6. The world is the package `Packages/net.wirenook.world`; the scene
under `Assets/` is generated from it. Everything is driven by scripts that
start Unity in batch mode. Code is AGPL-3.0-or-later with the VRChat/Unity
linking exception in `LICENSE_ADDENDUM`.

**The scene and the program assets are generated.** Change
`Editor/WorldBuild.cs` and rebuild; do not edit them in the editor.

## Repo Map

- `Packages/net.wirenook.world/Editor/` — `WorldBuild` (the generator: project settings, UdonSharp program assets, the scene), `WorldChecks` (validation, the SDK export, the state of the SDK panel), `Batch` (the entry point `scripts/unity-batch.sh` hands to Unity), `Reflect` (describes SDK types, Udon nodes and what a compiled method calls).
- `Packages/net.wirenook.world/Runtime/` — the UdonSharp behaviours, each with its program asset (`.asset`) beside it, and `Wirenook.World.Runtime.asset`, the UdonSharp assembly definition that makes UdonSharp compile this assembly.
- `Packages/net.wirenook.world/Runtime/Core/` — engine-free C#. Compiled by plain dotnet in CI and, being in the same assembly, callable from the behaviours.
- `Packages/net.wirenook.world/Tests/` — tests of `Runtime/Core`. Plain dotnet and Unity both run them.
- `Packages/net.wirenook.world/UnityTests/` — tests that need the engine: the world played in ClientSim. Unity only; CI does not see them.
- `Assets/Scenes/Wirenook.unity` — the generated scene.
- `Assets/SerializedUdonPrograms/` — the SDK's cache of compiled Udon programs. Ours are committed; its `.gitignore`, written by the generator, ignores the rest.
- `Assets/UdonSharp/UdonSharpDataLocator.asset` — committed so that UdonSharp does not create it, and copy its sample scripts into `Assets/`, on first import.
- `Packages/com.vrchat.core.bootstrap/` — VRChat's resolver bootstrapper, vendored byte-for-byte. Don't touch.
- `Packages/vpm-manifest.json` — the VPM dependencies: `com.vrchat.worlds` (which locks `com.vrchat.base`) and `com.vrchat.core.vpm-resolver`. Edit it with `vrc-get`, not by hand.
- `Packages/.gitignore` — allowlist inversion keeping resolver-installed packages out of git. Load-bearing.
- `ProjectSettings/` — pinned project configuration. The layers, collision matrix, input axes and scripting defines in it were written by the SDK and by `WorldBuild.EnsureProject`.
- `scripts/` — the pipeline (`world.sh`, `unity-batch.sh`, `unity-log.sh`, `test-playmode.sh`, `test-results.py`) and the checks every module has (`check-meta.sh`, `check-manifests.py`, `format.sh`, `test.sh`).
- `.github/workflows/ci-cd.yml` — the checks that need neither Unity nor the SDK. The Unity steps run on a machine that has both.
- `docs/PIPELINE.md` — findings: timings, every error met and its fix, the verified contact API, what works headless.
- `Logs/batch/`, `Logs/tests/` — one directory per run with the whole editor log. Not committed.

## Commands

```bash
scripts/world.sh setup|compile|rebuild|check|validate|test|build|all   # see the script header
scripts/unity-batch.sh Namespace.Type.Method [string args...]         # any static editor method
scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Describe <Type>  # fields, properties, methods
scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Serialized <Component type>
scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Udon <fragment>  # the Udon nodes: what Udon can call
scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Survey <fragment>...   # all of the above for a subject
scripts/test-playmode.sh [filter]
scripts/check-meta.sh && scripts/check-manifests.py && scripts/format.sh --check && scripts/test.sh
```

## Working headless

- One Unity per project. Close the editor before running a script; never run two scripts at once. `unity-batch.sh` refuses when `Temp/UnityLockfile` is held.
- Entry points are static, take strings, return a short text. A returned string is the result; throwing fails the run; so does logging an error (`--allow-logged-errors` to look anyway).
- A method that must outlive its own call (it awaits something) returns a `Task` and is run with `--async`.
- A compile error stops Unity before any method runs: exit 1, the errors printed, in about six seconds.
- "compiler errors in an earlier pass" in the output of a run that succeeded is Unity compiling once from a stale file list, then again. It happens after a file or package was removed while the editor was closed.
- The VRChat SDK is compiled and thinly documented. Ask it (`Reflect`) instead of guessing; for whether an entry point touches credentials, `Reflect.Calls` lists what a compiled method calls.
- Shell here-documents fail on this machine whenever their text contains an apostrophe, and unquoted ones eat backslashes. Write the script to a file and run that.
- Unity writes `.meta` files. Commit them; never hand-write them.

## Rules that are easy to break

- **Never open the SDK control panel from code, and never call `VRC_SdkBuilder.ExportSceneResource()`.** The panel's `OnEnable` and that method's `VerifyCredentials` both sign in with the credentials stored on the machine. `WorldChecks.Build` calls the delegate behind it, `VRC_SdkBuilder.RunExportSceneResource`, which does not.
- **The scene is edited in place, never recreated.** Objects keep their ids inside the file, so the SDK's network ids, a world id and anything else stored against them survive a rebuild. A new object goes through `Find`, a component through `Component` or `Behaviour`.
- **Set an UdonSharp behaviour's fields, then `UdonSharpEditorUtility.CopyProxyToUdon`.** The world runs on the values in the UdonBehaviour, not on the C# component's. The interaction text is the UdonBehaviour's own.
- **A new program asset gets `ScriptVersion = CurrentVersion`** (`WorldBuild.EnsurePrograms`). UdonSharp only sets it from the editor's update loop, which batch mode never reaches, and refuses to copy values until it is set.
- **Compile UdonSharp with `UdonSharpCompilerV1.CompileSync`**, and once before creating assets: a compile UdonSharp started on its own while loading runs on another thread and crashes if its caches are invalidated under it.
- **A manually synced UdonBehaviour and a VRC Object Sync cannot share an object.** The SDK refuses to build it; `WorldChecks.Validate` says so first.
- **Contact events arrive on every client.** A behaviour that counts them counts only where it is the owner and syncs the count (`FireCounter`).
- **Udon reads very little of a contact component**: its shape, `CalculateProximity`, `UpdateCollisionTags`, `UpdateContentTypes`, `ApplyConfigurationChanges`, `enabled`. Tags, receiver type and the allow flags are set in the generator.
- **`Runtime/Core/` and `Tests/` compile with plain dotnet in CI**: no `UnityEngine` there, classic NUnit asserts only. A Core method called from a behaviour must also be something Udon can do: static, arithmetic and plain types.
- **Engine tests go in `UnityTests/`, not `Tests/`.** They are edit-mode tests that enter play mode; after `yield return new EnterPlayMode()` every local variable is gone, so look things up after it.
- **In those tests `yield return null` is an editor tick, not a game frame**; about a hundred pass per frame. Wait on a condition with a deadline or on `Time.frameCount` (`Frames`). A contact entering or leaving is reported one game frame later.
- **Do not move the engine tests to the Test Runner's PlayMode platform.** It starts play mode in an empty scene, ClientSim gives up for want of a scene descriptor, and Udon loaded afterwards runs without ClientSim's helpers.
- **A test that plays the scene plays the one on disk.** Rebuild first when the generator changed.
- **`WorldChecks.Build` puts back what the SDK's exporter changes**: the scene file, five machine-wide EditorPrefs, the signature it stamps into the compiled programs, and the bundle it writes under `LocalLow/VRChat/VRChat/Worlds`. `BuildAndKeep` leaves the bundle and the prefs for the SDK's "Test Last Build". `RebuildKeepsBuildData` proves that a rebuild keeps the network ids a build stores in the scene; run it after changing how the generator finds or makes objects.
- **`ProjectSettings/EditorBuildSettings.asset` is ignored**: it holds a GUID the SDK makes up per machine. If the world ever needs a scene list, the generator sets it.
- **A `file:` package referenced in place is imported by this project too.** Unity writes `.meta` files into it for anything that has none, a batch run included. Trying `net.wirenook.assets` here did exactly that to the assets repository.
- **Do not add to `Batch.Noise` casually.** It holds errors recognised by a stack frame that are the SDK's and not news; anything added there stops failing runs.
- Never weaken the `Packages/.gitignore` allowlist; it is what keeps the SDK out of git.

## The SDK Boundary

- The VRChat SDK and Unity are proprietary; the repository must stay clonable, checkable and testable without either installed. `scripts/test.sh` and the checks are that part.
- `scripts/world.sh setup` installs the SDK with `vrc-get`. The resolver is locked in `vpm-manifest.json` too, so the bootstrapper finds it and does not download one in the middle of a batch run.
- Reflection into the SDK's internals is confined to `WorldChecks.Build` (three internal methods of `VRC_SdkBuilder`, one interface found by name). Each throws by name when an SDK version drops it.

## House Rules

- Every asset gets a `CREDITS.md` line at intake — source, author, license, URL. CC0 first.
- Nothing proprietary and nothing licence-incompatible enters this repository; generate or draw it instead.
- Unity editor stays on 2022.3.22f1, the version VRChat supports.
- Version lives in `package.json`.
- The linking exception in `LICENSE_ADDENDUM` is load-bearing legal text. Don't reword it casually.
- Uploading asks the person uploading to confirm they hold the rights to the content. That confirmation is theirs; do not automate it.

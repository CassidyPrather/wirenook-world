---
name: wirenook-world
description: The wirenook.net VRChat world as a headless pipeline — a Unity world project whose scene, art and UdonSharp programs are generated from code, compiled, played in ClientSim, rendered to stills and exported by scripts, with no person in the editor; its interactive parts are skill checks (net.wirenook.contacts), its light rooms use VRC Light Volumes
---

# wirenook-world

Unity 2022.3 project at the repository root with the VRChat Worlds SDK
3.10.6. The world is the package `Packages/net.wirenook.world`; the scene
under `Assets/` is generated from it. Its puzzles and gadgets are built on
the skill checks of `net.wirenook.contacts`, referenced in place from
`../contacts` (`Packages/manifest.json`); two light rooms have VRC Light
Volumes (`red.sim.lightvolumes`, a VPM dependency like the SDK). Everything is driven by scripts that start
Unity in batch mode. Code is AGPL-3.0-or-later with the VRChat/Unity
linking exception in `LICENSE_ADDENDUM`.

**The scene, the materials, the textures, the sounds and the program
assets are generated.** Change the generator and rebuild; do not edit them
in the editor.

## Repo Map

- `Packages/net.wirenook.world/Editor/`
  - `WorldBuild.cs` — the entry points (`Rebuild`, `Compile`), project set-up, UdonSharp programs, the scene's skeleton, and the shared pieces (`Bar`, `Voice`, `Glow`, `Shows`, `Facing`).
  - `WorldBuild.Hub.cs` (plaza, pedestals, package stalls, the spec file readers), `WorldBuild.Lab.cs` (contact lab, lamp board, targets, loadout kiosk, tool rack), `WorldBuild.Rooms.cs` (grill, light rooms, render-queue gallery), `WorldBuild.Volumes.cs` (the light volume manager, a volume per room given, the light-volume material), `WorldBuild.Dungeon.cs`.
  - `WorldKit.cs` — the generator's hands: find-or-make objects and components, materials, shapes, words, signs, senders, pickups, and the sweep of whatever a run did not ask for.
  - `WorldArt.cs` — the palette, and the textures, sounds and one mesh made by arithmetic.
  - `WorldProps.cs` — `Shape`, a low-poly mesh in the making (flat faces, a palette colour per face, how much it glows), and the props built with it, by name. `WorldBuild.Wilds.cs` — the mountains, pines and rocks round the edge, and the lantern posts.
  - `WorldReview.cs` — the review cameras and `WorldReview.Render`; `WorldLight.cs` — light probes and `WorldLight.Bake` (lightmaps, probes, light volumes; an `--async` run).
  - `WorldChecks.cs` (validation, the SDK export), `Batch.cs` (what `scripts/unity-batch.sh` hands to Unity), `Reflect.cs` (ask the SDK what it has).
- `Packages/net.wirenook.world/Runtime/` — the world's own UdonSharp behaviours (`TagLamps`, `Patrol`, `LocalSwitch`) with their program assets, and `Runtime/Core/` (engine-free: `GrillRules`).
- `Packages/net.wirenook.world/Spec/` — what a person edits: `world.json` (name, description, tags for an upload), `pedestals.json`, `stalls.json`; and the palette copied from wirenook-assets.
- `Packages/net.wirenook.world/{Materials,Textures,Sounds,Meshes,Lighting}/` — generator output, committed. `Shaders/` — `Wirenook/World/Pane` (unlit, blending as properties), `Wirenook/World/Text`, `Wirenook/World/Prop` (vertex colours under a pixel grain; every prop) and `Wirenook/World/Stone` (a pixel texture laid by world position; walls, floors, paving).
- `Packages/net.wirenook.world/Tests/` (plain dotnet and Unity) and `UnityTests/` (the world played in ClientSim; Unity only).
- `Assets/Scenes/Wirenook.unity` — the generated scene; `Assets/Scenes/Wirenook/` — the bake's output, with the light volumes' textures and their atlas in `VRCLightVolumes/`.
- `Assets/SerializedUdonPrograms/` — the SDK's cache of compiled Udon programs. Ours and the skill checks' are committed; its `.gitignore`, written by the generator, ignores the rest.
- `Assets/UdonSharp/UdonSharpDataLocator.asset` — committed so that UdonSharp does not copy its sample scripts into `Assets/`.
- `Packages/com.vrchat.core.bootstrap/`, `Packages/vpm-manifest.json`, `Packages/.gitignore` — the house layout: the bootstrapper vendored byte-for-byte, VPM dependencies edited with `vrc-get`, the allowlist that keeps the SDK out of git.
- `scripts/` — `world.sh` (every step), `unity-batch.sh`, `unity-log.sh`, `test-playmode.sh`, `test-results.py`, `review-sheet.py`, and the checks every module has.
- `docs/PIPELINE.md` (findings), `docs/DUNGEON.md` (the dungeon's solution).
- `dist/world-review/` — the stills. `Logs/batch/`, `Logs/tests/` — one directory per run. Not committed.

## Commands

```bash
scripts/world.sh setup|compile|rebuild|check|validate|test|build|review|bake|all   # see the script header
scripts/world.sh upload [pc|android|ios|all]   # build for the platform and send it to VRChat; then: live, publish
scripts/unity-batch.sh Namespace.Type.Method [string args...]                      # any static editor method
scripts/unity-batch.sh Wirenook.World.Editor.WorldReview.Render "14 grill"         # one still
scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Describe <Type>               # also Serialized, Udon, Survey, Calls
scripts/test-playmode.sh [filter]
scripts/check-meta.sh && scripts/check-manifests.py && scripts/format.sh --check && scripts/test.sh
```

## Working headless

- One Unity per project. Close the editor before running a script; never run two scripts at once.
- **This project imports `../contacts` in place** and writes `.meta` files there for anything that has none. It is a package for two targets whose avatar side does not compile here, by design; its avatar assets (models, prefabs, generated animators) import and are used by nothing. Do not reference an avatar-only module in place from here.
- Entry points are static, take strings, return a short text. Throwing fails the run; so does logging an error (`--allow-logged-errors` to look anyway). A `Task`-returning method needs `--async`.
- A compile error stops Unity before any method runs: exit 1, the errors printed, in about six seconds.
- Look at the world with `scripts/world.sh review`, then read `dist/world-review/sheets/sheet-N.png` (six stills each) before any single still.
- The VRChat SDK is compiled and thinly documented. Ask it (`Reflect`) instead of guessing.
- Shell here-documents on this machine fail on an apostrophe and halve backslashes. Write the file with a file tool and run it.
- Unity writes `.meta` files. Commit them; never hand-write them.

## Rules that are easy to break

- **Everything in the scene goes through `WorldKit`.** `Node` finds an object by name under its parent or makes it; `Get` and `Udon` find a component or add it; `Sweep` removes the objects and components a run did not ask for. An object made any other way is deleted at the end of the run. Two children of one parent cannot share a name.
- **The scene is edited in place, never recreated**, so ids a build stored in it (network ids, a world id) survive. `WorldChecks.RebuildKeepsBuildData` proves it; run it after changing how the kit finds things.
- **A rebuild must change nothing the second time** (`scripts/world.sh check`). Anything written to disk goes through "only if different" (`WorldArt.WriteIfChanged`) or is a pure function of the code.
- **The scene is saved the way checks start.** `Shows` sets what a `SkillToggle` will show before it has run; a helper that adds another kind of switch must do the same, or the first frame flickers and the stills lie.
- **A switch must not sit on an object it switches off** (`SkillToggle`, `TagLamps`' lamps): it could not switch it on again.
- **A builder from another package gets its objects from the kit and its components kept**: pass `(parent, name) => kit.Node(parent, name)` as its node factory and call `kit.Keep` on every component it reports (the shape course in `WorldBuild.Lab.cs`). Otherwise the sweep removes what it made.
- **A prop is one mesh and the one prop material**: `kit.Prop(parent, name, "barrel", ...)`. A new one is a function in `WorldProps` that adds boxes, prisms and blobs to a `Shape` in palette colours, and a line in its table. Colours go on as vertex colours, in linear space; glow is the first texture coordinate. Do not give a prop a material of its own.
- **A material's file is its name.** `kit.Mat("sky")` makes `Materials/sky.mat` for the palette colour `sky`; the skybox was once saved under that name too, and whichever ran last won: the world had a Standard material for a sky. It is `night-sky.mat` now. Name nothing after a palette colour.
- **A test room's outside may be dressed; its inside may not.** The light rooms wear a stone skin 3.5 cm off their walls (`Stone ...` under each room): separate boxes that are not static and take no part in the bake. The walls themselves, the gallery's backdrop and the lab's grid are what the tests are of. Leave them.
- **The stone shader is for things that stand still**: it reads the world position. On the hoard's door it is used on purpose, so that the door is the wall until it moves.
- **What a motion scales or turns is saved as it starts** (the beanstalk as a shoot), like what a toggle shows.
- **The yard (`WorldBuild.Yard.cs`) is cut to the game master's pieces**, whose sizes live in another repository (`CryptPieces.cs` in cass-avatar). If the pendulum's pivot, the barricade's width or the rift's height changes there, the constants at the top of the yard and the numbers in `TheYardFitsThePiecesItIsFor` change here. Everything in it needs a collider: the avatar sets things down by raycast.
- **A seat is `Bench`** or `Sit` (in `WorldBuild.Wilds.cs`): a log, and on it two objects with a trigger collider, a VRC Station and the `Seat` behaviour, whose `Interact` is `UseAttachedStation`. A test that sits down must stand up again before play mode ends, or ClientSim throws on the way out.
- **Light with no lamp is a halo**: `kit.Halo(parent, name, "glow-orange", ...)`, an additive dithered quad. Do not add realtime lights for mood; the colour room has the only ones.
- **Sparks and fireflies are `kit.Motes`**: a particle system drawn with a halo's material. A still never shows them (particles do not run in a batch render), so they are placed by arithmetic and seen in the client or not at all.
- **A recording is `WorldArt.Recorded(name)`**, an `.ogg` in `Sounds/recorded/` with its CREDITS.md line; a loop that is simply there is `kit.Ambience`, which also adds the VRC Spatial Audio Source that keeps VRChat from making it ten decibels louder and forty metres wide.
- **Furnish names a prop by its place in the list**, so adding one in the middle renames the rest: fine for furniture, wrong for anything synced or found by a test. Give those a node of their own.
- **Puzzles are descriptions**: a `CheckSpec` handed to `kit.Check`. Do not fill a `SkillCheck`'s arrays by hand. `Keyed(spec)` makes the master key work on it.
- **Sign faces are unlit (`WorldKit.Flat`), words go at z = -0.03 in front of them**, and a sign is read from its -Z side; `Facing(x, z)` gives the angles that turn it to be read from another direction.
- **Words are Unity's `TextMesh` with our text shader**, in the built-in dynamic font. Unity's own font material draws through walls.
- **Never open the SDK control panel from code, and never call `VRC_SdkBuilder.ExportSceneResource()`**: both sign in with stored credentials. `WorldChecks.Build` calls the delegate behind it, which does not.
- **Set an UdonSharp behaviour's fields, then `kit.Done(behaviour)`.** The world runs on the values in the UdonBehaviour.
- **Engine tests go in `UnityTests/`.** They are edit-mode tests that enter play mode. After `yield return new EnterPlayMode()` every local variable is gone, *including the object lambdas capture into*: each test enters play mode and then hands over to a second method. `yield return null` there is an editor tick, not a frame: wait with `Until` or `Seconds`.
- **`GameObject.Find` with a path also returns switched-off objects.** The tests use `Shown(path)`.
- **A test that plays the scene plays the one on disk.** Rebuild first when the generator changed.
- **The bake is not part of `rebuild` or `all`.** `scripts/world.sh bake` after the light rooms change; commit `Assets/Scenes/Wirenook/`.
- **The bake is an `--async` run and must stay one.** VRC Light Volumes turns the bake's answers into textures and packs its atlas from the editor's update loop after Unity's bake ends; `WorldLight.Bake` waits for the saved atlas.
- **The light volumes and their manager are the kit's objects, registered by `WorldBuild.Volumes`**, not made from the package's menus: the sweep would delete those. The rebuild sets what it decides (place, size, density, the registry) and leaves alone what a bake wrote (the textures, the atlas and where each volume sits in it), which is why a rebuild after a bake changes nothing.
- **Two light volumes must not share an object name**: the package saves a volume's textures under its object's name alone, and the second overwrites the first.
- **Only a shader that reads light volumes shows one.** The world's own surfaces are Unity's Standard and static, lit by lightmaps. `Volumed` (in `WorldBuild.Volumes.cs`) makes a material on the package's sample shader for things that move.
- **A still shows light volumes only because `WorldReview.Render` calls the manager's `UpdateVolumes()` first, and reflections only because it calls `ReflectionProbe.UpdateCachedState()`.** In the editor both happen from the update loop; without the second, chrome renders black. `WorldLight.Reflections` reports what each probe holds and which probe each chrome ball takes.
- **`Runtime/Core/` and `Tests/` compile with plain dotnet in CI**: no `UnityEngine` there, classic NUnit asserts only.
- **Two surfaces never share a depth** (`WorldSurfaces`, run by `Validate`, and `WorldFlicker`, run by `scripts/world.sh check`, which looks at what is drawn). A thing that lies on another is given a lift (`WorldKit.Lift*`, on stone and pane materials; words always have the most), never a millimetre's gap; a lift only ever goes on the nearer face, never to win against a real gap. Floors meet edge to edge or a centimetre apart in height, never stacked in one plane. A shadow is a card behind a sign facing the front only, or a disc on the floor (`FloorShadow`), never a second solid beside the thing. `scripts/unity-batch.sh Wirenook.World.Editor.WorldSurfaces.Report` lists any pair; `WorldSurfaces.Explain "<path>"` says which faces.
- **Jumping is the world's to give** (`Runtime/Walking.cs` on the scene descriptor's object): VRChat gives a player no jump until a world does.
- **Do not add to `Batch.Noise` casually**: anything there stops failing runs.
- Never weaken the `Packages/.gitignore` allowlist.

## Style

Two looks, one palette (`Spec/wirenook-palette.toml`, and nothing outside it).

- **Words only where they are needed**, which is almost nowhere: the test rooms' signs, the lamp board's tags, package names, avatar names, the world's name and the two addresses (`WorldChecks.Words` holds the list, and `Validate` fails anything else). A thing that needs a label is made again so that it does not.
- **wirenook.net**, for the plaza, the stalls, the lab, the rooms and the few signs: flat colours; the rabbit; target rings, grids, checkers, dot matrices; squares, circles and triangles; a hard violet shadow down and to the right of anything that is a sign or a plinth (`WorldKit.Sign`). Orange belongs.
- **The `meta` avatars' look**, asked for by the owner on 2026-11-27 so the world sits with the avatars shown in it, for the dungeon, the props and the edge of the map: low-poly forms with flat faces, pixel detail in the textures (32 pixels to the metre, point filtered, with mips), fantasy furniture where a dungeon wants it (stone, torches, banners, barrels, chests, crystals, mushrooms, pines, mountains). Stone is the palette's greys and lilacs; wood, brass and leaf are in it too.

No flowers (leaves, mushrooms and a beanstalk are fine). No goth: no skulls, bones or blood. Nothing that reads as a real weapon.

## House Rules

- Every asset gets a `CREDITS.md` line at intake — source, author, license, URL. CC0 first. Today the only third-party assets are the CC0 recordings in `Sounds/recorded/`, made from their sources by `scripts/make-recorded-sounds.py`; everything else is generated.
- Nothing proprietary and nothing licence-incompatible enters this repository.
- Unity editor stays on 2022.3.22f1, the version VRChat supports.
- Version lives in `package.json`.
- `main` is the only long-lived branch. Commit to it; work that runs beside other work (a cloud session, a parallel task) goes on a short-lived branch of its own and comes back by pull request, and GitHub deletes the branch once it is merged.
- The linking exception in `LICENSE_ADDENDUM` is load-bearing legal text. Don't reword it casually.
- **Uploading goes through an editor that is signed in**, which this project never is: `scripts/world.sh upload` builds here and hands the bundle to the avatar project's editor (`Assets/DevTools/WorldUpload` in cass-avatar, over its bridge). The world's id is `id` in `Spec/world.json`; the generator writes it into the scene. Every batch run names its build target (`WIRENOOK_TARGET`, PC by default), because Unity remembers the last one.
- Uploading asks whoever uploads to confirm they hold the rights to the content, once per world id and editor session. That confirmation is the owner's. They gave it in writing for this world on 2026-11-27, to be recorded on their behalf (`VRCCopyrightAgreement.Agree`, see the header of `scripts/world.sh`); without their word for it, do not record it.
- **Publishing (Community Labs) is the owner's call each time**; `scripts/world.sh publish` exists and is not part of any other step.

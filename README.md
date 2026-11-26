# Wirenook World

The wirenook.net VRChat world: a small test and social world for
wirenook.net's packages, generated from code and built, played and checked
from the command line with nobody in the editor.

Unity 2022.3.22f1, VRChat Worlds SDK 3.10.6 (which carries UdonSharp and
ClientSim). The world is the package `net.wirenook.world`; its interactive
parts are built on
[`net.wirenook.skill-checks`](https://github.com/CassidyPrather/skill-checks),
referenced in place from `../skill-checks`.

Not uploaded. For an upload: name `wirenook.net`, tags `author_tag_ai` and
`author_tag_agplv3`, capacity 16 (8 recommended), and the description in
`Packages/net.wirenook.world/Spec/world.json`, which names this repository.

## What is in it

A plaza at night under the rabbit's moon, and round it:

| Where | What |
| --- | --- |
| The plaza | Poly Bunyn on a target; a ring of **avatar pedestals** for the cass avatars; a welcome board with the source address |
| West: the package street | A **stall per package** (eleven) with its name, a sentence and its `github.com/CassidyPrather/...` address, the avatar that shows it off beside it, and the **VCC listing** board at the end |
| East: the contact lab | Eleven stations that **emit** VRChat's standard traits (a campfire, ice, a tap, a fan, ammunition, snacks, a drink, a brush, paint, a mallet, a spike); a **board with a lamp per tag** that lights for whatever touches its plate; a dummy and **targets** that fall to `Projectile` and `Damage*` and get up again, one riding a rail; the **loadout kiosk** |
| North of the lab | The **shape course**: a pyramid, a cube and a ball taken in order by walking into them; then the gate opens. Built by the world side of [`net.wirenook.shape-collector`](https://github.com/CassidyPrather/shape-collector) (`ShapeCourse.Build`), the same package that lays the course out from an avatar; the world only says where it stands and what it looks like |
| North-east | **Cassidy's grill**. Fire lights the coals; the patty cooks for as long as they burn; there is a window in which it is done |
| By the dungeon door | A rack of **tools** to carry: torch, ice lolly, watering can, paper fan, wrench |
| North: the dungeon | Boarded up. Six puzzles in two rooms and a vault. [docs/DUNGEON.md](docs/DUNGEON.md) is the solution |
| South-west: the light rooms | A **photo studio** (baked light and probes), a **darkroom**, a **colour room** (three strong realtime lights), a **hall of mirrors** (a mirror each visitor switches for themselves) |
| South-east: the gallery | Eight **panes that differ only in render queue, blend and ZWrite**, a water plane and a particle fountain, free-standing so avatar effects can be held in front of and behind each |

Everything is primitives and a twenty-sided ball in flat palette colours.
The textures (checkers, grid, dots, contour lines, target rings, the
rabbit, the sky) and the five sounds are written by arithmetic in
`Editor/WorldArt.cs`. No third-party assets.

The avatars and the packages are data, not code:
`Spec/pedestals.json` (slug, label, description, id; an avatar without an
id gets a "coming soon" plinth) and `Spec/stalls.json`.

## Commands

```bash
scripts/world.sh setup      # install the SDK packages vpm-manifest.json locks (vrc-get); once per clone
scripts/world.sh compile    # every C# assembly and every UdonSharp program compiles
scripts/world.sh rebuild    # generate the art, the program assets and the scene
scripts/world.sh check      # rebuild, and fail if that changed any file
scripts/world.sh validate   # what the SDK would refuse to build
scripts/world.sh test       # dotnet tests, then the world played in ClientSim
scripts/world.sh build      # the SDK's own .vrcw export, nobody signed in
scripts/world.sh review     # stills of the world into dist/world-review/, and contact sheets of them
scripts/world.sh bake       # the light rooms' lightmap, the light probes, the reflection probes
scripts/world.sh all        # compile, check, validate, test, build
```

Underneath:

```bash
scripts/unity-batch.sh <Namespace.Type.Method> [args...]   # run a static editor method in batch mode
scripts/test-playmode.sh [filter]                          # Unity Test Framework, batch mode
scripts/test.sh                                            # Runtime/Core + Tests with plain dotnet, no Unity
scripts/check-meta.sh && scripts/check-manifests.py && scripts/format.sh --check
scripts/unity-batch.sh Wirenook.World.Editor.Reflect.Describe VRC.Dynamics.ContactReceiver
```

Unity must not have this project open while any of these run; one Unity
per project. This project imports `../skill-checks` and
`../shape-collector` in place (`Packages/manifest.json`): do not run its
Unity while another editor is writing in those packages.

## How it is built

`WorldBuild.Rebuild` sets the project up as the SDK and ClientSim want it,
makes sure every UdonSharp behaviour (the world's three and the skill
checks' eleven) has its program asset, compiles UdonSharp and waits,
writes the art, then brings the scene to what the code says through
`WorldKit`: every object found by its name under its parent or made, every
component found or added, and at the end whatever the run did not ask for
removed. Run twice it writes the same bytes; `scripts/world.sh check`
holds it to that.

The areas are one file each: `WorldBuild.Hub.cs` (plaza and stalls),
`.Lab.cs` (contact lab, kiosk, tools), `.Rooms.cs` (grill, light rooms,
gallery), `.Dungeon.cs`, and `WorldReview.cs` (the cameras the stills are
taken from).

A puzzle is a description handed to the kit:

```csharp
var thawing = Keyed(new CheckSpec { AdvanceRate = 1f / 6f, CancelRate = 0.5f, IdleRate = -0.04f, Latch = true })
    .Need(TagGroup.AnyOf(SkillTags.Fire, SkillTags.Hot));
thawing.CancelTags = Tags(SkillTags.Cold, SkillTags.Freezer);
SkillCheck thaw = kit.Check(kit.Node(stand, "Check", new Vector3(0f, 1.25f, 0f)), thawing, 0.55f);
Bar(kit, stand, "Bar", thaw, new Vector3(0f, 0.75f, -0.52f), 0.8f);
```

## Testing

- **`scripts/test.sh`**: `Runtime/Core/` and `Tests/` with plain dotnet.
- **`scripts/test-playmode.sh`**: Unity in batch mode; the generated scene
  played in ClientSim. The tests carry the world's own tools into its
  checks and make loose contact senders: a check filling under fire and
  what is synced reproducing it, cold beating fire, the planks, the master
  key, both braziers at once, three in the ring, two tags from two sources,
  proximity, the crucible's band, the inner door and the reset lever, the
  grill, the targets, the lamp board, the campfire, the shape course, the
  kiosk's limits. Seventeen in all, and the skill checks' 291 Core tests
  again under Unity's own NUnit.
- **`scripts/world.sh validate`, `build`**: the scene against the SDK's
  blocking checks, and the SDK's exporter producing the `.vrcw`.
- **`scripts/world.sh review`**: 24 stills for looking at.

What no test reaches: an avatar's own contacts (ClientSim's player has
none), a second real player, late joiners, the mirror, the pedestals'
pictures and switching, and how any of it looks in a headset.

## Uploading

Not automated, on purpose. Open the project in Unity, open
`VRChat SDK > Show Control Panel`, sign in, and build from there with the
name, description and tags from `Spec/world.json`. The panel validates,
assigns the world its id on first upload and asks you to confirm you hold
the rights to the content; that confirmation is yours. Commit the scene
afterwards: the id and the network ids the SDK assigned are in it, and
`Rebuild` keeps them.

## Limits and unknowns

- Nothing here has been seen in the VRChat client.
- **Light volumes are not in.** VRC Light Volumes 3.0.1 (REDSIM, MIT)
  installs with `vrc-get install red.sim.lightvolumes` and compiles here;
  it was tried and taken out again, because placing volumes and baking
  them with nobody in the editor is work of its own
  ([docs/PIPELINE.md](docs/PIPELINE.md)). The light rooms use Unity's baked
  lightmaps, light probes and reflection probes (`scripts/world.sh bake`).
- The moonlight is a realtime light with shadows. Whether it stays out of
  the rooms in the client depends on the shadow distance there.
- The avatar pedestals carry ids and nothing else has been checked about
  them: they show and switch avatars only in the client.
- Android and iOS builds are untried.
- The pieces of the SDK this leans on that are not public API are listed in
  [docs/PIPELINE.md](docs/PIPELINE.md).

## Development

[SKILL.md](SKILL.md) has the map and the rules;
[docs/PIPELINE.md](docs/PIPELINE.md) has what was found on the way;
[docs/DUNGEON.md](docs/DUNGEON.md) is the dungeon's solution.

The VRChat SDK is not in this repository. `Packages/.gitignore` allows
only our own packages and VRChat's bootstrapper; `scripts/world.sh setup`
fetches the rest.

## Legal

Code is AGPL-3.0-or-later ([LICENSE](LICENSE)) with an exception that
permits linking with the VRChat SDK and Unity
([LICENSE_ADDENDUM](LICENSE_ADDENDUM)). The VRChat SDK and Unity are
proprietary and are not part of this repository.

## Credits

[CREDITS.md](CREDITS.md).

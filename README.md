# Wirenook World

The wirenook.net VRChat world: a small test and social world for
wirenook.net's packages, generated from code and built, played and checked
from the command line with nobody in the editor.

Unity 2022.3.22f1, VRChat Worlds SDK 3.10.6 (which carries UdonSharp and
ClientSim) and [VRC Light Volumes](https://github.com/REDSIM/VRCLightVolumes)
3.0.1. The world is the package `net.wirenook.world`; its interactive
parts are built on the skill checks of
[`net.wirenook.contacts`](https://github.com/CassidyPrather/contacts),
referenced in place from `../contacts`.

On VRChat as `wrld_fb7e84be-3276-443d-bcb1-104d031144d5`, for PC,
Android and iOS, since 2026-11-27: name `wirenook.net`, tags `author_tag_ai` and
`author_tag_agplv3`, capacity 32 (16 recommended), and the description in
`Packages/net.wirenook.world/Spec/world.json`, which names this repository.
See [Uploading](#uploading).

## What is in it

A plaza at night under the rabbit's moon, in a ring of low-poly mountains
and pines, and round it:

| Where | What |
| --- | --- |
| The plaza | The **Stanford bunny** on the orange plinth, a plaque saying whose it is (it takes a crown, if somebody brings it the one in the dungeon); six logs to sit on round it; a welcome board with the source address; a **cart with the ice lolly** on its south-west side |
| North-west: the campfire | Six logs round a fire, **two seats on each**. The fire carries `Fire` and `Hot`, so an avatar's marshmallow toasts on it, and **the torch** in its stand lights in it. It crackles |
| West: the package street | A **stall per repository** (nine: the avatar, the seven packages, this world) with its name and the avatar that shows it off before it, running on to the avatar hall's gateway, where a board has the address of the **VCC listing** to add to the Creator Companion or ALCOM: `https://wirenook.net/vpm/listing.json` |
| South of the street: the garden | Beds of flowers, hedges, a **well with the watering can** by it, and a gazebo with **the paper fan** on its tea table |
| Far west: the avatar hall | Every public avatar on a pedestal, in **bays by family**, each bay with **menu boards** for what its avatars do (drawn from their menus as built); the **feature table** at the door (every avatar against every feature); a **mirror** across the far end of the nave, off until you switch it on for yourself; the presence diagram and a slow, colourful fountain in the tragedian's bay, whose north door has a path to the yard. See [The avatar hall](#the-avatar-hall) |
| North of the hall: the long walk | A straight lane with a stripe every five metres, for Dash, and past its end a pillar with a ledge five metres up, for Flight |
| East: the contact lab | Eleven stations that **emit** VRChat's standard traits (a campfire, ice, a tap, a fan, ammunition, snacks, a drink, a brush, paint, a mallet, a spike); a **board with a lamp per tag** that lights for whatever touches its plate; a dummy and **targets** that fall to `Projectile` and `Damage*` and get up again, one riding a rail; the **loadout kiosk** |
| North of the lab | The **shape course**: a pyramid, a cube and a ball taken in order by walking into them; then the gate opens. Built by `ShapeCourse.Build` in [`net.wirenook.contacts`](https://github.com/CassidyPrather/contacts), out of skill checks; the world only says where it stands and what it looks like. (An avatar lays the same game out anywhere with the shape collector of `net.wirenook.party-tricks`) |
| Against the dungeon's front, east of its door | The **workshop**, a lean-to: the **wrench** on its workbench, the **mallet** on its anvil |
| Far out in the south-east | **Cassidy's grill**, in a clearing in the trees: a kettle grill, a picnic table, a cool box. Smoke over the trees is the only clue; stepping stones run out to it from the gallery's corner. Fire lights the coals; the patty cooks for as long as they burn, raw, done, then a cinder; there is a window in which it is done |
| West of the dungeon: the yard | A walled floor **made to set a game out in**, for the tragedians. See [The yard](#the-yard) |
| North: the dungeon | Boarded up, behind an arch and battlements. Six puzzles in two rooms and a vault; two wings nobody has to enter, a garden and a hall of lanterns, with three more; a cracked wall with a store behind it; and a hoard behind a door that looks like wall. **Solved with the world's tools**, which live where they belong (the torch by the campfire, the can by the well, the fan in the gazebo, the lolly in its cart, the wrench and mallet in the workshop) and go home by themselves when left lying for two minutes. The dungeon hears fire, cold, water, wind and blows from the world's senders only, so an avatar's contact tester does not solve it, and the lab's kiosk tag is put down on leaving the lab. [docs/DUNGEON.md](docs/DUNGEON.md) is the solution |
| South-west: the light rooms | A **volume room** (baked light kept in a VRC Light Volume) and a **photo studio** with the same lamps and no volume (baked light and light probes), to walk between; a **darkroom** (one baked red lamp, in a light volume); a **colour room** (three strong realtime lights); a **hall of mirrors** (a mirror each visitor switches for themselves). See [The light rooms](#the-light-rooms) |
| South-east: the gallery | Eight **panes that differ only in render queue, blend and ZWrite**, a water plane and a particle fountain, free-standing so avatar effects can be held in front of and behind each |

**Hardly anything is labelled.** The first evening anyone walked round it,
it was found labelled all over, and labelled again: a sign for every
place, a sentence under every name, a hint on every puzzle. Now the
only words are those the test rooms need to be tests (the light rooms'
and the gallery's signs, the lamp board's tags), a package's name on
its stall, an avatar's name on its plinth, and the world's name and the
two addresses. None in the dungeon. A puzzle or a gadget says what it wants by what it looks
like and does. `WorldChecks.Validate` fails a scene with words anywhere
else (`WorldChecks.Words`). Pictures are not labels: the avatar hall's
feature table and menu boards, and the bunny's plaque, have words in them
because they explain what nothing else can.

**No two surfaces fight for the same depth.** The first evening also
found them flickering through each other from across the plaza:
overlapping floors laid in one plane, signs' faces a millimetre off their
edges, shadows the size of what cast them. `WorldSurfaces` reads every
triangle in the scene and finds pairs of faces of different things that
face the same way, overlap, and lie within two centimetres of each
other, passing over the ones nobody can see (inside something solid) or
that cannot flicker (the two sides of a switch, two glows that write no
depth, a pair told apart by a lift). The world as it was uploaded on 27
November had 324 such pairs; now it has none, and `Validate` fails a
scene with one. What lies on a surface (a carpet, a sign's face, a
picture, a glow, words, a shadow on the floor) is drawn with a **lift**:
its shader pulls it towards the eye by steps of the depth buffer
(`WorldKit`'s `Lift*` constants, the `_Lift` property of the stone and
pane shaders).

That was not enough: the next client still flickered at the lab's range
and round the avatars, because a check of geometry is not a look at what
is drawn. **`WorldFlicker` looks.** Every review view, and fifteen more at
the places a client showed trouble (`World/Flicker`), is drawn into an id
picture, each draw in a colour of its own with its material's own cull,
depth write and lift, three times with near planes a percent apart, at
0.01 m and at 0.05 m. Moving the near plane moves nothing on the screen,
only how depth rounds, so a pixel that changes hands is two faces the
depth buffer cannot tell apart. It found the lab's grid over a paved
floor under all of it, told apart by one step of lift (18,000 pixels
trading places in one view of the range), and the plaza under every path
that runs onto it. Floors now never share a plane: they meet edge to
edge (the lab's rim is a frame round its grid), or one is a centimetre
under the other (the plaza's paving is three centimetres high, the
paths and places on it four), the higher also lifted more. Faces of one
material that lays its texture by where it is (two walls of one brick
meeting at a corner) may trade pixels, which shows nothing; the report
lists those apart and does not fail on them. `scripts/world.sh check`
runs it and fails on any other pair; `WorldFlicker.Probe "<view>" x y`
says which draw wins one pixel at each near plane.

The world's reference camera (`World/Reference Camera`) sets the near
plane VRChat draws with to 0.05 m, the most it allows, which gives the
depth buffer five times the precision of 0.01 m at every distance, and
the far plane to 600 m, past the hills on the horizon.

Every sign is one closed ink slab, its edge on every side and its whole
back, with its face laid on the front and its violet shadow a card just
behind that faces the front only: from behind or the side there is the
slab and nothing else (the shadow was a second solid box, and from
behind it was a violet slab with a strip of ink round two edges, which
read as lines from a distance). A pedestal is one closed shape, base and
top, with its shadow a disc on the floor. A stall's back runs its whole
width and its sides stop at the back's front face. Words on a sign are
measured with the font's own advances and made no bigger than fits 92%
of the face from where they stand, broken onto two or three lines when
that lets them be bigger, and the build fails if any leave their face
(`WorldChecks.Overflowing`).

Two looks meet in it. The signs, the stalls, the lab's grid and what is
inside the test rooms are the site's: primitives and a twenty-sided ball
in flat palette colours. The dungeon, the yard, the edge of the map and
the outside of nearly everything else are the `meta` avatars': low-poly
forms with pixel detail. The light rooms are stone huts from outside and
exactly what they were inside; the gallery's backdrop stands between two
pillars and is itself untouched; the lab's grid has a paved rim, pillars
for a gate and lanterns at its corners; every signpost stands on a stone
foot. Those are the props of `Editor/WorldProps.cs`
(torches, pillars, an arch, barrels, crates, a chest, crystals,
mushrooms, pines, rocks, mountains, some thirty in all), each one mesh
made by arithmetic with its colours on its corners, all drawn by one
material whose shader lays a pixel grain over them
(`Shaders/WirenookProp.shader`); and brick walls, flagged floors and the
plaza's paving in pixel textures laid by where a surface is in the world
(`Shaders/WirenookStone.shader`), so a brick is the same size on every
wall.

Light that no lamp casts is painted on: a dithered round glow added to
the wall behind each torch, the floor round each crystal, the ground
under each lantern post and round the campfire (`WorldKit.Halo`). It
costs a quad each and no realtime light, which matters on a headset.
The same glow, small, is the sparks off the campfire and the fireflies
over the grass (`WorldKit.Motes`, four particle systems, 124 particles at
most between them).

The sky is a shader (`Shaders/WirenookNightSky.shader`) that works each
pixel out from the direction it looks in, with no picture wrapped round
the world, so it has no seam and does not pinch overhead: a gradient up
from the horizon, stars from a hash of a 3D lattice of cells (which has
no poles and no edge), and the rabbit's moon in the north. Past the
mountains a ring of low hills closes the horizon, the ground runs on a
metre lower out under them, and ten clouds drift round about a turn in
three hours, turned by their shader (`Shaders/WirenookDistant.shader`),
all three one mesh each in `Editor/WorldBuild.Sky.cs`. The clouds are
KayKit's (CC0), read from their OBJ files in `Meshes~`.

Some props are not made by arithmetic but taken from CC0 packs (KayKit,
Kenney, Quaternius, by way of a local mirror): the torch, the lolly, the
wrench, the mallet, the workbench, the anvil, the well, the cart, the
gazebo, hedges, pots, flowers, a log stack, a stump, a bucket, a tent and
the patties. `scripts/import-props.py` writes each into `Meshes~` as
faces only, every face recoloured to the nearest palette colour, so they
are drawn by the same one prop material and cost no texture. The
Stanford bunny (`scripts/make-bunny.py`, decimated in Blender to 1,500
triangles) is the one asset not under CC0: the Stanford 3D Scanning
Repository's terms, free and non-commercial, with credit, which its
plaque gives.

The textures (checkers, grid, dots, bricks, flagstones, planks, paving,
a carpet, target rings, the rabbit, the moon) are written by arithmetic
in `Editor/WorldArt.cs`. Every sound is a recording, all CC0
(`Sounds/recorded/`, [CREDITS.md](CREDITS.md)), the five every check
makes included; see [What it sounds like](#what-it-sounds-like). The one
third-party package the world uses, VRC Light Volumes, is installed by
`scripts/world.sh setup` like the SDK.

The avatars and the packages are data, not code:
`Spec/pedestals.json` (slug, label, description, id; an avatar without an
id gets a "coming soon" plinth; `place` is `hall:<bay>`, the bay it
stands before, in the file's order) and `Spec/stalls.json`. Sixteen
avatars have pedestals, all of them public. A pedestal cannot hand a
visitor a private avatar, so `cass-quickhack` (which carries a bought
prop and uploads private) has none, and neither do the deprecated
variants nor `meta`, a base that is never uploaded. The listing address
on the board is `listing` in `Spec/world.json`.

## The avatar hall

West of the package street, through a gateway between two pillars: a
walled, roofless hall of the dungeon's stone, 44 m by 28 m
(`Editor/WorldBuild.Hall.cs`).

- **The feature table** stands at the door: every public avatar (its
  picture, its name, the platforms it is for) against every feature, a
  dot where it has it on every platform it is for and a ring where on PC
  alone. Features nearly every avatar has (the away animation, the
  invisible switch, the colour slider) are left out, as they are from the
  thumbnails, and the contact tester and shield share a column.
- **The nave** runs west from it to a mirror across the far end, off
  until you switch it on for yourself: walk towards it to watch a gait.
- **The bays**, either side: the tragedian's (the presence diagram, a
  slow, colourful fountain to switch "Block obnoxious effects" on beside,
  and a door north to a path to the yard), the audience's (a bleacher),
  the bot's, the probe's, cass's, the adventurer's (a shelf out of reach,
  a bench for the stations), the lights' (roofed, so nothing lights it but
  what you carry), the contact toys' (two targets) and the gaits'. Each
  family's avatars stand on pedestals at the nave's edge before their bay,
  and its back wall has a **menu board** for each submenu worth one
  (`Spec/tutorials.json`): the path through the radial menu, what is in
  it with its own icons and words, and a line of what the menu does not
  say.

Nothing on the boards or the table is written by hand. In cass-avatar,
`Wirenook.Cass.Editor.CassFeatures.Write` builds every public variant as
an upload would and writes what it carries (`docs/features.json`) and how
its menu is laid out (`docs/menus.json`). `scripts/world.sh features`
copies those, the thumbnails' cut-outs, the icons, the presence diagram
and the font in, and `scripts/hall-pictures.py` draws
`Textures/feature-table.png` and `Textures/menu-boards.png` from them,
measuring every string against its box. It writes the hash of what it
drew from to `Spec/hall-pictures.txt`; `WorldChecks.Validate` fails a
world whose pictures are older than their data, and the world builds
without cass-avatar beside it. A menu entry renamed in an avatar breaks
`scripts/hall-pictures.py` until `Spec/tutorials.json` names it anew.

### The light rooms

Two of the five rooms are a pair. The **volume room** and the **photo
studio** hold the same things under the same two baked lamps (a warm key
and a cyan fill): a backdrop and a colour chart, two balls in Unity's
Standard shader, and a beam and a post in a shader that reads light
volumes. Nothing of those four is static. The one difference is that the
volume room's air is measured by a
[VRC Light Volume](https://github.com/REDSIM/VRCLightVolumes): a grid of
baked samples, four to the metre, that a shader which knows about light
volumes reads at every pixel.

- In the studio the beam is one colour from end to end: light probes
  give a thing one answer for the whole of it.
- In the volume room the beam is bright and warm at the key lamp's end
  and dim at the other.
- The balls look the same in both rooms: the Standard shader reads light
  probes wherever it is.
- An avatar is the real subject. Whether it changes between the rooms
  says whether its shader reads light volumes (current lilToon and
  Poiyomi do).
- The ball on the stand by the volume room's door is a pickup in the
  light-volume shader: lit by the volume in the room, by light probes
  once it is carried out.

The darkroom has a volume as well. Outdoors there is none: everything out
there is lit in real time, and a volume would hold only the sky's ambient
colour, which the light probes already give. Where volumes end, things
fade to light probes over a quarter of a metre.

## The yard

The `meta-tragedian` and `meta-tragedian-crypt` avatars set things down
in the world by pointing at it: zones, a pause, a barricade, a pendulum, a
chest and its key, a rift. The yard is 19 m by 20 m of flagged floor west
of the dungeon and north of the campfire, reached by a paved path from
the dungeon's front and by another from the tragedian's bay in the avatar
hall, and everything in it is
cut to those pieces (their sizes are read from `CryptPieces.cs` in
cass-avatar and written at the top of `Editor/WorldBuild.Yard.cs`).
Everything has a collider, since a piece lands where the pointing hits.

| Where in the yard | What is there | For |
| --- | --- | --- |
| East side: the lane, 4.7 m wide between walls 2.6 m high | Across its mouth a wall with a gap of 2.2 m | The **barricade**, 2.1 m wide and 1.6 m tall: it bars the lane |
| Half way up the lane | Two posts and a beam whose underside is 3.36 m up; under it a walkway 2 m wide between two blocks half a metre high; an orange mark on the floor under the middle of the beam | The **pendulum**: set on the mark, it hangs from 3.2 m with its housing against the beam, and its blade (2.6 m down, 1.6 m to either side) sweeps the walkway and passes over the blocks. Turn it so that it swings east and west |
| The lane's end | A plinth 1.4 m by 1 m, 0.6 m high | The **chest** |
| West of the lane, behind a screen 1.9 m high | A ledge 0.8 m high and a barrel | The **key**: five metres from the chest through two walls, seen from neither the lane nor the floor |
| North-west: the bay | Dark brick on three sides and a roof at 3.4 m, 5.1 m by 5.6 m inside, open to the south; a mark in the middle | The **rift** (1.7 m tall, its middle 1.45 m up): two and a half metres clear on every side to walk round it |
| South: the open floor | A dais with steps on two sides, two pillars on it, a pillar stump, a low wall, crates, a barrel, rubble | The **zones** and the **pause**, whose dashes are drawn where things cross the edge of a sphere: on bare paving that is one ring |
| South-west | A round table and six stools, each a seat | Players, **dice** and **notices** |

Three ways in: the south-east corner, where the path from the dungeon's
front arrives, a gap in the south wall towards the campfire, and a gate
in the west wall where the path from the avatar hall comes in. No sign. Eight lantern posts with
their pools of light; torches with their glow, and a banner each, on the
two tall walls that face the open floor (the lane's west wall and the
outside of the bay's east wall), and on the lane's mouth and the
pendulum's posts; barrels, crates, a shelf, a crystal and mushrooms along
the edges. The open floor is left open and nothing is lit inside the bay. A ClientSim test holds the yard to
the sizes above by casting rays (`TheYardFitsThePiecesItIsFor`); no
avatar has set anything down in it.

## What it sounds like

Quiet: every bed and every fire is set well under a speaking voice.
"Level" is the loop's own (its RMS, in dB below full scale), "at" is what
is left after the source's volume, heard from inside its near distance.

| Where | What | Kind | Level | Volume | At | Full within | Gone by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Everywhere out of doors | Crickets, 10.0 s loop | A bed: from no direction, centred on the plaza | -27.9 dB | 0.25 | -40 dB | 30 m | 70 m |
| The west: stalls, campfire, yard | The same crickets 7% slower, 10.3 s | A bed, centred between the campfire and the stalls | -28.9 dB | 0.2 | -43 dB | 22 m | 60 m |
| The east: lab, grill, gallery | The same 7% faster, 9.0 s | A bed, centred on the lab | -29.9 dB | 0.16 | -46 dB | 22 m | 60 m |
| Inside the dungeon | Low wind and water drips, 92 s loop | A bed, centred on the dungeon | -27.5 dB | 0.35 | -37 dB | 9 m | 25 m |
| The campfire | A wood fire, 28 s loop | A point: it comes from the fire | -24.2 dB | 0.5 | -30 dB | 1.5 m | 13 m |
| Each torch (sixteen in the dungeon, five of the eight in the yard) | A stretch of the same fire with the low end off, 6 to 7 s, three takes in turn | A point | -34 dB | 0.6 | -39 dB | 0.6 m | 6 m |
| A dungeon door rising | Stone on stone, 1.6 s, once | A point; the checks' own voice | | 0.5 | | 1 m | 9 m |
| Every check | A machine's murmur raised a fifth while it advances (1.5 s loop) and lowered while it goes back (4 s); a two-note chime when it completes, a short blip when it is undone, a knock on wood for the lab's targets | A point; the check's own voice | -24 dB | 0.5 | -30 dB | 1 m | 9 m |
| The garden's well, the hall's fountain | Drips, four drops in a 3.2 s loop | A point | -36 dB | 0.45 | -43 dB | 1 m | 4 to 7 m |
| The grill | A torch's fire, and a sizzle while the coals burn | Points | -33, -23 dB | 0.35, 0.4 | | 1 m | 8 m |
| The avatar hall | The low crickets, very quiet | A bed | -29 dB | 0.08 | -51 dB | 12 m | 24 m |

Volume falls in a straight line between the two distances. Ten seconds
of crickets is short enough to notice, so there are three beds of them,
of three lengths and pitches and centred in three places: the mixture at
any one spot takes about eight minutes to come round again. The beds
overlap at the dungeon's door, where one gives way to the other over a
few steps. Each loop has its end faded into its own start and was
measured afterwards (`scripts/make-recorded-sounds.py` prints the table):
the step across every seam is smaller than an ordinary loud step within
the sound (0.04 to 0.21 of one; 0.69 for the slowed crickets), and the
50 ms either side of it are within 5 dB of the loop's level. Each source carries a VRC Spatial Audio Source with no gain
and the audio source's own curve, without which VRChat adds ten decibels
and forty metres (`WorldKit.Ambience`).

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
scripts/world.sh bake       # the light rooms' lightmap, light probes, reflection probes and light volumes
scripts/world.sh all        # compile, check, validate, test, build
scripts/world.sh upload [pc|android|ios|all]   # build for the platform and send it to VRChat
scripts/world.sh live       # what VRChat holds for the world
scripts/world.sh publish    # put it in Community Labs; the owner's call
scripts/unity-batch.sh Wirenook.World.Editor.WorldChecks.Census   # what the world asks to be drawn, counted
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
per project. This project imports `../contacts` in place
(`Packages/manifest.json`): do not run its Unity while another editor is
writing in that package.

## How it is built

`WorldBuild.Rebuild` sets the project up as the SDK and ClientSim want it,
makes sure every UdonSharp behaviour (the world's four and the skill
checks' eleven) has its program asset, compiles UdonSharp and waits,
writes the art, then brings the scene to what the code says through
`WorldKit`: every object found by its name under its parent or made, every
component found or added, and at the end whatever the run did not ask for
removed. Run twice it writes the same bytes; `scripts/world.sh check`
holds it to that.

The areas are one file each: `WorldBuild.Hub.cs` (plaza and stalls),
`.Lab.cs` (contact lab and kiosk), `.Rooms.cs` (grill, light rooms,
gallery), `.Volumes.cs` (the light volumes and their manager),
`.Dungeon.cs`, `.Wilds.cs` (the mountains and trees round the edge, the
lantern posts, the campfire and the benches), `.Tools.cs` (the dungeon's
tools and their homes: the garden, the ice cart, the workshop), `.Hall.cs`
(the avatar hall, the long walk, the stage path), `.Yard.cs`, `.Sky.cs`, and
`WorldReview.cs` (the cameras the stills are taken from).
`WorldProps.cs` holds the props.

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
  kiosk's limits; and from 27 November the lanterns' order and the dust
  on their hint, the beanstalk and the hoard, the bunny's crown, a seat
  by the fire, the two mirrors' switches and which way they face, and
  that the beds and fires are playing, looped and quiet, and that the
  yard fits the pieces it is for, and the cracked wall; and from 28
  November that whoever arrives can jump, that a torch starts unlit, is
  lit by the campfire and put out by water, that every receiver in the
  dungeon that carries a trait takes world contacts only, that leaving
  the lab puts the kiosk's tag down, and that a tool left lying goes home.
  Thirty in all, and the
  skill checks' 291 Core tests
  again under Unity's own NUnit.
- **`scripts/world.sh validate`, `build`**: the scene against the SDK's
  blocking checks, and the SDK's exporter producing the `.vrcw`.
- **`scripts/world.sh review`**: 49 stills for looking at, and `WorldChecks.Census` for counting.

What no test reaches: an avatar's own contacts (ClientSim's player has
none, so that the dungeon refuses an avatar's tester is tested by how its
receivers are set, not by a tester), a second real player, late joiners,
the mirror, the pedestals' pictures and switching, whether a tool sent home
lands there for everyone, and how any of it looks in a headset.

## Uploading

```bash
scripts/world.sh review         # the picture an upload sends is one of these stills
scripts/world.sh upload all     # PC, then Android, then iOS
scripts/world.sh live
```

Nobody is ever signed in to VRChat in this project, which only runs in
batch mode. So an upload is two halves:

1. **Here**, `WorldChecks.BuildForUpload` builds the bundle as
   `scripts/world.sh build` does, for the platform named in
   `WIRENOOK_TARGET`, and leaves it in `dist/upload/<platform>/` with an
   `upload.json`: the world's id, name, description, tags and capacities
   from `Spec/world.json`, the bundle's signature, and the still to send
   as its picture (`thumbnail` in the same file). `network-ids.txt`
   beside it lists the ids the exporter gave the synced objects; the PC
   and Android lists must be the same, or people on the two could not
   share an instance.
2. **In an editor that is signed in**, `WorldUpload.Send` reads that file
   and makes the calls the SDK's own builder makes after a build
   (`VRCApi.CreateNewWorld` the first time, `VRCApi.UpdateWorldBundle`
   after). That editor is the avatar project's, cass-avatar, where this
   repository is mounted as `modules/wirenook-world`; the code is
   `Assets/DevTools/WorldUpload` there and is reached over its bridge.
   A bundle for a platform the editor is not on goes through the same two
   requests with the bundle's platform named, since the SDK's method
   labels everything with the editor's.

The world's id was made up here (`wrld_` and a GUID, which is what the
SDK does) and lives in `Spec/world.json`; the generator writes it into
the scene.

VRChat asks whoever uploads to confirm they hold the rights to the
content, once per world id and editor session. `Send` refuses an id with
no agreement recorded in the session. The owner gave theirs in writing
for this world on 2026-11-27 and it was recorded on their behalf; the
command is in the header of `scripts/world.sh`.

A world is private until it is published to Community Labs
(`scripts/world.sh publish`), which VRChat allows an account about once a
week and which is not part of an upload. This one was published on
2026-11-27, at its owner's word; uploads since have kept it public.

**The Android and iOS bundles are not the PC one with other textures.** In
them the moon casts no shadows (`WorldChecks.Build` switches them off in the open
scene for a headset's build and the scene file is put back afterwards):
every shadow caster is drawn twice, and the census counts twelve hundred and fifty of
them. Everything else is the same scene, and the three builds' network
ids are compared on every upload.

Without the other editor: open this project in Unity, open
`VRChat SDK > Show Control Panel`, sign in, and press Build and Publish.
The scene holds the world's id, so that updates the same world.

## Limits and unknowns

- Nothing here has been seen in the VRChat client.
- **Light volumes have been seen only in the editor's own renders**
  (`dist/world-review/26-volume-room.png` beside `20-studio.png`): the
  beam takes the volume's light there. In the client it depends on the
  manager's Udon program handing shaders the volumes as the world starts;
  a ClientSim test holds it to that (two volumes, switched on, the atlas
  bound), and nothing here can look at the picture that results. No
  avatar has stood in a volume.
- **Reflections** have been seen in the editor's own renders
  (`dist/world-review/29-chrome.png`): each chrome ball mirrors its room
  from the room's baked, box-projected reflection probe.
  `scripts/unity-batch.sh Wirenook.World.Editor.WorldLight.Reflections`
  says what each probe holds and which probe each ball takes. Not seen in
  the client.
- The moonlight is a realtime light with shadows. Whether it stays out of
  the rooms in the client depends on the shadow distance there.
- The avatar pedestals carry ids and nothing else has been checked about
  them: they show and switch avatars only in the client.
- The Android and iOS builds are uploaded and have not been joined from a
  headset, a phone or a tablet. They have the same shaders and no moon
  shadows. What it costs there is
  counted, not measured (`WorldChecks.Census`, 27 November: 1,580 mesh
  renderers, 230 of them words, 78,000 triangles, 88 materials, 157
  kinds of mesh and material, which is what instancing can draw in one
  go).
- The props' shader, the stone shader, the painted glows and the sky have
  been seen only in the editor's own renders.
- The sparks and the fireflies have not been seen at all: particles do
  not run in the editor's renders.
- **Nobody has heard the world.** The recordings were chosen by name,
  length and measured level, and the seams and levels in
  [What it sounds like](#what-it-sounds-like) are measurements. Whether
  three overlapping loops of crickets hide their ten seconds, whether a torch sounds like a
  torch, and whether any of it is too loud or too quiet is for the first
  pair of ears. The checks' own sounds (two notes, a wobble, a knock)
  were made before any of this and are louder as files; they too now
  carry a VRC Spatial Audio Source, at half volume to 9 m.
- **The mirrors have never been seen working.** A VRChat mirror draws
  nothing in the editor or in ClientSim. The hall of mirrors' one faced
  the wall behind it until 27 November (a quad is seen from its -Z side);
  a test now holds both mirrors to facing where people stand.
- The seats are VRChat stations used from an Udon `Interact`. A ClientSim
  test sits on one; how an avatar sits on a log 42 cm high is unseen.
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

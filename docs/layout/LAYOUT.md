# wirenook.net: the layout, boxed out

> Superseded in December 2026 by the islands (`docs/ISLANDS.md`): this describes the town
> that came before. Its rules on words, flicker and seams still hold.

A design for the next version of the world. It answers the notes on the
world from the evening of 2026-11-28 (the "World" section) and is written
for whoever builds it. Nothing here is built yet. The world as it stands
is the one at `daed823`: `Editor/WorldBuild.*.cs`, `Spec/pedestals.json`
and the review sheets in `dist/world-review/sheets/`.

Diagrams (regenerate with `python docs/layout/make_diagrams.py --png`):

| File | What |
| --- | --- |
| [current.png](current.png) | The world today, from the generator's own coordinates |
| [proposed.png](proposed.png) | The proposal: districts, paths, where each tool lives, sound zones |
| [hall.png](hall.png) | The Avatar Hall: bays, the feature table, the mirror, the Long Walk |
| [sky.png](sky.png) | The sky, the horizon and the clouds, in section |
| [construction.png](construction.png) | Why signs, stalls and floors seam and flicker, and how to build them instead |

Coordinates are world metres as the generator uses them: the plaza's
centre is the origin, +x is east, +z is north.

**As built (28 November 2026).** All eight stages are in the generator.
Where the build differs from the plan below:

- The plaza is 22 m in radius, not 11 (`WorldKit.Tube` takes radii): the
  benches stand 7.6 m from the bunny, and the ice cart is on the paving at
  (-12, -9.4), not on the rim.
- The avatars' pedestals stand at the nave's edge before their bays, not
  in the bays' mouths: a 6 m bay holds two plinths at most, the gaits' has
  three.
- One torch at the camp, one behind the cracked wall. A torch does not
  burn out by itself; one sent home after two minutes alone goes out.
- Twenty menu boards, the atlas's whole capacity; no board for the probe.
- The hall's room tone is the low crickets, very quiet.
- Not done: the render-based check of every new place from 5, 15 and 40 m
  separately (the flicker finder runs every review view and eleven new
  flicker views), and the Long Walk's stripes are flat boxes on the lane.

## The plan in one paragraph

The plaza is a place to meet, with the real Stanford bunny on the orange
plinth in its middle, benches and no pedestals. Every pedestal moves to an
**Avatar Hall** in a new west quarter, at the end of the market street.
There, every avatar has a pedestal and, where its menu holds anything
non-trivial, a tutorial bay; a **feature table** greets you at the door;
the tragedian's bay opens onto a path to the yard, its stage. The tool
bench goes. Each dungeon tool lives where it belongs (the torch at the
campfire, the watering can at a garden well, the paper fan in a garden
gazebo, the ice lolly in a freezer cart, the wrench and the mallet in a
workshop against the dungeon's wall). The contact lab keeps its test gear
inside its own bounds, and the dungeon answers only to the world's tools,
not to tags an avatar or the lab's kiosk hands out. The grill goes far
out into the trees, polished, with smoke to find it by. The sky becomes a
shader with no texture, so it has no seam and no pinch; a ring of far
hills closes the horizon; low-poly clouds drift. Signs, stalls, pedestals
and floors are rebuilt so that nothing overlaps nearly in plane, and a
render-based check finds flicker the way a player would see it.

## Districts

| District | Where (x, z) | What is there | Words allowed | Tools | Sound |
| --- | --- | --- | --- | --- | --- |
| Plaza | circle r 11 at (0, 0) | Stanford bunny on the orange plinth (the crown still goes on it); six benches on a ring at 7.6 m; spawn at (0, -8.5); welcome board at (0, -12.5) | world name, source address | none | crickets bed (kept) |
| Market | x -46..-11, z -5.4..5.4 | the nine package stalls, as now, with the street run on to the hall's gateway; the listing board at the gateway | package names, the listing address | none | west crickets bed (kept) |
| Avatar Hall | x -90..-46, z -14..14 | every pedestal, a tutorial bay per avatar family, the feature table, a mirror (see below) | avatar names on plinths; the table and the menu boards are pictures | none | a quiet room tone, 12 m |
| Long Walk | x -90..-54, z 16..19, flight pillar at (-92.5, 17.5) | a straight lane for Dash with a stripe every 5 m; a pillar with a ledge at 5 m for Flight | none | none | none |
| Garden | x -36..-13, z -11.8..-6.2 | allotment beds, a well, a gazebo with a tea table | none | watering can (well), paper fan (tea table) | well water, 4 m |
| Camp | circle r 6.5 at (-21.5, 13.5) | as now, and a stand of unlit torches by the fire | none | torch | fire (kept) |
| Yard | x -36..-17, z 20..40 | as now: the tragedian's stage | none | none | west crickets |
| Workshop | x 3..11, z 9.6..13, a lean-to on the dungeon's front east wall | a bench, an anvil, a stack of spare planks like those across the door | none | wrench (bench), mallet (anvil) | none |
| Ice cart | (-9.4, -6) on the plaza's south-west rim | a freezer cart | none | ice lolly | none |
| Contact lab | x 9.3..28.7, z -7.7..7.7, shape course north of it | as now, the tool rack and grill gone from its corner | lamp board's tag names (a test) | lab gear only, which stays inside | east crickets (kept), low hum at the kiosk |
| Dungeon | as now | as now | **none** | none | dungeon air (kept) |
| Light rooms, gallery | as now | as now | their signs (tests) | none | none |
| The grill | clearing r 6 at (62, -58) | the grill, a picnic table, smoke above the trees | none | none | fire and sizzle, 8 m |

The forecourt keeps the dungeon's door and nothing else: the five game
master pedestals and the dressing mirror move to the hall. The stepping
stones to the grill start at the gallery's south-east corner.

### Keep the mountains and trees out

Mountains are placed by `Wilds` on a ring 104 to 120 m round (0, 8), 62
to 108 m wide. The one at `i = 8` lands due west and reaches in to
x ≈ -50: it would stand in the hall. Give the mountains the trees'
`Built()` test: if a mountain's footprint (half its width) reaches a built
area, push it out until it does not. Add the hall, the Long Walk and its
pillar, the garden, the workshop, the grill's clearing and the stepping
stones to `Built()` so trees stay off them.

## The plaza and the Stanford bunny

The orange-banded plinth in the middle keeps its shape and its crowning
check. Poly Bunyn, the faceted imitation, is replaced with the Stanford
bunny: the scan from the Stanford 3D Scanning Repository, decimated in
Blender to about 1,500 triangles, flat-shaded, coloured by vertex in the
palette's ice and lavender, drawn by the props' material. The decimation
is a script kept with the other Blender sources so it can be run again.
The crown's anchor moves to the new head. Check the repository's terms
before committing the mesh (see [Assumptions](#assumptions-to-confirm)).

The target picture under the plinth goes: it is a second surface lying
on the paving, which is a cause of flicker (see below). Paint the rings
into the paving shader inside a radius, or cut the target as part of the
plaza's floor mesh.

## The Avatar Hall

[hall.png](hall.png). A walled, roofless hall of the dungeon's stone,
44 m by 28 m, entered from the market through a gateway of two pillars.

- **Foyer** (x -54..-46). The feature table stands free in the middle,
  10 m by 5 m, read from the east as you come in.
- **Nave** (x -84..-54, z -6..6). Open floor, 12 m wide. It is also the
  gait catwalk: walk west towards the mirror to watch yourself.
- **Mirror** (x -90..-84). One mirror across the west end, off until a
  visitor switches it on for themself (`LocalSwitch`, as the dressing
  mirror does today). It replaces the dressing mirror.
- **Bays**, 6 m wide and 8 m deep, each with its pedestals at the mouth
  facing the nave and its tutorial behind:

| Bay | Pedestals | Tutorial |
| --- | --- | --- |
| Tragedian (north, 12 m wide) | tragedian, crypt tragedian, desktop tragedian | the presence diagram (`adventure-tools/Documentation~/presence-diagram.png`, 3 m by 2 m); menu boards for placing (aim with one hand, set down with the red button only you see, turn with the aiming hand), the pause (ring size, darkness, the "paused" billboard outside), dice and notices, afflictions, block obnoxious effects, dash, flight, the carry seat; a slow, colourful particle fountain to try the blocker on; a door north to the stage path and the yard |
| Audience | audience | a board with the eye and the ear and what their colours mean; a short bleacher |
| Bot | wirenook bot, wirenook contacts | party tricks, the campfire, the afflictions tracker and the tragedian's touch that works it |
| Probe | probe | none: it is for debugging |
| Cass | cass, cass shuffle | party tricks, the vanishing act, the outfit shuffle |
| Adventure | cass adventure | a shelf with something on it out of reach (stepladder), a bench (stations), a far wall (laser pointer, megaphone), a pit to catch up out of (catch-up portal), notices |
| Lights | cass flashlight, cass lantern | a roofed nook nothing in the world lights, so only the avatar's own light shows |
| Contacts | cass contacts | the tester, darts, shield and marshmallow, with a few targets; points the way to the lab for everything else |
| Gaits | cass gaits, cass lite, cass cyber | the gait sampler's menu; the nave is the catwalk |

`cass-shuffle` is public but has no pedestal today: give it one. The
probe keeps one, out of the way.

**Pedestal data.** `place` in `Spec/pedestals.json` names a bay
(`"hall:tragedian"`, `"hall:cass"` and so on) and the order in the file is
the order in the bay. `Hub` loses the ring and the forecourt row; a new
`WorldBuild.Hall.cs` reads the bays. The market stalls keep their own
showcase pedestals; those are off to the side already.

**The feature table.** Rows are avatars (each with its cut-out thumbnail
and its name), columns are features (each with its icon from
`net.wirenook.assets/Icons`, the icons the thumbnails use), and a cell is
a dot where the avatar has the feature, a ring where it has it on PC only.
Columns are grouped (moving, showing, contacts, game master, presence,
looks); rows by family, in the hall's order. Features everybody has (the
AFK animation, the invisible switch, the colour slider) are left out, as
they are from the thumbnails.

It is generated, never drawn by hand:

1. cass-avatar writes `docs/features.json` (committed) from its build
   reports: for each public variant its slug, label, platforms and
   feature ids with platform flags; and each feature's label and icon.
   The thumbnail composer (`tools/thumbnail/manifest.py`) already has
   this list; it gains a writer.
2. `scripts/world.sh features` copies that file and the public variants'
   cut-outs into `Spec/features.json` and `Textures/avatars/`, so the
   world builds without cass-avatar beside it.
3. A Python composer in the world, like the thumbnail one, renders
   `Textures/feature-table.png` (2048 by 1024) from them, measuring every
   string against the box it goes in. The world shows it on one card.
   `WorldChecks` fails a build whose table is older than its data.

**The menu boards** are generated the same way: an editor method in
cass-avatar dumps each variant's expressions menu (names, icons, nesting)
to JSON, and the composer draws a board per tutorial topic as the path
through the radial menu, with the menu's own icons and its own words,
then the effect as a picture. Renaming a menu entry then changes its
board at the next build. All boards share one 2048 by 2048 atlas.

## The tools, where they belong

| Tool | Tags | Home | How it gets there |
| --- | --- | --- | --- |
| Torch | `Fire`, `Hot` once lit | the camp, a stand of unlit torches | Unlit at first. Its head is a check: `Fire` or `Hot` from the world (the campfire, the lab's campfire station, a dungeon brazier) lights it, `Water`, `Wet` or `Cold` puts it out, and only while it burns is its sender on (a sender's tags cannot change, but it can be switched, as the kiosk's badge is). It burns out after five minutes held by nobody. |
| Watering can | `Water`, `Wet` | the garden's well | |
| Paper fan | `Wind` | the gazebo's tea table | |
| Ice lolly | `Cold`, `Freezer` | the freezer cart | |
| Wrench | `Technician` | the workshop bench | |
| Mallet | `Damage`, `DamageBlunt`, `Weapon` | the workshop anvil | |
| Spare torch | as the torch | behind the cracked wall, as now | |
| Master key | `GameMaster` | at the hall's gateway, behind the listing board | |

Every tool is a synced pickup, as now. A tool dropped outside its home and
left alone for two minutes goes back (`VRCObjectSync.Respawn` from a small
`HomeTether` behaviour run by its owner), so the next group finds it.

### Contact test gear stays in the lab, and the dungeon wants the tools

Two things would let a visitor skip the dungeon's tools today:

1. **The kiosk's badge.** It rides on the player (a VRC Player Object)
   and carries a chosen `Fire`, `Cold`, `Water`, `Wind` or `Technician`
   wherever they go. It is a world object, so the dungeon cannot tell it
   from a tool. Fix: a trigger box round the lab (x 8.7..29.6, z
   -8.4..12.6, the red dashes on the map); when the local player leaves
   it, their badge is cleared (`OnPlayerTriggerExit`). A second clear on
   entering the dungeon's door covers anyone who left some other way
   (respawn, a portal).
2. **An avatar's own senders.** A contacts avatar's tester carries the
   same trait tags. Fix: the dungeon's checks hear trait tags from the
   world only. A VRChat contact receiver has a content-type filter
   (`WorldKit.Receiver` sets `contentTypes = DynamicsUsageFlags.Everything`
   today; confirm the flag names with `Reflect.Describe
   VRC.Dynamics.ContactReceiver`). Two tag groups must still come from
   avatars: `Torso` (the ring counts people) and `GameMaster` (the
   tragedian's key; the golden carrot is a world object). So a check
   whose groups mix the two needs a receiver for each source.
   That is a change to the skill checks in `net.wirenook.contacts`: a
   source per tag group, which the builder turns into one receiver per
   source.

The lab itself is untouched: everything in it is a fixture, and the
badge works anywhere inside it. If the lab ever gets pickups of its own,
they get a `HomeTether` whose home is the lab and whose wait is nothing:
carried out, they go back at once.

Every puzzle still has a way through with the tools, since the cracked
wall gives the second flame. Change `docs/DUNGEON.md` ("What to bring",
the braziers, the lock, the gizmo, the garden, the dust) to name the tools
alone, and add ClientSim tests: a lit torch lights the planks and an
unlit one does not; leaving the lab clears the badge; a loose avatar-type
`Fire` sender does not burn the planks; the wrench and the fan still mend
the gizmo; three `Torso` senders still fill the ring.

## The grill

Far out in the south-east, in a clearing 6 m across at (62, -58), about
85 m from the spawn and out of sight through the trees. A thin column of
smoke (20 particles, rising 12 m, through `WorldKit.Motes`) stands above
the trees as the only clue, and a line of flat stepping stones runs out
to it from the gallery's south-east corner. Polish:

- A kettle grill rebuilt in the props' style: bowl, lid on a hinge, legs,
  an ash catcher. Nothing in the CC0 packs is a grill.
- The patty's look follows its check: raw, cooked, burnt, from
  `quaternius-low-poly-food-pack/BurgerPatty_Raw`, `_Cooked` and
  `_Burned`.
- A picnic table and a cooler; a spatula hook with nothing on it, since
  the golden one is in the vault.
- Sound: the fire, and a sizzle while it cooks (the same CC0 sources as
  `net.wirenook.assets`' `sizzle.wav`).
- The master key still works on it.

## Stand-ins from the CC0 mirror

`http://cc0.cor.home`, searched through `/index/search.json` (ids below are
its item ids). Import rules, so the look and the budget hold:

- Take the glTF, convert it in Blender to the props' format: one mesh,
  colours on its corners remapped to the palette, no texture, drawn by the
  shared props material with its pixel grain. KayKit's single gradient
  atlas and Quaternius's per-material colours both bake to vertex colour.
- At most about 1,500 triangles for a hand-held thing, 3,000 for a big
  one. Scale from the record's bounding box.
- Credit each pack in `CREDITS.md` (all CC0; Poly Haven asks to be named
  as the source). Avoid Poly Haven's scanned models in the world itself:
  2k textures each are too heavy for a headset.

| Where | For | Candidates |
| --- | --- | --- |
| Tools | torch | `kaykit-dungeon-pack/torch`, `rpg-tools-bits/torch`, `quaternius-lowpoly-survival-pack/WoodenTorch` |
| | watering can | none low-poly in the mirror (only `polyhaven-models/watering_can_metal_01`, too heavy): keep the handmade one, rebuilt |
| | paper fan | none: keep handmade (a folding fan) |
| | ice lolly | `kenney-food-kit/popsicle`, `quaternius-low-poly-food-pack/Popsicle_Strawberry` |
| | wrench | `rpg-tools-bits/wrench_A` |
| | mallet | `rpg-tools-bits/mallet`, `rpg-tools-bits/hammer` |
| Workshop | bench, anvil, bucket | `kenney-survival-kit/workbench`, `quaternius-fantasy-props-megakit/Workbench`, `rpg-tools-bits/anvil`, `quaternius-fantasy-props-megakit/Anvil_Log`, `rpg-tools-bits/bucket_metal` |
| Garden | well, planters, flowers, hedge | `quaternius-lowpoly-medieval-village-pack/props/Well`, `kaykit-medieval-hexagon/buildings/blue/building_well_blue`, `kenney-nature-kit/pot_large`, `kenney-nature-kit/flower_purpleA`, `kenney-fantasy-town-kit/hedge`, `quaternius-lowpoly-crops-pack/Carrot_Crop` |
| Camp | fire, logs, stumps, tent | `kenney-nature-kit/campfire_stones`, `kenney-nature-kit/log_stack`, `kenney-nature-kit/stump_round`, `kenney-nature-kit/tent_detailedOpen` |
| Ice cart | cart | `kenney-fantasy-town-kit/cart`, `quaternius-fantasy-props-megakit/Stall_Cart_Empty` |
| Market | stall dressing | `kenney-fantasy-town-kit/stall-bench`, `kaykit-dungeon-pack/barrel_small`, `kaykit-dungeon-pack/crates_stacked` (the stalls stay the site's own; see below) |
| Plaza | benches, lamp posts | `kenney-fantasy-town-kit/stall-bench`, `city-builder-bits/bench`, `kenney-fantasy-town-kit/lantern` |
| Lab | dummy, targets | `prototype-bits/Dummy_Base` (and its parts), `kenney-prototype-kit/target-a-round`, `kenney-blaster-kit/target-large` |
| Grill | table, cooler, patties | `polyhaven-models/wooden_picnic_table` (too heavy: model it), `quaternius-low-poly-food-pack/BurgerPatty_*`, `kenney-food-kit/frying-pan` |
| Dungeon | dressing | `kaykit-dungeon-pack/` barrels, `box_stacked`, `table_long`, `chair`, `pillar_decorated`, `torch_mounted` |
| Sky | clouds | `kaykit-medieval-hexagon/decoration/nature/cloud_big`, `cloud_small`, `quaternius-ultimate-platformer-pack/nature/Cloud_1`, `Cloud_2`, `Cloud_3` |

## The sky, the horizon, clouds

[sky.png](sky.png). Today's sky is `Skybox/Panoramic` over a
latitude-longitude picture. That kind of mapping has a seam where the
picture's left and right edges meet (and the sampler picks the smallest
mip along it, which draws a line), and every pixel of the picture's top
row is squeezed into the zenith, which is the pinch.

Instead, `Wirenook/World/NightSky`, a skybox shader with no texture
coordinates at all:

- **Gradient** by the view direction's height: horizon haze to deep
  violet at the zenith. Below the horizon, the far hills' base colour.
  Normalise the direction per pixel, not per vertex.
- **Stars** from a hash of the direction: scale the unit direction by a
  density, floor it to a 3D cell, hash the cell, and draw a dot at a
  jittered point in a few percent of cells, with a slow twinkle from
  `_Time`. A 3D lattice has no poles and no wrap, so no pinch and no seam.
- **The moon**: a disc in a fixed direction, drawn by projecting the view
  direction onto two axes at right angles to it and sampling the rabbit
  moon picture at that point (with `tex2Dlod`, so no derivatives and no
  mip line), plus a soft glow. The same picture as today, without the
  panorama.
- **Far hills**: a ring mesh, 230 to 260 m out round (0, 8), 6 to 20 m
  high, hashed heights over 64 segments, vertex colour from dark at the
  crest to the horizon haze at the foot, unlit, no pixel grain (grain at
  that distance only shimmers). With the ground extended by a flat ring
  out to 270 m underneath, there is no edge anywhere.
- **Clouds**: about ten of the meshes above, 90 to 170 m out and 35 to
  60 m up, 8 to 20 m long, one opaque unlit material lit from the moon's
  side by vertex colour, drifting round the world's vertical axis in the
  vertex shader (no Udon). Static batching keeps them one draw call.
- **Reference camera** on the scene descriptor (today it is none): near
  plane 0.05 m, far 600 m, so everything above is in view and the depth
  buffer has more precision (see below). Check in the client what VRChat
  makes of it.

## Words

Kept as the evening's rule, and written down as an allow list in
`WorldChecks.Words`, by place:

- the light rooms' and the gallery's signs (they are tests);
- package names on stalls and the listing address;
- avatar names on plinths;
- the world's name and source address on the welcome board.

Pictures are not labels: the feature table, the presence diagram and the
menu boards carry words in them (a feature's name, the menu's own entry
names) because they explain something that cannot be shown otherwise.
**Nothing in the dungeon**, pictures included.

## Flicker, seams, overflowing text: causes and rules

[construction.png](construction.png). The first fix (`77512b1`) measured
geometry: no two faces within 2 cm, facing alike and overlapping, unless
told apart by a lift. The client still flickers at the avatar ring and in
the lab, so geometry is not the whole story. Likely causes, each with
what to change:

1. **Lifts one depth step apart.** The floors' lifts are -1, -2, -3, -4
   and -5 (`WorldKit.LiftRim` to `LiftRaised`) and lie in one plane. A
   25 m street or the 280 m ground is two triangles a face (Unity's cube),
   and the error in depth across such a triangle at a distance is more
   than one step. *Rule:* stop stacking floors. A rim is a frame round a
   hole that the floor fills; places meet edge to edge. Cut big floors
   into tiles of at most 4 m. Any lift that remains is at least 16 steps
   from its neighbour.
2. **Lifts beating real gaps.** A lift pulls by depth steps, and a depth
   step is a few millimetres at 20 m but a fraction of one at 2 m. So a
   lifted card 5 mm behind something nearer (the range's target face
   against its post, a sign's face inside its edge) wins at one distance
   and loses at another, and flickers in between. *Rule:* what is lifted
   lies exactly on its surface or behind nothing; never lift to win
   against a gap.
3. **Hard shadows as solid boxes.** `WorldKit.Sign`, the pedestals and
   the stalls draw the site's drop shadow as a second solid offset behind
   the thing (`Shadow` boxes and tubes, `Awning Shadow`). From behind and
   from the side these are thin slabs of another colour, crossing the
   thing's own sides; the pedestal's shadow tube is turned 7° and crosses
   the base's facets. *Rule:* everything is a closed shape that reads
   from every side. A drop shadow is a card facing the front from just
   behind the thing, culled from behind, or painted into the face or the
   floor. This is also the **seams on the backs of pedestal labels**: from
   behind, a label is the violet shadow box with an ink strip 4 to 9 cm
   wide along two edges, which aliases into lines from a distance.
4. **Pieces that nearly meet.** A stall's 12 cm side runs 6 cm past its
   back and stops 2.5 cm short of its rear face (`Stalls` in
   `WorldBuild.Hub.cs`): from behind, a 6 cm step in two greys, with the
   violet awning slab under it. These are the **lines on the backs of the
   booths**. *Rule:* pieces butt: the back runs the full width and the
   sides meet its front face, so the faces that touch face each other and
   are hidden. No visible face of one piece within 2 cm of another's
   unless they are one mesh.
5. **The grain's triplanar switch on round things.** `WirenookStone`
   picks its projection from the interpolated normal; on a cylinder
   (pedestal bases are `Tube`s with a grain) the normal turns inside a
   triangle, the projection flips in the middle of it, and the sampler's
   mip choice jumps on that line. *Rule:* take the axis from the face's
   flat normal (`cross(ddx(worldPos), ddy(worldPos))`), or give round
   things a grain-free material.
6. **The test does not look like the client.** The review cameras use a
   0.1 m near plane; the client's is smaller, and the depth buffer's
   precision falls with it. *Rule:* measure what is drawn. A flicker
   finder renders each review view twice into an ID buffer (a replacement
   shader that writes each renderer's own colour), the second time with
   the camera moved by a fraction of a pixel, at near planes of 0.01 and
   0.05 m, from 5, 15 and 40 m; any pixel whose renderer changes is a
   fight. It runs in `scripts/world.sh check` and fails on any. It
   replaces trust in the 2 cm rule, which stays as a fast pre-check.

**Overflowing text.** `WorldKit.Words` sets a line height and nothing
else; `Wrap` counts characters, but the font (Unity's built-in
proportional one) does not have equal characters. Signs are sized by
hand. The renames made labels longer: "desktop tragedian" at 0.16 m is
about 1.45 m wide on a 1.3 m pedestal sign. And a stall's name sits 0.4 m
behind the fronts of its sides, so from an angle the sides cut it off
("orld Sync" in review still 05). *Rules:* measure text with the font
(`Font.RequestCharactersInTexture`, then each character's advance) and
shrink it to fit 92% of its face, wrapping before it goes below a minimum
height; `WorldChecks.Fits` fails a scene where any text's bounds leave its
face. Stall names move to the awning's front edge, where nothing stands in
front of them.

## Sound

All CC0, quiet, as the world's sound is now. The beds and fires stay.

| Where | What | Source |
| --- | --- | --- |
| Garden | well water trickling, a point within 4 m | OpenGameArt CC0 water (rubberduck's "100 CC0 SFX", the set `net.wirenook.assets` took its splash from) |
| Hall | almost nothing: a low room tone, 12 m | crickets bed low-passed, or none |
| Lab | a low hum at the kiosk, 3 m | `kenney-sci-fi-sounds/computerNoise_000` |
| Grill | fire, and sizzle while cooking | the camp's fire recording; `net.wirenook.assets` sizzle sources |
| Every check (`WorldArt.Sounds`, now synthesized) | advance and regress loops; complete; undone; knock | `kenney-sci-fi-sounds/computerNoise_001` pitched up and down; `kenney-interface-sounds/confirmation_002`; `kenney-interface-sounds/back_002`; `kenney-impact-sounds/impactPlank_medium_000` |

Replace `WorldArt.Sounds`' synthesis with cuts from recordings, as
`net.wirenook.assets/tools/sfx.py` now does, and credit them.

## On a headset

- Imported props are vertex-coloured and drawn by the shared props
  material: no new textures, static-batched.
- New textures: the feature table (2048 by 1024), the menu-board atlas
  (2048 by 2048), the moon (128). About 4 MB at ASTC 6x6.
- Clouds and far hills are one material each; the sky is one pass.
- No new lights. The lights bay is dark on purpose; lightmaps stay in the
  light rooms.
- Run `WorldChecks.Census` before stage 3 and after each stage, and hold
  draw calls and triangles in the busiest view on Android to what they
  were plus the hall.

## Staged plan for the implementation

In priority order; each stage ends with `scripts/world.sh check`, review
stills of what it touched, and a commit.

1. **Measure.** The flicker finder (rule 6) and the review cameras at the
   client's near plane. Run it on the world as it is and confirm it finds
   the avatar ring and the lab's range. A baseline census.
2. **Rebuild what flickers and seams.** `Sign` as one closed slab with a
   front-only shadow card; stalls that butt, names on the awning; the
   pedestal as one mesh with its shadow on the floor; floors as frames and
   tiles, lifts 16 apart; the grain's flat-normal axis; the reference
   camera; text measured and fitted with `WorldChecks.Fits`. The flicker
   finder must report none.
3. **The sky.** `NightSky`, far hills, ground ring, clouds.
4. **The plaza and the hall.** Stanford bunny; ring and forecourt row
   gone; benches; `WorldBuild.Hall.cs` with the bays, pedestals by
   `place`, the mirror, the Long Walk and pillar, the stage path; the
   mountains' and trees' keep-out; the feature table pipeline.
5. **Tools and the dungeon.** Tool rack gone; camp torches with their
   lighting check; garden, well and gazebo; ice cart; workshop; lab bounds
   clearing the badge; dungeon trait receivers world-only (the contacts
   change first); `HomeTether`; `DUNGEON.md` and the ClientSim tests
   above.
6. **Tutorials.** The menu dump in cass-avatar, the board composer, each
   bay's practice props, the presence diagram placed.
7. **The grill, the stand-ins, the sound.** The grill moved and
   polished; CC0 props swapped in by area; check sounds from recordings;
   new beds.
8. **Words and documents.** The allow list; `README.md` ("What is in it",
   "What it sounds like"); review cameras for the new places; then upload.

## Assumptions to confirm

- **The Stanford bunny's terms.** The Stanford 3D Scanning Repository
  asks for acknowledgement and limits some models to non-commercial use;
  the world is free and non-commercial, but every other third-party asset
  in it is CC0. Read the terms for the bunny before committing it, and
  credit the Stanford Computer Graphics Laboratory in `CREDITS.md`.
- **Words in pictures.** The menu boards and the feature table carry the
  menu's and the features' names. That is read here as allowed, since
  they are pictures of the menu and not labels on things.
- **Where the hall goes.** West, past the market, because the tragedian's
  bay can then open onto the yard. South of the spawn is the other place
  with room (z -28 to -64), nearer the arrival but away from the yard.
- **The avatars' tester in the dungeon.** The design stops avatars' trait
  tags from solving puzzles, but not their body (`Torso`) or the
  tragedian's key (`GameMaster`). Damage from an avatar's weapon no longer
  breaks the cracked wall; only the mallet does.
- **The fountain for the blocker.** It is colourful and slow, never a
  strobe: it shows the blocker greying something out without being the
  kind of effect the blocker exists for.

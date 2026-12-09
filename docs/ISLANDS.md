# wirenook.net as islands

The world, rewritten in December 2026: every area is a page of wirenook.net, and
every page an island floating in the site's sky. This file says where each
page is and how you get there. `docs/layout/LAYOUT.md` describes the town that
came before; its rules on words, flicker and seams still hold.

Coordinates are world metres: the Index's centre is the origin, +x east, +z north.
The generator code is in `Packages/net.wirenook.world/Editor/WorldBuild.*.cs`.

## The map

| Island | Site page | Where | How you get there | Code |
| --- | --- | --- | --- | --- |
| Index | `/` | origin, r 20 | where everyone arrives (south side, facing the pylon) | `WorldBuild.Site.cs` |
| Blog | `/blog/` | north, (0, 2, 64), r 11 | bridge from the Index | `WorldBuild.Pages.cs` |
| A post's island (48) | each post | in rings north of the blog, older further out and higher | its card in the blog's rack; the glowing pad takes you back | `WorldBuild.Pages.cs` |
| Reviews | `/blog/reviews/` | a pier east from the blog, about 300 m | walk; a pad at the far end takes you back | `WorldBuild.Pages.cs` |
| Theater | none yet (`/playlists/` is a draft) | south, (0, -1.5, -60), r 13 | bridge from the Index | `WorldBuild.Pages.cs` |
| VRChat | `/vrchat/` | west, (-54, 0, 0), 40 x 16 | bridge from the Index | `WorldBuild.Site.cs` |
| Утопия | `/arms-derby/`; `/omninet-elegy/` on the back of its wall | south of VRChat, (-56, 0, -34), 24 x 16 | bridge from VRChat | `WorldBuild.Utopiya.cs` |
| Avatars | `/avatars/` | west of VRChat, (-108, 1, 0), r 17 | bridge from VRChat | `WorldBuild.Avatars.cs` |
| Tests | only in VRChat | east, (70, 0, -1.5), 72 x 48 | bridge from the Index | `WorldBuild.Site.cs` |
| Range | only in VRChat | (60, 2, -76), 32 x 16 | the pad on the Tests island, under the tester icon | `WorldBuild.Range.cs` |
| Grill | the grill floating on the home page | north-west, up, (-40, 6, 40), r 6.5 | stepping stones from the Index; one is only there while somebody sees it | `WorldBuild.Site.cs` |
| Notice of seizure | `/adam-carpenter/` | far off and low, (-150, -24, -170) | a door behind the theater's screen; no way back but stepping off | `WorldBuild.Pages.cs` |

A wall nobody can see runs round every island's edge, with gaps only where a bridge
leaves. Anyone who falls anyway respawns at the Index (`RespawnHeightY` -40).

`validate` checks that the islands reached on foot can be walked to. It bakes a
navmesh from the scene's colliders for a person-sized walker, and asks for a path from
the spawn to a spot on each (`WorldChecks.Walks`). A gap left in the wrong place
fails the build. `Wirenook.World.Editor.WorldChecks.Reach` (through
`scripts/unity-batch.sh`) prints how far each walk is.

## The sky

- **Sky and night.** `Shaders/WirenookSky.shader`: the site's blue by day, the press
  kit's night stage by night, a sea of cloud below the horizon. `DayNight` sets
  `_UdonNight`, the sun and the ambient light for each visitor on their own. It
  starts from their local clock (night from 19:00 to 07:00), and the switch by the
  spawn turns it over. It also switches the day and night post-processing volumes
  (PC only).
- **The sky window.** The Index's middle is a window onto the sky below.
  `WirenookSkyWindow.shader` marks the stencil, and `WirenookAbyss.shader` draws
  clouds and stars only where the mark is.
- **What drifts by.** `Drifter`: the dithered Stanford bunny and the site's dithered
  pictures. Each crosses on the server's clock, so everyone sees the same thing at
  the same time.
- **Winter cabbages.** `WinterCabbage`: three Calabi–Yau manifolds, degrees 3 to 5,
  folding as they drift, high and far out where nobody walking can reach.
  - Stare at one for 2.5 s and it dithers away.
  - Once it has been seen, it vanishes the moment it is not drawn.
  - Within a few metres it hums a dial tone: a landline with power and no line.
  - Touching one calls `touchedEvent` on `touched`, which is not wired to anything yet.

- **The quantum bunny.** `Quantum`: a small dithered bunny that is only ever where
  somebody last saw it. When nobody's eyes, camera or mirror has it in view, it moves
  to one of six spots on other islands. Keeping it in one place takes a watcher.
- **Wind.** `WorldArt.Wind` makes a 24-second loop of filtered noise in gusts, and
  everyone hears it everywhere, quietly. The only other sounds are the fires and
  the cabbages.

## The Index

The home page's things, life size: the pylon and spinning icosahedron, the logo
card, the campfire, the sofas, the night switch, Pearsall's webring button (a
portal to the Strange Pear world), and the Ozymandias poem that the home page's
"Index" panel opens on, on a tablet at the north-west edge.

## Themed islands

A post that the site prints in a theme of its own gets that theme on its island too.
`scripts/site-pages.py` copies each post's `theme` into `Spec/site.json`, along with
the furniture of a broadsheet's front page (its `newsprint-head`).

- **fake-news** (`/blog/moloch/`): a newsprint floor, the front page on a stand
  (nameplate, motto, folio line, headline, deck, byline, as the post gives them), and
  loose pages that blow across every couple of minutes. Everyone sees them at the same
  time. The seizure notice behind the theater, `/adam-carpenter/`, is the same story.
- **cohost** (the 25 posts in `content/blog/cohost/`, which the site prints in
  `assets/cohost.css`). The site's blog feed drifts into cohost's look and out again over
  `blog.archiveFade` (8) posts at the era's ends (`layouts/partials/blog/drift.html`), and
  so do the islands, newest first. Each lectern blends from violet to cohost's cherry, and
  each floor turns cohost's warm off-white once its post is more than halfway in. In the
  blog's rack, each card has a plate behind it that blends the same way. The
  site's feed counts reviews too and the islands don't, so the ramp lands a little
  differently. `ArchiveFade` in `WorldBuild.Pages.cs` follows hugo.toml by hand.
- **lancer** (`/arms-derby/`, `/omninet-elegy/`, `static/lancer/utopiya.css`): an island
  of its own. The pages' black, with a grid underfoot that stays still, and on the wall
  behind the page a grid that drifts as the page's background does. The page is a black
  panel with its crimson heading and the grey block of the invitation, in the page's own
  words and colours, unlit. The back of the wall faces out toward the theater and carries
  the elegy's heading and its first word. The site lists the elegy nowhere either. The
  grid is drawn here, not copied: the site's `grid-bg.png` is GPL-3.0, derived from
  COMP/CON.

## Performance

- **Culling.** `WorldBuild.Cull` gives each compact cluster on an island (16 m or
  smaller: a pedestal, a stall, a sofa, a lane) an LOD group that stops drawing it
  below 1.5% of the screen's height. That is about a metre at sixty metres. Things
  that act on being seen, mirrors and the video player are left out. Past 600 m the
  reference camera's far clip culls everything else.
- **Light.** Light probes sit on a grid of about 10 m over each island, at foot and head
  height, with finer grids in the light rooms. Light volumes are only in the volume
  room and the darkroom. Point light volumes at the campfire and the grill give their
  warm light to avatars whose shaders read light volumes. `scripts/world.sh bake` measures them; run it again
  whenever an island moves.
- **Quest.** `WIRENOOK_TARGET=Android scripts/world.sh build` builds the bundle with
  nobody signed in. The theater's screen has its own shader
  (`WirenookVideoScreen.shader`), because USharpVideo's does not compile for GLES3.
- **Post-processing** (PC only): a day and a night profile on layer 22, switched by
  `DayNight`. A switch in the hall of mirrors turns it off and on for whoever presses
  it, to compare an avatar with and without it.
- **What it asks to draw** (`Wirenook.World.Editor.WorldChecks.Census`, 9 December):
  1196 mesh renderers as the world starts, 149 of them words, 90,503 triangles, 124
  materials in 220 kinds of mesh and material (what GPU instancing draws in one go),
  and 4 realtime lights, 1 with shadows. Words are a mesh each and are not instanced.
  These are counts from the scene, not a measurement in a client: the frame rate on
  Quest with 48 post islands in view is still to be seen.

## Couplings with the site

Some pages are in one and missing from the other, on purpose:

- Only in the world: the tests, the range, the grill's island, the winter cabbages.
- Only on the site so far: `/guestbook/`, `/style/` (press kit),
  `/apartment/`, `/webring-widget/`, `/cohost/`. Each could become an island, or
  stay a page the world only hints at.
- The seized page has no link back on the site, and no way back in the world.
- `/attendee-guide/` stands beside the spawn, where a big event arrives. Its steps are
  in the page's words; the page's screenshots are VRChat's and are not carried, so the
  steps that led into one end with a full stop instead of a colon.
- `/licenses/` is a board at the VRChat island's west end: the page's title and first
  sentence, the world's source, and whose work it carries under what terms. The credits
  are read from `CREDITS.md` as the world is built, so a line added there appears there.
- `/lazuli-aether/`, which the site lists nowhere, is behind the VRChat island's north
  row of stalls: its heading, its hello, and its button, which draws a blood type with
  the page's own weights for whoever presses it (`BloodType`).

## Open questions for Cassidy

- Text on the islands is the site's own titles and dates only. Any label beyond
  that needs your words.
- The theater has the player (USharpVideo, as in the apartment). It has no
  playlists yet, because `data/playlists.toml` on the site has no ids
  (see `docs/vrc-tv.md` there).
- Pearsall's 88x31 button is fetched from GitHub when the world loads, so the world
  does not carry a file we may not relicense. Whether VRChat's image loader
  accepts `raw.githubusercontent.com` without "Allow Untrusted URLs" needs a test
  in the client.
- The yard (`WorldBuild.Yard.cs`) is no longer built. Keep it, move it, or delete it?

# wirenook.net as islands

The world, rewritten in December 2026: every area is a page of wirenook.net, and
every page a room alone in its own sky. This file is the map: which page is which room,
and what is in it. How gates, halls, panels and mains work is in `docs/GATES.md`.
`docs/layout/LAYOUT.md` describes the town that came before; its rules on words, flicker
and seams still hold.

The generator is `Packages/net.wirenook.world/Editor/WorldBuild.*.cs`. The table of rooms
is `Plan` in `WorldBuild.Map.cs`, with the links everybody arrives to below it.

## The map

Where a room is depends on what has been dialled since; only the Index, the theater and the
tests never move. A *secret* room has no gate to it until somebody types its URL.

| Room | Page | What is in it | Code |
| --- | --- | --- | --- |
| Index | `/`, `/attendee-guide/`, `/webring-widget/` | the pylon over a window in the floor, the fire, a bench of tools, the guide, the poem | `.Site`, `.Tools` |
| Blog | `/blog/` and every post without a room | the library: a card for each post, reading tables | `.Shelves` |
| Board games, Steam, Goodreads, VNDB | `/blog/board-games/`, `/blog/reviews/…/` | a rack for each kind of review; a steam engine, heaps of books, an empty word box | `.Shelves`, `.Furnish` |
| Moloch | `/blog/moloch/` | a morning in Texas, its front page on a stand | `.Places` |
| Notice of seizure (secret) | `/adam-carpenter/` | the takedown | `.Places` |
| Cohost | `/cohost/` | two drums with the posts of the era on them, which spin when shoved (`Whirl`); the goat has the knife | `.Places`, `.Toys` |
| Press kit | `/style/` | a bench that gives a shape any surface, the brief, the palettes, the mark | `.Style` |
| Games | `/games/` | an arcade, a cabinet for each game, a claw machine | `.Corners` |
| Guestbook (secret) | `/guestbook/` | roadworks: the book is blank | `.Corners` |
| Licences | `/licenses/` | the world's credits, the packages' and the avatars' | `.Corners` |
| Theater | `/playlists/` (a draft) | the video player | `.Pages` |
| VRChat | `/vrchat/` | a stall for each package | `.Site` |
| Avatars | `/avatars/` | every public avatar on a pedestal | `.Avatars` |
| Tests, Range | `/vrchat/tests/`, `/vrchat/range/` (only here) | light rooms, mirrors, sounds; the contact tester's lanes | `.Site`, `.Range` |
| Утопия | `/arms-derby/`, `/omninet-elegy/` | the invitation, and the elegy behind it | `.Utopiya` |
| Lazuli (secret) | `/lazuli-aether/` | the button that draws a blood type | `.Places` |
| Yard (secret) | `/yard/` (only here) | somewhere to set down the tragedian's pieces | `.Yard` |
| Five plants (secret) | `/robots.txt`, `/blog/feed.xml`, `/blog/index.json`, `/llms.txt`, `/sitemap.xml` | power, water, translation, coherence, attention | `.Mains` |

A wall nobody can see runs round every room's edge, with gaps only at its gates.
`validate` walks the links everybody arrives to (`WorldChecks.Walks`), and fails if one
cannot be walked.

## How things are modelled

Everything that is not imported is built from a few forms in
`Editor/WorldShape.Forms.cs`:

| form | for |
| --- | --- |
| `Box` | a block; its edges are bevelled unless told otherwise |
| `Lathe` | anything turned: columns, balusters, lamps, table legs |
| `Sweep`, `Course` | a moulding along a line, or round a rectangle |
| `Tube` | anything bent: handles, piping, branches |
| `Cushion`, `Loaf` | anything stuffed |
| `Flame`, `Foliage`, `Trunk`, `Conifer` | what they say |

Rules that came out of looking at it:

- Every form is closed. A solid with a side missing shows its inside as soon
  as somebody lies it down or puts their head in it.
- Round things are shaded round (`Smooth`). Stone, ore and far hills keep their faces.
- Trim is `Painted` or `Metal` (`Finish`); only wood and cloth have the pixel grain.
- No two faces closer than 2 cm in one plane unless one is lifted.
  `world.sh validate` finds them, and this says which faces they are:
  `scripts/unity-batch.sh Wirenook.World.Editor.WorldSurfaces.Explain "<part of a path>"`
- What there is a lot of has two levels of detail (`WorldKit.Levels`): the gates and the sofas.

The gates are in `WorldBuild.Arch.cs`. A `Style` names its crown (`Crown`) and its columns;
the rest of the stonework is shared.

## The bench of tools

Panels and plants open to contact tags, which an avatar may or may not send. So that
nobody is left out, what is on the bench beyond the Index's fire sends them too: the
torch (fire), a creamsicle (cold, and food), a mallet, scissors, a paintbrush, a fan and a
watering can. With a head, that opens everything. Nothing says so.

## The sky

- **Sky and night.** `Shaders/WirenookSky.shader`: the site's blue by day, the press
  kit's night stage by night, a sea of cloud below the horizon. A room can have a sky of
  its own (`Skies` in `WorldBuild.Sky.cs`). `DayNight` sets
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
- **Winter cabbages.** `WinterCabbage`: three Calabi–Yau manifolds, degrees 3 to 5, high
  and far out where nobody walking can reach. Their shape is the Coherence Works kit's
  (`Manifold.cginc`): all four dimensions are in the mesh, and the shader turns it through
  the one that cannot be seen. `WirenookCabbage.shader` lacquers them with this sky.
  - Stare at one for 2.5 s and it dithers away.
  - Once it has been seen, it vanishes the moment it is not drawn.
  - Within a few metres it hums a dial tone: a landline with power and no line.
  - Touching one calls `touchedEvent` on `touched`, which is not wired to anything yet.
  - While Coherence is cut, fourteen more are in the rooms.
- **The large things.** `WirenookMonolith.shader`, after the idea in tokioflo's video loops:
  a cluster of tall boxes whose faces are cut into thin columns, each drawn as one sample of
  the sky behind it, pulled down its whole height, and dealt again a few times a second. Their
  tops fade into the sky. One cluster is there for 47 seconds in every eleven minutes. Four
  more are while Attention is cut.
- **Fog.** `WirenookFog.shader`, in the rooms listed in `Fogs` (`WorldBuild.Weather.cs`). On
  PC, twelve steps through a box of moving noise, stopped by the depth of what is in it; on
  Quest and in mirrors, four flat sheets. It is ours, and not from the VRCLV Fog pack.
- **Wind.** `WorldArt.Wind` makes a 24-second loop of filtered noise in gusts, and
  everyone hears it everywhere, quietly.

- **The quantum bunny.** `Quantum`: a small dithered bunny that is only ever where
  somebody last saw it. When nobody's eyes, camera or mirror has it in view, it moves
  to one of six spots in other rooms. Keeping it in one place takes a watcher.

## Plants

`Plants` in `WorldBuild.Furnish.cs` puts a few pots round the edge of each room in its table,
wherever nothing solid stands and no gate opens, so a room that changes finds them new
places. They are leaves only: the press kit says never flowers.

## Themed islands

A post that the site prints in a theme of its own gets that theme on its island too.
`scripts/site-pages.py` copies each post's `theme` into `Spec/site.json`, along with
the furniture of a broadsheet's front page (its `newsprint-head`).

- **fake-news** (`/blog/moloch/`): a newsprint floor, the front page on a stand
  (nameplate, motto, folio line, headline, deck, byline, as the post gives them), and
  loose pages that blow across every couple of minutes. Everyone sees them at the same
  time. The seizure notice behind the theater, `/adam-carpenter/`, is the same story.
- **cohost** (the posts in `content/blog/cohost/`, which the site prints in
  `assets/cohost.css`). The site's blog feed drifts into cohost's look and out again over
  `blog.archiveFade` (8) posts at the era's ends (`layouts/partials/blog/drift.html`), and
  in the library each card has a plate behind it that blends the same way. The site's feed
  counts reviews too, so the ramp lands a little differently. `ArchiveFade` in
  `WorldBuild.Pages.cs` follows hugo.toml by hand.
- **lancer** (`/arms-derby/`, `/omninet-elegy/`, `static/lancer/utopiya.css`): the pages'
  black, with a grid underfoot that stays still, and on the wall behind the page a grid that
  drifts as the page's background does. The page is a black panel with its crimson heading and
  the grey block of the invitation, in the page's own words and colours, unlit. The back of the
  wall carries the elegy's heading and its first word. The site lists the elegy nowhere either.
  The grid is drawn here, not copied: the site's `grid-bg.png` is GPL-3.0, derived from
  COMP/CON.

## Which posts

The site can be read dry. `scripts/site-pages.py --mode` takes the same choice here, and one between:

| Mode | What is carried |
| --- | --- |
| `mild` (as it is now) | everything without `angst` among the `labels` in its front matter |
| `wet` | everything |
| `dry` | only what the site marks `dry` |

A post's `labels` and `author` are copied into `Spec/site.json`; nothing in the world shows the author yet.
Run `site-atlas.py` and a rebuild afterwards; the racks lay themselves out for however many
there are.

## Performance

- **Rooms.** Only the room somebody is in is drawn, or the hall; two where a straight bridge
  joins them (`Islands.Show`). Its lights go with it, point light volumes included, so an
  avatar's shader goes through no more than a few.
- **Culling.** `WorldBuild.Cull` gives each compact cluster in a room (16 m or
  smaller) an LOD group that stops drawing it below 1.5% of the screen's height. That is
  about a metre at sixty metres. Things that act on being seen, mirrors and the video player
  are left out.
- **Light.** Light probes sit on a grid of about 10 m over each room, at foot and head
  height, with finer grids in the light rooms. Baked light volumes are only in the volume
  room and the darkroom. Point light volumes (`FireLights`) at the campfire and at whatever
  glows give their colour to avatars whose shaders read light volumes.
  `scripts/world.sh bake` measures the baked ones.
- **Quest.** `WIRENOOK_TARGET=Android scripts/world.sh build` builds the bundle with
  nobody signed in. The theater's screen has its own shader
  (`WirenookVideoScreen.shader`), because USharpVideo's does not compile for GLES3.
- **Post-processing** (PC only): a day and a night profile on layer 22, switched by
  `DayNight`. A switch in the hall of mirrors turns it off and on for whoever presses
  it, to compare an avatar with and without it.
- **Size.** On 12 December the bundle is about 40 MB, on PC and on Quest.
  The limit this world keeps to is 100 MB, and 200 MB is the most there is. The yard is the
  first thing to go; the rest of the order is at the end of `docs/GATES.md`.

## Couplings with the site

Some pages are in one and missing from the other, on purpose:

- Only in the world: the tests, the range, the yard, the winter cabbages.
- Only on the site so far: `/apartment/`.
- The plants stand at addresses the site uses for files.
- `/attendee-guide/` stands beside the spawn, where a big event arrives. Its steps are
  in the page's words; the page's screenshots are VRChat's and are not carried, so the
  steps that led into one end with a full stop instead of a colon.
- `/licenses/`: the world's credits are read from `CREDITS.md` as the world is built, so a
  line added there appears there. The packages' and the avatars' come from `Spec/credits.json`,
  which `scripts/site-credits.py` writes from their repositories.
- `/style/`: the brief and the palettes are the page's own (`data/press_kit.toml`).
- The lojban is the site's (`data/translations/jbo.toml`). It only has to look like a language
  nobody in the room reads, so nobody who speaks it has been asked.

## Open questions for Cassidy

- Text in the rooms is the site's own titles and dates only. Any label beyond
  that needs your words.
- The theater has the player (USharpVideo, as in the apartment). It has no
  playlists yet, because `data/playlists.toml` on the site has no ids
  (see `docs/vrc-tv.md` there).

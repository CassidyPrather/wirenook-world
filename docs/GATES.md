# Gates, halls and what is behind the walls

The plan for the second half of the islands rewrite (12 December 2026), from Cassidy's
notes on the first. `docs/ISLANDS.md` is the map; this is the machinery.

## The idea

Each page is a room alone in its own sky. No room sees another, unless a straight
bridge is laid on purpose for the view. That keeps a headset drawing one room at a time,
and lets a room have a sky of its own (a morning in Texas) that its neighbours never see.

- **Tiles.** The map is a grid of 8 m tiles. A room is so many tiles by so many; its
  *territory* is two tiles more on every side. Territories never overlap.
- **Gates.** A gate stands in the middle of one tile of a room's edge, under a lintel that
  says the whole URL it goes to. The default is a marble arch.
- **Ways.** Gate, one tile of open bridge, one tile of *vestibule* (a little house with a
  baffle wall in it, so you never see through), then a hall of as many tiles as it takes,
  then the same again the other way round. All in the style of the gate that asked.
  Between two rooms marked `open`, in line and next to each other, the way is a straight
  open bridge and both are drawn.
- **Where you are** is worked out from where your head is, every frame, from nothing else:
  a room, a hall, or *offstage*. So teleporting, respawning or an avatar that walks
  through walls can't confuse it.
- **The shell.** A box round wherever you are, drawn in the colours of the sky, hides
  everything beyond it, other visitors included. It marks the stencil where it shows, resets
  the depth there so that things in the sky can be drawn at their true distance, then puts
  its own depth back.
- **Offstage** is out of bounds: a head through a hall's wall, or somebody flying off the
  map. The shell goes away, every room is drawn where it really is, and so is what keeps
  it all up.

## Dialling

Some gates lead nowhere yet. In every room one of them has a panel in its right pier
(a room with no gate to spare has the panel in the last of those it has). Break into it
and there is a line to type a URL on. `Islands.Dial` then:

1. finds the room with that URL (a post's URL is the blog's, unless the post has a room);
2. finds it a gate that is free;
3. if the room is linked to nothing and nobody is in it, moves it next to the gate that
   asked; otherwise looks for a way from here to where it is;
4. lays the hall by breadth-first search over free tiles, keeping politely clear of the
   tiles other gates would need;
5. failing that, rearranges: takes up whatever nobody is in or on the way to, and looks
   for somewhere to put all of it back with the new link in it. That is done a little
   each frame, for as long as a few seconds;
6. or, if there is no way, refuses: the leaves part, a bridge reaches out, finds nothing,
   comes back, and the gate shuts. It says nothing.

The map, who is linked to whom and the halls' turns are synced. Everything else is made
from them on each client, when it is needed. The build runs the same code to lay out the
world everybody arrives in. Rooms nobody has linked are parked off the map, 400 m up.
`scripts/unity-batch.sh Wirenook.World.Editor.WorldMap.Try` dials at random a thousand
times and says how often it was refused and how long it took.

Secret rooms have no gate leading to them until somebody types the URL:
`/adam-carpenter/` (read the Moloch post), `/guestbook/`, the yard, and the plant rooms.

## Panels

What opens a panel suits its room, and is one or two of the published contact tags. Nothing
says which. `Technician` opens any of them; `GameMaster` opens and shuts them. They shut
themselves after four minutes.

| Style | The panel | What opens it |
| --- | --- | --- |
| marble | a slab | `Cold` or `Freezer`, then within forty seconds `Damage`, `DamageBlunt` or `Weapon` |
| library | wood, with a dead candle on a bracket | `Fire`, `Hot` |
| porch | wind chimes | `Wind` |
| seized | evidence tape | `DamageSharp`, `Weapon` |
| cohost | a face | anything `Consumable` |
| works | an electronic lock | `Water`, `Wet` |
| velvet | a painted keyhole | `Brush`, `Dye` |
| utopiya | a scanner | `Head` |

`WorldBuild.Panels.cs` builds them; `Console.cs` is the screen. For anybody whose avatar sends
no contacts, the torch and the bench of tools by the Index's fire send all of these
(`WorldBuild.Tools.cs`); the scanner only wants a head.

## Mains

Halls carry lines from five plants, which are rooms at the addresses of the site's own
machine files. Not every hall carries every main (`Style.Mains`), and a line goes dead
when its plant does. The machines are from the Coherence Works kit,
[`net.wirenook.coherence`](https://github.com/CassidyPrather/wirenook-assets/blob/main/Packages/net.wirenook.coherence/README.md),
or are built with it.

| Main | Plant | Its weak spot | While it is out |
| --- | --- | --- | --- |
| Power | `/robots.txt` | the open cabinet: `Water`, `Wet` | lamps and whatever glows go dark |
| Water | `/blog/feed.xml` (it is a feed) | the taped pipe: `Cold`, `Freezer` | puddles come up through every floor |
| Translation | `/blog/index.json` | the drums of type: `Brush`, `Dye`, `Fire` | words, cards and URLs are in lojban |
| Coherence | `/llms.txt` | the witness's line of sight: `Hand`, `Head`, `Shield` | the picture stops agreeing with itself, and winter cabbages come indoors |
| Attention | `/sitemap.xml`, with a model of the map as it is now | the dish: anything `Consumable` | the statues that watch you turn their backs, and four more large things stand in the sky |

Each breaks for everybody, and mends itself after one or two minutes. `Mains.cs` follows
the five checks and sets two shader globals, `_UdonFaults` (power, water, translation,
attention) and `_UdonIncoherence`, from which the world's shaders do most of the rest. For
anything else, `WhenCut(main, thing)` and `WhenWhole(main, thing)` in
`WorldBuild.Mains.cs` show a thing only while a main is out, or only while it is not.

## Lojban

The lojban is kept in one place, the site's `data/translations/jbo.toml`.
`scripts/site-pages.py` copies what the world needs to `Spec/jbo.json`, and
`scripts/site-atlas.py` letters the cards in it. `WorldKit.Words` looks each text up as it
writes it, and where there is a translation writes that too. A title with no translation is
quoted the way lojban quotes foreign names. Words with neither (the long texts) stay as
they are.

## What gets cut first if the download gets big

In this order, from 100 MB: the yard; the second cloud sky; the marble's normal maps;
the largest textures from 1024 to 512.

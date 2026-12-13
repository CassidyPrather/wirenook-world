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

Some gates lead nowhere yet. Somewhere near each is a panel that can be broken into (with
the things in `net.wirenook.contacts`), and behind its cover a field to type a URL in.
`Islands.Dial` then:

1. finds the room with that URL (a post's URL is the blog's, unless the post has a room);
2. finds it a gate that is free;
3. if the room is linked to nothing and nobody is in it, moves it next to the gate that
   asked; otherwise looks for a way from here to where it is;
4. lays the hall by breadth-first search over free tiles;
5. or, if there is no way, refuses: the bridge reaches out, finds nothing, comes back,
   and the gate shuts.

The map, who is linked to whom and the halls' turns are synced. Everything else is made
from them on each client, when it is needed. The build runs the same code to lay out the
world everybody arrives in. Rooms nobody has linked are parked off the map.

Secret rooms have no gate leading to them until somebody types the URL:
`/adam-carpenter/` (read the Moloch post), `/guestbook/`, the yard, and the plant rooms.

## Mains

Rooms and halls carry pipes and wires from plant rooms, which are the site's own machine
pages:

| Main | Plant | When it breaks |
| --- | --- | --- |
| Power | `/robots.txt` | lamps and signs go out |
| Water | `/blog/feed.xml` (it is a feed) | fountains stop |
| Translation | `/blog/index.json` | every word turns to lojban |
| Coherence | `/llms.txt` | the picture stops agreeing with itself |
| Attention | `/sitemap.xml`, with a model of the map as it is now | nothing is being watched, so what must not be watched comes out |
| Hush | under everything; it drains noise | the noise comes back up |

## What gets cut first if the download gets big

In this order, from 100 MB: the yard; the second cloud sky; the marble's normal maps;
the largest textures from 1024 to 512.

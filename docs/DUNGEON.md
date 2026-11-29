# The dungeon: what it is and how to get through it

Spoilers, all of them. The dungeon is north of the plaza. It exists to put
every part of the skill checks library (in `net.wirenook.contacts`) to use; each puzzle below says which.
It is built in `Editor/WorldBuild.Dungeon.cs`.

There is not a word in it. Each puzzle says what it wants by what it is:
a key in ice, a crucible with a band marked on its gauge, a gizmo throwing
sparks, a ring with three figures over it. The names below are this
page's, not the dungeon's.

Meant for three or four people, playable by up to eight. Room A's puzzles
can each be done by one person; room B's need more than one. Two people can
finish it with the scarecrow's help; one person cannot without the master
key.

## What to bring

The world's own tools, each where it belongs. The dungeon hears the traits
it wants (fire, cold, water, wind, the technician's, the blows) from the
world's tools alone: a contact tester or a weapon on an avatar does
nothing in here, and the contact lab's kiosk gives a tag that stays in the
lab (it is put down on leaving the lab, and again at the dungeon's door).
What an avatar still brings is its body: the ring counts `Torso`.

| Thing | Tags | Where it lives |
| --- | --- | --- |
| Torch | `Fire`, `Hot`, once lit | in a stand by the campfire, north-west of the plaza. It starts unlit: hold its head in the campfire (or the lab's fire, or another lit torch) and it catches. Water, wet, cold or freezer puts it out. |
| Ice lolly | `Cold`, `Freezer` | in the cart on the plaza's south-west side |
| Watering can | `Water`, `Wet` | on a stump by the well in the garden, south of the package street |
| Paper fan | `Wind` | on the tea table in the garden's gazebo |
| Wrench | `Technician` | on the workbench in the workshop against the dungeon's front, east of the door |
| Mallet | `Damage`, `DamageBlunt`, `Weapon` | on the anvil in the workshop |

There is one of each, and a second torch behind the cracked wall in room B.
A tool left lying anywhere but its home for two minutes goes back there by
itself, so the next group finds it; a torch that goes home goes out.

## The way in

**The planks.** The door is boarded up. Nothing says so, but the torch
by the campfire lights in the fire, and the planks are wood: hold
`Fire` or `Hot` to them for five seconds and they burn away for good.
Stop early and they smoulder out slowly; water (`Water`, `Wet`) puts them
out faster.
*Shows: a requirement of one tag from a group, a cancel tag, drift, latch.*

## Room A: three puzzles, one person each

A lamp over the inner door lights for each one done. All three, and the
door rises.

1. **The key in the ice** (west wall). A key in a block of ice. `Fire` or `Hot`
   for six seconds thaws it. `Cold` or `Freezer` undoes the work at three
   times the speed, and left alone it refreezes, slowly. Once thawed it
   stays thawed.
   *Shows: cancel beating advance, idle drift downwards, latch.*

2. **The crucible** (east wall).
   Heat (`Fire`, `Hot`) raises the upper bar; it sinks by itself, and cold
   or water sinks it fast. Between the two green marks (55% to 80%) the
   lower bar fills; outside them it empties in a second. Keep the heat
   between the marks for four seconds: heat, take the torch away before the
   upper mark, put it back before the lower one.
   *Shows: a check with no latch that drifts at both ends, a second check
   fed by a signal that is a range of the first, a check that is only time
   spent in a state.*

3. **The lock** (north wall, left of the door). A lock with a small
   eye. The wrench
   held in it opens it in five seconds at dead centre, more slowly towards
   the edge, and not at all at the very edge; let go and it winds back
   fast.
   *Shows: a custom tag, a small receiver, proximity scaling the rate.*

## Room B: three puzzles, more than one person

A wall down the middle keeps the two braziers out of each other's reach.

4. **The braziers.** Two, one each side of the wall. `Fire` or
   `Hot` lights one in a second and a half; it goes out less than two
   seconds after the flame leaves. Both must be alight at the same moment.
   Two people with a flame each: the camp's torch, and the second torch,
   behind the cracked wall (below), lit from the first. Once both have burned
   together it is remembered, and they may go out.
   *Shows: a check with no latch and a fast fade when complete, a third
   check fed by two signals, latching the fact that two things were once
   true together.*

5. **The gizmo** (north wall, left). It throws sparks until it is mended,
   which is how it says it runs hot. It needs a `Technician`
   and it needs cooling (`Wind`, `Cold` or `Freezer`) at the same time,
   and it needs them from two different sources: one person carrying both
   tags is not enough. Eight seconds. A person with the wrench and another
   with the fan or the ice lolly.
   *Shows: several groups all needed, counting sources instead of tags.*

6. **The ring** (north-east), with three small figures over its gauge.
   Three people standing in the ring for three seconds: it feels the `Torso` sender every avatar has.
   This is the one puzzle an avatar's own contacts solve.
   For two people there is a scarecrow in the south-east corner of the
   room that can be carried into the ring; it has a `Torso` too.
   *Shows: avatars' standard contacts as the way in, a big receiver where
   being there is enough, counting people.*

All three, and the vault door rises.

**The cracked wall** (east wall, half way along). Not one of the
three. A stretch of wall cracked from top to bottom. Three seconds of
`Damage`, `DamageBlunt`, `DamageSharp`, `Weapon` or `Projectile` from the
world brings it down: the mallet from the workshop. An avatar's own weapons
do nothing to it. The
seconds need not be in one go; what is done stays done. Behind it is a
store with a spare torch on a plinth: the second flame the braziers want.
*Shows: a check that never drifts, so that work adds up between visits;
a check that hears its tags from the world's senders only.*

## The wings: two puzzles nobody has to do

Room A has a doorway in each side wall, to a garden in the west and a hall
of lanterns in the east. Neither wing is on the way to the vault.

7. **The garden** (west wing). A planter with a shoot in it. `Water` or `Wet` grows a beanstalk in six seconds: the watering
   can from the garden's well. `Fire` or `Hot` burns it back three
   times as fast. Left alone it neither grows nor shrinks. Grown, it bears
   a glowing fruit and stays grown.
   *Shows: a check that keeps what it has when left, with water as the
   work and fire as the undoing: the planks' rule turned round.*

8. **The dust** (east wing, the lantern hall). A heap of it on the north
   wall. `Wind` for two seconds blows it off for good: the paper fan. It is not needed for anything; under it is a
   niche with the next puzzle in small, three little lanterns from smallest
   to largest with the smallest one lit.
   *Shows: a check that only uncovers something.*

9. **The lanterns** (east wing). Three lanterns of
   three sizes on plinths along the east wall, set out middle, small,
   large. Each lights under `Fire` or `Hot` in a second and a half, but
   only once the next smaller one burns; fire held to the wrong one does
   nothing at all. A lit one is another lantern altogether, its glass
   burning; lit, they stay lit.
   *Shows: a check that takes another check's completion as one of its
   own requirements, chained three long.*

## The hoard

The vault's west wall has two lamp sockets high up and nothing under them
but brick, and a trail of gold dust on the floor before it. One lamp
lights for the beanstalk, one for the largest lantern.
Both, and a slab of that wall rises: the hoard is behind it. A chest
opens as the door does; there is gold, and the carrot crown, which can be
carried out.

## After the dungeon

The crown carries a contact tag of its own, `Crown`. Held up to the
Stanford bunny's head on the plaza for a second, it is the bunny's: it
wears a large one from then on, with a glow behind its head. Nothing says
so. The master key takes it off again; the lever in the vault does not
reach it.

## The vault

The golden spatula, on its plinth in a glow, throwing sparks. It can be
picked up and carried out. And a red lever, which says what it does when
pointed at (VRChat's own words over anything that can be used). It resets every
check in the dungeon, the planks, the wings and the hoard's door included.
Anyone can pull it; each check's owner does the resetting. (The spatula and
the crown, if somebody carried them off, stay where they were left.)

## The master key

For whoever is running the game. A golden carrot lying on the ground behind
the VCC listing board beside the avatar hall's gateway, at the west end of
the package street. It carries `GameMaster`. So does a tragedian's
skeleton key (net.wirenook.adventure-tools); the dungeon hears that tag
from avatars as well as from the world.

Touch it to any puzzle, door or the grill: a check that is not complete
becomes complete; one that is complete is reset. Doors have their check at
handle height on the south side. Touching the planks with it opens the
dungeon; touching them again boards it up.

The key does not work on the crucible's heat, the braziers themselves or
the campfire, which are states and not achievements. For "both at once" its
check is at the south end of the dividing wall, at hand height.

## Late joiners and leaving

Every check syncs four values when its rate changes and nothing else
(see the contacts README, under skill checks). Someone who joins half way finds burnt
planks burnt, open doors open and a half-thawed block half thawed and
still moving. Tools are synced pickups. If the person who owns a check
leaves, VRChat hands it to someone else, who carries on from the last
values with the contacts they see.

## What has been tested

By `scripts/test-playmode.sh`, in ClientSim, with the world's own senders:
the torch starting unlit, burning nothing until the campfire lights it,
staying lit out of the fire and going out in water; every receiver in the
dungeon that carries a trait taking world contacts only; leaving the
contact lab putting the kiosk's tag down; a tool left lying going home;
the planks burning and staying burnt; water not bringing them back; the
master key completing and resetting them; cold beating fire on the ice;
two braziers needing to burn at once, and that being kept after they go
out; the ring refusing two and accepting three (two loose `Torso` senders
and the scarecrow); the gizmo refusing one source with both tags, refusing
the wrench alone, and advancing with wrench and fan; the lock going slower
off centre.

Also tested: the crucible (straight through the band is not enough; fed
and starved between the marks it completes), the inner door rising when
the three puzzles of room A are complete, its three lamps, and the lever
putting everything back.

And the wings: fire on the largest lantern doing nothing while the others
are dark, the fan blowing the dust off the niche, the three lighting smallest first and staying lit; water
growing the beanstalk, fire burning it back with the water still there,
the fruit, the first lamp over the hidden door, and the slab of wall and
the chest's lid both moving once the garden and the lanterns are done.
And the bunny: a torch does not crown it, the crown does. And the
cracked wall: fire does nothing to it, the mallet's work is kept between
two blows, it falls, and the torch behind it, lit at the campfire, lights a
brazier.

Not tested: the vault door (it is the inner door's code with other
checks), and anything with a real avatar or a second real player: that an
avatar's tester really is refused (ClientSim has no avatar contacts; the
test reads how the receivers are set), that a player walking out of the
lab really fires the trigger, and that a respawned tool really lands home
for everyone. Nobody has walked through it.

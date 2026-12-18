# The range: how the contact tester is used, shown without words

Research notes for the tester's tutorial area (2026-12-08). The "shooting
gimmick" is the **Wirenook Contact Tester** from `net.wirenook.contacts`
(`Editor/Kit/ContactsBuild.Tester.cs`: ammunition and pouch about line 470,
`TriggerLayer` about 518, `ShotLayer` about 567; README "Tester"), carried
by `cass-contacts` and `wirenook-contacts`. It has nothing to do with the
Finger gun gesture, which only changes the face.

## How it is used

1. Radial menu **Contacts → Tester → Tester**: the tool pops into the right
   hand (0.28 s), a pouch onto the right hip. Six rounds, pips on its back.
2. Optional: **Head** (touch effects), **Shot** (Dart, Floater, Lob; darts
   by default).
3. Aim with the right hand; only the wearer sees the landing mark.
4. **Right fist with the trigger pulled fires one shot** (since 17
   December: 90 % of the trigger, held 0.06 s; ThumbsUp no longer fires).
   Holding it does no more: let go to fire again. The menu's **Fire** button is for
   controllers that never make a fist.
5. Dart: 18 m/s to the ray's hit (30 m), sticks 2.5 s; `Projectile, Damage,
   DamageSharp`. Floater: 2 m/s ahead up to 12 m, pops; `Projectile, Water,
   Wet`. Lob: arcs 1.4 s to the wearer's floor level 7 m ahead; `Projectile,
   Damage, DamageBlunt`.
6. Empty: the mark goes, a pull clicks, the pouch pulses.
7. Reload: push either end of the tool into the pouch or any `Ammunition`
   sender. One dip fills it (since 17 December; it took six).

## What people get wrong

- A finger gun (only a face), not a fist.
- Holding the fist for automatic fire.
- Two different "Fire" entries (a Head and a button).
- Reloading is hidden (it took six dips until 17 December; one now).
- With nothing behind a target the ray misses and the mark floats 30 m off.

## The tutorial, as built

Five stations in a row, each a loop played by a ghost mannequin over a
lane with a target, a backstop behind every target. Pictures are the menu's
own icons (`net.wirenook.assets/Icons/`): `contacts`, `tester`,
`tester-shot`, `shot-dart`, `shot-floater`, `shot-lob`, `tester-fire`,
`trait-ammunition`.

1. Take it out: the menu path pressed, the tool and pouch pop in.
2. Fist, not finger gun: a finger gun does nothing; a fist fires.
3. Release to fire again: three open-and-close rhythms, three shots.
4. Reload: empty click, one dip into the pouch, the pips fill. (Built when it took six dips; the station needs redoing to match.)
5. Shot types: dart to the board, floater drifting, lob to a floor ring.

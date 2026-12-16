# Room 6 - Cafeteria

The facility's lunch hall. Three guards are eating lunch, one of them right by the exit. The alien swallows
the kitchen cat and turns into an alien cat with the cat's powers (pounce up high, honk). Its first cat trick
ends the lunch break: the guards jump up and start patrolling. Then the alien sets off a chain: it honks the lunch
horn so every guard lines up for food, right under the heavy tray rack hanging from the ceiling. Then it
grows heavy on the rack's hook, and the rack comes down on the whole line at once.

## Map
![Room 6 top-down map](room6_map.png)

Top view, with the camera at the bottom. The alien comes in from Room 4 through a door in the left wall,
at the top left. The kitchen is at the bottom left, nearest the camera. A low wall with the serving counter on
its hall side separates it from the hall; the kitchen door is at the right end of the counter. A ceiling rail
runs above the lunch line, the tables are at the top and on the right, and the exit is in the right wall, at
the bottom right. The camera is the same as in every other room. The rail stops short of the left wall so it
doesn't hide the door, and the line guard eats at a table to the right of the rail.

## The chain (5 actions, each one needs the one before it)

| # | Action | Abilities | What the player has to understand |
|---|--------|-----------|-----------------------------------|
| 1 | **Get the cat.** The guards sit eating, facing their tables (they still see what is in front of them). Walk down the left side and in through the kitchen door at the right end of the counter. The cat sleeps on top of the 2.7 m pantry. Shrink, jump up, press E. The alien turns into an alien cat. | Shrink (light gravity: a higher jump), swallow (E) | The cat is too high at normal size. Shrinking makes the jump higher. Swallowing an animal gives its power (like the lighter, magnet and so on in earlier rooms), and here you can see it: cat ears, stripes, whiskers, paws and a wagging tail. |
| 2 | **Pounce onto the ceiling rail** (4.4 m). From the kitchen doorway press F. It's the first cat trick: *"MRRRAOW?!"* After a startled second the guards jump up from lunch and start their patrols (the line guard walks back and forth in front of the line, the hall guard loops around the right tables, the exit guard stands up by its stool). | Cat: pounce (F) | Nothing reaches the rail with a jump, not even when shrunk. A cat jumps onto high places, and the F badge ("Pounce up") shows where it will land. Any cat trick (pounce, honk or hop) is noisy: from now on the hall is patrolled, but up on the rail nobody sees you. |
| 3 | **Honk the horn.** A big bulb horn stands on the rail near where the pounce lands. Next to it press F ("Honk the horn"). *HONK HONK! Lunch time!* | Cat: honk (F) | One clear thing to do: the horn calls every guard (the exit guard too) to the three lunch-line spots under the rack. They wait there for 12 s. The horn is up on the rail: only the cat gets to it. |
| 4 | **Grow heavy on the hook.** Walk along the rail to the yellow hook plate above the middle of the rack and grow (Up arrow, to 80% or more). The rack drops and knocks out everyone under it for 14 s. | Grow (heavy gravity) | The rack hangs from the hook. A "↑ Grow heavy on the hook" badge shows up next to it. At normal size the hook holds the rack. Timing: wait until all three guards stand in line (honk again if one is missing). |
| 5 | **Walk out.** Shrink back, drop off the rail, cross the hall and leave through the exit. | Move, size | The exit guard was also in the line, so the door is free. Hurry: after 14 s they stand up and go back to their posts. |

## Why it works (and only this way)
- **The exit guard** (fast, wide view) sits (later stands) in a walled alcove with its back to the exit door.
  There is no way around it or behind it. Only the lunch horn moves it away.
- **The guards don't know the cat is the alien.** With the cat in its belly the alien looks like a cat, so
  being seen doesn't catch it. A guard that sees it gets annoyed ("Hey! Shoo, cat!") and runs after it (faster
  than it walks, around the tables), and only grabbing it (a touch) catches it. Out of sight for 2.5 s, or up
  somewhere it can't reach (the rail, a counter), the guard gives up, looks around and goes back to its patrol.
  The exit guard doesn't leave its door: it steps at most 1.3 m out after the cat, enough to grab a cat trying
  to slip past it. Without the cat, the alien is the alien again: seen means caught.
- **Lunch first, patrols later:** while the guards eat, getting to the cat is calm. The first cat trick ends
  that, so the cat's powers come with a price: the second half is played with patrolling guards.
- **The rail** is the only way to reach the horn and the hook. Every jump (any size, from the floor or the
  counter) is too short. Only the cat's pounce gets there.
- **The horn** can only be honked from the rail (from the floor it's far overhead), and only by the cat.
- **The rack** drops only from the hook, with the alien heavy (80%+). If it drops with nobody under it, it
  knocks out nobody ("Nobody was under it...") and goes back up after 16 s, so the player can try again.
- **The kitchen's wall to the hall** is low (1.3 m, behind the counter), with an invisible wall above it: the way
  in is the kitchen door at the right end of the counter. A pounce never goes through a wall: from inside the
  kitchen, F is a hop.
- **Getting caught** at any point sends the player back to the checkpoint at the room's door.

## Before and after
| Before | The line | After |
|--------|----------|-------|
| ![before](room6_before.png) | ![line](room6_lineup.png) | ![after](room6_after.png) |
| The guards eat lunch (two at the tables, one on a stool by the exit). The rack hangs high, the cat sleeps on the pantry. | The horn honked: all three guards wait under the rack, facing the counter. The alien cat stands on the hook. | The rack is on the floor and the whole line is knocked out under it. The way to the exit is clear. |

| A guard at lunch | The alien cat |
|------------------|---------------|
| ![seated guard](room6_seated.png) | ![alien cat](room6_alien_cat.png) |

![The alien cat next to the lunch horn on the rail](room6_horn.png)

## Look
- The same cartoon style and toned-down pastel colors as the other rooms. The floor is a mint and cream
  cafeteria checker, the walls are the same rounded walls as in Rooms 3 and 4.
- Props (Blender, `cafe.py`, in Assets/Art/Models/Props):
  - ServingCounter: glass sneeze guard and trays of peas, mash and sauce.
  - CeilingRail: a steel beam with yellow edges, hung from the ceiling.
  - TrayRack: a steel frame full of colored trays, a pudding and pots.
  - LunchHorn: a big bulb horn on a stand (a red rubber bulb and a brass trumpet). It squashes when honked.
  - Cat: an orange tabby, curled up.
  - Pantry: cans and sacks, with a cushion on top.
  - Stove, Sink.
  - CafeTable: a table with benches and lunch trays.
  - Vending, TrashBin, MenuBoard, Plant, Stool.
- The alien-cat look (Blender, `catlook.py`, Assets/Art/Models/AlienCatLook.fbx): ears, stripes, nose,
  whiskers, paws, a cream belly patch and a tail, lined up with the alien model. CatLook (on the player) shows it
  while the cat is in the belly, hides the alien's leaf ears and hands, and wags the tail.
- Seated guards: the guard sits a little higher (on the bench) with its legs forward under the table.
- The materials are in Assets/Art/Materials/Props (Cafe*) and Assets/Art/Materials/Room06 (R6_*).

## On screen
- Key badges only:
  - E over the cat.
  - F "Pounce up" over the landing spot on the rail.
  - F "Honk the horn" over the horn.
  - ↑ "Grow heavy on the hook" at the hook.
- Short toasts: "Hey! Shoo, cat!" (a guard starts chasing the cat; at most every 6 s), "MRRRAOW?! The guards jump up from their lunch..." (the first cat trick), "HONK HONK! Lunch
  time!" (the horn), and the number of guards knocked out (the rack).

## Tuning
- The layout is built by AgentScripts/BuildRoom06.cs. The art goes on top with AgentScripts/DressRoom06.cs.
  Run both, in this order:
  `unity command script run --file AgentScripts/BuildRoom06.cs --entry BuildRoom06.All`
  `unity command script run --file AgentScripts/DressRoom06.cs --entry DressRoom06.All`
  The layout covers the kitchen, pantry, counter, rail, rack, horn, line spots, tables, guards, alcove and exit.
- **CatPower** (on the player in Core.prefab): honk reach, pounce range and rise, apex height, hop height.
- **LunchHorn:** line spots, how long the guards wait (12 s).
- **LunchBreak:** the seated guards, how long they stare before getting up (1.2 s), the message.
- **Each guard, Seated At Start / Stand Spot:** sits at the start, and where it steps to when it gets up. Its
  post from then on is the last point of its patrol.
- **Each guard, The Alien Cat:** catch reach (0.9 m), chase speed (1.5x walking), how long it remembers the
  cat (2.5 s), how far a guard with no patrol leaves its post (1.3 m).
- **CatLook** (on the player): the look, the tail, how much it wags, the alien parts it hides.
- **TrayRack:** heavy value (80), knock-out seconds (14), rise-back seconds (16), footprint.
- **PouncePerch** (on the rail): the surface you can pounce onto.
- **Exit_End_of_Game, GameEnd:** the end screen's text.

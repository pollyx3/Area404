# Room 5 - Cafeteria

The facility's lunch hall. Three guards stand between the alien and the exit. The alien swallows the
kitchen cat, gets its powers (pounce and swat), and sets off a chain in the cafeteria: it rings the lunch
bell so every guard lines up for food, right under the heavy tray rack hanging from the ceiling. Then it
grows heavy on the rack's hook, and the rack comes down on the whole line at once.

## Map
![Room 5 top-down map](room5_map.png)

Top view, with the camera at the bottom. The alien comes in from Room 4 through a door in the left wall
(lower left, like the earlier rooms). Kitchen top left, behind a low wall and the serving counter; a ceiling
rail above the lunch line; tables on the right; the exit in the right wall (lower right). The camera looks a
little steeper here than in the other rooms (50 instead of 38 degrees) so it sees into the kitchen.

## The chain (5 actions, each one needs the one before it)

| # | Action | Abilities | What the player has to understand |
|---|--------|-----------|-----------------------------------|
| 1 | **Get the cat.** Sneak past the line guard into the kitchen (its door is at the right end of the counter). The cat sleeps on top of the 2.7 m pantry. Shrink, jump up, press E. | Shrink (light gravity: a higher jump), swallow (E) | The cat is too high at normal size. Shrinking makes the jump higher. Swallowing an animal gives its power (like the lighter, magnet and so on in earlier rooms). |
| 2 | **Pounce onto the ceiling rail** (4.4 m). Stand near the rail (the kitchen doorway is a good spot) and press F. | Cat: pounce (F) | Nothing reaches the rail with a jump, not even when shrunk. A cat jumps onto high places, and the F badge ("Pounce up") shows where it will land. |
| 3 | **Swat the ladle onto the bell.** The ladle lies on the rail's edge, right above the lunch bell. Walk to it and press F. *DING DING! Lunch time!* | Cat: swat (F) | Cats push things off shelves. The ladle falls on the bell, and the bell calls every guard (the exit guard too) to the three lunch-line spots under the rack. They wait there for 12 s. |
| 4 | **Grow heavy on the hook.** Walk along the rail to the yellow hook plate above the middle of the rack and grow (Up arrow, to 80% or more). The rack drops and knocks out everyone under it for 14 s. | Grow (heavy gravity) | The rack hangs from the hook. A "↑ Grow heavy on the hook" badge shows up next to it. At normal size the hook holds the rack. Timing: wait until all three guards stand in line (ring again if one is missing). |
| 5 | **Walk out.** Shrink back, drop off the rail, cross the hall and leave through the exit. | Move, size | The exit guard was also in the line, so the door is free. Hurry: after 14 s they stand up and go back to their posts. |

## Why it works (and only this way)
- **The exit guard** (fast, wide view) stands in a walled alcove with its back to the exit door. There is no way
  around it or behind it. Only the lunch bell moves it away.
- **The rail** is the only way to reach the ladle and the hook. Every jump (any size, from the floor or the
  counter) is too short. Only the cat's pounce gets there.
- **The ladle** is the only way to ring the bell. Swatting it is a cat ability.
- **The rack** drops only from the hook, with the alien heavy (80%+). If it drops with nobody under it, it
  knocks out nobody ("Nobody was under it...") and goes back up after 16 s, so the player can try again.
- **The kitchen's front wall** is low (1.3 m, behind the counter) so the camera sees in, with an invisible wall
  above it: the way in is the kitchen door at the right end of the counter.
- **Getting caught** at any point sends the player back to the checkpoint at the room's door.

## Before and after
| Before | The line | After |
|--------|----------|-------|
| ![before](room5_before.png) | ![line](room5_lineup.png) | ![after](room5_after.png) |
| Two guards patrol the hall, the fast one guards the exit. The rack hangs high, the cat sleeps on the pantry. | The bell rang: all three guards wait under the rack, facing the counter. The alien stands on the hook. | The rack is on the floor and the whole line is knocked out under it. The way to the exit is clear. |

![The cat on the pantry](room5_cat.png)

## Look
- The same cartoon style and toned-down pastel colors as the other rooms. The floor is a mint and cream
  cafeteria checker, the walls are the same rounded walls as in Rooms 3 and 4.
- Props (Blender, `cafe.py`, in Assets/Art/Models/Props):
  - ServingCounter: glass sneeze guard and trays of peas, mash and sauce.
  - CeilingRail: a steel beam with yellow edges, hung from the ceiling.
  - TrayRack: a steel frame full of colored trays, a pudding and pots.
  - LunchBell: a brass bell.
  - Ladle.
  - Cat: an orange tabby, curled up.
  - Pantry: cans and sacks, with a cushion on top.
  - Stove, Sink.
  - CafeTable: a table with benches and lunch trays.
  - Vending, TrashBin, MenuBoard, Plant.
- The materials are in Assets/Art/Materials/Props (Cafe*) and Assets/Art/Materials/Room05 (R5_*).

## On screen
- Key badges only:
  - E over the cat.
  - F "Pounce up" over the landing spot on the rail.
  - F "Swat the Ladle" over the ladle.
  - ↑ "Grow heavy on the hook" at the hook.
- The bell and the rack show a short toast: "DING DING! Lunch time!", and the number of guards knocked out.

## Tuning
- The layout is built by AgentScripts/BuildRoom05.cs. The art goes on top with AgentScripts/DressRoom05.cs.
  Run both, in this order:
  `unity command script run --file AgentScripts/BuildRoom05.cs --entry BuildRoom05.All`
  `unity command script run --file AgentScripts/DressRoom05.cs --entry DressRoom05.All`
  The layout covers the kitchen, pantry, counter, rail, rack, bell, line spots, tables, guards, alcove and exit.
- **CatPower** (on the player in Core.prefab): swat range, pounce range and rise, apex height, hop height.
- **LunchBell:** line spots, how long the guards wait (12 s), the striker (the ladle).
- **TrayRack:** heavy value (80), knock-out seconds (14), rise-back seconds (16), footprint.
- **Swattable** (on the ladle): push speed.
- **PouncePerch** (on the rail): the surface you can pounce onto.
- **Exit_End_of_Game, GameEnd:** the end screen's text.

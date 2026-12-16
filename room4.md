# Room 4 - Archive Room

In this room the player solves a puzzle where it has to open multiple doors.
Each door has its own colored cartridge to open it. There is one cartridge slot in which you can
fit only one cartridge at a time (and therefore open only one door at a time).
You need to open all doors in order to get to the exit, and also to get all cartridges.

## Layout
![Room 4 layout sketch](room4_layout.jpg)

The sketch is drawn sideways: turn it a quarter turn counter-clockwise to see the room as the camera does
(the spawn and its door at the lower left, the exit at the upper right).

- **Look.** An archive, in the cartoon style of the other rooms (sketch: `firstgame/Assets/ROOM 4.png.kra`):
  a yellow floor of long straight planks, plain walls like the other rooms. The three sliding doors are mobile
  archive shelves (double-sided bookshelves with a column of file drawers, a crank wheel, posts and top band in
  the door's color)
  that roll into the dividing wall when they open (SlidingShelfLook; the part inside the wall is cut away).
  Fixed bookcases (books in yellows, browns and greys) and file-drawer cabinets stand along the walls (low ones on the front wall, so the camera sees
  in), the archivist's desk with a chair is in the spawn area's back corner, and the hiding pillar is a stack
  of archive boxes. The decoration is under the scene's Decor object; the materials are in
  Assets/Art/Materials/Graybox (Room 4 only) and Assets/Art/Materials/Props (Arch*).
- **Size.** 25.2 x 14 m, like Room 3.
- **Arrival.** Room 3 is left through a door, so the player arrives through a (closed) door in the left
  wall at the lower-left corner. The checkpoint is at the spawn.
- **Dividing walls.** Four thin walls (0.5 m thick, 3 m tall) stand alternately against the front and the
  back wall: divider 1 (front), divider 2 (back), divider 3 (front), divider 4 (back). Their ends overlap
  in the middle of the room, and three doors close the gaps between them, so the room is a chain of areas:
  - **Spawn area** (left): the spawn, the slot, and cartridge 1 on divider 1.
  - **Door 1 (red)**, between the end of divider 1 and divider 2.
  - **Aisle 2** (front middle): cartridge 2 on divider 3. A guard walks back and forth along it.
  - **Door 2 (green)**, between divider 2 and the end of divider 3.
  - **Aisle 3** (back middle): cartridge 3 on divider 4. A guard walks back and forth along it.
  - **Door 3 (blue)**, between the end of divider 3 and divider 4.
  - **Exit area** (right): the exit, a doorway in the right wall near the back. A guard walks back and
    forth from the exit doorway down toward a pillar in the open front part of the area.
- **No jumping over.** Invisible walls stand on top of every divider and door, up to the top of the room,
  so they can't be jumped over at any gravity or size. (An open doorway is open, of course.)
- **The slot.** On the left wall, up from the spawn.
- **Shelves and cartridges.** Each cartridge sits on a small bracket high up on its divider (2.45 m),
  facing the area it is reached from, above a shelf (1.1 m high, 1 m deep, 1.6 m wide). From the floor the
  cartridge is out of reach; jump up onto the shelf and press E there.
- **Guards.** One in aisle 2, one in aisle 3 and one by the exit, all the slow guard (long sight, slow walk).
  None in the spawn area.
- **Crates.** Two big (1 m) swallowable crates, cardboard archive boxes to look at (the Item_Crate prefab, under the scene's Crates object): one in the
  spawn area, one in aisle 2. They are immovable (Swallowable, Immovable): they can't be pushed, only
  swallowed and spat out. Like a knocked-out guard, a crate spat into an open doorway keeps the door
  from closing, and it never wakes up.
- **The pillar** (1.6 x 1.6 m, 2.2 m tall) in the front of the exit area. Walking down from the exit, the
  exit guard looks right at it, so it is the place to hide.

## Rules
- **Swallowing a guard.** Get behind the guard, out of its view cone, and press E. This is the same
  control as in the other rooms. You can't swallow it while it can see you, or from the side.
- **Disguise.** While a guard is in your belly the alien looks like a guard. Guards of the same type
  don't catch it, even when they look right at it. The disguise also holds during the swallow animation.
- **One thing at a time.** With something in the belly you can't swallow anything else: the screen says
  "Spit out <name> first (Q)". There is no automatic spit.
- **Swallow / spit lock.** Swallowing and spitting each take half a second. During it the alien can't
  walk, jump, change gravity, use powers or keys; only swallow or spit.
- **Spitting a guard out.** Q puts it on the floor in front of you as an unconscious body. You're seen
  as the alien again.
- **Waking up.** A spat-out guard is unconscious for 15 seconds, then stands up where it lies and the
  alarm goes off at once (alert mode, below). It goes on with its patrol from that spot: the same walk,
  shifted to where it woke up. If that walk runs into a wall it turns around instead of walking into it.
  One that wakes up on a shelf first walks straight to the nearest edge and drops down to the floor, and
  only then starts its patrol, from where it landed.
  Swallowing the body again before it wakes hides it; spitting it out again restarts the 15 seconds.
- **A body in a doorway.** A closing door that hits an unconscious guard keeps it knocked out: it doesn't
  wake up while the door keeps pressing on it. Take the body away and its 15 seconds run again.
- **Bodies and alert.** If any guard sees an unconscious body (or a guard wakes up), the alarm goes off (a red light and a
  message) and the guards go into alert mode until the player leaves the room:
  - they keep their patrol,
  - they walk 50% faster,
  - halfway along every leg of its patrol, each guard stops, turns 90 degrees to look to the side
    (right on one leg, left on the next) for 2 seconds, then turns back and walks on. It's always
    at the same spots, so the player can learn the pattern.
- **Cartridges.** The colored cartridges are located above the shelves. Jump onto the shelf and hit E.
  - Q spits the cartridge out.
  - F near the cartridge slot puts it into the slot and opens the matching door.
  - F anywhere else prints a message: "Please insert the cartridge into the slot".
  - F at the slot without a cartridge says where the cartridges are.
- **The slot.** It holds one cartridge. Putting a new one in pops the old one out onto the floor in front
  of the slot (it can be swallowed again), and the old one's door closes.
- **Doors.** Sliding colored doors between the dividers are opened by inserting the cartridges into the slot.
  They slide sideways into a dividing wall to open (door 1 into divider 1, doors 2 and 3 into the divider on
  their right) and back out to close. When their matching cartridge is replaced, the door closes. If
  something is blocking it from being closed (the player, a guard, a body, an object), it slides open
  again, waits 1.5 seconds, and tries again, until the blocking object is removed.

## Walkthrough
1. Jump onto the shelf by the spawn, swallow cartridge 1 (C1), and insert it into the slot. Door 1 (D1) opens.
2. Walk to aisle 2 (look out for the guard that patrols there). Jump onto its shelf and swallow cartridge 2 (C2).
3. Spit C2 out near door 1, swallow the guard from behind, and spit it into the doorway of the open D1.
4. Swallow C2 again, go back to the slot and insert it. C1 pops out and D1 tries to close, but the lying
   guard keeps it open. Door 2 (D2) opens. (Be quick: from spitting the guard to inserting C2 you have
   15 seconds before it wakes up. Once the door presses on it, it stays down.)
5. Walk to aisle 3 (look out for the guard that patrols there). Jump onto its shelf and swallow cartridge 3 (C3).
6. Spit C3 out near door 2, swallow the guard, and spit it into the doorway of the open D2.
7. Swallow C3, go back to the slot through D1 and insert it. D2 tries to close but the lying guard keeps
   it open. Door 3 (D3) opens.
8. Walk through D1, D2 and D3 into the exit area. Hide behind the pillar while the exit guard walks down
   toward it. When it reaches the bottom of its walk (still looking at the pillar), go around the left of
   the pillar, up behind the guard, and out of the exit in the right wall, on to Room 5 (the security room).

### With the crates instead of the guards
The two crates (archive boxes) do the guards' job in steps 3 and 6, with no guard to sneak up on and no
wake-up timer: a crate never wakes up. They can't be pushed, so the only way to move one is to swallow it.
1. As above: C1 into the slot, D1 opens.
2. Swallow the crate in the spawn area (by the desk), walk to the open D1 and spit it into the doorway.
3. Walk into aisle 2, jump onto its shelf and swallow C2 (look out for the aisle 2 guard). Back at the slot,
   insert it: C1 pops out, D1 bumps into the crate and stays open, and D2 opens.
4. Swallow the crate in aisle 2 (near the middle of the aisle), spit it into the doorway of the open D2.
5. Swallow C3 in aisle 3 (look out for the aisle 3 guard), go back to the slot and insert it: D2 is held by
   the crate, D3 opens.
6. As step 8 above: past the exit guard, hiding behind the pillar, and out.

The two ways mix: one door can be held by a crate and the other by a knocked-out guard.

## On screen
- No hint texts (only Room 1 has them). Key badges next to things show what to press: E over a cartridge or
  a guard you can swallow, F at the slot when you carry a cartridge. No Q badges.

## Tuning (in the Inspector)
- The layout (dividers and their thickness, doors, shelves and their height, the invisible walls' top,
  guard patrols, slot, spawn, exit) is built by AgentScripts/BuildRoom04.cs; change the numbers there and re-run it:
  `unity command script run --file AgentScripts/BuildRoom04.cs --entry BuildRoom04.All`
- Door_* objects, Door component: open offset (how far and which way it slides), Into Wall (slides sideways into the wall), duration, Bounces When
  Blocked, blockers (which layers stop it), retry seconds (1.5).
- Cartridge_* objects: Cartridge (color name, color, the door it opens), Swallowable (display name).
- CartridgeSlot: use range, the messages, Holder (where the cartridge sits) and EjectPoint (where the old one lands).
- Crates/Crate_*: Transform (where it stands and its size; Position Y = half the size), Swallowable
  (Immovable). Their archive-box look is the ArchiveBoxLook child, made by BuildRoom04.DressCrates.
- Each guard: Guard (patrol points), Swallowable (Unconscious Seconds: 15 in Room 4; the guard prefabs hold the default of 10).
- Alarm object, Guard Alert component: speed multiplier, side-look angle and seconds.
- Exit_to_Room_05, RoomExit: the next scene (Room_05).

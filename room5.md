# Room 5 - Security Room

The main challenge is security cameras. They see like guards but never walk: each one hangs on a wall and
turns from side to side in its own pattern. The exit has a camera right above it, so the player can't just
walk out. The way to switch the cameras off is the access key: it hangs on the wall right under one of the
cameras. Swallow it and put it in the card reader near the end of the room, and every camera shuts down.
But that also sets off the alarm, and two guards come in through the exit door.

## Layout
Seen from the camera (x to the right, z up the screen). 25.2 x 14 m, like Rooms 3 and 4.

```
 back wall                                   exit door + EXIT CAMERA
 +------------------------------------------+==[ ]==+-------+
 door   desk     |        CAMERA 2 / key    |  |   |  |       |
 from   (spawn)  |                          |  fin   fin     |
 Room 4          |          [pillar]        |                |
 |               |                          |      [rack]    CAMERA 3
 CAMERA 1        |                     |    |                |
 |                                     |         [rack]      |
 |               (gap)                 |                 reader
 +-------------------------------------+--------------------+
 area A                area B          partition 2   area C
          partition 1
```

- **Arrival.** Room 4's exit is a doorway in its right wall at z = 5, so the player comes in through the
  doorway in Room 5's left wall at z = 5 (the back-left corner). Its metal door shuts behind the player. The checkpoint is at the spawn, next to a
  security desk with three monitors.
- **Two partitions** (0.5 m thick, 3 m tall, invisible walls above them up to the top of the room, so no
  jumping over) make the room a snake of three areas:
  - **Area A** (left): partition 1 hangs from the back wall at x = -5; the way on is the gap at the front.
  - **Area B** (middle): partition 2 stands on the front wall at x = 3; the way on is the gap at the back.
    A pillar (1.4 x 1.4 m) stands in front of the key.
  - **Area C** (right): two server racks, the card reader on the right wall in the front-right corner, and
    the exit.
- **The exit** is a doorway in the back wall at x = 10 (a corridor leads on to Room 6, see facility.md), at the end of a short entry between two fins
  (2.5 m long, invisible walls above them too). Every way to the door goes between the fins.
- **The access key** (a yellow key card) hangs on the back wall of area B, right under camera 2, at
  1.2 m: within reach from the floor.
- **The card reader** is on the right wall in the front-right corner: near the end of the room, but far
  out of the exit camera's sight.

## Security cameras
Each camera stands for a guard that can't move: a blue cone on the floor, cut short by walls, the pillar
and the racks (anything at least 1.2 m tall). The player anywhere in the cone, at any height (jumping
doesn't help), is caught just like by a guard: "CAUGHT!", back to the checkpoint, the room starts over.
A guard disguise doesn't fool a camera.

Each camera stops at one side, turns to the other side (easing in and out), stops there, and turns back.
Always the same, so the player can learn it. Each has its own pattern:

| Camera | Where | Looks | Reach | Cone | Turns | Speed | Stops (left / right) |
|---|---|---|---|---|---|---|---|
| 1 | left wall of area A | across area A | 7 m | 50° | ±50° | 30°/s (slow) | 1.5 s / 1.5 s |
| 2 | back wall of area B, over the key | down the room | 9 m | 50° | ±55° | 45°/s (fast) | 0.8 s / 0.8 s |
| 3 | right wall of area C | across area C | 7.5 m | 60° | ±45° | 22°/s (very slow) | 0.6 s / 2.5 s (long when turned to the back) |
| Exit | right above the exit door | out between the fins | 5.5 m | 84° | ±15° | 20°/s | 0.5 s / 0.5 s |

- **Blind spots.** A camera can't see right along its own wall. Camera 1 never reaches the back strip of
  area A, so arriving is safe. Camera 2, turned all the way, sees 80° to the side: right along the back wall
  beside it (more than about 1.2 m from it) it never looks.
- **The exit camera** is wide and turns only a little, so whichever way it looks it always covers the way in
  between the fins: with it on, the door can't be reached.

## The access key and the lockdown
- Swallow the key (E), the same way as Room 4's cartridges. Q spits it out again.
- F at the card reader with the key in the belly puts it in for good: the reader's light turns green and
  - every camera shuts down (cone gone, light off, the head droops),
  - the alarm goes off (alert mode: red light, flashing ALARM, guards walk 50% faster and stop halfway
    along every leg to look to the side, as in the other rooms),
  - the first guard appears in the exit doorway at once, the second 1.5 s later.
- F anywhere else with the key says "Bring the access key to the card reader". F at the reader without the
  key says where the key is.
- **The door guard** walks out between the fins and then back and forth in front of them
  (x = 5.5 to 11.7). Coming out, it looks straight down the room toward the reader, so the player can't run
  for the door before it has started its patrol.
- **The other guard** walks out the same way, along the back of area C and area B, down past partition 1
  and back up area A to where the player came in, and patrols back and forth there. It walks along the back
  while the player is at the reader in the front, so there is room to keep out of its way.
- Once both are in place, the middle of the room is safe; only the door guard stands between the player and
  the exit.

## Walkthrough
1. Walk along the back of area A to partition 1 (camera 1 can't see this strip). Wait for camera 1 to turn
   all the way to the front, then go down along partition 1 and through the gap at its front.
2. In area B walk up behind the pillar (camera 2 can't see through it). Wait for camera 2 to turn all the
   way to the left (toward area A), then go around the pillar's right side to the key and swallow it
   (stand a little to the right of it).
3. Slip right along the back wall (camera 2's blind spot). When camera 2 turns to the left again, go
   through the gap behind partition 2 and down area C along partition 2 (out of camera 3's reach).
4. At the front of area C wait for camera 3 to turn to the back (it stops there 2.5 s), then run along the
   front to the reader and press F. Cameras off, alarm on, guards coming.
5. Hide behind the rack in the middle of area C (south of it) while the guards come in. One goes off to the
   left; the other patrols in front of the exit.
6. When the door guard walks past the exit toward the right wall (back to you), run up behind it and out
   through the door before it turns around, on to Room 6 (the cafeteria).

The play test Room05PlayTests.Walkthrough does exactly this, at walking speed and timed on the real
cameras, so the room is known to be passable.

## On screen
- No hint texts (only Room 1 has them). Key badges: E over the key when it can be swallowed, F at the reader
  with the key in the belly, Q over the alien to spit.

## Tuning (in the Inspector)
- The layout (partitions, fins, pillar, racks, key, reader, spawn, exit, guards' routes, cameras' places
  and patterns) is built by AgentScripts/BuildRoom05.cs; change the numbers there and re-run it:
  `unity command script run --file AgentScripts/BuildRoom05.cs --entry BuildRoom05.All`
  (it also points Room 4's exit at Room 5).
- SecurityCameras/Camera_*, Security Camera component:
  - Sight: View Range, View Angle (cone width), Floor Offset, Sight Height (how tall a thing must be to
    block it).
  - Sweep pattern: Sweep Angle (each side of the middle), Turn Speed, Pause Left, Pause Right, Start Time
    (where in its pattern it starts). The middle of the sweep is the camera object's forward direction.
  - Look: cone color, the light's colors and blink speed, tilt, droop.
  - Caught: the loss message.
- AccessKey: Swallowable (display name). AccessKeyReader: use range, messages, light colors, Holder (where
  the key sits).
- SecurityLockdown: which cameras (empty = all), the alarm, the incoming guards in order, the delay before
  the first one and between them.
- Guard_Door / Guard_Spawn (inactive until the lockdown): Guard (Entry Route: the walk in, done once;
  Patrol Points: the patrol after it).
- Alarm, Guard Alert: speed multiplier, side look, the message.
- Exit_to_Room_06, RoomExit: the next scene (Room_06).

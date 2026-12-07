# Room 3 - Guard Room

In this room the player learns the mechanics of swallowing a guard: the disguise, spitting a guard out,
hiding the body, and keys.

## Layout
- **Arrival.** Room 2 is left through a vent, so the player arrives under an open vent in the left wall,
  inside the pen.
- **The pen.** The player spawns in an enclosure in the back-left corner (about 7.4 x 8.6 m) and can't get
  out of it, not even by jumping at light gravity, or from the top of the pillar inside it. Its walls are
  low 1.2 m walls (so the player is easy to see), with invisible walls above them up to 6 m. The checkpoint is at the spawn.
- **The pen guard.** The pen's only exit is a 1 m wide doorway in its right wall (an invisible lintel at 2.5 m). A guard walks
  back and forth from inside the pen (about 2.4 m in) out through the doorway, stopping just past it.
  It starts inside the pen, already walking out toward the doorway (away from the player). Even at
  its farthest point its body still plugs the doorway, and the invisible wall above the doorway stops the
  player from jumping over it.
- **The hiding pillar.** The player spawns behind a pillar inside the pen, out of the pen guard's sight.
  When the guard walks away (toward the doorway), the player can sneak up behind it.
- **The main room.** 4 pillars to hide behind, and 3 guards with keys:
  - Red key: walks back and forth along the front of the room.
  - Green key: walks back and forth across the middle, front to back.
  - Blue key: walks a rectangle on the right side.
- **The door.** In the back wall on the right, with a gray lock next to it. The lock takes the blue key, but
  it doesn't show that until you try a key. Behind it is the way to Room 4.
- All 4 guards are the same type (the slow guard: long sight, slow walk).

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
- **Waking up.** A spat-out guard is unconscious for 10 seconds, then stands up where it lies and the
  alarm goes off at once (alert mode, below). It goes on with its patrol from that spot: the same walk,
  shifted to where it woke up. If that walk runs into a wall it turns around instead of walking into it.
  Guards have gravity: one that wakes up on something high (a pillar, a shelf) falls when its walk takes
  it off the edge, and patrols on from where it lands.
  Swallowing the body again before it wakes hides it; spitting it out again restarts the 10 seconds.
- **Bodies and alert.** If any guard sees an unconscious body (or a guard wakes up), the alarm goes off (a red light and a
  message) and the guards go into alert mode until the player leaves the room:
  - they keep their patrol,
  - they walk 50% faster,
  - halfway along every leg of its patrol, each guard stops, turns 90 degrees to look to the side
    (right on one leg, left on the next) for 2 seconds, then turns back and walks on. It's always
    at the same spots, so the player can learn the pattern.
- **Keys.** The swallowed guard's key comes along in the belly. Next to the door the screen shows
  "F  Try the <color> key" (a key in the belly) or "Door: locked. You need a guard's key".
  - The lock is gray, so it doesn't give away which key it takes.
  - F with the wrong key does nothing, but the lock lights up in the color of the right key for
    1 second, then goes back to gray.
  - F with no key shows a message and does nothing.

## Walkthrough
1. Wait behind the pillar until the pen guard walks out of the doorway, follow it, and press E behind it.
2. Walk out disguised. The other guards ignore you.
3. Spit the pen guard out (Q) where no guard will see the body. Behind pillar 4, by the left wall, is a safe spot.
   It wakes up 10 seconds later and the alarm goes off, so be quick (or expect the faster, side-looking guards).
4. If you don't know which key the lock takes yet: try the key you have (F at the lock) and watch the
   lock flash blue. Then, as the alien again, sneak up behind the blue-key guard and swallow it (E). Now you're disguised again.
   (Your belly holds one guard: spit the one you have out (Q) before swallowing the blue-key guard.)
5. Stand next to the door and press F. It opens (and the lock stays blue). Walk through to Room 4.

## Hints on screen
- In the pen (until the pen guard is swallowed): "You're locked in with a guard. Hide behind the pillar.
  When it walks away from you, sneak up behind it and press E to swallow it."
- Just outside the pen doorway: "A guard in your belly is a disguise: the other guards think you're one of
  them. The door takes one of the guards' keys. Try a key on the lock (F) to see which color it takes.
  Spit a guard out (Q) where nobody will see the body."

## Tuning (in the Inspector)
- Pen size, doorway and wall heights: PenEastX, PenSouthZ, DoorwayHeight, GuardInX and GuardOutX (how far the
  pen guard walks in and out), PenWallHeight and GlassHeight (the top of the invisible walls) at the top of AgentScripts/BuildRoom03.cs; re-run the builder after changing them.
- Alarm object, Guard Alert component: speed multiplier, side-look angle (90), alternate sides, side-look seconds,
  and a view-range multiplier (1 = unchanged; the GDD says alert should also widen the view).
- Each guard: Guard (patrol points, wall check distance), Guard Key (key name and color), Swallowable
  (Unconscious Seconds: how long a spat-out guard stays down, 15). The guard prefabs hold the defaults.
- Core prefab, Player, Swallower: Swallow Seconds and Spit Seconds (the half-second lock).
- Keyhole_Blue, Keyhole component: which key it takes, its key color, its gray locked color, how long
  a wrong key reveals the color (1 s), and how close you must stand.
- The Hint_* objects: hint text.

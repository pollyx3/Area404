# Room 3 - Guard Room

In this room the player learns the mechanics of swallowing a guard: the disguise, spitting a guard out,
hiding the body, and keys.

## Layout
- **The pen.** The player spawns in a glass enclosure in the back-left corner and can't get out of it,
  not even by jumping at light gravity, or from the top of the pillar inside it. The glass walls are 6 m
  tall. The checkpoint is at the spawn.
- **The pen guard.** The pen's only exit is a 1 m wide glass corridor with a glass roof. A guard walks back
  and forth inside the corridor, between the pen end and the room end. Its body fills the corridor, and
  the roof stops the player from jumping over it, so the player can't pass without being caught.
- **The hiding pillar.** The player spawns behind a pillar inside the pen, out of the pen guard's sight.
  When the guard walks away (out along the corridor), the player can sneak up behind it.
- **The main room.** 4 pillars to hide behind, and 3 guards with keys:
  - Red key: walks back and forth along the front of the room.
  - Green key: walks back and forth across the middle, front to back.
  - Blue key: walks a rectangle on the right side.
- **The door.** In the back wall on the right, with a blue keyhole next to it. Behind it is the way to Room 4.
- All 4 guards are the same type (the slow guard: long sight, slow walk).

## Rules
- **Swallowing a guard.** Get behind the guard, out of its view cone, and press E. This is the same
  control as in the other rooms. You can't swallow it while it can see you, or from the side.
- **Disguise.** While a guard is in your belly the alien looks like a guard. Guards of the same type
  don't catch it, even when they look right at it. The disguise also holds during the short moment
  of swallowing a new guard.
- **Spitting a guard out.** Q, or swallowing something new, puts the old one on the floor in front of
  you as an unconscious body. You're seen as the alien again.
- **Bodies and alert.** If any guard sees an unconscious body, the alarm goes off (a red light and a
  message) and the guards go into alert mode until the player leaves the room:
  - they keep their patrol,
  - they walk 50% faster,
  - every second, each guard has a 10% chance to turn around (180 degrees), look behind it for
    2 seconds, then turn back.
- **Keys.** The swallowed guard's key comes along in the belly. Next to the door the screen shows either
  "F  Unlock door" (blue key in the belly) or "Door: needs the blue key". F with the wrong key, or with
  no key, shows a message and does nothing.

## Walkthrough
1. Wait behind the pillar until the pen guard walks out along the corridor, follow it, and press E behind it.
2. Walk out disguised. The other guards ignore you.
3. Spit the pen guard out (Q) where no guard will see the body. Behind pillar 4, by the left wall, is a safe spot.
4. As the alien again, sneak up behind the blue-key guard and swallow it (E). Now you're disguised again.
   (You can also swallow the blue-key guard while still disguised. The pen guard then lands right
   there as a body, which may set off the alarm.)
5. Stand next to the door and press F. It opens. Walk through to Room 4.

## Hints on screen
- In the pen (until the pen guard is swallowed): "You're locked in with a guard. Hide behind the pillar.
  When it walks away from you, sneak up behind it and press E to swallow it."
- Just outside the corridor: "A guard in your belly is a disguise: the other guards think you're one of
  them. The door takes the BLUE key. Spit this guard out (Q) where nobody will see the body, then
  swallow the blue-key guard (E)."

## Tuning (in the Inspector)
- Alarm object, Guard Alert component: speed multiplier, look-back chance, check interval and duration,
  and a view-range multiplier (1 = unchanged; the GDD says alert should also widen the view).
- Each guard: Guard (patrol points), Guard Key (key name and color).
- Keyhole_Blue, Keyhole component: which key it takes, and how close you must stand.
- The Hint_* objects: hint text.

# Room 1 - Glass Tank and Flamethrower

In this room the player learns the two gravity directions (heavy and light), swallowing an object
for its power, and sneaking past a guard.

## Layout
- The player spawns inside a glass tank on the left side of the room. The checkpoint is inside the tank.
- A high shelf (2.5 m) stands at the back of the room. The flamethrower lies on top of it.
- The exit door is in the right wall. It is metal, with a metal lock on it.
- Two cover blocks stand near the door (front and back) to hide behind.
- One fast guard patrols a loop in front of the door.

## Intro (game start)
When the game starts in this room, a short intro plays before the player gets control:
1. The camera is zoomed in on the glass tank, which fills the screen. The alien lies on its back inside.
2. After a moment it gets up (with a little overshoot) and looks left and right.
3. The camera pulls back to the normal room view. Only then does the game start: controls work and the guard starts patrolling.

It plays once per session. Getting caught and going back to the tank does not replay it.
Tuning: `IntroCutscene` object in Room_01 -> IntroCutscene component (close-up distance, lie / get-up /
look-around / zoom-out times). Move its child `IntroFocus (tank center)` to change what the camera zooms in on.

## Walkthrough
1. **Break out of the tank (heavy).** Glass walls keep the player in. Turn heavy (Up arrow), jump and
   land on the tank floor. The first heavy landing cracks the glass, the second shatters it.
   Normal landings do nothing.
2. **Get the flamethrower (light).** A normal jump can't reach the shelf. Turn light (Down arrow) and
   jump onto it. Press E next to the flamethrower to swallow it. It gives the fire power.
3. **Melt the lock.** Face the lock and press F to breathe fire. Fire turns itself off after 3 seconds,
   and F lights it again. The lock melts a little at a time: about 12 seconds of fire in total.
   Progress is kept between bursts and shown on screen ("Lock melted: N%").
4. **Avoid the guard while melting.** The guard watches the door part of the time. Its patrol leaves
   safe windows of 2+ seconds to melt a bit, but no window is long enough to melt the whole lock.
   Hide behind the cover between bursts.
5. When the lock is fully melted the door slides down into the floor. Walk through to Room 2.

## Guard rules shown here
- The guard sees only inside its cone on the floor. Tall objects block it.
- The guard can't see up onto the high shelf, or the top of a light jump close to it
  (it sees 25 degrees up and 60 degrees down).
- Caught = back to the checkpoint inside the tank. The tank is whole again and the gravity meter resets.

## Hints on screen
- In the tank: "You're locked in a glass tank! Up arrow = heavier. Then jump (Space) and land to crack the glass."
- Near the shelf: "The flamethrower is up on the shelf. Down arrow = lighter, so you jump higher. Press E next to it to swallow it."
- Near the door: "Melt the metal lock: face it and press F to breathe fire. It melts a little at a time - hide behind the pillars when the guard looks your way!"

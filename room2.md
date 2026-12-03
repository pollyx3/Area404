# Room 2 - Crate, Hammer and Vent

In this room the player learns to use heavy landings to break things, and to use a power in mid-air
at light gravity.

## Layout
- The player arrives in the middle of the left side, in front of a closed metal door: Room 1 is left through
  a door, so Room 2 is entered through one.
- A wooden crate stands in the front-right corner. A hammer is hidden inside it.
- A vent with a spinning fan is high up on the back wall (at about 3.4 m). The vent is the way out.
- One fast guard walks a loop: diagonally from the back-left to the front-right, then up the right side
  to just under the vent, then back along the back wall.

## Walkthrough
1. **Break the crate (heavy).** Climb on top of the crate, turn heavy (Up arrow) and jump on it.
   It takes 3 heavy landings to break it. Normal landings do nothing. When it breaks, the hammer falls out.
2. **Swallow the hammer (E).** It gives the hammer power. F swings a big hammer sideways in front of
   the alien, at body height (2x the original size, a 0.3 s swing, and it stays visible for a moment
   after the hit). The hammer in the crate is the same size. Whatever the hammer's head touches
   during the swing takes the blow.
3. **Smash the fan (light + F in mid-air).** A normal jump is too low to reach the fan. Turn light
   (Down arrow), jump up to the vent and press F near the top of the jump to smash the fan.
   While the fan is whole it blocks the vent.
4. **Jump into the vent.** Smashing the fan doesn't take you through. Land, then do another light jump
   into the vent. A normal jump can't get in even when it's open. The vent leads to Room 3.

## Don't burn the crate
If the player brings the flamethrower from Room 1 and uses it on the crate, the crate catches fire,
the fire spreads to the alien, and the player loses ("BURNED!"): back to the last checkpoint
(the tank in Room 1). Burning the crate is never a way to open it.

## Guard
- The guard crosses the room diagonally, left to right first, then walks up to the vent and back
  along the back wall.
- It watches the spot under the vent for part of every loop (about 3 seconds out of 25), coming within
  about 1.3 m of it. Time the fan smash and the jump into the vent for when it's walking away.
- Standing at the arrival spot is safe.

## Hints on screen
- Near the crate: "A wooden crate! Climb on top, turn heavy (Up arrow) and jump on it a few times to break it open."
- Under the vent: "A vent with a spinning fan. Turn light (Down arrow), jump up and press F in mid-air to smash it with the hammer. Then jump in!"

## Tuning (in the Inspector)
- Hammer size: Core prefab, Player/HammerSwing scale. Swing timing and width: Player, Hammer Power (Swing Seconds, Hold Seconds, Swing Arc).
  After changing the swing size, re-run `MatchHammerItem.Run` in AgentScripts/ModifyRoom02.cs so the crate hammer matches.
- Burning: WoodenCrate, Flammable (seconds until loss, message, fire size). The fire effect is the Fx_Burning prefab.
- Guard route: Guard_Diagonal, Guard (patrol points).

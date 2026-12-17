# The facility: walking from room to room

The rooms are no longer separate screens. They sit side by side in one facility, laid out like the sketch in
`rooms.jpg` (turn it a quarter turn counter-clockwise to see it as the camera does). The room you're in fills the
screen, and the rooms around it show at the edges: the room you came from, the next room, and the facility's
other rooms with guards walking their rounds. You walk through a doorway, a corridor or a vent into the next
room, and the camera glides over with you. Behind you a shutter comes down, so there's no going back.

## Map
Seen from the camera (x to the right, z up the screen). Each room is 25.2 x 14 inside, with 0.56 thick walls.

| Room | Where on the map | Way in | Way out |
|------|------------------|--------|---------|
| 1 | (0, 0, 0) | (start, in the tank) | Door in the right wall, shared with Room 2 |
| 2 | (26.32, 0, 0) | Door in the left wall (the shutter) | Vent high on the back wall, into the duct |
| 3 | (56.64, 0, 5.36) | Vent in the left wall, from the duct | Door in the back wall, into the corridor |
| 4 | (85.96, 0, 20.02) | Door in the left wall (the shutter), from the corridor | Opening in the right wall, shared with Room 5 |
| 5 | (112.28, 0, 20.02) | Door in the left wall (the shutter) | Opening in the back wall, into the corridor |
| 6 | (141.6, 0, 25.08) | Door in the left wall (the shutter), from the corridor | The exit (end of the game) |

- **Room 1 to 2:** a shared wall. Room 1's metal door leads straight through Room 2's doorway.
- **Room 2 to 3:** a raised vent duct behind Room 2's back wall. The vent squeezes the alien into the duct.
  At the far end the alien squeezes through Room 3's vent and drops into the pen.
- **Room 3 to 4:** a short corridor. North out of Room 3's back door, then east into Room 4's doorway.
- **Room 4 to 5:** a shared wall with an opening.
- **Room 5 to 6:** another short corridor. North out of Room 5's exit, then east into Room 6's doorway.
  (Room 5 isn't in the sketch: it took Room 6's place next to Room 4, and Room 6 moved on to the east.)

The facility is underground. Packed soil (dark brown) fills everything between the rooms, corridors and the duct,
up to the top of the walls. Every room's outer walls are 4 m tall (Room 2's height: its vent is 2.95 to 3.85 m up),
with a lintel over each doorway up to the top. A doorway is the same size on both sides of a shared wall:
Room 1 to 2 is 2.8 m wide and 3 m high, Room 4 to 5 is 1.8 m wide and 2.5 m high. Camera-side (front) walls stay
low (0.6 m), so the camera sees in, and the soil in front of a room is cut down to that height too.

All around are the facility's other rooms, which the player never enters. They're graybox and dimly lit, so they
don't draw the eye from the room being played: the big ones have one guard walking a round, the small ones none. Rooms in front of a playable room (lower on the screen) have a low back wall, so they never
hide it.

## How it plays
- Only the room you're in, the one before it and the one after it are loaded, plus the shell (corridors and other rooms).
- The next room stands still (frozen) until you walk in: its guards don't move and its timers don't run, so
  every room starts when you get there (Room 5's cameras start turning and the Room 6 cat leaps as you arrive). The room behind you stays live,
  but its way into your room is shut.
- Leaving a room ends its alarm. Only the room you're in can raise one.
- A wall that stands between the camera and the alien (Room 2's back wall, when you're in the duct behind it)
  is hidden while it's in the way. It still casts its shadow and still blocks. Only back walls (and
  the lintels over their doors) are ever hidden. Side walls stay, also while the alien walks through a door in one.
- Walking into a room saves the checkpoint at its entrance, in every room (with or without a checkpoint pad).
- Caught: you go back to the checkpoint, and the facility is put back together around that room.
- Playing a room scene on its own still works. The facility loads around it. The room tests switch the facility
  off and test each room alone.

## Where it lives
- `Assets/Scenes/Facility.unity`: the shell. The duct, the corridors, floor slabs in the doorways, the other rooms
  and their guards, and the dark ground under everything. Built with Room 1 at the origin. Replace the graybox
  with art here (keep the names: walls whose names start with "Wall" get hidden when they block the view).
- `Assets/Resources/FacilityMap.asset`: where each room goes, in order. The corridors in the shell must match it.
- `Core` prefab: **FacilityDirector** (on the GameManager object) and **WallCutaway** (on the Main Camera).
- In each room: **RoomEntrance** on the `Entry_Door_from_...` object (its `Door_Metal` is the shutter), and the
  **Openings** list on **RoomBounds** (gaps in the invisible walls where a doorway leads on).
- `AgentScripts/BuildFacility.cs` builds all of it, and is safe to run again. The room builders keep the doorways.

## What to tune (Inspector)
- **Core > GameManager object > FacilityDirector > Enter Margin**: how far into the next room the alien must be
  before it counts as entered (the room wakes up, the shutter comes down, the camera goes over).
- **Core > Main Camera > RoomCamera > Glide Smooth Time**: how slowly the camera glides between rooms and corridors.
- **Core > Main Camera > WallCutaway**: Min Height (only walls whose top is this high get hidden), Radius (how wide
  a line of sight is kept clear), Behind By (how far past a wall the alien must be before it's hidden).
- **Soil**: rebuilt by `AgentScripts/BuildFacility.cs` (the `Soil` blocks in the Facility scene). The colour is the
  `Facility_Soil` material in `Assets/Art/Materials/Facility`; `CutDepth` in the builder sets how far in front of a
  room the soil is cut down.
- **Facility > CameraZone_Duct / CameraZone_Corridor**: the box where the camera frames the corridor instead of the
  room, and Focus (what it looks at).
- **Facility > Other_Rooms > DimRooms > Brightness**: how dim the other rooms and their guards look (1 = as bright
  as the playable rooms). It shows in the Scene view as you drag it.
- **Facility > Other_Rooms > ... > Guard_Round > BackgroundGuard**: Patrol (points in the room's space), Speed,
  Pause Seconds.
- **Each room's Entry_Door_from_... > Door_Metal > Door**: how fast the shutter closes (Duration).

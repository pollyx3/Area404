// Puts the rooms together into one facility (see FacilityDirector). Run in the Editor (not in Play Mode):
//   unity command script run --file AgentScripts/BuildFacility.cs --entry BuildFacility.All --project-path <project>
// Safe to run again: every step checks what is already there.
//
// What it does:
//  1. Room scenes: cuts the doorway into the left (entrance) wall of Rooms 2, 4, 5 and 6 and turns their
//     "Door_Metal (closed behind you)" into a shutter that really closes; leaves gaps in every room's invisible
//     walls where a doorway leads on; hides the dark doorway panels when the facility is on; gives Room 2's
//     vent a point in the duct behind it to squeeze the player to.
//  2. Assets/Scenes/Facility.unity: everything around the playable rooms, in graybox: the vent duct from Room 2
//     to Room 3, the corridors from Room 3 to Room 4 and from Room 5 to Room 6, floor slabs in the doorways, and the facility's other rooms
//     (never entered) with guards walking their rounds. Built with Room 1 at the origin.
//  3. Resources/FacilityMap: where each room goes. 4. Build settings. 5. Core prefab: FacilityDirector, WallCutaway.
//  6. Static batching off (rooms are moved into place at runtime).
//
// The facility is underground: every room's outer walls are 4 m tall (Room 2's height: its vent is 2.95..3.85 m up),
// with a lintel over each doorway up to the top, and a doorway is as wide on both sides of a shared wall. Packed
// soil fills everything between the rooms up to the top of the walls. Camera-side (front) walls stay low (0.6 m)
// so the camera sees in, and the soil in front of a room is cut down the same way.
//
// The map (seen from the camera: x to the right, z up the screen; each room is 25.2 x 14 inside, walls 0.56):
//   Room 1 (0,0,0) | shared wall, door | Room 2 (26.32,0,0)
//   Room 2's vent (back wall, x 7, 3.4 m up) -> a raised duct behind Room 2 -> Room 3's vent (left wall, z 3.7)
//   Room 3 (56.64,0,5.36): its back door (x 9) -> a corridor north, then east -> Room 4's entrance (left wall, z -4.6)
//   Room 4 (85.96,0,20.02) | shared wall, opening at z 5 | Room 5 (112.28,0,20.02)
//   Room 5: its exit (back wall, x 10) -> a corridor north, then east -> Room 6's entrance (left wall, z 5)
//   Room 6 (141.6,0,25.08)
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildFacility
{
    const string ShellPath = "Assets/Scenes/Facility.unity";
    const string MapPath = "Assets/Resources/FacilityMap.asset";
    const string CorePath = "Assets/Resources/Core.prefab";
    const string MatDir = "Assets/Art/Materials/Facility";
    const int Ground = 6, IgnoreRaycast = 2;
    const float WallTop = 4f, FrontTop = 0.6f;

    public static readonly (string scene, Vector3 pos)[] Rooms =
    {
        ("Room_01", new Vector3(0f, 0f, 0f)),
        ("Room_02", new Vector3(26.32f, 0f, 0f)),
        ("Room_03", new Vector3(56.64f, 0f, 5.36f)),
        ("Room_04", new Vector3(85.96f, 0f, 20.02f)),
        ("Room_05", new Vector3(112.28f, 0f, 20.02f)),
        ("Room_06", new Vector3(141.6f, 0f, 25.08f)),
    };

    // Duct from Room 2's vent to Room 3's vent (world, Room 1 at the origin).
    const float DuctX0 = 32.2f, DuctX1 = 43.48f, DuctZ0 = 7.56f, DuctZ1 = 10.26f, DuctFloor = 1.75f;
    const float DuctInZ0 = 8.16f, DuctInZ1 = 9.96f; // inside, lined up with Room 3's vent (z 8.16..9.96)
    /// <summary>
    /// A corridor: north out of a room's back door (the stub: x0..stubX1, z stubZ0..z0), then east (x0..x1, z0..z1)
    /// to the next room's entrance.
    /// </summary>
    struct Corridor { public string name; public float x0, x1, z0, z1, stubX1, stubZ0; }
    static readonly Corridor[] Corridors =
    {
        // From Room 3's back door to Room 4's entrance.
        new Corridor { name = "Corridor_Room03_to_Room04", x0 = 64.14f, x1 = 72.8f, z0 = 13.92f, z1 = 16.92f, stubX1 = 67.14f, stubZ0 = 12.92f },
        // From Room 5's exit to Room 6's entrance.
        new Corridor { name = "Corridor_Room05_to_Room06", x0 = 120.78f, x1 = 128.44f, z0 = 28.58f, z1 = 31.58f, stubX1 = 123.78f, stubZ0 = 27.58f },
    };

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return $"{active.path} has unsaved changes: save it first.";
        string keep = active.path;
        var log = new List<string>();
        log.AddRange(ConvertRooms());
        log.Add(BuildShell());
        log.Add(MakeMap());
        log.Add(AddToBuildSettings(ShellPath));
        log.Add(SetupCore());
        log.Add(NoStaticBatching());
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(keep)) EditorSceneManager.OpenScene(keep, OpenSceneMode.Single);
        return string.Join("\n", log);
    }

    // ---------------------------------------------------------------- 1. Room scenes

    public static List<string> ConvertRooms()
    {
        var log = new List<string>();
        // Outer walls, in the room's space: left x -13.16..-12.6, right 12.6..13.16, back z 7..7.56; sides z -7..7.
        log.Add(Room("Room_01", () =>
        {
            Back(); Left(-7f, 7f);
            Right(-7f, -1.4f, "Wall_Right_Front"); Right(1.4f, 7f, "Wall_Right_Back"); Right(-1.4f, 1.4f, "Wall_Right_AboveDoor", 3f);
            SetOpenings(new[] { Opening(RoomBounds.Side.Right, 0f, 2.8f, 3.0f) });
        }));
        log.Add(Room("Room_02", () =>
        {
            // The doorway lines up with Room 1's door (2.8 wide, 3 high).
            Back(); Right(-7f, 7f);
            Left(-7f, -1.4f, "Wall_Left_Front"); Left(1.4f, 7f, "Wall_Left_Back"); Left(-1.4f, 1.4f, "Wall_Left_AboveEntrance", 3f);
            Entrance("Entry_Door_from_Room_01");
            SetOpenings(new[] { Opening(RoomBounds.Side.Left, 0f, 2.8f, 3.0f) });
            // The vent: squeeze into the duct behind the back wall (above its floor, in the middle).
            var exit = Root("Vent_Exit_to_Room_03 (light jump, fan broken)").GetComponent<RoomExit>();
            var pt = Child(exit.transform, "PassThrough (into the duct)");
            pt.position = new Vector3(7f, DuctFloor + 0.7f, (DuctInZ0 + DuctInZ1) / 2f);
            Set(exit, "passThrough", pt);
        }));
        log.Add(Room("Room_03", () =>
        {
            Left(-7f, 7f); Right(-7f, 7f);
            Wall("Wall_Back_Left", -13.16f, 7.6f, 0f, 7f, 7.56f); Wall("Wall_Back_Right", 10.4f, 13.16f, 0f, 7f, 7.56f);
            Wall("Wall_Back_AboveDoor", 7.6f, 10.4f, 3f, 7f, 7.56f);
            SetOpenings(new[] { Opening(RoomBounds.Side.Back, 9f, 2.8f, 3.0f) });
            HideInFacility(Find("Room/Doorway_Dark"));
        }));
        log.Add(Room("Room_04", () =>
        {
            Back();
            Left(-7f, -6.1f, "Wall_Left_Front"); Left(-3.1f, 7f, "Wall_Left_Back"); Left(-6.1f, -3.1f, "Wall_Left_AboveEntrance", 3f);
            Right(-7f, 4.1f, "Wall_Right_Front"); Right(5.9f, 7f, "Wall_Right_Back"); Right(4.1f, 5.9f, "Wall_Right_AboveExit", 2.5f);
            Entrance("Entry_Door_from_Room_03");
            SetOpenings(new[] { Opening(RoomBounds.Side.Left, -4.6f, 3.0f, 3.0f), Opening(RoomBounds.Side.Right, 5f, 1.8f, 2.5f) });
            HideInFacility(Find("Room/Exit_Doorway_Dark"));
        }));
        log.Add(Room("Room_05", () =>
        {
            // The doorway in lines up with Room 4's exit (1.8 wide, 2.5 high); the exit is in the back wall.
            Left(-7f, 4.1f, "Wall_Left_Front"); Left(5.9f, 7f, "Wall_Left_Back"); Left(4.1f, 5.9f, "Wall_Left_AboveDoor", 2.5f);
            Right(-7f, 7f);
            Wall("Wall_Back_Left", -13.16f, 9.1f, 0f, 7f, 7.56f); Wall("Wall_Back_Right", 10.9f, 13.16f, 0f, 7f, 7.56f);
            Wall("Wall_Back_AboveExit", 9.1f, 10.9f, 2.5f, 7f, 7.56f);
            EntryDoor("Entry_Door_from_Room_04", 5f, 1.8f, 2.5f);
            Entrance("Entry_Door_from_Room_04");
            SetOpenings(new[] { Opening(RoomBounds.Side.Left, 5f, 1.8f, 2.5f), Opening(RoomBounds.Side.Back, 10f, 1.8f, 2.5f) });
            HideInFacility(Find("Room/Entry_Doorway_Dark"));
            HideInFacility(Find("Room/Exit_Doorway_Dark"));
        }));
        log.Add(Room("Room_06", () =>
        {
            // The doorway is as big as its door (2.2 wide, 3 high).
            Back();
            Left(-7f, 3.9f, "Wall_Left_Front"); Left(6.1f, 7f, "Wall_Left_Back"); Left(3.9f, 6.1f, "Wall_Left_AboveEntrance", 3f);
            Right(-7f, -5.3f, "Wall_Right_Front"); Right(-3.5f, 7f, "Wall_Right_Back"); Right(-5.3f, -3.5f, "Wall_Right_AboveExit", 2.5f);
            var old = Find("Entry_Door_from_Room_04"); // before Room 5 came in between
            if (old != null) old.name = "Entry_Door_from_Room_05";
            Entrance("Entry_Door_from_Room_05");
            SetOpenings(new[] { Opening(RoomBounds.Side.Left, 5f, 2.2f, 3.0f) });
        }));
        return log;
    }

    static string Room(string name, System.Action edit)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity", OpenSceneMode.Single);
        edit();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"{name}: doorways ready";
    }

    /// <summary>The way in: a real gap in the left wall, its shutter closes, the dark panel goes in the facility.</summary>
    static void Entrance(string entryName)
    {
        var entry = Root(entryName);
        HideInFacility(entry.transform.Find("Doorway_Dark"));
        var shutterT = entry.transform.Cast<Transform>().First(t => t.name.StartsWith("Door_Metal"));
        var shutter = shutterT.gameObject;
        shutter.isStatic = false;
        shutter.layer = Ground; // blocks the player and the guards' view like a wall
        var box = Ensure<BoxCollider>(shutter);
        float thick = 0.3f / Mathf.Max(shutterT.lossyScale.x, 0.001f);
        box.size = new Vector3(thick, 1f, 1f);
        var door = Ensure<Door>(shutter);
        Set(door, "openOffset", new Vector3(0f, -3.05f, 0f));
        Set(door, "bouncesWhenBlocked", true);
        var re = Ensure<RoomEntrance>(entry);
        Set(re, "shutter", door);
    }

    /// <summary>A metal door in the left wall's doorway, for a room built with an open one.</summary>
    static void EntryDoor(string entryName, float z, float width, float height)
    {
        if (Find(entryName) != null) return;
        var entry = new GameObject(entryName).transform;
        var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Graybox/Graybox_Metal_Door.mat");
        Box("Door_Metal (closed behind you)", entry, new Vector3(-12.58f, 0f, z - width / 2f), new Vector3(-12.52f, height, z + width / 2f), metal, Ground, true);
    }

    static void Back() => Wall("Wall_Back", -13.16f, 13.16f, 0f, 7f, 7.56f);
    static void Left(float z0, float z1, string name = "Wall_Left", float bottom = 0f) => Wall(name, -13.16f, -12.6f, bottom, z0, z1);
    static void Right(float z0, float z1, string name = "Wall_Right", float bottom = 0f) => Wall(name, 12.6f, 13.16f, bottom, z0, z1);

    /// <summary>
    /// Room/name as a box from (x0, bottom, z0) to (x1, WallTop, z1) in the room's space: resized if it is there,
    /// otherwise a copy of the room's other walls (same look, collider and layer).
    /// </summary>
    static void Wall(string name, float x0, float x1, float bottom, float z0, float z1)
    {
        var room = Find("Room");
        var t = room.Find(name);
        if (t == null)
        {
            var like = room.Cast<Transform>().First(c => c.name.StartsWith("Wall_") && c.GetComponent<MeshRenderer>() != null && !c.name.Contains("Front_Low"));
            t = Object.Instantiate(like.gameObject, room).transform;
            t.name = name;
        }
        t.localRotation = Quaternion.identity;
        t.localPosition = new Vector3((x0 + x1) / 2f, (bottom + WallTop) / 2f, (z0 + z1) / 2f);
        t.localScale = new Vector3(x1 - x0, WallTop - bottom, z1 - z0);
    }

    static RoomBounds.Opening Opening(RoomBounds.Side side, float along, float width, float height) =>
        new RoomBounds.Opening { side = side, along = along, width = width, height = height };

    static void SetOpenings(RoomBounds.Opening[] openings)
    {
        var rb = Object.FindAnyObjectByType<RoomBounds>();
        var so = new SerializedObject(rb);
        var arr = so.FindProperty("openings");
        arr.arraySize = openings.Length;
        for (int i = 0; i < openings.Length; i++)
        {
            var e = arr.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("side").enumValueIndex = (int)openings[i].side;
            e.FindPropertyRelative("along").floatValue = openings[i].along;
            e.FindPropertyRelative("width").floatValue = openings[i].width;
            e.FindPropertyRelative("height").floatValue = openings[i].height;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void HideInFacility(Transform t)
    {
        if (t != null && t.GetComponent<HiddenInFacility>() == null) t.gameObject.AddComponent<HiddenInFacility>();
    }

    // ---------------------------------------------------------------- 2. The facility shell

    static Material floorMat, wallMat, ductMat, propMat, groundMat, soilMat;

    public static string BuildShell()
    {
        floorMat = Mat("Facility_Floor", new Color(0.44f, 0.45f, 0.47f));
        wallMat = Mat("Facility_Wall", new Color(0.66f, 0.67f, 0.69f));
        ductMat = Mat("Facility_Duct", new Color(0.52f, 0.56f, 0.6f));
        propMat = Mat("Facility_Prop", new Color(0.55f, 0.57f, 0.62f));
        groundMat = Mat("Facility_Ground", new Color(0.16f, 0.17f, 0.19f));
        soilMat = Mat("Facility_Soil", new Color(0.30f, 0.22f, 0.15f));

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Below everything, so the gaps between rooms read as the building's concrete slab, not the sky.
        var ground = Box("Ground", null, new Vector3(SoilX0, -0.35f, SoilZ0), new Vector3(SoilX1, -0.25f, SoilZ1), groundMat, 0, false);
        ground.isStatic = true;

        BuildDuct();
        foreach (var c in Corridors) BuildCorridor(c);
        BuildThresholds();
        BuildOtherRooms();
        int soil = BuildSoil();

        EditorSceneManager.SaveScene(scene, ShellPath);
        return $"{ShellPath}: built ({soil} soil blocks)";
    }

    static void BuildDuct()
    {
        var root = new GameObject("Duct_Room02_to_Room03 (vent)").transform;
        float zMid = (DuctInZ0 + DuctInZ1) / 2f;
        Box("Duct_Floor", root, new Vector3(DuctX0, 0f, DuctZ0), new Vector3(DuctX1, DuctFloor, DuctZ1), ductMat, Ground, true);
        // Low on the camera side so the player in the duct stays in view.
        Box("Duct_Side_South", root, new Vector3(DuctX0, DuctFloor, DuctZ0), new Vector3(DuctX1, DuctFloor + 0.6f, DuctInZ0), ductMat, Ground, true);
        Box("Wall_Duct_North", root, new Vector3(DuctX0, 0f, DuctInZ1), new Vector3(DuctX1, WallTop, DuctZ1), ductMat, Ground, true);
        Box("Wall_Duct_West", root, new Vector3(DuctX0 - 0.3f, 0f, DuctZ0), new Vector3(DuctX0, WallTop, DuctZ1), ductMat, Ground, true);
        // Invisible walls: light-gravity jumps can't leave the duct (Room 2's own bounds close the south side).
        Bound("Bound_North", root, new Vector3(DuctX0 - 1f, -3f, DuctZ1), new Vector3(DuctX1 + 0.6f, 15f, DuctZ1 + 1f));
        Bound("Bound_West", root, new Vector3(DuctX0 - 1f, -3f, DuctZ0 - 0.6f), new Vector3(DuctX0, 15f, DuctZ1));
        Bound("Bound_South_PastRoom02", root, new Vector3(39.4f, -3f, DuctInZ0 - 1f), new Vector3(DuctX1, 15f, DuctInZ0));

        // The far end: squeeze through Room 3's vent and drop into its pen (Room 3's left wall is at x 43.48..44.04).
        var vent = new GameObject("VentPassage_into_Room03").transform;
        vent.SetParent(root, false);
        vent.position = new Vector3(DuctX1 - 0.45f, DuctFloor + 0.7f, zMid);
        var trig = vent.gameObject.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.size = new Vector3(0.9f, 1.4f, DuctInZ1 - DuctInZ0);
        vent.gameObject.layer = IgnoreRaycast;
        var target = Child(vent, "Target (inside Room 3, under its vent)");
        target.position = new Vector3(45.04f, 2.1f, zMid);
        Set(vent.gameObject.AddComponent<VentPassage>(), "target", target);

        Zone("CameraZone_Duct", root, new Vector3(DuctX0, -2f, DuctZ0), new Vector3(DuctX1, 8f, DuctZ1));
    }

    static void BuildCorridor(Corridor c)
    {
        float CorX0 = c.x0, CorX1 = c.x1, CorZ0 = c.z0, CorZ1 = c.z1, StubX1 = c.stubX1, StubZ0 = c.stubZ0;
        var root = new GameObject(c.name).transform;
        Box("Floor", root, new Vector3(CorX0, -0.2f, CorZ0), new Vector3(CorX1, 0f, CorZ1), floorMat, Ground, true);
        Box("Floor_FromDoor", root, new Vector3(CorX0, -0.2f, StubZ0), new Vector3(StubX1, 0f, CorZ0), floorMat, Ground, true);
        Box("Wall_North", root, new Vector3(CorX0 - 0.3f, 0f, CorZ1), new Vector3(CorX1, WallTop, CorZ1 + 0.3f), wallMat, Ground, true);
        Box("Wall_West", root, new Vector3(CorX0 - 0.3f, 0f, StubZ0), new Vector3(CorX0, WallTop, CorZ1), wallMat, Ground, true);
        Box("Wall_East_OfStub", root, new Vector3(StubX1, 0f, StubZ0), new Vector3(StubX1 + 0.3f, WallTop, CorZ0 - 0.3f), wallMat, Ground, true);
        // Low on the camera side.
        Box("Side_South_Low", root, new Vector3(StubX1, 0f, CorZ0 - 0.3f), new Vector3(CorX1, FrontTop, CorZ0), wallMat, Ground, true);
        Bound("Bound_North", root, new Vector3(CorX0 - 1f, -3f, CorZ1 + 0.3f), new Vector3(CorX1 + 0.6f, 15f, CorZ1 + 1.3f));
        Bound("Bound_West", root, new Vector3(CorX0 - 1f, -3f, StubZ0 - 0.6f), new Vector3(CorX0, 15f, CorZ1 + 1.3f));
        Bound("Bound_SouthEast", root, new Vector3(StubX1, -3f, StubZ0), new Vector3(CorX1, 15f, CorZ0));
        Zone("CameraZone_Corridor", root, new Vector3(CorX0, -2f, StubZ0), new Vector3(CorX1, 8f, CorZ1));
    }

    /// <summary>Floor across each doorway's wall thickness (the room floors stop at the walls).</summary>
    static void BuildThresholds()
    {
        var root = new GameObject("Doorway_Floors").transform;
        Box("Room01_to_Room02", root, new Vector3(12.6f, -0.2f, -1.5f), new Vector3(13.72f, 0f, 1.5f), floorMat, Ground, true);
        Box("Room03_BackDoor", root, new Vector3(64.24f, -0.2f, 12.36f), new Vector3(67.04f, 0f, 12.92f), floorMat, Ground, true);
        Box("Room04_Entrance", root, new Vector3(72.8f, -0.2f, 13.92f), new Vector3(73.36f, 0f, 16.92f), floorMat, Ground, true);
        Box("Room04_to_Room05", root, new Vector3(98.56f, -0.2f, 23.82f), new Vector3(99.68f, 0f, 26.22f), floorMat, Ground, true);
        Box("Room05_Exit", root, new Vector3(121.18f, -0.2f, 27.02f), new Vector3(123.38f, 0f, 27.58f), floorMat, Ground, true);
        Box("Room06_Entrance", root, new Vector3(128.44f, -0.2f, 28.58f), new Vector3(129f, 0f, 31.58f), floorMat, Ground, true);
    }

    // The facility's other rooms: outer rectangle (x0, x1, z0, z1); lowBack for rooms in front of (below on screen)
    // a playable room, so their back wall never hides it.
    static readonly (string name, float x0, float x1, float z0, float z1, bool lowBack)[] Others =
    {
        ("Other_West_of_Room01", -40f, -13.36f, -7.56f, 7.56f, false),
        ("Other_North_of_Room01", -13.16f, 13.16f, 7.76f, 22f, false),
        ("Other_South_of_Room01", -13.16f, 13.16f, -22f, -7.76f, true),
        ("Other_North_of_Room02", 13.36f, 39.3f, 10.46f, 24f, false),
        ("Other_South_of_Room02", 13.36f, 39.48f, -22f, -7.76f, true),
        ("Other_South_of_Room03", 43.48f, 69.8f, -16f, -2.4f, true),
        ("Other_North_of_Room03", 43.68f, 63.64f, 13.12f, 27f, false),
        ("Other_South_of_Room04", 72.8f, 99.12f, -2f, 12.26f, true),
        ("Other_South_of_Room05", 99.32f, 125.44f, -2f, 12.26f, true),
        ("Other_South_of_Room06", 128.44f, 154.76f, 3.06f, 17.32f, true),
        ("Other_North_of_Room04", 72.8f, 99.12f, 27.78f, 42f, false),
        ("Other_North_of_Room05", 99.32f, 120.28f, 27.78f, 42f, false),
        ("Other_North_of_Room06", 128.44f, 154.76f, 32.84f, 47f, false),
        ("Other_East_of_Room06", 154.96f, 181f, 17.52f, 32.64f, false),
    };

    static void BuildOtherRooms()
    {
        var all = new GameObject("Other_Rooms (not playable)").transform;
        var slow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Slow.prefab");
        var fast = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Fast.prefab");
        for (int n = 0; n < Others.Length; n++)
        {
            var o = Others[n];
            var room = new GameObject(o.name).transform;
            room.SetParent(all, false);
            Vector3 c = new Vector3((o.x0 + o.x1) / 2f, 0f, (o.z0 + o.z1) / 2f);
            room.position = c;
            const float t = 0.3f;
            Box("Floor", room, new Vector3(o.x0, -0.2f, o.z0), new Vector3(o.x1, 0f, o.z1), floorMat, 0, true);
            Box(o.lowBack ? "Side_North_Low" : "Wall_North", room, new Vector3(o.x0, 0f, o.z1 - t), new Vector3(o.x1, o.lowBack ? FrontTop : WallTop, o.z1), wallMat, 0, true);
            Box("Side_South_Low", room, new Vector3(o.x0, 0f, o.z0), new Vector3(o.x1, FrontTop, o.z0 + t), wallMat, 0, true);
            Box("Wall_West", room, new Vector3(o.x0, 0f, o.z0 + t), new Vector3(o.x0 + t, WallTop, o.z1 - t), wallMat, 0, true);
            Box("Wall_East", room, new Vector3(o.x1 - t, 0f, o.z0 + t), new Vector3(o.x1, WallTop, o.z1 - t), wallMat, 0, true);

            // A few blocks (desks, crates, machines) so each room reads as a room.
            var rng = new System.Random(17 + n * 31);
            float w = o.x1 - o.x0, d = o.z1 - o.z0;
            for (int i = 0; i < 4; i++)
            {
                float bx = (float)(rng.NextDouble() * 2.2 + 1.0), bz = (float)(rng.NextDouble() * 1.4 + 0.8), bh = (float)(rng.NextDouble() * 0.9 + 0.7);
                float px = o.x0 + 1.5f + (float)rng.NextDouble() * (w - 3f - bx);
                float pz = (i % 2 == 0) ? o.z1 - t - 0.2f - bz : o.z0 + t + 0.6f + (float)rng.NextDouble() * (d * 0.3f);
                Box($"Block_{i}", room, new Vector3(px, 0f, pz), new Vector3(px + bx, bh, pz + bz), propMat, 0, true);
            }

            // Guards walking their rounds (an inset rectangle; a second guard in big rooms walks across).
            float ix = Mathf.Max(1f, w / 2f - 3.2f), iz = Mathf.Max(1f, d / 2f - 3.4f);
            MakeBackgroundGuard(n % 2 == 0 ? slow : fast, room, "Guard_Round", new[]
            {
                new Vector3(-ix, 0f, -iz), new Vector3(ix, 0f, -iz), new Vector3(ix, 0f, iz), new Vector3(-ix, 0f, iz),
            }, 1.4f + 0.1f * (n % 4));
            if (w * d > 300f)
                MakeBackgroundGuard(n % 2 == 0 ? fast : slow, room, "Guard_Across", new[]
                {
                    new Vector3(ix * 0.6f, 0f, 0f), new Vector3(-ix * 0.6f, 0f, 0f),
                }, 1.7f);
        }
    }

    // ---------------------------------------------------------------- Soil

    const float SoilX0 = -45f, SoilX1 = 195f, SoilZ0 = -35f, SoilZ1 = 60f;
    // In front of a room (below it on screen) the soil is cut down this far, so it never hides the room's floor
    // (the camera looks down at about 50 degrees: a 4 m bank 3.5 m away just clears the front wall's foot).
    const float CutDepth = 3.5f;

    /// <summary>
    /// Packed soil fills every space that isn't a room, a corridor or the duct, up to the top of the walls, as a
    /// few big blocks. Returns how many.
    /// </summary>
    static int BuildSoil()
    {
        var spaces = new List<Rect>();
        foreach (var r in Rooms) spaces.Add(Rect.MinMaxRect(r.pos.x - 13.16f, r.pos.z - 7.56f, r.pos.x + 13.16f, r.pos.z + 7.56f));
        spaces.Add(Rect.MinMaxRect(DuctX0 - 0.3f, DuctZ0, DuctX1, DuctZ1));
        foreach (var c in Corridors)
        {
            spaces.Add(Rect.MinMaxRect(c.x0 - 0.3f, c.z0 - 0.3f, c.x1, c.z1 + 0.3f));
            spaces.Add(Rect.MinMaxRect(c.x0 - 0.3f, c.stubZ0, c.stubX1 + 0.3f, c.z0));
        }
        foreach (var o in Others) spaces.Add(Rect.MinMaxRect(o.x0, o.z0, o.x1, o.z1));

        // Where the soil is cut down: in front of each room, the duct's open end and the corridors.
        var cuts = new List<(Rect r, float top)>();
        foreach (var r in Rooms) cuts.Add((Rect.MinMaxRect(r.pos.x - 13.16f, r.pos.z - 7.56f - CutDepth, r.pos.x + 13.16f, r.pos.z - 7.56f), FrontTop));
        cuts.Add((Rect.MinMaxRect(DuctX0, DuctZ0 - CutDepth, DuctX1, DuctZ0), DuctFloor + 0.6f));
        foreach (var c in Corridors) cuts.Add((Rect.MinMaxRect(c.stubX1, c.z0 - 0.3f - CutDepth, c.x1, c.z0 - 0.3f), FrontTop));

        // A grid on every edge, each cell soil (with its height) or not, merged into as few boxes as it takes.
        var xs = new SortedSet<float> { SoilX0, SoilX1 };
        var zs = new SortedSet<float> { SoilZ0, SoilZ1 };
        foreach (var r in spaces.Concat(cuts.Select(c => c.r))) { xs.Add(Snap(r.xMin)); xs.Add(Snap(r.xMax)); zs.Add(Snap(r.yMin)); zs.Add(Snap(r.yMax)); }
        var X = xs.Where(x => x >= SoilX0 && x <= SoilX1).ToArray();
        var Z = zs.Where(z => z >= SoilZ0 && z <= SoilZ1).ToArray();
        int nx = X.Length - 1, nz = Z.Length - 1;
        var top = new float[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                var c = new Vector2((X[i] + X[i + 1]) / 2f, (Z[j] + Z[j + 1]) / 2f);
                if (spaces.Any(r => r.Contains(c))) { top[i, j] = 0f; continue; }
                float h = WallTop;
                foreach (var cut in cuts) if (cut.r.Contains(c)) h = Mathf.Min(h, cut.top);
                top[i, j] = h;
            }

        var root = new GameObject("Soil (packed earth between the rooms)").transform;
        var done = new bool[nx, nz];
        int count = 0;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float h = top[i, j];
                if (done[i, j] || h <= 0f) continue;
                int i1 = i;
                while (i1 + 1 < nx && !done[i1 + 1, j] && top[i1 + 1, j] == h) i1++;
                int j1 = j;
                while (j1 + 1 < nz && Enumerable.Range(i, i1 - i + 1).All(k => !done[k, j1 + 1] && top[k, j1 + 1] == h)) j1++;
                for (int a = i; a <= i1; a++) for (int b = j; b <= j1; b++) done[a, b] = true;
                var go = Box($"Soil_{count++}", root, new Vector3(X[i], -0.25f, Z[j]), new Vector3(X[i1 + 1], h, Z[j1 + 1]), soilMat, 0, false);
                go.isStatic = true;
            }
        return count;
    }

    static float Snap(float v) => Mathf.Round(v * 100f) / 100f;

    /// <summary>The real guard's look, without its brain: walks a round, sees nothing, catches no one.</summary>
    static void MakeBackgroundGuard(GameObject prefab, Transform room, string name, Vector3[] patrol, float speed)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, room);
        go.name = name;
        go.transform.localPosition = patrol[0];
        Vector3 dir = patrol[1] - patrol[0];
        go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        foreach (var c in go.GetComponents<Guard>()) Object.DestroyImmediate(c, true);
        foreach (var c in go.GetComponents<Swallowable>()) Object.DestroyImmediate(c, true);
        foreach (var c in go.GetComponents<Collider>()) Object.DestroyImmediate(c, true);
        foreach (var c in go.GetComponents<Rigidbody>()) Object.DestroyImmediate(c, true);
        var cone = go.transform.Find("VisionCone");
        if (cone != null) cone.gameObject.SetActive(false);
        var bg = go.AddComponent<BackgroundGuard>();
        var so = new SerializedObject(bg);
        var p = so.FindProperty("patrol");
        p.arraySize = patrol.Length;
        for (int i = 0; i < patrol.Length; i++) p.GetArrayElementAtIndex(i).vector3Value = patrol[i];
        so.FindProperty("speed").floatValue = speed;
        var legs = go.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Leg_")).ToArray();
        var l = so.FindProperty("legs");
        l.arraySize = legs.Length;
        for (int i = 0; i < legs.Length; i++) l.GetArrayElementAtIndex(i).objectReferenceValue = legs[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- 3-5. Map, build settings, Core

    static string MakeMap()
    {
        var map = AssetDatabase.LoadAssetAtPath<FacilityMap>(MapPath);
        bool created = map == null;
        if (created)
        {
            map = ScriptableObject.CreateInstance<FacilityMap>();
            AssetDatabase.CreateAsset(map, MapPath);
        }
        var so = new SerializedObject(map);
        var arr = so.FindProperty("rooms");
        arr.arraySize = Rooms.Length;
        for (int i = 0; i < Rooms.Length; i++)
        {
            var e = arr.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("scene").stringValue = Rooms[i].scene;
            e.FindPropertyRelative("position").vector3Value = Rooms[i].pos;
        }
        so.FindProperty("shellScene").stringValue = "Facility";
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(map);
        return $"{MapPath}: {(created ? "created" : "updated")}";
    }

    static string AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return $"Build settings: {path} already there";
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        return $"Build settings: added {path}";
    }

    /// <summary>
    /// Rooms next to the current one are moved into place at runtime; walls merged by static batching would be
    /// drawn where the scene had them. (WebGL already has it off.)
    /// </summary>
    static string NoStaticBatching()
    {
        foreach (var t in new[] { BuildTarget.StandaloneWindows64, BuildTarget.StandaloneLinux64, BuildTarget.StandaloneOSX, BuildTarget.WebGL })
            PlayerSettings.SetStaticBatchingForPlatform(t, false);
        return "Player settings: static batching off (rooms are moved into place at runtime)";
    }

    static string SetupCore()
    {
        var root = PrefabUtility.LoadPrefabContents(CorePath);
        var gm = root.GetComponentInChildren<GameManager>(true);
        var director = Ensure<FacilityDirector>(gm.gameObject);
        var gmSo = new SerializedObject(gm);
        var cam = gmSo.FindProperty("roomCamera").objectReferenceValue as RoomCamera;
        gmSo.FindProperty("facility").objectReferenceValue = director;
        gmSo.ApplyModifiedPropertiesWithoutUndo();
        Set(director, "gameManager", gm);
        Set(director, "roomCamera", cam);
        var player = root.GetComponentInChildren<PlayerController>(true);
        var cut = Ensure<WallCutaway>(cam.gameObject);
        Set(cut, "target", player.transform);
        PrefabUtility.SaveAsPrefabAsset(root, CorePath);
        PrefabUtility.UnloadPrefabContents(root);
        return "Core: FacilityDirector on the GameManager, WallCutaway on the camera";
    }

    // ---------------------------------------------------------------- helpers

    static T Ensure<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static GameObject Root(string name) =>
        SceneManager.GetActiveScene().GetRootGameObjects().First(g => g.name == name);

    static Transform Find(string path)
    {
        var parts = path.Split('/');
        var root = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == parts[0]);
        if (root == null) return null;
        return parts.Length == 1 ? root.transform : root.transform.Find(string.Join("/", parts.Skip(1)));
    }

    static Transform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
        return t;
    }

    /// <summary>A box between two world corners.</summary>
    static GameObject Box(string name, Transform parent, Vector3 min, Vector3 max, Material mat, int layer, bool collider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = (min + max) / 2f;
        go.transform.localScale = new Vector3(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y), Mathf.Abs(max.z - min.z));
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.layer = layer;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Bound(string name, Transform parent, Vector3 min, Vector3 max)
    {
        var go = new GameObject(name);
        go.layer = IgnoreRaycast;
        go.transform.SetParent(parent, false);
        go.transform.position = (min + max) / 2f;
        go.AddComponent<BoxCollider>().size = new Vector3(max.x - min.x, max.y - min.y, max.z - min.z);
    }

    static void Zone(string name, Transform parent, Vector3 min, Vector3 max)
    {
        var go = new GameObject(name);
        go.layer = IgnoreRaycast;
        go.transform.SetParent(parent, false);
        go.transform.position = (min + max) / 2f;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(max.x - min.x, max.y - min.y, max.z - min.z);
        go.AddComponent<CameraZone>();
    }

    static Material Mat(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Facility");
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) throw new System.Exception($"{target.GetType().Name}.{field} not found");
        switch (value)
        {
            case Object o: p.objectReferenceValue = o; break;
            case bool b: p.boolValue = b; break;
            case float f: p.floatValue = f; break;
            case Vector3 v: p.vector3Value = v; break;
            default: throw new System.Exception($"Set: unsupported {value?.GetType()}");
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

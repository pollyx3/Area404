// Builds Room_04 "Archive Room" (see room4.md and its layout sketch). Graybox look: the materials in
// Assets/Art/Materials/Graybox are the pre-art-pass graybox ones. Also turns Room_03's end-of-game
// exit into the way into Room_04. Run in the Editor:
//   unity command script run --file AgentScripts/BuildRoom04.cs --entry BuildRoom04.All
//
// Seen from the camera (x to the right, z up the screen). The room is 25.2 x 14 (x -12.6..12.6, z -7..7).
// Four thin dividing walls stand alternately on the front and back walls; three doors along z = 0.5
// close the gaps between their ends, so the room is a chain of areas:
//   spawn area (left, with the slot)  -D1-  aisle 2 (front middle)  -D2-  aisle 3 (back middle)  -D3-  exit area (right)
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildRoom04
{
    const string RoomPath = "Assets/Scenes/Room_04.unity";
    const string Mats = "Assets/Art/Materials/Graybox/";
    const int Ground = 6, IgnoreRaycast = 2, Swallowable = 10;
    // Outer walls are WallHeight tall, like every room in the facility (BuildFacility.cs); inside walls are Height.
    const float WallHeight = 4f;
    const float Height = 3f, DoorZ = 0.5f, DoorThickness = 0.3f;
    const float InnerX = 12.6f, InnerZ = 7f;
    // Invisible walls above the dividers and doors reach up to here (the room bounds' top), so nobody jumps over.
    const float BlockTop = 15f;
    const float DividerThickness = 0.5f;
    const float CrateSize = 1.0f;
    // The shelf under each cartridge: a platform to jump onto (the alien jumps 1.4 m at normal gravity).
    const float ShelfTop = 1.1f, ShelfDepth = 1.0f, ShelfWidth = 1.6f, CartridgeLedgeTop = 2.45f;

    // Dividing walls: center x, z range.
    static readonly (string name, float x, float z0, float z1)[] Dividers =
    {
        ("Divider_1", -5.0f, -InnerZ, 1.0f),
        ("Divider_2", -1.0f, 0.0f, InnerZ),
        ("Divider_3", 3.0f, -InnerZ, 1.0f),
        ("Divider_4", 7.0f, 0.0f, InnerZ),
    };
    static float Left(int i) => Dividers[i].x - DividerThickness / 2f;
    static float Right(int i) => Dividers[i].x + DividerThickness / 2f;

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string>();
        log.Add(BuildRoom());
        log.Add(LinkRoom03());
        AddToBuildSettings(RoomPath);
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    static string BuildRoom()
    {
        var scene = EditorSceneManager.OpenScene(RoomPath, OpenSceneMode.Single);
        var keep = new HashSet<string> { "Directional Light", "RoomBounds", "Spawn_default", "CameraAnchor" };
        foreach (var r in scene.GetRootGameObjects())
            if (!keep.Contains(r.name)) Object.DestroyImmediate(r);
        GameObject Root(string n) => scene.GetRootGameObjects().First(r => r.name == n);

        var floorMat = Mat("Graybox_Floor");
        var wallMat = Mat("Graybox_Wall");

        // ---------- Floor and walls (exit doorway in the right wall, near the back) ----------
        var room = new GameObject("Room").transform;
        Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(InnerX * 2f, 0.2f, InnerZ * 2f), floorMat, Ground);
        const float wallT = 0.56f, exitZ = 5f, exitHalf = 0.9f;
        float wx = InnerX + wallT / 2f, wz = InnerZ + wallT / 2f;
        // Left wall, with the doorway in from Room 3 (z -6.1..-3.1, 3 m high).
        const float entryZ = -4.6f, entryHalf = 1.5f, entryTop = 3f;
        Box("Wall_Left_Front", room, new Vector3(-wx, WallHeight / 2f, (-InnerZ + entryZ - entryHalf) / 2f), new Vector3(wallT, WallHeight, entryZ - entryHalf + InnerZ), wallMat, Ground);
        Box("Wall_Left_Back", room, new Vector3(-wx, WallHeight / 2f, (entryZ + entryHalf + InnerZ) / 2f), new Vector3(wallT, WallHeight, InnerZ - entryZ - entryHalf), wallMat, Ground);
        Box("Wall_Left_AboveEntrance", room, new Vector3(-wx, (entryTop + WallHeight) / 2f, entryZ), new Vector3(wallT, WallHeight - entryTop, entryHalf * 2f), wallMat, Ground);
        Box("Wall_Back", room, new Vector3(0f, WallHeight / 2f, wz), new Vector3(InnerX * 2f + 2f * wallT, WallHeight, wallT), wallMat, Ground);
        Box("Wall_Front_Low", room, new Vector3(0f, 0.3f, -wz), new Vector3(InnerX * 2f + 2f * wallT, 0.6f, wallT), wallMat, Ground);
        float lowEnd = exitZ - exitHalf, highStart = exitZ + exitHalf;
        Box("Wall_Right_Front", room, new Vector3(wx, WallHeight / 2f, (-InnerZ + lowEnd) / 2f), new Vector3(wallT, WallHeight, lowEnd + InnerZ), wallMat, Ground);
        Box("Wall_Right_Back", room, new Vector3(wx, WallHeight / 2f, (highStart + InnerZ) / 2f), new Vector3(wallT, WallHeight, InnerZ - highStart), wallMat, Ground);
        Box("Wall_Right_AboveExit", room, new Vector3(wx, (2.5f + WallHeight) / 2f, exitZ), new Vector3(wallT, WallHeight - 2.5f, exitHalf * 2f), wallMat, Ground);
        Box("Exit_Doorway_Dark", room, new Vector3(wx + 0.2f, 1.25f, exitZ), new Vector3(0.1f, 2.5f, exitHalf * 2f), Mat("Graybox_VentOpening"), 0, false)
            .AddComponent<HiddenInFacility>(); // Room 5 is really there in the facility

        // ---------- Dividing walls, with invisible walls above them (no jumping over) ----------
        var dividers = new GameObject("Dividers").transform;
        foreach (var d in Dividers)
        {
            Vector3 size = new Vector3(DividerThickness, Height, d.z1 - d.z0);
            Box(d.name, dividers, new Vector3(d.x, Height / 2f, (d.z0 + d.z1) / 2f), size, wallMat, Ground);
            Invisible(d.name + "_Above", dividers, new Vector3(d.x, (Height + BlockTop) / 2f, (d.z0 + d.z1) / 2f), new Vector3(DividerThickness, BlockTop - Height, d.z1 - d.z0));
        }

        // ---------- Doors between the dividers' ends: they slide sideways into a divider to open ----------
        var doors = new GameObject("Doors").transform;
        var d1 = MakeDoor(doors, "Door_1_Red", Right(0), Left(1), -1, Red);   // into divider 1
        var d2 = MakeDoor(doors, "Door_2_Green", Right(1), Left(2), +1, Green); // into divider 3
        var d3 = MakeDoor(doors, "Door_3_Blue", Right(2), Left(3), +1, Blue);   // into divider 4

        // ---------- Cartridges, high up over a shelf (jump onto the shelf, then take it) ----------
        var items = new GameObject("Cartridges").transform;
        MakeCartridge(items, "Cartridge_1_Red", "red", Red, d1, new Vector3(Left(0), 0f, -2.6f), -1);   // Divider_1, spawn side
        MakeCartridge(items, "Cartridge_2_Green", "green", Green, d2, new Vector3(Left(2), 0f, -2.6f), -1); // Divider_3, aisle 2 side
        MakeCartridge(items, "Cartridge_3_Blue", "blue", Blue, d3, new Vector3(Left(3), 0f, 4.2f), -1);    // Divider_4, aisle 3 side

        // ---------- Two swallowable crates: they can jam a door instead of a knocked-out guard ----------
        var crates = new GameObject("Crates").transform;
        var cratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Item_Crate.prefab");
        MakeCrate(cratePrefab, crates, "Crate_Spawn", new Vector3(-8.0f, 0f, 3.0f), 15f);   // spawn area, for door 1
        MakeCrate(cratePrefab, crates, "Crate_Aisle2", new Vector3(-0.8f, 0f, -2.2f), -10f); // aisle 2, for door 2

        // ---------- The slot, on the left wall up from the spawn ----------
        var slot = new GameObject("CartridgeSlot");
        slot.transform.position = new Vector3(-InnerX, 0f, 0f);
        Box("Slot_Plate", slot.transform, new Vector3(-InnerX + 0.1f, 1.3f, 0f), new Vector3(0.2f, 0.9f, 1.1f), Mat("Graybox_Metal_Door"), 0, false);
        Box("Slot_Opening", slot.transform, new Vector3(-InnerX + 0.21f, 1.4f, 0f), new Vector3(0.02f, 0.12f, 0.5f), Mat("Graybox_VentOpening"), 0, false);
        var holder = new GameObject("Holder").transform;
        holder.SetParent(slot.transform, false);
        holder.position = new Vector3(-InnerX + 0.3f, 1.4f, 0f);
        holder.rotation = Quaternion.Euler(0f, 90f, 0f);
        var eject = new GameObject("EjectPoint").transform;
        eject.SetParent(slot.transform, false);
        eject.position = new Vector3(-InnerX + 1.0f, 0f, 0f);
        eject.rotation = Quaternion.Euler(0f, 90f, 0f);
        var cs = slot.AddComponent<CartridgeSlot>();
        Set(cs, "holder", holder);
        Set(cs, "ejectPoint", eject);

        // ---------- Exit area: a pillar in the open front part, to hide behind from the exit guard ----------
        Box("Pillar_Hide", new GameObject("Cover").transform, new Vector3(10.4f, 1.1f, -3.2f), new Vector3(1.6f, 2.2f, 1.6f), Mat("Graybox_Platform"), Ground);

        // ---------- Guards: one in aisle 2, one in aisle 3, one by the exit ----------
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Slow.prefab");
        MakeGuard(prefab, "Guard_Aisle2", new Vector3(-4.0f, 0f, -4.6f), 90f,
            new[] { new Vector3(1.5f, 0f, -4.6f), new Vector3(-4.0f, 0f, -4.6f) }, "Guard");
        MakeGuard(prefab, "Guard_Aisle3", new Vector3(0.2f, 0f, 3.4f), 90f,
            new[] { new Vector3(5.0f, 0f, 3.4f), new Vector3(0.2f, 0f, 3.4f) }, "Guard");
        // Walks back and forth from the exit doorway toward the pillar; walking down it looks (8 m) at the pillar.
        MakeGuard(prefab, "Guard_Exit", new Vector3(11.2f, 0f, 5.6f), 180f,
            new[] { new Vector3(11.2f, 0f, 0.0f), new Vector3(11.2f, 0f, 5.6f) }, "Guard");

        // ---------- Arrival (a closed door on the left wall, lower-left corner), spawn, checkpoint ----------
        const float spawnZ = -4.6f;
        var entry = new GameObject("Entry_Door_from_Room_03").transform;
        var entryDark = Box("Doorway_Dark", entry, new Vector3(-InnerX + 0.02f, 1.55f, spawnZ), new Vector3(0.04f, 3.1f, 3.0f), Mat("Graybox_VentOpening"), 0, false);
        var entryDoor = Box("Door_Metal (closed behind you)", entry, new Vector3(-InnerX + 0.05f, 1.5f, spawnZ), new Vector3(0.06f, 3.0f, 2.8f), Mat("Graybox_Metal_Door"), 0, false);
        Shutter(entry, entryDoor, entryDark);

        var spawnPos = new Vector3(-11.2f, 0.8f, spawnZ);
        var spawn = Root("Spawn_default");
        spawn.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, 90f, 0f));
        var cp = new GameObject("Checkpoint");
        cp.transform.position = new Vector3(spawnPos.x, 0f, spawnPos.z);
        var pad = Box("Pad", cp.transform, new Vector3(spawnPos.x, 0.02f, spawnPos.z), new Vector3(1.8f, 0.04f, 1.8f), Mat("Graybox_Checkpoint"), IgnoreRaycast, false);
        var trig = new GameObject("Trigger") { layer = IgnoreRaycast };
        trig.transform.SetParent(cp.transform, false);
        trig.transform.position = spawnPos;
        trig.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1.6f, 1.6f);
        var checkpoint = trig.AddComponent<Checkpoint>();
        Set(checkpoint, "spawn", spawn.GetComponent<SpawnPoint>());
        Set(checkpoint, "indicator", pad.GetComponent<Renderer>());

        // ---------- Exit: through the doorway in the right wall: the end screen ----------
        var exit = new GameObject("Exit_End_of_Game") { layer = IgnoreRaycast };
        exit.transform.position = new Vector3(InnerX - 0.15f, 0.8f, exitZ);
        var exitBox = exit.AddComponent<BoxCollider>();
        exitBox.isTrigger = true;
        exitBox.size = new Vector3(0.3f, 1.6f, exitHalf * 2f);
        var end = exit.AddComponent<GameEnd>();
        Set(end, "subtitle", "You made it out of the archive room.\nThanks for playing Area 404!");

        // ---------- Alarm (alert mode) ----------
        var alarm = new GameObject("Alarm");
        var ga = alarm.AddComponent<GuardAlert>();
        var lightGo = new GameObject("AlarmLight");
        lightGo.transform.SetParent(alarm.transform, false);
        lightGo.transform.position = new Vector3(0f, 6f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.15f, 0.1f);
        l.range = 30f;
        l.intensity = 4f;
        l.shadows = LightShadows.None;
        l.enabled = false;
        Set(ga, "alarmLight", l);

        // ---------- Room bounds and camera (same size as Room_03) ----------
        var rb = new SerializedObject(Root("RoomBounds").GetComponent<RoomBounds>());
        rb.FindProperty("center").vector3Value = Vector3.zero;
        rb.FindProperty("innerSize").vector2Value = new Vector2(InnerX * 2f, InnerZ * 2f);
        Openings(rb, (RoomBounds.Side.Left, -4.6f, 3.0f, 3.0f), (RoomBounds.Side.Right, 5f, 1.8f, 2.5f));
        rb.ApplyModifiedPropertiesWithoutUndo();
        Root("CameraAnchor").transform.position = new Vector3(0f, 18.6f, -22.75f);

        // ---------- Hints ----------
        Hint("Hint_Cartridges", new Vector3(-9.6f, 1.5f, -3f), new Vector3(6f, 3f, 8f),
            "The doors open with colored cartridges. Jump onto the shelf under one and press E to swallow it.\nBring it to the slot on the wall and press F. The slot holds one cartridge at a time.");
        Hint("Hint_Exit", new Vector3(8.5f, 1.5f, -0.5f), new Vector3(5f, 3f, 3f),
            "A guard walks between the exit and the pillar. Hide behind the pillar while it comes down,\nthen go around it and slip out the door behind its back.");
        Hint("Hint_Jam", new Vector3(-0.5f, 1.5f, -2.5f), new Vector3(6f, 3f, 5f),
            "A new cartridge pops the old one out, and its door shuts. Doors don't close on anything in the way...\nA knocked-out guard lying in a doorway keeps that door open.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Built and saved Room_04";
    }

    /// <summary>Room_03's door now leads into Room_04 (it used to end the game).</summary>
    static string LinkRoom03()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room_03.unity", OpenSceneMode.Single);
        var exit = scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith("Exit_"));
        if (exit == null) return "Room_03: no exit found";
        var end = exit.GetComponent<GameEnd>();
        var door = Object.FindObjectsByType<Door>(FindObjectsSortMode.None).First(d => d.name == "Door_Metal");
        if (end != null) Object.DestroyImmediate(end);
        var re = exit.GetComponent<RoomExit>() ?? exit.AddComponent<RoomExit>();
        Set(re, "targetScene", "Room_04");
        Set(re, "requiredDoor", door);
        exit.name = "Exit_to_Room_04 (needs open door)";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Room_03: exit now goes to Room_04";
    }

    static readonly Color Red = new Color(0.9f, 0.2f, 0.2f), Green = new Color(0.2f, 0.8f, 0.3f), Blue = new Color(0.2f, 0.45f, 1f);

    static Door MakeDoor(Transform parent, string name, float x0, float x1, int slideSign, Color color)
    {
        float width = x1 - x0, x = (x0 + x1) / 2f;
        var go = Box(name, parent, new Vector3(x, Height / 2f, DoorZ), new Vector3(width, Height, DoorThickness),
            ColoredMat("Graybox_Door_" + name.Split('_').Last(), color), Ground);
        var door = go.AddComponent<Door>();
        var so = new SerializedObject(door);
        // Sideways by its own width into the divider (thin as it is: the part inside is hidden).
        so.FindProperty("openOffset").vector3Value = new Vector3(slideSign * width, 0f, 0f);
        so.FindProperty("intoWall").boolValue = true;
        so.FindProperty("duration").floatValue = 0.8f;
        so.FindProperty("bouncesWhenBlocked").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        // Not over the door either (the invisible wall starts at the top of the closed door, so the open doorway stays open).
        Invisible(name + "_Above", parent, new Vector3(x, (Height + BlockTop) / 2f, DoorZ), new Vector3(width, BlockTop - Height, DoorThickness));
        return door;
    }

    /// <summary>
    /// A shelf against a divider (face at x = faceX, sticking out toward `side`), low enough to jump onto,
    /// and the cartridge on a small bracket high above it: out of reach from the floor, easy to take
    /// standing on the shelf.
    /// </summary>
    static void MakeCartridge(Transform parent, string name, string colorName, Color color, Door door, Vector3 face, int side)
    {
        Box(name + "_Shelf", parent, new Vector3(face.x + side * ShelfDepth / 2f, ShelfTop / 2f, face.z), new Vector3(ShelfDepth, ShelfTop, ShelfWidth), Mat("Graybox_Platform"), Ground);
        Box(name + "_Bracket", parent, new Vector3(face.x + side * 0.15f, CartridgeLedgeTop - 0.04f, face.z), new Vector3(0.3f, 0.08f, 0.6f), Mat("Graybox_Platform"), 0, false);
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = Swallowable;
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(face.x + side * 0.15f, CartridgeLedgeTop + 0.16f, face.z);
        go.transform.localScale = new Vector3(0.22f, 0.32f, 0.42f);
        go.GetComponent<Renderer>().sharedMaterial = Mat("Graybox_Item_Metal_Dark");
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true; // stays on its bracket until swallowed
        body.mass = 0.5f;
        var sw = go.AddComponent<Area404.Swallowable>();
        Set(sw, "displayName", char.ToUpper(colorName[0]) + colorName.Substring(1) + " cartridge");
        var c = go.AddComponent<Cartridge>();
        Set(c, "colorName", colorName);
        SetColor(c, "color", color);
        Set(c, "door", door);
    }

    static void MakeCrate(GameObject prefab, Transform parent, string name, Vector3 pos, float yaw)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.name = name;
        // Bigger than the prefab's 0.6 m, and immovable: it can't be pushed, only swallowed and spat out.
        g.transform.localScale = Vector3.one * CrateSize;
        g.transform.SetPositionAndRotation(pos + Vector3.up * CrateSize / 2f, Quaternion.Euler(0f, yaw, 0f));
        g.GetComponent<Rigidbody>().isKinematic = true;
        var so = new SerializedObject(g.GetComponent<Area404.Swallowable>());
        so.FindProperty("immovable").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        ArchiveBoxLook(g);
    }

    /// <summary>
    /// Re-dresses the crates in the open Room_04 as cardboard archive boxes (no rebuild):
    ///   unity command script run --file AgentScripts/BuildRoom04.cs --entry BuildRoom04.DressCrates
    /// </summary>
    public static string DressCrates()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var scene = EditorSceneManager.GetActiveScene();
        var crates = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Crates");
        if (crates == null) return "No Crates object in the open scene (" + scene.path + ")";
        foreach (Transform c in crates.transform) ArchiveBoxLook(c.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Dressed " + crates.transform.childCount + " crates";
    }

    /// <summary>
    /// A cardboard archive box (the materials of the room's box stack), drawn in place of the plain
    /// crate cube: a box with a lid that overhangs a little, a paper label with a colored stripe on
    /// the front and back, and a hand hole on each side. Only looks: the crate's own collider stays.
    /// </summary>
    static void ArchiveBoxLook(GameObject crate)
    {
        var old = crate.transform.Find("ArchiveBoxLook");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        crate.GetComponent<MeshRenderer>().enabled = false;
        var look = new GameObject("ArchiveBoxLook").transform;
        look.SetParent(crate.transform, false);
        var soft = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Models/Props/SoftBox.fbx");
        string props = "Assets/Art/Materials/Props/";
        Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(props + n + ".mat") ?? throw new System.Exception("Missing material " + n);
        void Part(string n, Vector3 pos, Vector3 scale, Material mat, bool rounded)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(look, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rounded && soft != null) go.GetComponent<MeshFilter>().sharedMesh = soft;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        // Local space of the 1 x 1 x 1 crate collider: -0.5..0.5 on every axis.
        Part("Box", new Vector3(0f, -0.08f, 0f), new Vector3(0.94f, 0.84f, 0.94f), M("ArchCard"), true);
        Part("Lid", new Vector3(0f, 0.39f, 0f), new Vector3(1f, 0.22f, 1f), M("ArchFrame"), true);
        foreach (float side in new[] { -1f, 1f })
        {
            Part(side < 0 ? "Label_Front" : "Label_Back", new Vector3(0f, -0.1f, side * 0.475f), new Vector3(0.46f, 0.28f, 0.02f), M("ArchPaper"), false);
            Part(side < 0 ? "Stripe_Front" : "Stripe_Back", new Vector3(0f, -0.01f, side * 0.487f), new Vector3(0.46f, 0.06f, 0.01f), M("ArchAccent"), false);
            Part(side < 0 ? "HandHole_Left" : "HandHole_Right", new Vector3(side * 0.474f, 0.05f, 0f), new Vector3(0.02f, 0.09f, 0.3f), M("PropWoodDark"), false);
        }
    }

    /// <summary>An invisible wall (Ignore Raycast, like the room bounds): blocks movement, not sight.</summary>
    static void Invisible(string name, Transform parent, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name) { layer = IgnoreRaycast };
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
        go.isStatic = true;
    }

    static GameObject MakeGuard(GameObject prefab, string name, Vector3 pos, float yaw, Vector3[] patrol, string displayName, bool pingPong = true)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.name = name;
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var so = new SerializedObject(g.GetComponent<Guard>());
        var pp = so.FindProperty("patrolPoints");
        pp.arraySize = patrol.Length;
        for (int i = 0; i < patrol.Length; i++) pp.GetArrayElementAtIndex(i).vector3Value = patrol[i];
        so.FindProperty("pingPong").boolValue = pingPong;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(g.GetComponent<Area404.Swallowable>(), "displayName", displayName);
        return g;
    }

    static void Hint(string name, Vector3 pos, Vector3 size, string text)
    {
        var go = new GameObject(name) { layer = IgnoreRaycast };
        go.transform.position = pos;
        var b = go.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.size = size;
        Set(go.AddComponent<HintZone>(), "hint", text);
    }

    /// <summary>
    /// The arrival door becomes the shutter that shuts behind the player in the facility (see BuildFacility.cs):
    /// it blocks like a wall, slides into the floor to open, and the dark panel behind it hides in the facility.
    /// </summary>
    static void Shutter(Transform entry, GameObject door, GameObject dark)
    {
        door.isStatic = false;
        door.layer = Ground;
        var box = door.GetComponent<BoxCollider>();
        if (box == null) box = door.AddComponent<BoxCollider>();
        box.size = new Vector3(0.3f / door.transform.lossyScale.x, 1f, 1f);
        var d = door.AddComponent<Door>();
        var so = new SerializedObject(d);
        so.FindProperty("bouncesWhenBlocked").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        var re = new SerializedObject(entry.gameObject.AddComponent<RoomEntrance>());
        re.FindProperty("shutter").objectReferenceValue = d;
        re.ApplyModifiedPropertiesWithoutUndo();
        dark.AddComponent<HiddenInFacility>();
    }

    /// <summary>Gaps in the invisible walls where a doorway leads on (see BuildFacility.cs).</summary>
    static void Openings(SerializedObject rb, params (RoomBounds.Side side, float along, float width, float height)[] openings)
    {
        var arr = rb.FindProperty("openings");
        arr.arraySize = openings.Length;
        for (int i = 0; i < openings.Length; i++)
        {
            var e = arr.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("side").enumValueIndex = (int)openings[i].side;
            e.FindPropertyRelative("along").floatValue = openings[i].along;
            e.FindPropertyRelative("width").floatValue = openings[i].width;
            e.FindPropertyRelative("height").floatValue = openings[i].height;
        }
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = layer == Ground && !name.StartsWith("Door_");
        return go;
    }

    static Material Mat(string n)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat");
        if (m == null) throw new System.Exception("Missing material " + n);
        return m;
    }

    /// <summary>A copy of the graybox door material in a color (created once, then reused).</summary>
    static Material ColoredMat(string n, Color color)
    {
        string path = Mats + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Mat("Graybox_Door")) { name = n };
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field) ?? throw new System.Exception($"{target.GetType().Name}.{field} not found");
        switch (value)
        {
            case string s: p.stringValue = s; break;
            case bool b: p.boolValue = b; break;
            case float f: p.floatValue = f; break;
            case Object o: p.objectReferenceValue = o; break;
            default: throw new System.Exception("Unsupported value for " + field);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetColor(Object target, string field, Color c)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).colorValue = c;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

// Builds Room_06 "Cafeteria" (see room6.md): the lunch-rush puzzle. Turns Room_04's end-of-game exit into
// the way into Room_06; Room_06's exit is now the end of the game. Run in the Editor:
//   unity command script run --file AgentScripts/BuildRoom06.cs --entry BuildRoom06.All
// (Room_06.unity must exist: a copy of Room_04.unity; everything but the light, bounds, spawn and camera
// anchor is rebuilt.)
//
// Seen from the camera (x to the right, z up the screen). The room is 25.2 x 14 (x -12.6..12.6, z -7..7).
//   Kitchen (front left, behind the serving counter). The cat starts in the hall, leaps onto the rail, then
//   wanders around the kitchen and the lunch line.
//   Lunch line (in front of the counter): the ceiling rail over it, the lunch horn on it and the hanging tray rack.
//   Dining hall (front and right): tables, a guard on patrol; the exit in the right wall, a guard in front of it.
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildRoom06
{
    public const string RoomPath = "Assets/Scenes/Room_06.unity";
    const string Mats = "Assets/Art/Materials/Room06/";
    const int Ground = 6, IgnoreRaycast = 2, Swallowable = 10;
    // Outer walls are WallHeight tall, like every room in the facility (BuildFacility.cs); inside walls are Height.
    const float WallHeight = 4f;
    const float Height = 3f, InnerX = 12.6f, InnerZ = 7f, BlockTop = 15f;
    public const float InnerXPublic = InnerX;

    // Kitchen (front left, near the camera): its wall to the hall along z = KitchenZ, from the left wall to the
    // kitchen door; side wall at x = KitchenX. The kitchen is the part with z < KitchenZ.
    public const float KitchenZ = -3.4f, KitchenDoorX0 = -3.0f, KitchenX = -1.0f, WallT = 0.4f, KitchenFrontH = 1.3f;
    // Serving counter on the hall side of the kitchen wall (from the wall to CounterEdgeZ).
    public const float CounterTop = 1.05f, CounterEdgeZ = -2.3f, CounterX0 = -12.2f, CounterX1 = -3.4f;
    // Ceiling rail over the lunch line. Its left end stops short of the left wall, so from the camera it
    // doesn't hide the door and the alien coming in.
    public const float RailTop = 4.4f, RailX0 = -8.8f, RailX1 = -2.2f, RailZ = -0.4f, RailWidth = 1.0f;
    // Hanging tray rack (center) and its hook plate on the rail.
    public const float RackX = -7.0f, RackBottom = 2.5f;
    // The lunch horn: on top of the rail, near its right end (where a pounce from the kitchen door lands).
    public const float HornX = -3.4f, HornZ = RailZ + 0.3f;
    // Pantry shelf in the kitchen (against the kitchen wall): a big cupboard (the cat used to sleep on top).
    public const float PantryX = -6.0f, PantryTop = 2.7f, PantryZ = KitchenZ - WallT / 2f - 0.45f;
    // The entry door from Room 4: the left wall, back corner.
    public const float SpawnX = -11.4f, SpawnZ = 5.0f;
    // The cat: where it sits when the room starts, where it lands on the rail (between the hook and the horn),
    // where it jumps back down to, and the spots it wanders between (kitchen, lunch line, the left of the hall).
    public static readonly Vector3 CatStart = new Vector3(-3.4f, 0f, 2.6f); // in view (not behind the rack)
    public static readonly Vector3 CatRailSpot = new Vector3(-5.6f, RailTop, RailZ);
    public static readonly Vector3 CatLandSpot = new Vector3(-4.2f, 0f, 1.8f);
    public static readonly Vector3[] CatSpots =
    {
        new Vector3(-9.2f, 0f, -5.4f), new Vector3(-5.2f, 0f, -5.6f), new Vector3(-2.2f, 0f, -6.2f), new Vector3(-11.0f, 0f, -6.4f),
        new Vector3(-2.0f, 0f, -3.4f),
        new Vector3(-10.2f, 0f, -1.4f), new Vector3(-6.6f, 0f, -1.5f), new Vector3(-3.4f, 0f, -1.3f),
        new Vector3(-11.2f, 0f, 1.6f), new Vector3(-7.8f, 0f, 2.4f), new Vector3(-4.2f, 0f, 2.2f), new Vector3(-1.8f, 0f, 1.2f),
    };
    public const float ExitZ = -4.4f, ExitHalf = 0.9f, AlcoveX = 10.2f, AlcoveHalf = 1.4f;

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string> { AddCatPower(), AddCatLook(), BuildRoom(), LinkRoom04() };
        AddToBuildSettings(RoomPath);
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    /// <summary>The player (in Resources/Core) gets the cat power next to its other powers.</summary>
    static string AddCatPower()
    {
        const string core = "Assets/Resources/Core.prefab";
        var root = PrefabUtility.LoadPrefabContents(core);
        var player = root.GetComponentInChildren<PlayerController>(true);
        string r = "Core: cat power already there";
        if (player.GetComponent<CatPower>() == null)
        {
            player.gameObject.AddComponent<CatPower>();
            PrefabUtility.SaveAsPrefabAsset(root, core);
            r = "Core: added the cat power";
        }
        PrefabUtility.UnloadPrefabContents(root);
        return r;
    }

    static string BuildRoom()
    {
        System.IO.Directory.CreateDirectory(Mats);
        var scene = EditorSceneManager.OpenScene(RoomPath, OpenSceneMode.Single);
        var keep = new HashSet<string> { "Directional Light", "RoomBounds", "Spawn_default", "CameraAnchor" };
        foreach (var r in scene.GetRootGameObjects())
            if (!keep.Contains(r.name)) Object.DestroyImmediate(r);
        GameObject Root(string n) => scene.GetRootGameObjects().First(r => r.name == n);

        var floorMat = Mat("R6_Floor", new Color(0.6f, 0.7f, 0.66f));
        var wallMat = Mat("R6_Wall", new Color(0.45f, 0.5f, 0.62f));
        var counterMat = Mat("R6_Counter", new Color(0.62f, 0.7f, 0.78f));
        var woodMat = Mat("R6_Wood", new Color(0.72f, 0.56f, 0.42f));
        var metalMat = Mat("R6_Metal", new Color(0.66f, 0.7f, 0.76f));
        var darkMat = Mat("R6_Dark", new Color(0.12f, 0.12f, 0.2f));

        // ---------- Floor and outer walls (exit doorway in the right wall, front part) ----------
        var room = new GameObject("Room").transform;
        Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(InnerX * 2f, 0.2f, InnerZ * 2f), floorMat, Ground);
        const float wallT = 0.56f;
        float wx = InnerX + wallT / 2f, wz = InnerZ + wallT / 2f;
        // Left wall, with the doorway in from Room 5 (z 3.9..6.1, 3 m high: as big as its door).
        const float entryHalf = 1.1f, entryTop = 3f;
        Box("Wall_Left_Front", room, new Vector3(-wx, WallHeight / 2f, (-InnerZ + SpawnZ - entryHalf) / 2f), new Vector3(wallT, WallHeight, SpawnZ - entryHalf + InnerZ), wallMat, Ground);
        Box("Wall_Left_Back", room, new Vector3(-wx, WallHeight / 2f, (SpawnZ + entryHalf + InnerZ) / 2f), new Vector3(wallT, WallHeight, InnerZ - SpawnZ - entryHalf), wallMat, Ground);
        Box("Wall_Left_AboveEntrance", room, new Vector3(-wx, (entryTop + WallHeight) / 2f, SpawnZ), new Vector3(wallT, WallHeight - entryTop, entryHalf * 2f), wallMat, Ground);
        Box("Wall_Back", room, new Vector3(0f, WallHeight / 2f, wz), new Vector3(InnerX * 2f + 2f * wallT, WallHeight, wallT), wallMat, Ground);
        Box("Wall_Front_Low", room, new Vector3(0f, 0.3f, -wz), new Vector3(InnerX * 2f + 2f * wallT, 0.6f, wallT), wallMat, Ground);
        float lowEnd = ExitZ - ExitHalf, highStart = ExitZ + ExitHalf;
        Box("Wall_Right_Front", room, new Vector3(wx, WallHeight / 2f, (-InnerZ + lowEnd) / 2f), new Vector3(wallT, WallHeight, lowEnd + InnerZ), wallMat, Ground);
        Box("Wall_Right_Back", room, new Vector3(wx, WallHeight / 2f, (highStart + InnerZ) / 2f), new Vector3(wallT, WallHeight, InnerZ - highStart), wallMat, Ground);
        Box("Wall_Right_AboveExit", room, new Vector3(wx, (2.5f + WallHeight) / 2f, ExitZ), new Vector3(wallT, WallHeight - 2.5f, ExitHalf * 2f), wallMat, Ground);
        Box("Exit_Doorway_Dark", room, new Vector3(wx + 0.2f, 1.25f, ExitZ), new Vector3(0.1f, 2.5f, ExitHalf * 2f), darkMat, 0, false);
        // The exit is at the back of an alcove: short walls on both sides, so the only way to the door is
        // past the front of the guard that stands in it.
        foreach (int s in new[] { -1, 1 })
        {
            var c = new Vector3((AlcoveX + InnerX) / 2f, Height / 2f, ExitZ + s * AlcoveHalf);
            Box(s < 0 ? "Exit_Alcove_Wall_Front" : "Exit_Alcove_Wall_Back", room, c, new Vector3(InnerX - AlcoveX, Height, WallT), wallMat, Ground);
            Invisible("Exit_Alcove_Wall_Above", room, new Vector3(c.x, (Height + BlockTop) / 2f, c.z), new Vector3(InnerX - AlcoveX, BlockTop - Height, WallT));
        }

        // ---------- Kitchen walls (with invisible walls above: nobody stands on top of them) ----------
        var kitchen = new GameObject("Kitchen").transform;
        float kzc = KitchenZ;
        float frontLen = KitchenDoorX0 + InnerX;
        // Low (a backsplash behind the counter) so the camera sees into the kitchen; the invisible wall above
        // still stops anybody from climbing over it.
        Box("Kitchen_Wall_Front", kitchen, new Vector3(-InnerX + frontLen / 2f, KitchenFrontH / 2f, kzc), new Vector3(frontLen, KitchenFrontH, WallT), wallMat, Ground);
        Invisible("Kitchen_Wall_Front_Above", kitchen, new Vector3(-InnerX + frontLen / 2f, (KitchenFrontH + BlockTop) / 2f, kzc), new Vector3(frontLen, BlockTop - KitchenFrontH, WallT));
        float sideLen = (kzc + WallT / 2f) + InnerZ;
        Box("Kitchen_Wall_Side", kitchen, new Vector3(KitchenX, Height / 2f, -InnerZ + sideLen / 2f), new Vector3(WallT, Height, sideLen), wallMat, Ground);
        Invisible("Kitchen_Wall_Side_Above", kitchen, new Vector3(KitchenX, (Height + BlockTop) / 2f, -InnerZ + sideLen / 2f), new Vector3(WallT, BlockTop - Height, sideLen));

        // The pantry shelf (a cupboard full of cans and sacks).
        Box("Pantry_Shelf", kitchen, new Vector3(PantryX, PantryTop / 2f, PantryZ), new Vector3(1.6f, PantryTop, 0.9f), woodMat, Ground);
        // A stove (low, far enough from the pantry that no jump from it reaches the cat) and the sink on the left wall.
        Box("Stoves", kitchen, new Vector3(-10.8f, 0.45f, PantryZ), new Vector3(1.6f, 0.9f, 0.9f), metalMat, Ground);
        Box("Sink", kitchen, new Vector3(-InnerX + 0.45f, 0.45f, -5.6f), new Vector3(0.9f, 0.9f, 2.0f), metalMat, Ground);

        // ---------- Serving counter ----------
        var line = new GameObject("LunchLine").transform;
        float counterBack = kzc + WallT / 2f;
        Box("Serving_Counter", line, new Vector3((CounterX0 + CounterX1) / 2f, CounterTop / 2f, (CounterEdgeZ + counterBack) / 2f),
            new Vector3(CounterX1 - CounterX0, CounterTop, CounterEdgeZ - counterBack), counterMat, Ground);

        // ---------- Ceiling rail (only the cat's pounce reaches it) ----------
        var rail = Box("Ceiling_Rail", line, new Vector3((RailX0 + RailX1) / 2f, RailTop - 0.15f, RailZ), new Vector3(RailX1 - RailX0, 0.3f, RailWidth), metalMat, Ground);
        rail.AddComponent<PouncePerch>();
        foreach (float x in new[] { RailX0 + 0.3f, (RailX0 + RailX1) / 2f, RailX1 - 0.3f })
            Box("Rail_Hanger", line, new Vector3(x, RailTop + 2f, RailZ), new Vector3(0.08f, 4f, 0.08f), metalMat, 0, false);

        // ---------- Tray rack hanging from the rail, its hook plate on top of the rail ----------
        var rackRoot = new GameObject("TrayRack");
        rackRoot.transform.position = new Vector3(RackX, 0f, RailZ);
        var rack = new GameObject("Rack").transform;
        rack.SetParent(rackRoot.transform, false);
        rack.position = new Vector3(RackX, RackBottom + 0.3f, RailZ);
        Box("Rack_Trays", rack, rack.position, new Vector3(4.4f, 0.6f, 2.0f), metalMat, 0, false);
        foreach (int s in new[] { -1, 1 })
            Box("Rack_Chain", rack, new Vector3(RackX + s * 1.6f, (RackBottom + 0.6f + RailTop - 0.3f) / 2f, RailZ), new Vector3(0.05f, RailTop - 0.3f - RackBottom - 0.6f, 0.05f), darkMat, 0, false);
        var plate = Box("Hook_Plate", rackRoot.transform, new Vector3(RackX, RailTop + 0.03f, RailZ), new Vector3(0.9f, 0.06f, 0.9f), Mat("R6_Hook", new Color(0.95f, 0.75f, 0.3f)), Ground);
        var tr = rackRoot.AddComponent<TrayRack>();
        Set(tr, "rack", rack);
        Set(tr, "hookPlate", plate.GetComponent<Collider>());

        // ---------- The lunch horn, up on the rail near its right end (the cat honks it: F) ----------
        var horn = new GameObject("LunchHorn");
        horn.transform.position = new Vector3(HornX, RailTop + 0.5f, HornZ);
        var hornModel = new GameObject("Horn_Model").transform;
        hornModel.SetParent(horn.transform, false);
        hornModel.position = new Vector3(HornX, RailTop, HornZ);
        Box("Horn_Body", hornModel, new Vector3(HornX, RailTop + 0.5f, HornZ), new Vector3(1.4f, 0.6f, 0.5f), Mat("R6_Brass", new Color(0.95f, 0.75f, 0.3f)), 0, false);
        var lb = horn.AddComponent<LunchHorn>();
        Set(lb, "squash", hornModel);

        // Line spots: under the rack, facing the counter (toward the kitchen, -z).
        var spots = new List<Transform>();
        foreach (float x in new[] { RackX - 1.4f, RackX, RackX + 1.4f })
        {
            var s = new GameObject("LineSpot").transform;
            s.SetParent(horn.transform, false);
            s.SetPositionAndRotation(new Vector3(x, 0f, RailZ), Quaternion.Euler(0f, 180f, 0f));
            spots.Add(s);
        }
        var lso = new SerializedObject(lb);
        var lsp = lso.FindProperty("lineSpots");
        lsp.arraySize = spots.Count;
        for (int i = 0; i < spots.Count; i++) lsp.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
        lso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- The cat (wanders; leaps onto the rail first) ----------
        MakeCat(null, CatStart);

        // ---------- Dining tables (low: 0.75 m) ----------
        var tables = new GameObject("Tables").transform;
        foreach (var p in new[] { new Vector3(-8.2f, 0f, 4.6f), new Vector3(-1.4f, 0f, 4.6f),
                                  new Vector3(2.8f, 0f, -4.0f), new Vector3(6.2f, 0f, -4.0f),
                                  new Vector3(3.2f, 0f, 0.6f), new Vector3(7.2f, 0f, 0.6f),
                                  new Vector3(3.2f, 0f, 4.6f), new Vector3(7.2f, 0f, 4.6f) })
            Box("Table", tables, p + new Vector3(0f, 0.375f, 0f), new Vector3(3.0f, 0.75f, 1.8f), woodMat, Ground);

        // ---------- Guards ----------
        var slow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Slow.prefab");
        var fast = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Fast.prefab");
        // All three start the room eating lunch (seated, facing their table); the alien's first cat trick gets
        // them up (LunchBreak). Then the line guard walks back and forth in front of the lunch line, the hall
        // guard loops around the middle tables, and the exit guard stands in front of the exit, its back to the
        // door (no way to get behind it). A seated guard's post is the last point of its patrol.
        var gLine = MakeGuard(slow, "Guard_Line", new Vector3(-0.9f, 0f, 4.6f - BenchOffset), 0f,
            new[] { new Vector3(-10.8f, 0f, 1.6f), new Vector3(-4.4f, 0f, 1.6f) });
        Seat(gLine, new Vector3(-0.9f, 0f, 3.05f));
        var gHall = MakeGuard(slow, "Guard_Hall", new Vector3(2.7f, 0f, 4.6f - BenchOffset), 0f,
            new[] { new Vector3(8.6f, 0f, -2.0f), new Vector3(8.6f, 0f, -6.0f), new Vector3(0.6f, 0f, -6.0f), new Vector3(0.6f, 0f, -2.0f) }, false);
        Seat(gHall, new Vector3(2.7f, 0f, 3.05f));
        // On a stool in the exit alcove (it stands up right there).
        var gExit = MakeGuard(fast, "Guard_Exit", new Vector3(InnerX - 0.85f, 0f, ExitZ), -90f, new Vector3[0]);
        Seat(gExit, new Vector3(InnerX - 1.25f, 0f, ExitZ));
        var lunch = new GameObject("LunchBreak").AddComponent<LunchBreak>();
        var lso2 = new SerializedObject(lunch);
        var lg = lso2.FindProperty("guards");
        var all = new[] { gLine, gHall, gExit };
        lg.arraySize = all.Length;
        for (int i = 0; i < all.Length; i++) lg.GetArrayElementAtIndex(i).objectReferenceValue = all[i].GetComponent<Guard>();
        // Now and then one of them gets up for a moment, then sits back down: the line guard goes for seconds
        // at the counter (right through the cat's part of the room), the hall guard to the vending machines, the
        // exit guard only stands up by its stool and stretches (it never leaves the exit).
        var bs = lso2.FindProperty("breakSpots");
        var by = lso2.FindProperty("breakYaw");
        var spotsAt = new[] { new Vector3(-5.4f, 0f, -1.6f), new Vector3(11.3f, 0f, 2.55f), new Vector3(InnerX - 1.25f, 0f, ExitZ) };
        var yaws = new[] { 180f, 90f, -90f };
        bs.arraySize = by.arraySize = spotsAt.Length;
        for (int i = 0; i < spotsAt.Length; i++) { bs.GetArrayElementAtIndex(i).vector3Value = spotsAt[i]; by.GetArrayElementAtIndex(i).floatValue = yaws[i]; }
        lso2.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Arrival (closed door, left wall, back corner), spawn, checkpoint ----------
        const float spawnZ = SpawnZ;
        var entry = new GameObject("Entry_Door_from_Room_05").transform;
        var entryDark = Box("Doorway_Dark", entry, new Vector3(-InnerX + 0.02f, 1.55f, spawnZ), new Vector3(0.04f, 3.1f, 2.4f), darkMat, 0, false);
        var entryDoor = Box("Door_Metal (closed behind you)", entry, new Vector3(-InnerX + 0.05f, 1.5f, spawnZ), new Vector3(0.06f, 3.0f, 2.2f), AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Graybox/Graybox_Metal_Door.mat"), 0, false);
        Shutter(entry, entryDoor, entryDark);
        var spawnPos = new Vector3(SpawnX, 0.8f, spawnZ);
        var spawn = Root("Spawn_default");
        spawn.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, 90f, 0f));
        var cp = new GameObject("Checkpoint");
        cp.transform.position = new Vector3(spawnPos.x, 0f, spawnPos.z);
        var pad = Box("Pad", cp.transform, new Vector3(spawnPos.x, 0.02f, spawnPos.z), new Vector3(1.6f, 0.04f, 1.6f), Mat("R6_Checkpoint", new Color(0.55f, 1f, 0.75f)), IgnoreRaycast, false);
        var ctrig = new GameObject("Trigger") { layer = IgnoreRaycast };
        ctrig.transform.SetParent(cp.transform, false);
        ctrig.transform.position = spawnPos;
        ctrig.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1.6f, 1.6f);
        var checkpoint = ctrig.AddComponent<Checkpoint>();
        Set(checkpoint, "spawn", spawn.GetComponent<SpawnPoint>());
        Set(checkpoint, "indicator", pad.GetComponent<Renderer>());

        // ---------- Exit: the end of the game ----------
        var exit = new GameObject("Exit_End_of_Game") { layer = IgnoreRaycast };
        exit.transform.position = new Vector3(InnerX - 0.15f, 0.8f, ExitZ);
        var exitBox = exit.AddComponent<BoxCollider>();
        exitBox.isTrigger = true;
        exitBox.size = new Vector3(0.3f, 1.6f, ExitHalf * 2f);
        var end = exit.AddComponent<GameEnd>();
        Set(end, "subtitle", "You made it out of the cafeteria.\nThanks for playing Area 404!");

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

        // ---------- Room bounds and camera ----------
        var rb = new SerializedObject(Root("RoomBounds").GetComponent<RoomBounds>());
        rb.FindProperty("center").vector3Value = Vector3.zero;
        rb.FindProperty("innerSize").vector2Value = new Vector2(InnerX * 2f, InnerZ * 2f);
        Openings(rb, (RoomBounds.Side.Left, SpawnZ, 2.2f, 3.0f));
        rb.ApplyModifiedPropertiesWithoutUndo();
        // The same camera as every other room.
        Root("CameraAnchor").transform.SetPositionAndRotation(new Vector3(0f, 18.6f, -22.75f), Quaternion.Euler(38f, 0f, 0f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Built and saved Room_06";
    }

    /// <summary>The cat (KitchenCat): swallow it for the cat power. Its origin is on the floor, facing +z.</summary>
    static void MakeCat(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Cat") { layer = Swallowable };
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 160f, 0f));
        var cc = go.AddComponent<CapsuleCollider>();
        cc.direction = 2;
        cc.radius = 0.2f;
        cc.height = 0.8f;
        cc.center = new Vector3(0f, 0.3f, 0f);
        // Graybox look (DressRoom06 puts the cat model here instead).
        var look = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        look.name = "Cat_Graybox";
        Object.DestroyImmediate(look.GetComponent<Collider>());
        look.transform.SetParent(go.transform, false);
        look.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.3f, 0f), Quaternion.Euler(90f, 0f, 0f));
        look.transform.localScale = new Vector3(0.36f, 0.4f, 0.36f);
        look.GetComponent<Renderer>().sharedMaterial = Mat("R6_Cat", new Color(1f, 0.66f, 0.35f));
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true; // KitchenCat moves it
        body.mass = 1f;
        var sw = go.AddComponent<Area404.Swallowable>();
        Set(sw, "displayName", "Cat");
        var so = new SerializedObject(sw);
        so.FindProperty("power").enumValueIndex = (int)PowerType.Cat;
        so.ApplyModifiedPropertiesWithoutUndo();
        var kc = go.AddComponent<KitchenCat>();
        var ko = new SerializedObject(kc);
        ko.FindProperty("railSpot").vector3Value = CatRailSpot;
        ko.FindProperty("landSpot").vector3Value = CatLandSpot;
        var sp = ko.FindProperty("spots");
        sp.arraySize = CatSpots.Length;
        for (int i = 0; i < CatSpots.Length; i++) sp.GetArrayElementAtIndex(i).vector3Value = CatSpots[i];
        ko.FindProperty("model").objectReferenceValue = look.transform;
        ko.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Room_04's exit now leads into Room_06 (it used to end the game).</summary>
    static string LinkRoom04()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room_04.unity", OpenSceneMode.Single);
        var exit = scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith("Exit_"));
        if (exit == null) return "Room_04: no exit found";
        var end = exit.GetComponent<GameEnd>();
        if (end != null) Object.DestroyImmediate(end);
        var re = exit.GetComponent<RoomExit>() ?? exit.AddComponent<RoomExit>();
        Set(re, "targetScene", "Room_06");
        exit.name = "Exit_to_Room_06";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Room_04: exit now goes to Room_06";
    }

    static void Invisible(string name, Transform parent, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name) { layer = IgnoreRaycast };
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
        go.isStatic = true;
    }

    static GameObject MakeGuard(GameObject prefab, string name, Vector3 pos, float yaw, Vector3[] patrol, bool pingPong = true)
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
        Set(g.GetComponent<Area404.Swallowable>(), "displayName", "Guard");
        return g;
    }

    /// <summary>How far a bench (where a guard sits) is from its table's middle (CafeTable).</summary>
    const float BenchOffset = 0.72f;

    static void Seat(GameObject guard, Vector3 standSpot)
    {
        var so = new SerializedObject(guard.GetComponent<Guard>());
        so.FindProperty("seatedAtStart").boolValue = true;
        so.FindProperty("standSpot").vector3Value = standSpot;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// The alien-cat look (ears, stripes, whiskers, nose, paws, tail) on the player in Resources/Core: a child of
    /// the drawn body lined up with the alien model, shown by CatLook while the cat is in the belly.
    /// </summary>
    static string AddCatLook()
    {
        const string fbx = "Assets/Art/Models/AlienCatLook.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        if (imp == null) return "Core: " + fbx + " missing";
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.importAnimation = false; imp.importCameras = false; imp.importLights = false;
        foreach (var n in new[] { "CafeCat", "CafeCatStripe", "CafeCatNose", "CafeCatBelly", "PropDark" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/Props/{n}.mat");
            if (m != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m);
        }
        imp.SaveAndReimport();

        const string core = "Assets/Resources/Core.prefab";
        var root = PrefabUtility.LoadPrefabContents(core);
        var player = root.GetComponentInChildren<PlayerController>(true);
        var alien = player.GetComponentsInChildren<Transform>(true).First(t => t.name == "AlienModel");
        var old = alien.parent.Find("CatLook");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var look = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), alien.parent);
        look.name = "CatLook";
        look.transform.SetLocalPositionAndRotation(alien.localPosition, alien.localRotation);
        look.transform.localScale = alien.localScale;
        foreach (var t in look.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = alien.gameObject.layer;
        foreach (var r in look.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        look.SetActive(false);
        var cl = player.GetComponent<CatLook>() ?? player.gameObject.AddComponent<CatLook>();
        var so = new SerializedObject(cl);
        so.FindProperty("look").objectReferenceValue = look;
        so.FindProperty("tail").objectReferenceValue = look.GetComponentsInChildren<Transform>(true).First(t => t.name == "CatTail");
        var hide = alien.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Ear_") || r.name.StartsWith("Hand_")).ToArray();
        var hp = so.FindProperty("hideWhileCat");
        hp.arraySize = hide.Length;
        for (int i = 0; i < hide.Length; i++) hp.GetArrayElementAtIndex(i).objectReferenceValue = hide[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, core);
        PrefabUtility.UnloadPrefabContents(root);
        return $"Core: alien-cat look added (hides {hide.Length} alien parts)";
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
        go.isStatic = layer == Ground && !name.StartsWith("Hook");
        return go;
    }

    /// <summary>A Room 6 material (created once, then reused), a copy of the toon wall material in a color.</summary>
    static Material Mat(string n, Color color)
    {
        string path = Mats + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Graybox/Graybox_Platform.mat");
            m = new Material(src) { name = n };
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
        }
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

    static void AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

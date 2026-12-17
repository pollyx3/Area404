// Builds Room_05 "Security Room" (see room5.md), points Room_04's exit at it, and leads on to Room_06.
// Run in the Editor:
//   unity command script run --file AgentScripts/BuildRoom05.cs --entry BuildRoom05.All
//
// Seen from the camera (x to the right, z up the screen). The room is 25.2 x 14 (x -12.6..12.6, z -7..7),
// like Rooms 3 and 4. Two partitions split it into three areas, walked through like a snake:
//   area A (left: arrival at the back, camera 1 on the left wall)
//     -> the gap at the FRONT of partition 1 ->
//   area B (middle: the access key on the back wall under camera 2, a pillar to hide behind)
//     -> the gap at the BACK of partition 2 ->
//   area C (right: camera 3 on the right wall, the card reader in the front-right corner,
//           the exit at the back behind two short walls, with the exit camera above the door)
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildRoom05
{
    const string RoomPath = "Assets/Scenes/Room_05.unity";
    const string TemplatePath = "Assets/Scenes/Room_04.unity";
    const int Ground = 6, IgnoreRaycast = 2, SwallowableLayer = 10;
    const float Height = 3f, WallT = 0.56f, PartT = 0.5f, FinT = 0.25f;
    // Outer walls are WallHeight tall, like every room in the facility (BuildFacility.cs); inside walls are Height.
    const float WallHeight = 4f;
    const float InnerX = 12.6f, InnerZ = 7f;
    const float BlockTop = 15f; // invisible walls above partitions and fins reach up to here: no jumping over
    const float CamHeight = 2.6f;

    // Arrival: a doorway in the left wall near the back (Room_04's exit is in its right wall at z = 5).
    const float EntryZ = 5f, DoorHalf = 0.9f;
    // Exit: an open doorway in the back wall, at the end of a short entry between two fins.
    const float ExitX = 10f, FinDepth = 2.5f;
    // Partition 1 hangs from the back wall (gap at the front), partition 2 stands on the front wall (gap at the back).
    const float P1X = -5f, P1Z0 = -1.5f, P2X = 3f, P2Z1 = 1.5f;

    static Material M(string path)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) throw new System.Exception("Missing material " + path);
        return m;
    }
    static Material Floor => M("Assets/Art/Materials/Greybox_Floor.mat");
    static Material Wall => M("Assets/Art/Materials/Greybox_Wall.mat");
    static Material Platform => M("Assets/Art/Materials/Greybox_Platform.mat");
    static Material Dark => M("Assets/Art/Materials/Greybox_VentOpening.mat");
    static Material Prop(string n) => M("Assets/Art/Materials/Props/" + n + ".mat");

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string> { BuildRoom(), LinkRoom04() };
        AddToBuildSettings(RoomPath);
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    /// <summary>Rebuild Room_05 only (Room_04 and the build settings untouched):
    ///   unity command script run --file AgentScripts/BuildRoom05.cs --entry BuildRoom05.RoomOnly</summary>
    public static string RoomOnly() => EditorApplication.isPlayingOrWillChangePlaymode ? "Exit Play Mode first." : BuildRoom();

    static string BuildRoom()
    {
        // Start from Room_04 for its light, bounds, spawn point and camera anchor.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RoomPath) == null && !AssetDatabase.CopyAsset(TemplatePath, RoomPath))
            throw new System.Exception("Could not copy " + TemplatePath);
        var scene = EditorSceneManager.OpenScene(RoomPath, OpenSceneMode.Single);
        var keep = new HashSet<string> { "Directional Light", "RoomBounds", "Spawn_default", "CameraAnchor" };
        foreach (var r in scene.GetRootGameObjects())
            if (!keep.Contains(r.name)) Object.DestroyImmediate(r);
        GameObject Root(string n) => scene.GetRootGameObjects().First(r => r.name == n);

        // ---------- Floor and outer walls (doorway in the left wall at the back, exit doorway in the back wall) ----------
        var room = new GameObject("Room").transform;
        Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(InnerX * 2f, 0.2f, InnerZ * 2f), Floor, Ground, soft: false);
        float wx = InnerX + WallT / 2f, wz = InnerZ + WallT / 2f;
        // Left wall, with the arrival doorway and its door (the shutter that shuts behind the player in the facility).
        float e0 = EntryZ - DoorHalf, e1 = EntryZ + DoorHalf;
        Box("Wall_Left_Front", room, new Vector3(-wx, WallHeight / 2f, (-InnerZ + e0) / 2f), new Vector3(WallT, WallHeight, e0 + InnerZ), Wall, Ground);
        Box("Wall_Left_Back", room, new Vector3(-wx, WallHeight / 2f, (e1 + InnerZ) / 2f), new Vector3(WallT, WallHeight, InnerZ - e1), Wall, Ground);
        Box("Wall_Left_AboveDoor", room, new Vector3(-wx, (2.5f + WallHeight) / 2f, EntryZ), new Vector3(WallT, WallHeight - 2.5f, DoorHalf * 2f), Wall, Ground);
        var entryDark = Box("Entry_Doorway_Dark", room, new Vector3(-wx - 0.2f, 1.25f, EntryZ), new Vector3(0.1f, 2.5f, DoorHalf * 2f), Dark, 0, collider: false, soft: false);
        // Back wall, open at the exit doorway.
        float x0 = ExitX - DoorHalf, x1 = ExitX + DoorHalf, outer = InnerX + WallT;
        Box("Wall_Back_Left", room, new Vector3((-outer + x0) / 2f, WallHeight / 2f, wz), new Vector3(x0 + outer, WallHeight, WallT), Wall, Ground);
        Box("Wall_Back_Right", room, new Vector3((x1 + outer) / 2f, WallHeight / 2f, wz), new Vector3(outer - x1, WallHeight, WallT), Wall, Ground);
        Box("Wall_Back_AboveExit", room, new Vector3(ExitX, (2.5f + WallHeight) / 2f, wz), new Vector3(DoorHalf * 2f, WallHeight - 2.5f, WallT), Wall, Ground);
        var exitDark = Box("Exit_Doorway_Dark", room, new Vector3(ExitX, 1.25f, wz + 0.2f), new Vector3(DoorHalf * 2f, 2.5f, 0.1f), Dark, 0, collider: false, soft: false);
        Box("Wall_Right", room, new Vector3(wx, WallHeight / 2f, 0f), new Vector3(WallT, WallHeight, InnerZ * 2f), Wall, Ground);
        exitDark.AddComponent<HiddenInFacility>(); // in the facility the corridor to Room 6 is really there
        var entry = new GameObject("Entry_Door_from_Room_04").transform;
        var entryDoor = Box("Door_Metal (closed behind you)", entry, new Vector3(-InnerX + 0.05f, 1.25f, EntryZ), new Vector3(0.06f, 2.5f, DoorHalf * 2f), M("Assets/Art/Materials/Graybox/Graybox_Metal_Door.mat"), Ground, soft: false);
        Shutter(entry, entryDoor, entryDark);
        Box("Wall_Front_Low", room, new Vector3(0f, 0.3f, -wz), new Vector3(InnerX * 2f + 2f * WallT, 0.6f, WallT), Wall, Ground);

        // ---------- Partitions and the exit's two fins, with invisible walls above them ----------
        var parts = new GameObject("Partitions").transform;
        Solid("Partition_1", parts, new Vector3(P1X, 0f, (P1Z0 + InnerZ) / 2f), new Vector3(PartT, Height, InnerZ - P1Z0), Wall);
        Solid("Partition_2", parts, new Vector3(P2X, 0f, (-InnerZ + P2Z1) / 2f), new Vector3(PartT, Height, P2Z1 + InnerZ), Wall);
        float finZ = InnerZ - FinDepth / 2f;
        Solid("Exit_Fin_Left", parts, new Vector3(x0 - FinT / 2f, 0f, finZ), new Vector3(FinT, Height, FinDepth), Wall);
        Solid("Exit_Fin_Right", parts, new Vector3(x1 + FinT / 2f, 0f, finZ), new Vector3(FinT, Height, FinDepth), Wall);

        // ---------- Cover: a pillar in area B (in front of the key), server racks in area C ----------
        var cover = new GameObject("Cover").transform;
        Box("Pillar_B", cover, new Vector3(-1f, 1.1f, 2f), new Vector3(1.4f, 2.2f, 1.4f), Platform, Ground);
        ServerRack(cover, "Rack_Reader", new Vector3(11.3f, 0f, -1.8f), 90f);
        ServerRack(cover, "Rack_C", new Vector3(7.5f, 0f, -2.6f), 0f);

        // ---------- Security cameras: each its own sweep ----------
        var cams = new GameObject("SecurityCameras").transform;
        // 1: left wall of area A, looks across it (+x). Slow and wide, long stops at both ends.
        // Out of its reach: the strip along the back where the player arrives (z > 4.5).
        MakeCamera(cams, "Camera_1_AreaA", new Vector3(-InnerX, CamHeight, -2.5f), 90f,
            range: 7f, angle: 50f, sweep: 50f, speed: 30f, pauseLeft: 1.5f, pauseRight: 1.5f, start: 0f);
        // 2: back wall of area B, right above the access key, looks down the room (-z). Fast, short stops.
        // Turned all the way it sees 80 degrees to the side: right along its own wall it never looks.
        MakeCamera(cams, "Camera_2_Key", new Vector3(-1f, CamHeight, InnerZ), 180f,
            range: 9f, angle: 50f, sweep: 55f, speed: 45f, pauseLeft: 0.8f, pauseRight: 0.8f, start: 1f);
        // 3: right wall of area C, looks across it (-x). Very slow; stops long when turned to the back, short to the front.
        MakeCamera(cams, "Camera_3_AreaC", new Vector3(InnerX, CamHeight, 0.5f), 270f,
            range: 7.5f, angle: 60f, sweep: 45f, speed: 22f, pauseLeft: 0.6f, pauseRight: 2.5f, start: 3f);
        // Exit: right above the exit door, looks out between the fins. Wide, small sweep: always covers the way in.
        MakeCamera(cams, "Camera_Exit", new Vector3(ExitX, 2.75f, InnerZ), 180f,
            range: 5.5f, angle: 84f, sweep: 15f, speed: 20f, pauseLeft: 0.5f, pauseRight: 0.5f, start: 0f, mountZ: -0.02f);

        // ---------- The access key, on the back wall right under camera 2 ----------
        var keyRoot = new GameObject("AccessKey_Spot").transform;
        Box("Key_Bracket", keyRoot, new Vector3(-1f, 0.97f, InnerZ - 0.1f), new Vector3(0.55f, 0.05f, 0.2f), Prop("PropMetal"), 0, collider: false, soft: false);
        var key = GameObject.CreatePrimitive(PrimitiveType.Cube);
        key.name = "AccessKey";
        key.layer = SwallowableLayer;
        key.transform.position = new Vector3(-1f, 1.17f, InnerZ - 0.08f);
        key.transform.localScale = new Vector3(0.42f, 0.32f, 0.05f);
        key.GetComponent<Renderer>().sharedMaterial = Prop("PropYellow");
        Part("Stripe", key.transform, new Vector3(0f, 0.25f, -0.55f), new Vector3(1f, 0.18f, 0.2f), Prop("PropBlack"));
        Part("Chip", key.transform, new Vector3(-0.28f, -0.12f, -0.55f), new Vector3(0.22f, 0.28f, 0.2f), Prop("PropMetal"));
        var kb = key.AddComponent<Rigidbody>();
        kb.isKinematic = true; // stays on the wall until swallowed
        kb.mass = 0.2f;
        var ksw = key.AddComponent<Area404.Swallowable>();
        Set(ksw, "displayName", "Access key");
        key.AddComponent<AccessKey>();

        // ---------- The card reader, on the right wall in the front-right corner ----------
        const float readerZ = -5f;
        var readerGo = new GameObject("AccessKeyReader");
        readerGo.transform.position = new Vector3(InnerX, 0f, readerZ);
        var rt = readerGo.transform;
        Box("Reader_Plate", rt, new Vector3(InnerX - 0.06f, 1.3f, readerZ), new Vector3(0.12f, 0.8f, 0.55f), Prop("PropDark"), 0, collider: false, soft: false);
        Box("Reader_Screen", rt, new Vector3(InnerX - 0.125f, 1.52f, readerZ), new Vector3(0.02f, 0.2f, 0.38f), Prop("PropScreen"), 0, collider: false, soft: false);
        Box("Reader_Slot", rt, new Vector3(InnerX - 0.125f, 1.22f, readerZ), new Vector3(0.02f, 0.05f, 0.34f), Dark, 0, collider: false, soft: false);
        var readerLight = Box("Reader_Light", rt, new Vector3(InnerX - 0.13f, 1.04f, readerZ), new Vector3(0.05f, 0.07f, 0.07f), Prop("PropRed"), 0, collider: false, soft: false);
        var holder = new GameObject("Holder").transform;
        holder.SetParent(rt, false);
        holder.position = new Vector3(InnerX - 0.2f, 1.22f, readerZ);
        holder.rotation = Quaternion.Euler(0f, 90f, 0f);
        var reader = readerGo.AddComponent<AccessKeyReader>();
        Set(reader, "holder", holder);
        Set(reader, "statusLight", readerLight.GetComponent<Renderer>());

        // ---------- Alarm (alert mode) ----------
        var alarm = new GameObject("Alarm");
        var ga = alarm.AddComponent<GuardAlert>();
        Set(ga, "alertToast", "Cameras offline! ALARM: guards are coming in");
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

        // ---------- The two guards that come in through the exit door once the key is in ----------
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Slow.prefab");
        Vector3 inDoor = new Vector3(ExitX, 0f, InnerZ - 0.4f);
        // Stays at the exit: out between the fins, then back and forth along the front of the fins.
        var gDoor = MakeGuard(prefab, "Guard_Door", inDoor, 180f,
            new[] { new Vector3(ExitX, 0f, 3.8f) },
            new[] { new Vector3(11.7f, 0f, 3.8f), new Vector3(5.5f, 0f, 3.8f) });
        // Walks all the way back to where the player came in (around both partitions) and patrols there.
        var gSpawn = MakeGuard(prefab, "Guard_Spawn", inDoor, 180f,
            new[] { new Vector3(ExitX, 0f, 4.4f), new Vector3(4.2f, 0f, 4.4f), new Vector3(-3.5f, 0f, 4.4f),
                    new Vector3(-3.5f, 0f, -4f), new Vector3(-7.5f, 0f, -4f), new Vector3(-7.5f, 0f, EntryZ) },
            new[] { new Vector3(-11f, 0f, EntryZ), new Vector3(-7.5f, 0f, EntryZ) });
        gDoor.SetActive(false);
        gSpawn.SetActive(false);

        var lockdown = new GameObject("SecurityLockdown").AddComponent<SecurityLockdown>();
        Set(lockdown, "alarm", ga);
        var so = new SerializedObject(lockdown);
        var ig = so.FindProperty("incomingGuards");
        ig.arraySize = 2;
        ig.GetArrayElementAtIndex(0).objectReferenceValue = gDoor.GetComponent<Guard>();
        ig.GetArrayElementAtIndex(1).objectReferenceValue = gSpawn.GetComponent<Guard>();
        so.FindProperty("secondsBetweenGuards").floatValue = 1.5f;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(reader, "lockdown", lockdown);

        // ---------- Arrival, spawn, checkpoint ----------
        var spawnPos = new Vector3(-11.2f, 0.8f, EntryZ);
        var spawn = Root("Spawn_default");
        spawn.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, 90f, 0f));
        var cp = new GameObject("Checkpoint");
        cp.transform.position = new Vector3(spawnPos.x, 0f, spawnPos.z);
        var pad = Box("Pad", cp.transform, new Vector3(spawnPos.x, 0.02f, spawnPos.z), new Vector3(1.8f, 0.04f, 1.8f), M("Assets/Art/Materials/Greybox_Checkpoint.mat"), IgnoreRaycast, collider: false, soft: false);
        var trig = new GameObject("Trigger") { layer = IgnoreRaycast };
        trig.transform.SetParent(cp.transform, false);
        trig.transform.position = spawnPos;
        trig.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1.6f, 1.6f);
        var checkpoint = trig.AddComponent<Checkpoint>();
        Set(checkpoint, "spawn", spawn.GetComponent<SpawnPoint>());
        Set(checkpoint, "indicator", pad.GetComponent<Renderer>());

        // ---------- Exit: through the doorway at the end of the fins: on to Room_06 (the cafeteria) ----------
        var exit = new GameObject("Exit_to_Room_06") { layer = IgnoreRaycast };
        exit.transform.position = new Vector3(ExitX, 0.8f, InnerZ - 0.15f);
        var exitBox = exit.AddComponent<BoxCollider>();
        exitBox.isTrigger = true;
        exitBox.size = new Vector3(DoorHalf * 2f, 1.6f, 0.3f);
        Set(exit.AddComponent<RoomExit>(), "targetScene", "Room_06");

        // ---------- Decoration: a security desk with screens by the arrival, cable trays ----------
        var decor = new GameObject("Decor").transform;
        Box("Desk", decor, new Vector3(-9.2f, 0.4f, 6.45f), new Vector3(2.4f, 0.8f, 0.9f), Prop("PropWoodDark"), Ground);
        for (int i = 0; i < 3; i++)
        {
            float x = -10.1f + i * 0.9f;
            Box("Monitor_" + i, decor, new Vector3(x, 1.12f, 6.7f), new Vector3(0.75f, 0.5f, 0.08f), Prop("PropBlack"), 0, collider: false, soft: false);
            Box("Monitor_Screen_" + i, decor, new Vector3(x, 1.12f, 6.655f), new Vector3(0.66f, 0.41f, 0.01f), Prop("PropScreen"), 0, collider: false, soft: false);
        }
        Box("Cable_Tray_Back", decor, new Vector3(0f, 2.95f, InnerZ - 0.12f), new Vector3(InnerX * 2f, 0.06f, 0.2f), Prop("PropMetal"), 0, collider: false, soft: false);

        // ---------- Room bounds and camera (same size as Room_04) ----------
        var rb = new SerializedObject(Root("RoomBounds").GetComponent<RoomBounds>());
        rb.FindProperty("center").vector3Value = Vector3.zero;
        rb.FindProperty("innerSize").vector2Value = new Vector2(InnerX * 2f, InnerZ * 2f);
        Openings(rb, (RoomBounds.Side.Left, EntryZ, DoorHalf * 2f, 2.5f), (RoomBounds.Side.Back, ExitX, DoorHalf * 2f, 2.5f));
        rb.ApplyModifiedPropertiesWithoutUndo();
        Root("CameraAnchor").transform.position = new Vector3(0f, 18.6f, -22.75f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Built and saved Room_05";
    }

    /// <summary>Room_04's exit now leads into Room_05 (it used to end the game).</summary>
    static string LinkRoom04()
    {
        var scene = EditorSceneManager.OpenScene(TemplatePath, OpenSceneMode.Single);
        var exit = scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith("Exit_"));
        if (exit == null) return "Room_04: no exit found";
        var end = exit.GetComponent<GameEnd>();
        if (end != null) Object.DestroyImmediate(end);
        var re = exit.GetComponent<RoomExit>() ?? exit.AddComponent<RoomExit>();
        Set(re, "targetScene", "Room_05");
        exit.name = "Exit_to_Room_05";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Room_04: exit now goes to Room_05";
    }

    /// <summary>
    /// A wall-mounted security camera: a plate and an arm on the wall, a head (body, hood, lens, blinking
    /// light) that turns, and its cone on the floor. `wallPoint` is on the wall's inner face; `yaw` points
    /// into the room (the middle of the sweep).
    /// </summary>
    static void MakeCamera(Transform parent, string name, Vector3 wallPoint, float yaw, float range, float angle,
        float sweep, float speed, float pauseLeft, float pauseRight, float start, float mountZ = 0f)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(wallPoint, Quaternion.Euler(0f, yaw, 0f));
        Part("Plate", root, new Vector3(0f, 0f, 0.02f + mountZ), new Vector3(0.3f, 0.3f, 0.04f), Prop("PropDark"));
        Part("Arm", root, new Vector3(0f, 0f, 0.14f), new Vector3(0.08f, 0.08f, 0.22f), Prop("PropMetal"));
        var head = new GameObject("Head").transform;
        head.SetParent(root, false);
        head.localPosition = new Vector3(0f, -0.02f, 0.26f);
        Part("Body", head, new Vector3(0f, 0f, 0.2f), new Vector3(0.24f, 0.22f, 0.46f), Prop("PropWhite"));
        Part("Hood", head, new Vector3(0f, 0.13f, 0.24f), new Vector3(0.3f, 0.04f, 0.56f), Prop("PropDark"));
        var lens = Part("Lens", head, new Vector3(0f, 0f, 0.44f), new Vector3(0.16f, 0.03f, 0.16f), Prop("PropBlack"), PrimitiveType.Cylinder);
        lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var led = Part("StatusLight", head, new Vector3(0.08f, 0.07f, 0.43f), new Vector3(0.045f, 0.045f, 0.045f), Prop("PropRed"), PrimitiveType.Sphere);

        var coneGo = new GameObject("Cone") { layer = IgnoreRaycast };
        coneGo.transform.SetParent(root, false);
        var mf = coneGo.AddComponent<MeshFilter>();
        var mr = coneGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = M("Assets/Art/Materials/VisionCone.mat");
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        var cam = root.gameObject.AddComponent<SecurityCamera>();
        var so = new SerializedObject(cam);
        so.FindProperty("head").objectReferenceValue = head;
        so.FindProperty("cone").objectReferenceValue = mf;
        so.FindProperty("statusLight").objectReferenceValue = led.GetComponent<Renderer>();
        so.FindProperty("viewRange").floatValue = range;
        so.FindProperty("viewAngle").floatValue = angle;
        so.FindProperty("sweepAngle").floatValue = sweep;
        so.FindProperty("turnSpeed").floatValue = speed;
        so.FindProperty("pauseLeft").floatValue = pauseLeft;
        so.FindProperty("pauseRight").floatValue = pauseRight;
        so.FindProperty("startTime").floatValue = start;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A tall server rack (solid, blocks sight): a dark cabinet with a column of blinking units.</summary>
    static void ServerRack(Transform parent, string name, Vector3 floorPos, float yaw)
    {
        var rack = Box(name, parent, floorPos + Vector3.up * 1.1f, new Vector3(1.2f, 2.2f, 1.0f), Prop("PropDark"), Ground);
        rack.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < 5; i++)
        {
            float y = -0.35f + i * 0.17f;
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Unit_" + i + (side < 0 ? "_Front" : "_Back"), rack.transform, new Vector3(0f, y, side * 0.505f), new Vector3(0.82f, 0.06f, 0.01f), Prop("PropMetal"));
                Part("Led_" + i + (side < 0 ? "_Front" : "_Back"), rack.transform, new Vector3(0.33f, y, side * 0.51f), new Vector3(0.05f, 0.03f, 0.01f), Prop(i % 2 == 0 ? "PropGreen" : "PropBlue"));
            }
        }
    }

    /// <summary>A wall and an invisible wall above it up to the top of the room (blocks movement, not sight).</summary>
    static void Solid(string name, Transform parent, Vector3 floorCenter, Vector3 size, Material mat)
    {
        Box(name, parent, floorCenter + Vector3.up * size.y / 2f, size, mat, Ground);
        var go = new GameObject(name + "_Above") { layer = IgnoreRaycast };
        go.transform.SetParent(parent, false);
        go.transform.position = floorCenter + Vector3.up * (size.y + BlockTop) / 2f;
        go.AddComponent<BoxCollider>().size = new Vector3(size.x, BlockTop - size.y, size.z);
        go.isStatic = true;
    }

    static GameObject MakeGuard(GameObject prefab, string name, Vector3 pos, float yaw, Vector3[] entry, Vector3[] patrol)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.name = name;
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var so = new SerializedObject(g.GetComponent<Guard>());
        void Points(string field, Vector3[] pts)
        {
            var p = so.FindProperty(field);
            p.arraySize = pts.Length;
            for (int i = 0; i < pts.Length; i++) p.GetArrayElementAtIndex(i).vector3Value = pts[i];
        }
        Points("entryRoute", entry);
        Points("patrolPoints", patrol);
        so.FindProperty("pingPong").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(g.GetComponent<Area404.Swallowable>(), "displayName", "Guard");
        return g;
    }

    /// <summary>A decoration piece (no collider) under a parent, in the parent's local space.</summary>
    static GameObject Part(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, PrimitiveType shape = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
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

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, bool collider = true, bool soft = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        // The rounded box the other rooms' walls use (looks only: the box collider stays).
        var softMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Models/Props/SoftBox.fbx");
        if (soft && softMesh != null) go.GetComponent<MeshFilter>().sharedMesh = softMesh;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = layer == Ground;
        return go;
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

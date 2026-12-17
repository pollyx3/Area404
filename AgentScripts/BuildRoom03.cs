// Builds Room_03 "Guard Room" (see room3.md). Run in the Editor:
//   unity command script run --file AgentScripts/BuildRoom03.cs --entry BuildRoom03.All
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildRoom03
{
    const string RoomPath = "Assets/Scenes/Room_03.unity";
    const string Mats = "Assets/Art/Materials/";
    const int Ground = 6, IgnoreRaycast = 2, GuardLayer = 8;

    // Pen (spawn enclosure) in the back-left corner; its only way out is a 1m doorway in its east wall.
    // The pen guard paces from inside the pen (GuardInX) out through the doorway, stopping just past it
    // (GuardOutX) so its body still plugs the doorway: the only way out is to swallow it.
    // The pen walls are ordinary walls (PenWallHeight tall) with invisible walls above them up to
    // GlassHeight, so nobody jumps out, even light and from the top of the pillar.
    const float PenEastX = -5.2f, PenSouthZ = -1.6f, CorridorZ = 3.7f, CorridorHalf = 0.5f, DoorwayHeight = 2.5f,
        GuardInX = -7.6f, GuardOutX = -4.6f, GlassHeight = 6f, PenWallHeight = 1.2f;

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string>();

        var scene = EditorSceneManager.OpenScene(RoomPath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        GameObject Root(string n) => roots.First(r => r.name == n);
        var room = Root("Room").transform;

        // Clear the old layout (pillars, guards, old exit) and anything a previous run built.
        foreach (var n in new[] { "Pillar_A", "Pillar_B", "Pillar_C", "Pillar_D" })
        { var t = room.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }
        foreach (var r in roots)
            if (r.GetComponent<Guard>() != null || r.name.StartsWith("Exit_") || r.name.StartsWith("Pen") ||
                r.name.StartsWith("Cover") || r.name.StartsWith("Door_") || r.name.StartsWith("Hint_") || r.name == "Alarm")
                Object.DestroyImmediate(r);
        foreach (var n in new[] { "Wall_Back_Left", "Wall_Back_Right", "Wall_Back_AboveDoor", "Doorway_Dark", "Door_Metal", "Keyhole_Blue" })
        { var t = room.Find(n); if (t != null) Object.DestroyImmediate(t.gameObject); }

                var stone = Mat("Greybox_Platform");
        var wallMat = Mat("Greybox_Wall");

        // ---------- Back wall with a doorway (x 8..10) ----------
        var oldBack = room.Find("Wall_Back");
        if (oldBack != null) oldBack.gameObject.SetActive(false);
        if (oldBack != null) Object.DestroyImmediate(oldBack.gameObject);
        const float doorX = 9f, doorHalf = 1.4f, backZ = 7.28f, wallLeft = -13.16f, wallRight = 13.16f;
        // 4 m like every room's outer walls in the facility (BuildFacility.cs), with a lintel over the 3 m door.
        Box("Wall_Back_Left", room, new Vector3((wallLeft + doorX - doorHalf) / 2f, 2f, backZ), new Vector3(doorX - doorHalf - wallLeft, 4f, 0.56f), wallMat, Ground, true, true);
        Box("Wall_Back_Right", room, new Vector3((doorX + doorHalf + wallRight) / 2f, 2f, backZ), new Vector3(wallRight - doorX - doorHalf, 4f, 0.56f), wallMat, Ground, true, true);
        Box("Wall_Back_AboveDoor", room, new Vector3(doorX, 3.5f, backZ), new Vector3(doorHalf * 2f, 1f, 0.56f), wallMat, Ground, true, true);
        Box("Doorway_Dark", room, new Vector3(doorX, 1.5f, backZ + 0.35f), new Vector3(doorHalf * 2f, 3f, 0.14f), Mat("Greybox_VentOpening"), 0, false, true)
            .AddComponent<HiddenInFacility>(); // the corridor to Room 4 is really there in the facility
        var door = Box("Door_Metal", room, new Vector3(doorX, 1.5f, backZ), new Vector3(doorHalf * 2f, 3f, 0.49f), Mat("Metal_Door"), Ground, true, false);
        var doorComp = door.AddComponent<Door>();

        var keyhole = Box("Keyhole_Blue", room, new Vector3(doorX - doorHalf - 0.6f, 1.3f, 6.95f), new Vector3(0.45f, 0.6f, 0.1f), Mat("Item_Metal_Dark"), 0, false, false);
        var kh = keyhole.AddComponent<Keyhole>();
        Set(kh, "door", doorComp);
        Set(kh, "keyName", "blue");
        SetColor(kh, "color", KeyColor("blue"));
        Set(kh, "keyholeVisual", keyhole.GetComponent<Renderer>());

        // Through the open door: on to Room_04.
        var exit = new GameObject("Exit_to_Room_04 (needs open door)") { layer = IgnoreRaycast };
        // A thin strip right at the doorway, so standing at the keyhole to open the door doesn't leave the room.
        exit.transform.position = new Vector3(doorX, 0.8f, 6.83f);
        var exitBox = exit.AddComponent<BoxCollider>();
        exitBox.isTrigger = true;
        exitBox.size = new Vector3(2.52f, 1.6f, 0.35f);
        var toRoom04 = exit.AddComponent<RoomExit>();
        Set(toRoom04, "targetScene", "Room_04");
        Set(toRoom04, "requiredDoor", doorComp);

        // ---------- Pen: ordinary walls, with invisible walls above them up to GlassHeight ----------
        var pen = new GameObject("Pen").transform;
        float zLo = CorridorZ - CorridorHalf, zHi = CorridorZ + CorridorHalf;
        void PenWall(string n, float x, float z, float sx, float sz, float bottom = 0f)
        {
            if (bottom < PenWallHeight)
                Box(n, pen, new Vector3(x, (bottom + PenWallHeight) / 2f, z), new Vector3(sx, PenWallHeight - bottom, sz), wallMat, Ground, true, true);
            float invBottom = Mathf.Max(bottom, PenWallHeight);
            var inv = Box(n + "_Invisible", pen, new Vector3(x, (invBottom + GlassHeight) / 2f, z), new Vector3(sx, GlassHeight - invBottom, sz), wallMat, IgnoreRaycast, true, true);
            Object.DestroyImmediate(inv.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(inv.GetComponent<MeshFilter>());
        }
        float southZ = PenSouthZ - 0.2f;
        PenWall("Wall_Pen_South", (-12.6f + PenEastX + 0.2f) / 2f, PenSouthZ, PenEastX + 0.2f + 12.6f, 0.4f);
        PenWall("Wall_Pen_East_South", PenEastX, (southZ + zLo) / 2f, 0.4f, zLo - southZ);
        PenWall("Wall_Pen_East_North", PenEastX, (zHi + 7f) / 2f, 0.4f, 7f - zHi);
        // Above the doorway (invisible when the walls are lower than the doorway), so nobody jumps
        // over the guard standing in it.
        PenWall("Wall_Pen_East_AboveDoorway", PenEastX, CorridorZ, 0.4f, CorridorHalf * 2f, DoorwayHeight);
        Box("Pillar_Hide", pen, new Vector3(-9.6f, 1.1f, CorridorZ), new Vector3(1.2f, 2.2f, 1.2f), stone, Ground, true, true);

        // ---------- Cover in the main room ----------
        var cover = new GameObject("Cover").transform;
        Box("Pillar_1", cover, new Vector3(-3f, 1.1f, -1.5f), new Vector3(1.6f, 2.2f, 1.6f), stone, Ground, true, true);
        Box("Pillar_2", cover, new Vector3(3.5f, 1.1f, 2.5f), new Vector3(1.6f, 2.2f, 1.6f), stone, Ground, true, true);
        Box("Pillar_3", cover, new Vector3(8.5f, 1.1f, 0f), new Vector3(1.6f, 2.2f, 1.6f), stone, Ground, true, true);
        Box("Pillar_4", cover, new Vector3(-9.5f, 1.1f, -4f), new Vector3(1.6f, 2.2f, 1.6f), stone, Ground, true, true);

        // ---------- Guards (all the same type, so one in the belly fools them all) ----------
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guard_Slow.prefab");
        // Starts inside the pen, already walking out toward the doorway (away from the player).
        var penGuard = MakeGuard(prefab, "Guard_Pen", new Vector3(GuardInX, 0f, CorridorZ), 90f,
            new[] { new Vector3(GuardOutX, 0f, CorridorZ), new Vector3(GuardInX, 0f, CorridorZ) }, true, "Guard", null);
        MakeGuard(prefab, "Guard_RedKey", new Vector3(-5f, 0f, -4.5f), 90f,
            new[] { new Vector3(-5f, 0f, -4.5f), new Vector3(5f, 0f, -4.5f) }, true, "Guard (red key)", "red");
        MakeGuard(prefab, "Guard_GreenKey", new Vector3(0f, 0f, -0.5f), 0f,
            new[] { new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 5.5f) }, true, "Guard (green key)", "green");
        MakeGuard(prefab, "Guard_BlueKey", new Vector3(6f, 0f, 3.5f), 90f,
            new[] { new Vector3(6f, 0f, 3.5f), new Vector3(11f, 0f, 3.5f), new Vector3(11f, 0f, -4.5f), new Vector3(6f, 0f, -4.5f) }, false, "Guard (blue key)", "blue");

        // ---------- Spawn + checkpoint behind the pillar in the pen ----------
        var spawnPos = new Vector3(-11.4f, 0.8f, CorridorZ);
        var spawn = Root("Spawn_default").transform;
        spawn.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, 90f, 0f));
        var cp = Root("Checkpoint").transform;
        cp.position = new Vector3(spawnPos.x, 0f, spawnPos.z);
        var cpPad = cp.Find("Pad");
        if (cpPad != null) cpPad.localScale = new Vector3(1.8f, 0.04f, 1.8f);
        var cpTrig = cp.Find("Trigger");
        if (cpTrig != null) cpTrig.GetComponent<BoxCollider>().size = new Vector3(1.6f, 1.6f, 1.6f);

        // ---------- Alarm (alert mode) ----------
        var alarm = new GameObject("Alarm");
        var ga = alarm.AddComponent<GuardAlert>();
        var lightGo = new GameObject("AlarmLight");
        lightGo.transform.SetParent(alarm.transform, false);
        lightGo.transform.position = new Vector3(2f, 6f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.15f, 0.1f);
        l.range = 30f;
        l.intensity = 4f;
        l.shadows = LightShadows.None;
        l.enabled = false;
        Set(ga, "alarmLight", l);

        // ---------- Hints ----------
        Hint("Hint_Pen", new Vector3((-12.6f + PenEastX) / 2f, 1.5f, (PenSouthZ + 7f) / 2f), new Vector3(-PenEastX - 12.6f - 0.4f, 3f, 7f - PenSouthZ - 0.4f),
            "You're locked in with a guard. Hide behind the pillar.\nWhen it walks away from you, sneak up behind it and press E to swallow it.",
            penGuard.GetComponent<Swallowable>());
        Hint("Hint_Disguise", new Vector3(-0.7f, 1.5f, 3.7f), new Vector3(4f, 3f, 5f),
            "A guard in your belly is a disguise: the other guards think you're one of them.\nThe door takes one of the guards' keys. Try a key on the lock (F) to see which color it takes. Spit a guard out (Q) where nobody will see the body.",
            null);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.Add("Built and saved Room_03");

        log.Add(SetupDisguiseOnCore());
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    static GameObject MakeGuard(GameObject prefab, string name, Vector3 pos, float yaw, Vector3[] patrol, bool pingPong, string displayName, string key)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.name = name;
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var guard = g.GetComponent<Guard>();
        var so = new SerializedObject(guard);
        var pp = so.FindProperty("patrolPoints");
        pp.arraySize = patrol.Length;
        for (int i = 0; i < patrol.Length; i++) pp.GetArrayElementAtIndex(i).vector3Value = patrol[i];
        so.FindProperty("pingPong").boolValue = pingPong;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(g.GetComponent<Swallowable>(), "displayName", displayName);

        if (key != null)
        {
            // A key on the guard's belt, on the right hip.
            var keyGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            keyGo.name = "Key_" + key;
            Object.DestroyImmediate(keyGo.GetComponent<Collider>());
            keyGo.layer = GuardLayer;
            keyGo.transform.SetParent(g.transform, false);
            keyGo.transform.localPosition = new Vector3(0.42f, 0.95f, 0.05f);
            keyGo.transform.localScale = new Vector3(0.08f, 0.32f, 0.16f);
            keyGo.GetComponent<Renderer>().sharedMaterial = Mat("Item_Metal_Dark");
            var gk = g.AddComponent<GuardKey>();
            Set(gk, "keyName", key);
            SetColor(gk, "color", KeyColor(key));
            Set(gk, "keyVisual", keyGo.GetComponent<Renderer>());
        }
        return g;
    }

    static Color KeyColor(string key) => key switch
    {
        "red" => new Color(0.95f, 0.2f, 0.2f),
        "green" => new Color(0.2f, 0.85f, 0.3f),
        _ => new Color(0.2f, 0.45f, 1f),
    };

    static void Hint(string name, Vector3 pos, Vector3 size, string text, Swallowable untilSwallowed)
    {
        var go = new GameObject(name) { layer = IgnoreRaycast };
        go.transform.position = pos;
        var b = go.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.size = size;
        var h = go.AddComponent<HintZone>();
        Set(h, "hint", text);
        if (untilSwallowed != null) Set(h, "untilSwallowed", untilSwallowed);
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, bool collider, bool isStatic)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = isStatic;
        return go;
    }

    static Material Mat(string n)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat");
        if (m == null) throw new System.Exception("Missing material " + n);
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

    /// <summary>Adds the guard-look shell and the Disguise component to the player in the Core prefab.</summary>
    static string SetupDisguiseOnCore()
    {
        const string corePath = "Assets/Resources/Core.prefab";
        var root = PrefabUtility.LoadPrefabContents(corePath);
        try
        {
            var player = root.transform.Find("Player");
            var old = player.Find("DisguiseLook");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // Player is scaled 0.8 (1.6m tall); the shell is guard-sized (1.8m tall, a bit wider).
            var look = new GameObject("DisguiseLook");
            look.transform.SetParent(player, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(look.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.125f, 0f);
            body.transform.localScale = new Vector3(1.125f, 1.125f, 1.125f);
            body.GetComponent<Renderer>().sharedMaterial = Mat("Guard_Slow_Body");
            var face = GameObject.CreatePrimitive(PrimitiveType.Cube);
            face.name = "Face";
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(look.transform, false);
            face.transform.localPosition = new Vector3(0f, 0.81f, 0.53f);
            face.transform.localScale = new Vector3(0.625f, 0.19f, 0.19f);
            face.GetComponent<Renderer>().sharedMaterial = Mat("Greybox_PlayerFace");
            look.SetActive(false);

            var d = player.GetComponent<Disguise>() ?? player.gameObject.AddComponent<Disguise>();
            var so = new SerializedObject(d);
            so.FindProperty("guardLook").objectReferenceValue = look;
            var tinted = so.FindProperty("tinted");
            tinted.arraySize = 1;
            tinted.GetArrayElementAtIndex(0).objectReferenceValue = body.GetComponent<Renderer>();
            var hide = so.FindProperty("hideWhileDisguised");
            hide.arraySize = 1;
            hide.GetArrayElementAtIndex(0).objectReferenceValue = player.Find("Face").gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, corePath);
            return "Added DisguiseLook + Disguise to Core/Player";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

// Each room's arrival point matches the kind of exit the player came through in the previous room:
//   Room_01 door -> Room_02 door,  Room_02 vent -> Room_03 vent.
// The Room_02 door is the shutter that shuts behind the player in the facility (see BuildFacility.cs, which also
// cuts the doorway into the wall); the vent is visual only (the duct's VentPassage squeezes the player through).
//   unity command script run --file AgentScripts/BuildEntryPoints.cs --entry BuildEntryPoints.All
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildEntryPoints
{
    const string Mats = "Assets/Art/Materials/";

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string>();
        // Inner face of each room's left wall: wall center x + half its 0.56 thickness.
        log.Add(Build("Room_02", "Entry_Door_from_Room_01", root => Door(root, -12.88f + 0.28f, 0f)));
        log.Add(Build("Room_03", "Entry_Vent_from_Room_02", root => Vent(root, -12.88f + 0.28f, 3.7f, 2.2f)));
        return string.Join("\n", log);
    }

    static string Build(string room, string name, System.Action<Transform> make)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/{room}.unity", OpenSceneMode.Single);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name.StartsWith("Entry_"))) Object.DestroyImmediate(old);
        var root = new GameObject(name).transform;
        make(root);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"{room}: {name}";
    }

    /// <summary>A closed metal door (same look as the exit doors) on the inner face of the left wall.</summary>
    static void Door(Transform root, float wallX, float z)
    {
        var dark = Piece("Doorway_Dark", root, new Vector3(wallX + 0.02f, 1.55f, z), new Vector3(0.04f, 3.1f, 3.0f), "Greybox_VentOpening");
        var door = Piece("Door_Metal (closed behind you)", root, new Vector3(wallX + 0.05f, 1.5f, z), new Vector3(0.06f, 3.0f, 2.8f), "Metal_Door");
        Shutter(root, door, dark);
    }

    /// <summary>An open vent (same look as Room_02's exit vent) on the inner face of the left wall.</summary>
    static void Vent(Transform root, float wallX, float z, float y)
    {
        Piece("Vent_Opening", root, new Vector3(wallX + 0.02f, y, z), new Vector3(0.04f, 0.9f, 1.6f), "Greybox_VentOpening");
        Piece("Vent_Frame_Top", root, new Vector3(wallX + 0.05f, y + 0.5f, z), new Vector3(0.1f, 0.1f, 1.8f), "Metal_Door");
        Piece("Vent_Frame_Bottom", root, new Vector3(wallX + 0.05f, y - 0.5f, z), new Vector3(0.1f, 0.1f, 1.8f), "Metal_Door");
        Piece("Vent_Frame_Left", root, new Vector3(wallX + 0.05f, y, z - 0.85f), new Vector3(0.1f, 1.0f, 0.1f), "Metal_Door");
        Piece("Vent_Frame_Right", root, new Vector3(wallX + 0.05f, y, z + 0.85f), new Vector3(0.1f, 1.0f, 0.1f), "Metal_Door");
    }

    const int Ground = 6;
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

    static GameObject Piece(string name, Transform parent, Vector3 pos, Vector3 scale, string material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + material + ".mat") ?? throw new System.Exception("Missing material " + material);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
        return go;
    }
}

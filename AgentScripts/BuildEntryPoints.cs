// Each room's arrival point matches the kind of exit the player came through in the previous room:
//   Room_01 door -> Room_02 door,  Room_02 vent -> Room_03 vent,  Room_03 door -> Room_04 door.
// Visual only (no colliders): the player arrives in front of it, as if they just came through.
//   unity command script run --file AgentScripts/BuildEntryPoints.cs --entry BuildEntryPoints.All
using System.Collections.Generic;
using System.Linq;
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
        log.Add(Build("Room_04", "Entry_Door_from_Room_03", root => Door(root, -11.48f + 0.28f, -4.2f)));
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
        Piece("Doorway_Dark", root, new Vector3(wallX + 0.02f, 1.55f, z), new Vector3(0.04f, 3.1f, 3.0f), "Greybox_VentOpening");
        Piece("Door_Metal (closed behind you)", root, new Vector3(wallX + 0.05f, 1.5f, z), new Vector3(0.06f, 3.0f, 2.8f), "Metal_Door");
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

    static void Piece(string name, Transform parent, Vector3 pos, Vector3 scale, string material)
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
    }
}

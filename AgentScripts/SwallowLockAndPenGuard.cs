// One-off: pen guard in Room_03 starts inside the pen walking out; Core player swallow/spit lock = 0.5s.
//   unity command script run --file AgentScripts/SwallowLockAndPenGuard.cs --entry SwallowLockAndPenGuard.All
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SwallowLockAndPenGuard
{
    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string>();

        // Core prefab: swallow animation and spit lock both 0.5 s.
        const string corePath = "Assets/Resources/Core.prefab";
        var root = PrefabUtility.LoadPrefabContents(corePath);
        try
        {
            var sw = root.GetComponentInChildren<Swallower>(true);
            var so = new SerializedObject(sw);
            log.Add($"Core swallowSeconds was {so.FindProperty("swallowSeconds").floatValue}");
            so.FindProperty("swallowSeconds").floatValue = 0.5f;
            so.FindProperty("spitSeconds").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, corePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // Room_03: the pen guard starts in the pen, facing the doorway, first walking out.
        const string roomPath = "Assets/Scenes/Room_03.unity";
        var active = EditorSceneManager.GetActiveScene();
        if (active.path == roomPath && active.isDirty) return string.Join("\n", log) + "\nRoom_03 has unsaved changes: save it first.";
        var scene = EditorSceneManager.OpenScene(roomPath, OpenSceneMode.Single);
        var guard = scene.GetRootGameObjects().Select(r => r.GetComponent<Guard>()).First(g => g != null && g.name == "Guard_Pen");
        const float inX = -7.6f, outX = -4.6f, z = 3.7f;
        guard.transform.SetPositionAndRotation(new Vector3(inX, 0f, z), Quaternion.Euler(0f, 90f, 0f));
        var gso = new SerializedObject(guard);
        var pp = gso.FindProperty("patrolPoints");
        pp.arraySize = 2;
        pp.GetArrayElementAtIndex(0).vector3Value = new Vector3(outX, 0f, z);
        pp.GetArrayElementAtIndex(1).vector3Value = new Vector3(inX, 0f, z);
        gso.FindProperty("pingPong").boolValue = true;
        gso.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.Add($"Guard_Pen now at {guard.transform.position}, facing {guard.transform.eulerAngles.y}, patrol out->in; Room_03 saved");
        return string.Join("\n", log);
    }
}

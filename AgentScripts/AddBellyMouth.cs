// Adds the belly mouth (swallow/spit animation) to Core/Player and wires it to the Swallower.
//   unity command script run --file AgentScripts/AddBellyMouth.cs --entry AddBellyMouth.Run
using Area404;
using UnityEditor;
using UnityEngine;

public static class AddBellyMouth
{
    const string CorePath = "Assets/Resources/Core.prefab";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var root = PrefabUtility.LoadPrefabContents(CorePath);
        try
        {
            var player = root.transform.Find("Player");
            var old = player.Find("BellyMouth");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // On the front of the body, below the visor. The capsule's surface is at z 0.5.
            var mouth = new GameObject("BellyMouth").transform;
            mouth.SetParent(player, false);
            mouth.localPosition = new Vector3(0f, -0.12f, 0f);
            mouth.localRotation = Quaternion.identity;
            mouth.localScale = Vector3.one; // the open size; closed = 0
            // Flattened spheres pushed just out of the front of the body, so the mouth follows its curve.
            Blob("Lips", mouth, new Vector3(0.82f, 0.66f, 0.3f), 0.37f, "Greybox_PlayerFace");
            Blob("Throat", mouth, new Vector3(0.64f, 0.5f, 0.3f), 0.395f, "Greybox_VentOpening");

            var so = new SerializedObject(player.GetComponent<Swallower>());
            so.FindProperty("bellyMouth").objectReferenceValue = mouth;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, CorePath);
            return "BellyMouth added to Core/Player and wired to Swallower";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // A flattened oval facing forward, centered `forward` meters in front of the body's axis.
    static void Blob(string name, Transform parent, Vector3 size, float forward, string material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, forward);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = size;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/" + material + ".mat");
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.layer = parent.gameObject.layer;
    }
}

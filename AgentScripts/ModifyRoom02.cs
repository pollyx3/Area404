// Room_02 changes: bigger hammer swing, flammable crate, guard also patrols under the vent.
//   unity command script run --file AgentScripts/ModifyRoom02.cs --entry ModifyRoom02.All
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ModifyRoom02
{
    const string CorePath = "Assets/Resources/Core.prefab";
    const string FirePath = "Assets/Prefabs/Fx_Burning.prefab";

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        var log = new List<string>();
        log.Add(Core());
        var fire = MakeFirePrefab();
        log.Add("Fire prefab: " + FirePath);
        log.Add(Room(fire));
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    static string Core()
    {
        var root = PrefabUtility.LoadPrefabContents(CorePath);
        try
        {
            var player = root.transform.Find("Player");
            var swing = player.Find("HammerSwing");
            swing.localScale = Vector3.one * 2f;
            var so = new SerializedObject(player.GetComponent<HammerPower>());
            so.FindProperty("swingSeconds").floatValue = 0.3f;
            so.FindProperty("holdSeconds").floatValue = 0.15f;
            so.FindProperty("hammerHead").objectReferenceValue = swing.Find("Head");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, CorePath);
            return "Hammer: 2x bigger, 0.3s swing + 0.15s hold";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static ParticleSystem MakeFirePrefab()
    {
        var core = PrefabUtility.LoadPrefabContents(CorePath);
        GameObject copy;
        try
        {
            var mouthFire = core.transform.Find("Player/Mouth/Fire");
            copy = Object.Instantiate(mouthFire.gameObject);
        }
        finally { PrefabUtility.UnloadPrefabContents(core); }

        copy.name = "Fx_Burning";
        copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        copy.transform.localScale = Vector3.one;
        foreach (Transform child in copy.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        var ps = copy.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.25f), new Color(1f, 0.35f, 0.05f));
        main.maxParticles = 300;
        main.gravityModifier = -0.4f; // flames rise
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 110f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;
        shape.rotation = Vector3.zero;
        // A flickering orange glow so the fire lights up its surroundings.
        var glow = new GameObject("Glow");
        glow.transform.SetParent(copy.transform, false);
        glow.transform.localPosition = Vector3.up * 0.6f;
        var light = glow.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.5f, 0.15f);
        light.range = 4f;
        light.intensity = 3f;
        light.shadows = LightShadows.None;
        var go = PrefabUtility.SaveAsPrefabAsset(copy, FirePath);
        Object.DestroyImmediate(copy);
        return go.GetComponent<ParticleSystem>();
    }

    static string Room(ParticleSystem fire)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room_02.unity", OpenSceneMode.Single);
        var crate = Object.FindAnyObjectByType<BreakableCrate>();
        var f = crate.GetComponent<Flammable>() ?? crate.gameObject.AddComponent<Flammable>();
        var so = new SerializedObject(f);
        so.FindProperty("firePrefab").objectReferenceValue = fire;
        so.FindProperty("body").objectReferenceValue = new SerializedObject(crate).FindProperty("crateBody").objectReferenceValue;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Diagonal to the front-right, then up the right side to just under the vent, then back
        // along the back wall: the vent is watched for part of every loop.
        var guard = Object.FindAnyObjectByType<Guard>();
        var g = new SerializedObject(guard);
        var pts = new[] { new Vector3(-7f, 0f, 4.2f), new Vector3(7f, 0f, -3.5f), new Vector3(7f, 0f, 4.6f) };
        var pp = g.FindProperty("patrolPoints");
        pp.arraySize = pts.Length;
        for (int i = 0; i < pts.Length; i++) pp.GetArrayElementAtIndex(i).vector3Value = pts[i];
        g.FindProperty("pingPong").boolValue = false;
        g.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var body = (Renderer)so.FindProperty("body").objectReferenceValue;
        return $"Room_02: crate is Flammable (body {body?.name}, layer {body?.gameObject.layer}); guard loop {string.Join(" -> ", pts)}";
    }
}

public static class MatchHammerItem
{
    /// <summary>Make the hammer item (in the crate) exactly the size of the swinging hammer.</summary>
    public static string Run()
    {
        const string itemPath = "Assets/Prefabs/Item_Hammer.prefab";
        var core = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Core.prefab").transform.Find("Player");
        var swing = core.Find("HammerSwing");
        // World size of the swing parts = their scale times the HammerSwing and Player scales.
        float k = swing.localScale.x * core.localScale.x;
        Vector3 handleScale = swing.Find("Handle").localScale * k;
        Vector3 headScale = swing.Find("Head").localScale * k;
        float gap = (swing.Find("Head").localPosition.y - swing.Find("Handle").localPosition.y) * k;

        var root = PrefabUtility.LoadPrefabContents(itemPath);
        try
        {
            var handle = root.transform.Find("Handle");
            var head = root.transform.Find("Head");
            handle.localScale = handleScale;
            head.localScale = headScale;
            // Keep the middle of the hammer at the pivot.
            float handleY = -gap * 0.5f;
            handle.localPosition = new Vector3(0f, handleY, 0f);
            head.localPosition = new Vector3(0f, handleY + gap, 0f);
            var box = root.GetComponent<BoxCollider>();
            if (box != null)
            {
                float bottom = handleY - handleScale.y; // the cylinder is 2 units tall
                float top = handleY + gap + headScale.y * 0.5f;
                box.center = new Vector3(0f, (bottom + top) * 0.5f, 0f);
                box.size = new Vector3(headScale.x, top - bottom, headScale.z);
            }
            PrefabUtility.SaveAsPrefabAsset(root, itemPath);
            return $"Item_Hammer: handle {handleScale}, head {headScale}, collider {box?.size}";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

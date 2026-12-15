// Dresses Room_05 "Cafeteria" (built by BuildRoom05) in the game's cartoon look: the props from Blender
// (Assets/Art/Models/Props: ServingCounter, CeilingRail, TrayRack, LunchBell, Ladle, Cat, CafeTable, Stove, Sink,
// Pantry, Vending, TrashBin, MenuBoard, Plant) replace the graybox boxes' looks (the boxes keep their colliders),
// and the Cafe*/R5_* materials are toon materials in the darker pastel palette of the other rooms.
// Existing materials (PropDark, PropMetal...) are only mapped, never changed. Run after BuildRoom05:
//   unity command script run --file AgentScripts/DressRoom05.cs --entry DressRoom05.All
using System.Collections.Generic;
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DressRoom05
{
    const string Props = "Assets/Art/Models/Props";
    const string PropMats = "Assets/Art/Materials/Props";
    const string R5 = "Assets/Art/Materials/Room05";
    static Shader toon;
    static Transform decor;
    static Mesh softBox;

    static readonly string[] Models = { "ServingCounter", "CeilingRail", "TrayRack", "LunchBell", "Ladle", "Cat", "CafeTable",
        "Stove", "Sink", "Pantry", "Vending", "TrashBin", "MenuBoard", "Plant", "Stool" };

    public static string All()
    {
        toon = Shader.Find("Area404/Toon");
        if (toon == null) return "Toon shader missing";
        var map = Materials();
        foreach (var m in Models) Remap($"{Props}/{m}.fbx", map);
        Dress();
        AssetDatabase.SaveAssets();
        return "Dressed Room_05";
    }

    /// <summary>The other rooms' palette was toned down (less saturated, a bit darker): new colors get the same.</summary>
    static Color Tone(Color c, float sat = 0.68f, float val = 0.82f)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        var t = Color.HSVToRGB(h, s * sat, v * val);
        t.a = c.a;
        return t;
    }

    static Material Toon(string path, Color c, float outline = 0.003f, float spec = 0f, float rim = 0.2f, Color? emission = null, float ambient = 0.35f)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(toon); AssetDatabase.CreateAsset(m, path); }
        m.shader = toon;
        m.SetColor("_BaseColor", Tone(c));
        m.SetColor("_ShadeColor", new Color(0.66f, 0.68f, 0.88f));
        m.SetFloat("_ShadeStep", 0.05f);
        m.SetFloat("_ShadeSoftness", 0.06f);
        m.SetFloat("_AmbientStrength", ambient);
        m.SetFloat("_SpecSize", spec);
        m.SetFloat("_SpecStrength", 0.55f);
        m.SetColor("_RimColor", Color.white);
        m.SetFloat("_RimStrength", rim);
        m.SetColor("_EmissionColor", emission ?? Color.black);
        m.SetColor("_OutlineColor", new Color(0.12f, 0.13f, 0.24f));
        m.SetFloat("_OutlineWidth", outline);
        m.SetShaderPassEnabled("SRPDefaultUnlit", outline > 0f);
        m.SetFloat("_Tiles", 0f);
        m.DisableKeyword("_TILES");
        m.SetFloat("_PlateBevel", 0f);
        m.SetFloat("_RivetSize", 0f);
        m.SetFloat("_TileAspect", 1f);
        m.SetFloat("_TileStagger", 0f);
        m.SetVector("_ClipPlane", Vector4.zero);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Dictionary<string, Material> Materials()
    {
        var map = new Dictionary<string, Material>();
        // Shared with the other rooms: map only.
        foreach (var n in new[] { "PropDark", "PropMetal", "PropLight", "PropBlack", "PropWood", "PropWoodDark", "PropWhite", "PropPink", "PropBlue", "PropYellow" })
            map[n] = AssetDatabase.LoadAssetAtPath<Material>($"{PropMats}/{n}.mat");
        void C(string n, Color c, float outline = 0.003f, float spec = 0f) => map[n] = Toon($"{PropMats}/{n}.mat", c, outline, spec);
        C("CafeCounter", new Color(0.58f, 0.85f, 0.8f));
        C("CafeSteel", new Color(0.84f, 0.87f, 0.93f), 0.003f, 0.4f);
        C("CafeTrayTeal", new Color(0.42f, 0.8f, 0.82f), 0f);
        C("CafeTrayPink", new Color(1f, 0.58f, 0.64f), 0f);
        C("CafeTrayYellow", new Color(1f, 0.84f, 0.42f), 0f);
        C("CafePudding", new Color(1f, 0.82f, 0.45f), 0.002f, 0.4f);
        C("CafeCaramel", new Color(0.72f, 0.42f, 0.24f), 0.002f, 0.5f);
        C("CafeJelly", new Color(0.98f, 0.42f, 0.56f), 0.002f, 0.5f);
        C("CafePeas", new Color(0.58f, 0.86f, 0.42f), 0f);
        C("CafeMash", new Color(1f, 0.97f, 0.86f), 0f);
        C("CafeSauce", new Color(0.95f, 0.45f, 0.36f), 0f);
        C("CafeBrass", new Color(1f, 0.78f, 0.34f), 0.003f, 0.6f);
        C("CafeSeat", new Color(0.98f, 0.55f, 0.5f));
        C("CafeCat", new Color(1f, 0.66f, 0.32f), 0.004f);
        C("CafeCatStripe", new Color(0.88f, 0.46f, 0.2f), 0f);
        C("CafeCatBelly", new Color(1f, 0.95f, 0.86f), 0.003f);
        C("CafeCatNose", new Color(1f, 0.58f, 0.66f), 0f);
        C("CafeCushion", new Color(0.62f, 0.58f, 0.95f));
        C("CafeCanRed", new Color(0.95f, 0.42f, 0.4f), 0f);
        C("CafeCanGreen", new Color(0.48f, 0.8f, 0.55f), 0f);
        C("CafeSack", new Color(0.92f, 0.8f, 0.6f), 0f);
        C("CafeGlass", new Color(0.82f, 0.94f, 1f), 0f, 0.5f);
        C("CafeHazard", new Color(1f, 0.82f, 0.3f), 0f);
        C("CafeVending", new Color(0.48f, 0.62f, 0.98f));
        C("CafeMenu", new Color(0.26f, 0.36f, 0.33f));
        C("CafeChalk", new Color(0.97f, 0.97f, 0.92f), 0f);
        C("CafePlant", new Color(0.45f, 0.78f, 0.48f));
        C("CafePot", new Color(0.92f, 0.54f, 0.38f));
        return map;
    }

    static void Remap(string fbx, Dictionary<string, Material> map)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        if (imp == null) throw new System.Exception("Missing model " + fbx);
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.importAnimation = false; imp.importCameras = false; imp.importLights = false; imp.addCollider = false;
        foreach (var kv in map)
            if (kv.Value != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        imp.SaveAndReimport();
    }

    static GameObject Find(string name) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .First(t => t.name == name).gameObject;
    static IEnumerable<GameObject> FindAll(string name) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(t => t.name == name).Select(t => t.gameObject).ToList();

    static void Hide(GameObject go) { var r = go.GetComponent<Renderer>(); if (r != null) r.enabled = false; }

    /// <summary>Puts a model in the room (no collider: the graybox box underneath keeps its own).</summary>
    static GameObject Prop(string name, Vector3 pos, float rotY, Transform parent = null)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Props}/{name}.fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent != null ? parent : decor);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
        go.transform.localScale = Vector3.one;
        return go;
    }

    /// <summary>A decoration that is also solid (a box collider around it, on the Ground layer).</summary>
    static GameObject SolidProp(string name, Vector3 pos, float rotY)
    {
        var go = Prop(name, pos, rotY);
        var rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = new Bounds(go.transform.InverseTransformPoint(rs[0].bounds.center), Vector3.zero);
        foreach (var r in rs)
        {
            var mb = r.GetComponent<MeshFilter>().sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1));
                b.Encapsulate(go.transform.InverseTransformPoint(r.transform.TransformPoint(corner)));
            }
        }
        var bc = go.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size;
        go.layer = LayerMask.NameToLayer("Ground");
        return go;
    }

    static void Dress()
    {
        var scene = EditorSceneManager.OpenScene(BuildRoom05.RoomPath, OpenSceneMode.Single);
        var old = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Decor");
        if (old != null) Object.DestroyImmediate(old);
        decor = new GameObject("Decor").transform;
        softBox = AssetDatabase.LoadAllAssetsAtPath($"{Props}/SoftBox.fbx").OfType<Mesh>().First();

        // ---------- Room materials: checkered cafeteria floor, walls like the other rooms ----------
        var floor = Toon($"{R5}/R5_Floor.mat", new Color(0.72f, 0.9f, 0.82f), 0f, 0f, 0f, null, 0.3f);
        floor.SetFloat("_Tiles", 1f);
        floor.EnableKeyword("_TILES");
        floor.SetFloat("_TileSize", 1.0f);
        floor.SetColor("_TileColor2", Tone(new Color(0.98f, 0.95f, 0.84f)));
        floor.SetColor("_GroutColor", Tone(new Color(0.55f, 0.66f, 0.66f)));
        floor.SetFloat("_GroutWidth", 0.03f);
        var wallSrc = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Graybox/Graybox_Wall.mat");
        var wall = AssetDatabase.LoadAssetAtPath<Material>($"{R5}/R5_Wall.mat");
        wall.shader = toon;
        wall.CopyPropertiesFromMaterial(wallSrc);
        EditorUtility.SetDirty(wall);
        // The rest of the graybox boxes that stay visible.
        Toon($"{R5}/R5_Counter.mat", new Color(0.58f, 0.85f, 0.8f));
        Toon($"{R5}/R5_Metal.mat", new Color(0.84f, 0.87f, 0.93f), 0.003f, 0.3f);
        Toon($"{R5}/R5_Dark.mat", new Color(0.14f, 0.14f, 0.22f), 0f, 0f, 0f, null, 0f);
        Toon($"{R5}/R5_Hook.mat", new Color(1f, 0.82f, 0.3f), 0.003f, 0.3f, 0.3f);
        Toon($"{R5}/R5_Checkpoint.mat", new Color(0.55f, 1f, 0.75f), 0f);
        Toon($"{R5}/R5_Wood.mat", new Color(0.86f, 0.64f, 0.46f));
        Toon($"{R5}/R5_Brass.mat", new Color(1f, 0.78f, 0.34f), 0.003f, 0.6f);
        Toon($"{R5}/R5_Cat.mat", new Color(1f, 0.66f, 0.32f));

        // Rounded walls (the colliders stay boxes).
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var r = mf.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial != wall) continue;
            if (mf.name.StartsWith("Wall_") || mf.name.StartsWith("Kitchen_Wall") || mf.name.StartsWith("Exit_Alcove")) mf.sharedMesh = softBox;
        }

        // ---------- Kitchen (front left): stove and pantry against the kitchen wall, facing the camera ----------
        float back = BuildRoom05.KitchenZ - BuildRoom05.WallT / 2f;
        Hide(Find("Stoves"));
        Prop("Stove", new Vector3(-10.8f, 0f, back), 180f);
        Hide(Find("Sink"));
        Prop("Sink", new Vector3(-12.6f, 0f, -5.6f), 90f);
        Hide(Find("Pantry_Shelf"));
        Prop("Pantry", new Vector3(BuildRoom05.PantryX, 0f, back), 180f);
        // The menu on the kitchen's side wall.
        Prop("MenuBoard", new Vector3(BuildRoom05.KitchenX - BuildRoom05.WallT / 2f, 0.2f, -5.3f), -90f);

        // The cat: a curled-up tabby on the pantry's cushion (the swallowable thing; its collider matches the model).
        var cat = Find("Cat");
        Object.DestroyImmediate(cat.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(cat.GetComponent<MeshFilter>());
        cat.transform.SetPositionAndRotation(new Vector3(BuildRoom05.PantryX, BuildRoom05.PantryTop + 0.06f, BuildRoom05.PantryZ), Quaternion.Euler(0f, 80f, 0f));
        cat.transform.localScale = Vector3.one;
        var cc = cat.GetComponent<CapsuleCollider>();
        cc.direction = 0;
        cc.radius = 0.2f;
        cc.height = 0.72f;
        cc.center = new Vector3(0f, 0.2f, 0f);
        Prop("Cat", cat.transform.position, 80f, cat.transform).transform.localPosition = Vector3.zero;

        // ---------- Serving line ----------
        Hide(Find("Serving_Counter"));
        // Its back against the kitchen wall, the food facing the hall (+z).
        float counterBack = BuildRoom05.KitchenZ + BuildRoom05.WallT / 2f;
        for (int i = 0; i < 4; i++)
            Prop("ServingCounter", new Vector3(BuildRoom05.CounterX0 + 1.1f + i * 2.2f, 0f, counterBack), 0f);

        Hide(Find("Ceiling_Rail"));
        foreach (var h in FindAll("Rail_Hanger")) Object.DestroyImmediate(h);
        Prop("CeilingRail", new Vector3((BuildRoom05.RailX0 + BuildRoom05.RailX1) / 2f, BuildRoom05.RailTop, BuildRoom05.RailZ), 0f);

        var rack = Find("Rack");
        foreach (Transform c in rack.transform) Hide(c.gameObject);
        Prop("TrayRack", rack.transform.position, 0f, rack.transform);

        Hide(Find("Bell_Body"));
        var swing = Find("Bell_Swing");
        Prop("LunchBell", swing.transform.position, 0f, swing.transform);

        var ladle = Find("Ladle");
        Object.DestroyImmediate(ladle.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(ladle.GetComponent<MeshFilter>());
        ladle.transform.localScale = Vector3.one;
        var lb = ladle.GetComponent<BoxCollider>();
        lb.size = new Vector3(0.9f, 0.14f, 0.3f);
        lb.center = Vector3.zero;
        Prop("Ladle", ladle.transform.position, 0f, ladle.transform);

        // ---------- Dining hall ----------
        foreach (var t in FindAll("Table"))
        {
            Hide(t);
            var p = t.transform.position;
            Prop("CafeTable", new Vector3(p.x, 0f, p.z), 0f);
        }
        SolidProp("Vending", new Vector3(12.6f, 0f, 3.2f), -90f);
        SolidProp("Vending", new Vector3(12.6f, 0f, 1.9f), -90f);
        SolidProp("TrashBin", new Vector3(11.9f, 0f, -0.8f), 0f);
        SolidProp("TrashBin", new Vector3(11.9f, 0f, 6.3f), 0f);
        SolidProp("Plant", new Vector3(-0.2f, 0f, 6.4f), 0f);
        SolidProp("Plant", new Vector3(11.9f, 0f, -6.4f), 0f);
        // The exit guard's stool (it sits there until the cat makes a mess).
        Prop("Stool", new Vector3(BuildRoom05.InnerXPublic - 0.8f, 0f, BuildRoom05.ExitZ), 0f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}

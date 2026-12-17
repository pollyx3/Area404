// Builds the title screen (Assets/Scenes/MainMenu.unity, first in the build): the drawing (Assets/Art/UI/
// TitleScreen.png, shown as is, filling the screen), the title and Start / Settings / Quit on the right as in the
// sketch, and the Settings panel (controls). Also adds ControlsLabel to Core's controls line. Run in the Editor:
//   unity command script run --file AgentScripts/BuildMainMenu.cs --entry BuildMainMenu.All
// Positions are in a 1920 x 1080 screen, measured from the right edge; move things in the scene afterwards freely.
using System.Linq;
using Area404;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class BuildMainMenu
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string ArtPath = "Assets/Art/UI/TitleScreen.png";
    const string FontPath = "Assets/Art/Fonts/PatrickHand-Regular.ttf";

    static readonly Color Ink = new Color(0.91f, 0.99f, 0.98f);       // the pale cyan white of the sketch's lettering
    static readonly Color InkShadow = new Color(0.1f, 0.13f, 0.25f, 0.55f);
    static Font font;

    public static string All()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play Mode first.";
        ImportArt();
        font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null) return "Missing font " + FontPath;
        BuildScene();
        AddToBuildSettingsFirst();
        string core = AddControlsLabel();
        AssetDatabase.SaveAssets();
        return "Built " + ScenePath + "; " + core;
    }

    static void ImportArt()
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.Uncompressed; // the drawing exactly as painted
        imp.alphaIsTransparency = false;
        imp.SaveAndReimport();
    }

    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.cullingMask = 0;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        var canvasGo = new GameObject("Menu", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var root = canvasGo.transform;

        // ---------- The drawing: fills the screen, never stretched (cropped a little on other screen shapes) ----------
        var frame = Rect("Art_Frame", root);
        Stretch(frame);
        var art = Rect("Art", frame).gameObject;
        var img = art.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        img.raycastTarget = false;
        var fit = art.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1080f;

        // ---------- Title, top right ----------
        var title = Label("Title", root, "Area 404", 210, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(1f, 0.5f), new Vector2(-450f, 318f), new Vector2(980f, 260f), new Vector2(0.5f, 0.5f));
        Ink2(title, 4f, 9f);

        // ---------- Start / Settings / Quit, under it ----------
        var buttons = Rect("Buttons", root);
        Stretch(buttons);
        var group = buttons.gameObject.AddComponent<CanvasGroup>();
        var start = MenuText("Start", buttons, "Start", new Vector2(-440f, 120f));
        var settings = MenuText("Settings", buttons, "Settings", new Vector2(-440f, -20f));
        var quit = MenuText("Quit", buttons, "Quit", new Vector2(-440f, -160f));
        Chain(start, settings, quit);

        // ---------- Settings panel ----------
        var panel = Rect("Settings_Panel", root);
        Place(panel, new Vector2(1f, 0.5f), new Vector2(-480f, -10f), new Vector2(820f, 800f), new Vector2(0.5f, 0.5f));
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        panelImg.type = Image.Type.Sliced;
        panelImg.pixelsPerUnitMultiplier = 0.25f; // big round corners
        panelImg.color = new Color(0.12f, 0.15f, 0.27f, 0.9f);
        var panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
        var header = Label("Header", panel, "Settings", 104, TextAnchor.MiddleCenter);
        Place(header.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 318f), new Vector2(700f, 130f), new Vector2(0.5f, 0.5f));
        Ink2(header, 3f, 6f);
        var controls = Label("Controls_Label", panel, "Controls: how do you want to move?", 46, TextAnchor.MiddleCenter);
        Place(controls.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 222f), new Vector2(740f, 70f), new Vector2(0.5f, 0.5f));
        controls.color = new Color(Ink.r, Ink.g, Ink.b, 0.8f);
        var classic = Card("Classic", panel, new Vector2(0f, 90f), "Classic", "WASD: move\nUp / Down arrows: grow / shrink", out var classicImg);
        var arrows = Card("Arrows", panel, new Vector2(0f, -110f), "Arrows", "Arrow keys: move\nA: grow        Z: shrink", out var arrowsImg);
        var common = Label("Same_Keys", panel, "Space: jump     E: swallow     Q: spit     F: power", 36, TextAnchor.MiddleCenter);
        Place(common.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -238f), new Vector2(760f, 60f), new Vector2(0.5f, 0.5f));
        common.color = new Color(Ink.r, Ink.g, Ink.b, 0.7f);
        var back = MenuText("Back", panel, "Back", new Vector2(0f, -322f));
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = backRect.anchorMax = new Vector2(0.5f, 0.5f);
        backRect.pivot = new Vector2(0.5f, 0.5f);
        backRect.sizeDelta = new Vector2(240f, 100f);
        back.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
        back.GetComponentInChildren<Text>().fontSize = 76;
        Chain(classic, arrows, back);

        // ---------- The bulb that points at the button you're on (like the alien's antenna) ----------
        var bulb = Rect("Selector", root);
        bulb.sizeDelta = new Vector2(36f, 36f);
        var bulbImg = bulb.gameObject.AddComponent<Image>();
        bulbImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        bulbImg.color = new Color(1f, 0.99f, 0.82f);
        bulbImg.raycastTarget = false;
        var glow = bulb.gameObject.AddComponent<Outline>();
        glow.effectColor = new Color(0.6f, 0.95f, 0.7f, 0.6f);
        glow.effectDistance = new Vector2(3f, -3f);

        // ---------- Black, over everything, for fading in and out ----------
        var fade = Rect("Fade", root);
        Stretch(fade);
        var fadeImg = fade.gameObject.AddComponent<Image>();
        fadeImg.color = Color.black;
        var fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();

        var menu = canvasGo.AddComponent<MainMenu>();
        var so = new SerializedObject(menu);
        so.FindProperty("title").objectReferenceValue = title.rectTransform;
        so.FindProperty("startButton").objectReferenceValue = start;
        so.FindProperty("settingsButton").objectReferenceValue = settings;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        so.FindProperty("buttonsGroup").objectReferenceValue = group;
        so.FindProperty("settingsPanel").objectReferenceValue = panelGroup;
        so.FindProperty("classicOption").objectReferenceValue = classic;
        so.FindProperty("arrowsOption").objectReferenceValue = arrows;
        so.FindProperty("backButton").objectReferenceValue = back;
        so.FindProperty("classicCard").objectReferenceValue = classicImg;
        so.FindProperty("arrowsCard").objectReferenceValue = arrowsImg;
        so.FindProperty("selector").objectReferenceValue = bulb;
        so.FindProperty("fade").objectReferenceValue = fadeGroup;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    // ---------- Helpers ----------

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
        r.sizeDelta = size;
        r.anchoredPosition = pos;
    }

    static Text Label(string name, Transform parent, string text, int size, TextAnchor align)
    {
        var t = Rect(name, parent).gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Ink;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>A soft dark edge and a drop shadow, so the pale letters read on the light walls.</summary>
    static void Ink2(Text t, float edge, float drop)
    {
        var o = t.gameObject.AddComponent<Outline>();
        o.effectColor = InkShadow;
        o.effectDistance = new Vector2(edge, -edge);
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.25f);
        s.effectDistance = new Vector2(drop * 0.5f, -drop);
    }

    /// <summary>A word you click (as in the sketch: just the handwritten word), left edge at `pos`.</summary>
    static MenuButton MenuText(string name, Transform parent, string text, Vector2 pos)
    {
        var r = Rect("Button_" + name, parent);
        Place(r, new Vector2(1f, 0.5f), pos, new Vector2(440f, 120f), new Vector2(0f, 0.5f));
        var hit = r.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f); // invisible, catches the mouse over the whole word
        var button = r.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var label = Label("Text", r, text, 100, TextAnchor.MiddleLeft);
        Stretch(label.rectTransform);
        Ink2(label, 3f, 6f);
        var mb = r.gameObject.AddComponent<MenuButton>();
        var so = new SerializedObject(mb);
        so.FindProperty("tint").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
        return mb;
    }

    /// <summary>A controls option: a card with a name and its keys. Lit up when chosen.</summary>
    static MenuButton Card(string name, Transform parent, Vector2 pos, string heading, string keys, out Image card)
    {
        var r = Rect("Option_" + name, parent);
        Place(r, new Vector2(0.5f, 0.5f), pos, new Vector2(700f, 176f), new Vector2(0.5f, 0.5f));
        card = r.gameObject.AddComponent<Image>();
        card.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        card.type = Image.Type.Sliced;
        card.pixelsPerUnitMultiplier = 0.35f;
        card.color = new Color(1f, 1f, 1f, 0.08f);
        var button = r.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var h = Label("Name", r, heading, 64, TextAnchor.UpperLeft);
        Place(h.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -12f), new Vector2(620f, 80f), new Vector2(0f, 1f));
        Ink2(h, 2f, 4f);
        var k = Label("Keys", r, keys, 38, TextAnchor.UpperLeft);
        Place(k.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -82f), new Vector2(640f, 90f), new Vector2(0f, 1f));
        k.lineSpacing = 0.9f;
        var mb = r.gameObject.AddComponent<MenuButton>();
        var so = new SerializedObject(mb);
        so.FindProperty("tint").objectReferenceValue = h;
        so.FindProperty("hoverScale").floatValue = 1.04f;
        so.FindProperty("sway").floatValue = 0.6f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return mb;
    }

    /// <summary>Up / down (and the arrows of a gamepad) go from one to the next.</summary>
    static void Chain(params MenuButton[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            var s = items[i].GetComponent<Selectable>();
            var nav = new Navigation { mode = Navigation.Mode.Explicit };
            if (i > 0) nav.selectOnUp = items[i - 1].GetComponent<Selectable>();
            if (i < items.Length - 1) nav.selectOnDown = items[i + 1].GetComponent<Selectable>();
            s.navigation = nav;
        }
    }

    static void AddToBuildSettingsFirst()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    /// <summary>Core's controls line names the player's keys (it follows the Settings choice).</summary>
    static string AddControlsLabel()
    {
        const string core = "Assets/Resources/Core.prefab";
        var root = PrefabUtility.LoadPrefabContents(core);
        var t = root.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name == "Controls");
        string r = "Core: no controls line found";
        if (t != null && t.GetComponent<ControlsLabel>() == null)
        {
            t.gameObject.AddComponent<ControlsLabel>();
            PrefabUtility.SaveAsPrefabAsset(root, core);
            r = "Core: the controls line follows the settings";
        }
        else if (t != null) r = "Core: controls line already set";
        PrefabUtility.UnloadPrefabContents(root);
        return r;
    }
}

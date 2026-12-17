using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// The title screen (MainMenu scene): the drawing, the title, Start / Settings / Quit. Settings picks the
    /// controls (<see cref="ControlScheme"/>). Everything animates: the screen fades in, the title drops in and
    /// floats, the buttons slide in one after another, a glowing bulb (like the alien's antenna) points at the
    /// button you're on, and Start fades out into Room 1. Built by AgentScripts/BuildMainMenu.cs.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Header("Title and buttons")]
        [SerializeField] RectTransform title;
        [SerializeField] MenuButton startButton;
        [SerializeField] MenuButton settingsButton;
        [SerializeField] MenuButton quitButton;
        [SerializeField] CanvasGroup buttonsGroup;

        [Header("Settings")]
        [SerializeField] CanvasGroup settingsPanel;
        [SerializeField] MenuButton classicOption;
        [SerializeField] MenuButton arrowsOption;
        [SerializeField] MenuButton backButton;
        [SerializeField] Image classicCard;
        [SerializeField] Image arrowsCard;
        [SerializeField] Color cardColor = new Color(1f, 1f, 1f, 0.08f);
        [SerializeField] Color chosenCardColor = new Color(0.3f, 0.56f, 0.44f, 0.6f);

        [Header("Look")]
        [Tooltip("The glowing bulb that points at the button you're on.")]
        [SerializeField] RectTransform selector;
        [Tooltip("Black, over everything: fades the screen in and out.")]
        [SerializeField] CanvasGroup fade;

        [Header("Game")]
        [SerializeField] string firstRoom = "Room_01";
        [SerializeField, Min(0.05f)] float fadeSeconds = 0.6f;

        enum MenuState { Intro, Main, Settings, Leaving }
        MenuState screen = MenuState.Intro;
        Vector2 titleHome;
        Vector2[] buttonHomes;
        RectTransform[] buttonRects;
        GameObject hiddenCore;
        InputAction backAction;
        Vector3 selectorVelocity;
        CanvasGroup titleGroup;
        float titleShown = 1f;

        public bool IsSettingsOpen => screen == MenuState.Settings;
        public bool IsLeaving => screen == MenuState.Leaving;
        public bool IsReady => screen == MenuState.Main;
        public MenuButton StartButton => startButton;
        public MenuButton SettingsButton => settingsButton;
        public MenuButton QuitButton => quitButton;
        public MenuButton ClassicOption => classicOption;
        public MenuButton ArrowsOption => arrowsOption;
        public MenuButton BackButton => backButton;

        void Awake()
        {
            // Back on the title screen during a game: the player, camera and HUD wait, hidden, until the next game.
            var gm = GameManager.Instance;
            if (gm != null) { hiddenCore = gm.gameObject; hiddenCore.SetActive(false); }
            GameplayLock.Locked = false;
            Time.timeScale = 1f;

            titleHome = title.anchoredPosition;
            titleGroup = title.GetComponent<CanvasGroup>();
            if (titleGroup == null) titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            buttonRects = new[] { (RectTransform)startButton.transform, (RectTransform)settingsButton.transform, (RectTransform)quitButton.transform };
            buttonHomes = new Vector2[buttonRects.Length];
            for (int i = 0; i < buttonRects.Length; i++) buttonHomes[i] = buttonRects[i].anchoredPosition;

#if UNITY_WEBGL && !UNITY_EDITOR
            quitButton.gameObject.SetActive(false); // a web page can't be quit
#endif
            Wire(startButton, StartGame);
            Wire(settingsButton, OpenSettings);
            Wire(quitButton, Quit);
            Wire(classicOption, () => Choose(Controls.Classic));
            Wire(arrowsOption, () => Choose(Controls.Arrows));
            Wire(backButton, CloseSettings);

            backAction = new InputAction("Back", InputActionType.Button);
            backAction.AddBinding("<Keyboard>/escape");
            backAction.AddBinding("<Gamepad>/buttonEast");

            settingsPanel.alpha = 0f;
            settingsPanel.gameObject.SetActive(false);
            ShowChosen();
        }

        void OnEnable() => backAction.Enable();
        void OnDisable() => backAction.Disable();

        void OnDestroy()
        {
            backAction.Dispose();
            if (hiddenCore != null) hiddenCore.SetActive(true);
        }

        void Start() => StartCoroutine(Intro());

        void Wire(MenuButton b, UnityEngine.Events.UnityAction action)
        {
            var button = b.GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                if (screen == MenuState.Intro || screen == MenuState.Leaving) return;
                b.Squash();
                action();
            });
        }

        // ---------- Animations ----------

        static float EaseOutBack(float t) { const float c = 1.9f; t -= 1f; return 1f + (c + 1f) * t * t * t + c * t * t; }
        static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        IEnumerator Intro()
        {
            fade.alpha = 1f;
            title.localScale = Vector3.zero;
            buttonsGroup.alpha = 1f;
            foreach (var r in buttonRects) SetAlpha(r, 0f);
            selector.gameObject.SetActive(false);

            // The drawing fades in from black.
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeSeconds) { fade.alpha = 1f - EaseOut(t); yield return null; }
            fade.alpha = 0f;
            fade.blocksRaycasts = false;

            // The title drops in with a bounce.
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.55f)
            {
                float k = EaseOutBack(t);
                title.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, k);
                title.anchoredPosition = titleHome + Vector2.up * (1f - Mathf.Clamp01(k)) * 120f;
                yield return null;
            }
            title.localScale = Vector3.one;

            // The buttons slide in from the right, one after another.
            yield return SlideButtons(true);
            screen = MenuState.Main;
            Select(startButton);
            selector.gameObject.SetActive(true);
            SnapSelector();
        }

        IEnumerator SlideButtons(bool comingIn)
        {
            const float each = 0.35f, gap = 0.09f;
            float total = each + gap * (buttonRects.Length - 1);
            for (float t = 0f; t <= total + 0.0001f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < buttonRects.Length; i++)
                {
                    float k = Mathf.Clamp01((t - gap * i) / each);
                    float p = comingIn ? EaseOutBack(k) : 1f - EaseOut(k);
                    buttonRects[i].anchoredPosition = buttonHomes[i] + Vector2.right * (1f - p) * 260f;
                    SetAlpha(buttonRects[i], Mathf.Clamp01(comingIn ? k * 1.5f : 1f - k * 1.5f));
                }
                yield return null;
            }
            for (int i = 0; i < buttonRects.Length; i++)
            {
                buttonRects[i].anchoredPosition = comingIn ? buttonHomes[i] : buttonHomes[i] + Vector2.right * 260f;
                SetAlpha(buttonRects[i], comingIn ? 1f : 0f);
            }
        }

        static void SetAlpha(RectTransform r, float a)
        {
            var g = r.GetComponent<CanvasGroup>();
            if (g == null) g = r.gameObject.AddComponent<CanvasGroup>();
            g.alpha = a;
            g.blocksRaycasts = a > 0.5f;
        }

        void Update()
        {
            // The title floats gently.
            if (screen != MenuState.Intro)
            {
                float t = Time.unscaledTime;
                title.anchoredPosition = titleHome + Vector2.up * Mathf.Sin(t * 1.6f) * 8f;
                title.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 1.2f);
            }
            // The title steps back while the settings panel is up.
            bool panelUp = settingsPanel.gameObject.activeSelf;
            titleShown = Mathf.MoveTowards(titleShown, panelUp ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            titleGroup.alpha = titleShown;
            MoveSelector(false);

            if (backAction.WasPressedThisFrame() && screen == MenuState.Settings) CloseSettings();
            // Keys always have something to move from (a mouse click on empty space clears the selection).
            if ((screen == MenuState.Main || screen == MenuState.Settings) && EventSystem.current != null
                && (EventSystem.current.currentSelectedGameObject == null || !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
                Select(screen == MenuState.Main ? startButton : (ControlScheme.Current == Controls.Classic ? classicOption : arrowsOption));
        }

        /// <summary>The glowing bulb glides to the left of the button you're on, and bobs.</summary>
        void MoveSelector(bool snap)
        {
            if (selector == null || !selector.gameObject.activeSelf) return;
            var es = EventSystem.current;
            var on = es != null ? es.currentSelectedGameObject : null;
            if (on == null || !on.activeInHierarchy) return;
            var r = (RectTransform)on.transform;
            // Worked out in the canvas's own units, so it sits the same on any screen size.
            var space = (RectTransform)selector.parent;
            var corners = new Vector3[4];
            r.GetWorldCorners(corners);
            Vector3 left = space.InverseTransformPoint((corners[0] + corners[1]) * 0.5f);
            Vector3 target = left + Vector3.left * 42f + Vector3.up * Mathf.Sin(Time.unscaledTime * 4f) * 5f;
            selector.localPosition = snap ? target : Vector3.SmoothDamp(selector.localPosition, target, ref selectorVelocity, 0.08f, Mathf.Infinity, Time.unscaledDeltaTime);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.12f;
            selector.localScale = Vector3.one * pulse;
        }

        void SnapSelector() { selectorVelocity = Vector3.zero; MoveSelector(true); }

        static void Select(MenuButton b)
        {
            if (b != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
        }

        // ---------- What the buttons do ----------

        public void StartGame()
        {
            if (screen != MenuState.Main) return;
            screen = MenuState.Leaving;
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            fade.blocksRaycasts = true;
            yield return SlideButtons(false);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeSeconds)
            {
                fade.alpha = EaseOut(t);
                title.localScale = Vector3.one * (1f + t * 0.08f);
                yield return null;
            }
            fade.alpha = 1f;
            SceneManager.LoadScene(firstRoom, LoadSceneMode.Single);
        }

        public void OpenSettings()
        {
            if (screen != MenuState.Main) return;
            screen = MenuState.Settings;
            StartCoroutine(OpenSettingsRoutine());
        }

        IEnumerator OpenSettingsRoutine()
        {
            yield return SlideButtons(false);
            settingsPanel.gameObject.SetActive(true);
            ShowChosen();
            Select(ControlScheme.Current == Controls.Classic ? classicOption : arrowsOption);
            yield return PanelIn(true);
        }

        public void CloseSettings()
        {
            if (screen != MenuState.Settings) return;
            screen = MenuState.Intro; // no clicks while it changes over
            StartCoroutine(CloseSettingsRoutine());
        }

        IEnumerator CloseSettingsRoutine()
        {
            yield return PanelIn(false);
            settingsPanel.gameObject.SetActive(false);
            yield return SlideButtons(true);
            screen = MenuState.Main;
            Select(settingsButton);
        }

        /// <summary>The settings panel pops in (fades and grows with a bounce) or shrinks away.</summary>
        IEnumerator PanelIn(bool show)
        {
            var r = (RectTransform)settingsPanel.transform;
            if (show) settingsPanel.interactable = settingsPanel.blocksRaycasts = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                float k = show ? EaseOutBack(t) : 1f - EaseOut(t);
                r.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k);
                settingsPanel.alpha = Mathf.Clamp01(show ? t * 1.6f : 1f - t * 1.6f);
                yield return null;
            }
            r.localScale = Vector3.one;
            settingsPanel.alpha = show ? 1f : 0f;
            settingsPanel.interactable = settingsPanel.blocksRaycasts = show;
        }

        void Choose(Controls c)
        {
            ControlScheme.Current = c;
            ShowChosen();
        }

        /// <summary>The chosen controls' card is lit up.</summary>
        void ShowChosen()
        {
            bool classic = ControlScheme.Current == Controls.Classic;
            if (classicCard != null) classicCard.color = classic ? chosenCardColor : cardColor;
            if (arrowsCard != null) arrowsCard.color = classic ? cardColor : chosenCardColor;
        }

        public void Quit()
        {
            if (screen != MenuState.Main) return;
            screen = MenuState.Leaving;
            StartCoroutine(QuitRoutine());
        }

        IEnumerator QuitRoutine()
        {
            fade.blocksRaycasts = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeSeconds) { fade.alpha = EaseOut(t); yield return null; }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

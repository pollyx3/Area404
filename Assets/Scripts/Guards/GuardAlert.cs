using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// The room's alarm. Put one in a room to give it an alert mode: when a guard finds an
    /// unconscious body, or notices something the alien broke (<see cref="Evidence"/>),
    /// every guard in the room keeps its patrol but walks faster, and halfway
    /// along every leg of its patrol it stops, turns 90 degrees to look to the side for a moment,
    /// then turns back and walks on. Always at the same spots, so the player can learn the pattern.
    /// Only leaving the room ends the alert.
    /// A room without this object has no alert mode.
    /// </summary>
    public class GuardAlert : MonoBehaviour
    {
        static readonly List<GuardAlert> all = new List<GuardAlert>();

        /// <summary>The alarm of the room the player is in (the active scene), or of the only room loaded.</summary>
        public static GuardAlert Current
        {
            get
            {
                var a = For(SceneManager.GetActiveScene());
                return a != null ? a : (all.Count > 0 ? all[all.Count - 1] : null);
            }
        }

        /// <summary>This room's alarm (several rooms can be loaded at once in the facility), or null.</summary>
        public static GuardAlert For(Scene scene)
        {
            for (int i = all.Count - 1; i >= 0; i--) if (all[i] != null && all[i].gameObject.scene == scene) return all[i];
            return null;
        }

        [Header("Alert mode")]
        [Tooltip("Guards' walking speed is multiplied by this during the alert (1.5 = 50% faster).")]
        [SerializeField, Min(1f)] float speedMultiplier = 1.5f;
        [Tooltip("Guards' view range is multiplied by this during the alert (1 = unchanged).")]
        [SerializeField, Min(1f)] float viewRangeMultiplier = 1f;
        [Tooltip("Halfway along each leg the guard turns this many degrees to look to the side (positive = to its right).")]
        [SerializeField, Range(-180f, 180f)] float sideLookAngle = 90f;
        [Tooltip("Turn right on one leg and left on the next.")]
        [SerializeField] bool alternateSides = true;
        [Tooltip("How long the guard stops to look to the side (including the turn) before turning back.")]
        [SerializeField, Min(0.1f)] float sideLookSeconds = 2f;

        [Header("Look")]
        [Tooltip("Optional: this light turns on (red alarm light) when the alert starts.")]
        [SerializeField] Light alarmLight;
        [SerializeField] string alertToast = "ALARM! The guards are on alert";

        [Header("While the alarm is on")]
        [Tooltip("Every guard's vision cone turns this color.")]
        [SerializeField] Color alertConeColor = new Color(1f, 0.12f, 0.08f, 0.38f);
        [Tooltip("Flashing text in the top-right corner. Empty = no banner.")]
        [SerializeField] string bannerText = "! ALARM !";
        [SerializeField] Color bannerColor = new Color(1f, 0.22f, 0.15f);
        [SerializeField, Min(10)] int bannerSize = 52;
        [Tooltip("How fast the banner and the alarm light pulse (pulses per second).")]
        [SerializeField, Min(0f)] float pulsesPerSecond = 1.5f;

        public bool IsActive { get; private set; }
        public float SpeedMultiplier => IsActive ? speedMultiplier : 1f;
        public float ViewRangeMultiplier => IsActive ? viewRangeMultiplier : 1f;
        public float SideLookAngle => sideLookAngle;
        public bool AlternateSides => alternateSides;
        public float SideLookSeconds => sideLookSeconds;
        public Color AlertConeColor => alertConeColor;
        /// <summary>True while the "ALARM" banner is on screen.</summary>
        public bool BannerShowing => banner != null && banner.gameObject.activeInHierarchy;

        Text banner;
        float lightIntensity;

        /// <summary>Raised once, when the alert starts.</summary>
        public event Action Raised;

        void Awake()
        {
            all.Add(this);
            if (alarmLight != null) { lightIntensity = alarmLight.intensity; alarmLight.enabled = false; }
        }

        void OnDestroy() => all.Remove(this);

        void OnEnable()
        {
            UnconsciousBody.Discovered += OnBodyDiscovered;
            Evidence.Discovered += OnEvidenceDiscovered;
        }

        void OnDisable()
        {
            UnconsciousBody.Discovered -= OnBodyDiscovered;
            Evidence.Discovered -= OnEvidenceDiscovered;
        }

        void OnBodyDiscovered(UnconsciousBody body, Guard by) { if (InThisRoom(by)) Raise(); }
        // Same alarm when a guard notices what the alien broke (shattered tank, smashed crate with the hammer gone...).
        void OnEvidenceDiscovered(Evidence evidence, Guard by) { if (InThisRoom(by)) Raise(); }

        // Only this room's guards set off this room's alarm, and only while the player is in it.
        bool InThisRoom(Guard by) =>
            (by == null || by.gameObject.scene == gameObject.scene) && FacilityDirector.IsCurrentRoom(gameObject.scene);

        /// <summary>Start the alert (does nothing if it is already on).</summary>
        public void Raise()
        {
            if (IsActive) return;
            IsActive = true;
            Debug.Log("[Area404] Alert mode");
            if (alarmLight != null) alarmLight.enabled = true;
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast(alertToast);
            if (!string.IsNullOrEmpty(bannerText)) banner = BuildBanner();
            Raised?.Invoke();
        }

        /// <summary>The player left the room: the alarm stops.</summary>
        public void End()
        {
            if (!IsActive) return;
            IsActive = false;
            if (alarmLight != null) { alarmLight.intensity = lightIntensity; alarmLight.enabled = false; }
            if (banner != null) Destroy(banner.canvas.gameObject);
            banner = null;
        }

        // Pulse the banner and the alarm light for as long as the alarm is on (only leaving the room ends it).
        void Update()
        {
            if (!IsActive) return;
            float pulse = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * pulsesPerSecond * 2f * Mathf.PI);
            if (banner != null)
            {
                var c = bannerColor;
                c.a = Mathf.Lerp(0.35f, 1f, pulse);
                banner.color = c;
            }
            if (alarmLight != null) alarmLight.intensity = lightIntensity * Mathf.Lerp(0.3f, 1f, pulse);
        }

        Text BuildBanner()
        {
            var root = new GameObject("AlarmBanner", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // under the end screen
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var label = new GameObject("Text", typeof(Text));
            label.transform.SetParent(root.transform, false);
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = bannerSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.UpperRight;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = bannerColor;
            text.text = bannerText;
            var rt = label.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-40f, -30f);
            rt.sizeDelta = new Vector2(600f, 100f);
            return text;
        }
    }
}

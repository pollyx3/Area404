using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// A "time to wake up" circle over the head of every unconscious guard: full when it's knocked out,
    /// emptying (clockwise) as its time to wake up runs out. A door hitting the body fills it up again
    /// (see <see cref="UnconsciousBody.Pin"/>). Drawn on the HUD canvas, following the bodies, so walls
    /// and doors never hide it.
    /// </summary>
    public class WakeUpIndicators : MonoBehaviour
    {
        [Tooltip("How high over the head the circle hangs (meters).")]
        [SerializeField, Min(0f)] float heightAboveHead = 0.6f;
        [Tooltip("Diameter on screen (pixels on the HUD canvas).")]
        [SerializeField, Min(8f)] float size = 56f;
        [SerializeField] Color backColor = new Color(0.1f, 0.09f, 0.16f, 0.85f);
        [SerializeField] Color fillColor = new Color(0.93f, 0.94f, 1f);
        [Tooltip("The fill's color when little time is left.")]
        [SerializeField] Color lowColor = new Color(1f, 0.45f, 0.35f);

        class Circle
        {
            public RectTransform root;
            public Image fill;
            public float lastFraction;
            public float flashUntil;
        }

        readonly List<Circle> circles = new List<Circle>();
        readonly List<UnconsciousBody> shown = new List<UnconsciousBody>();
        RectTransform rect;
        static Sprite disc;

        /// <summary>The bodies with a circle showing right now, and how full each is (for tests).</summary>
        public static WakeUpIndicators Instance { get; private set; }
        public IReadOnlyList<UnconsciousBody> Shown => shown;
        public float FillOf(UnconsciousBody body)
        {
            int i = shown.IndexOf(body);
            return i < 0 ? -1f : circles[i].fill.fillAmount;
        }

        void Awake()
        {
            Instance = this;
            rect = (RectTransform)transform;
            if (disc == null) disc = MakeDisc(64);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void LateUpdate()
        {
            var cam = Camera.main;
            var canvas = GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            shown.Clear();
            if (cam != null)
                foreach (var b in UnconsciousBody.All)
                    if (b != null && b.isActiveAndEnabled && b.WillWakeUp) shown.Add(b);
            while (circles.Count < shown.Count) circles.Add(MakeCircle());

            for (int i = 0; i < circles.Count; i++)
            {
                var c = circles[i];
                bool on = i < shown.Count;
                Vector3 screen = Vector3.zero;
                if (on)
                {
                    screen = cam.WorldToScreenPoint(shown[i].Head + Vector3.up * heightAboveHead);
                    on = screen.z > 0f;
                }
                if (c.root.gameObject.activeSelf != on) c.root.gameObject.SetActive(on);
                if (!on) { c.lastFraction = -1f; continue; }

                float f = shown[i].WakeFraction;
                // Filled up again (a door hit the body): a little pop.
                if (c.lastFraction >= 0f && f > c.lastFraction + 0.02f) c.flashUntil = Time.unscaledTime + 0.2f;
                c.lastFraction = f;
                c.fill.fillAmount = f;
                c.fill.color = Color.Lerp(lowColor, fillColor, Mathf.InverseLerp(0.1f, 0.35f, f));

                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, uiCamera, out Vector2 local);
                c.root.anchoredPosition = local + new Vector2(0f, size * 0.6f); // its bottom just over the head
                float pop = Mathf.Clamp01((c.flashUntil - Time.unscaledTime) / 0.2f);
                c.root.localScale = Vector3.one * (1f + 0.25f * pop);
            }
        }

        Circle MakeCircle()
        {
            var c = new Circle();
            c.root = NewRect("WakeUpCircle", rect);
            c.root.anchorMin = c.root.anchorMax = new Vector2(0.5f, 0.5f);
            c.root.pivot = new Vector2(0.5f, 0.5f);
            c.root.sizeDelta = new Vector2(size, size);
            Disc(c.root, backColor, 0f);
            c.fill = Disc(c.root, fillColor, 6f);
            c.fill.type = Image.Type.Filled;
            c.fill.fillMethod = Image.FillMethod.Radial360;
            c.fill.fillOrigin = (int)Image.Origin360.Top;
            c.fill.fillClockwise = false; // the empty part grows clockwise from the top, like a clock running down
            c.root.gameObject.SetActive(false);
            c.lastFraction = -1f;
            return c;
        }

        static Image Disc(RectTransform parent, Color color, float inset)
        {
            var r = NewRect("Disc", parent);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = disc;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            return r;
        }

        /// <summary>A white anti-aliased disc, made in code so no texture asset is needed.</summary>
        static Sprite MakeDisc(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}

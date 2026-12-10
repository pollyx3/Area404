using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// Key badges in the world: a yellow tag saying what happens, with the key to press under it
    /// (E next to something to swallow, F next to the slot or a lock, Q over the alien to spit...).
    /// Each frame <see cref="SwallowHUD"/> lists what to show with <see cref="Show"/>; badges that weren't
    /// listed this frame disappear. The badges are drawn on the HUD canvas, following their objects.
    /// </summary>
    public class KeyPrompts : MonoBehaviour
    {
        public struct Entry
        {
            public Vector3 world;   // where it hangs (top of the object)
            public string key;      // "E", "F", "Q"... or null for a tag without a key
            public string label;
        }

        [SerializeField] Font font;
        [SerializeField] Color tagColor = new Color(1f, 0.83f, 0.16f);
        [SerializeField] Color infoTagColor = new Color(0.93f, 0.94f, 1f);
        [SerializeField] Color inkColor = new Color(0.1f, 0.09f, 0.16f);
        [SerializeField, Min(8)] int labelSize = 22;
        [SerializeField, Min(8)] int keySize = 28;

        class Badge
        {
            public RectTransform root, tag, key;
            public Image tagImage;
            public Text label, keyLetter;
            public float shownAt;
        }

        readonly List<Entry> entries = new List<Entry>();
        readonly List<Badge> badges = new List<Badge>();
        RectTransform rect;
        Sprite rounded;

        /// <summary>The badges showing right now, as "E Swallow Lighter" (for tests).</summary>
        public IReadOnlyList<Entry> Visible => entries;

        void Awake()
        {
            rect = (RectTransform)transform;
            rounded = MakeRoundedSprite();
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void SetFont(Font f) { if (f != null) font = f; }

        /// <summary>Start a new frame's list.</summary>
        public void Clear() => entries.Clear();

        /// <summary>Show a badge at a world point this frame. Badges at (almost) the same point stack upward.</summary>
        public void Show(Vector3 world, string key, string label)
        {
            if (string.IsNullOrEmpty(label) && string.IsNullOrEmpty(key)) return;
            entries.Add(new Entry { world = world, key = key, label = label });
        }

        /// <summary>Show a HUD prompt string like "F  Insert the red cartridge" (key, two spaces, text).</summary>
        public void ShowPrompt(Vector3 world, string prompt)
        {
            if (string.IsNullOrEmpty(prompt)) return;
            if (prompt.Length > 3 && prompt[1] == ' ' && prompt[2] == ' ' && char.IsLetter(prompt[0]))
                Show(world, prompt.Substring(0, 1), prompt.Substring(3));
            else Show(world, null, prompt);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            var canvas = GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            while (badges.Count < entries.Count) badges.Add(MakeBadge());
            var stacked = new List<Vector3>();
            for (int i = 0; i < badges.Count; i++)
            {
                var b = badges[i];
                bool on = i < entries.Count && cam != null;
                Vector3 screen = Vector3.zero;
                if (on)
                {
                    screen = cam.WorldToScreenPoint(entries[i].world);
                    on = screen.z > 0f;
                }
                if (!on)
                {
                    if (b.root.gameObject.activeSelf) b.root.gameObject.SetActive(false);
                    continue;
                }
                var e = entries[i];
                if (!b.root.gameObject.activeSelf) { b.root.gameObject.SetActive(true); b.shownAt = Time.unscaledTime; }

                bool hasKey = !string.IsNullOrEmpty(e.key);
                b.key.gameObject.SetActive(hasKey);
                b.keyLetter.text = hasKey ? e.key : "";
                b.label.text = e.label ?? "";
                b.tag.gameObject.SetActive(!string.IsNullOrEmpty(e.label));
                b.tagImage.color = hasKey ? tagColor : infoTagColor;
                float w = b.label.preferredWidth + 28f;
                b.tag.sizeDelta = new Vector2(w, labelSize + 16f);
                b.tag.anchoredPosition = new Vector2(0f, hasKey ? keySize + 28f : 0f);

                // Several badges on one spot (over the alien): stack them.
                int level = 0;
                foreach (var s in stacked) if ((s - e.world).sqrMagnitude < 0.04f) level++;
                stacked.Add(e.world);

                RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, uiCamera, out Vector2 local);
                float bob = Mathf.Sin(Time.unscaledTime * 3f + i) * 3f;
                float height = (hasKey ? keySize + 30f : 0f) + labelSize + 20f;
                b.root.anchoredPosition = local + new Vector2(0f, bob + level * (height + 6f));
                // Pop in.
                float k = Mathf.Clamp01((Time.unscaledTime - b.shownAt) / 0.15f);
                b.root.localScale = Vector3.one * (0.6f + 0.4f * (1f - (1f - k) * (1f - k)));
            }
        }

        Badge MakeBadge()
        {
            var b = new Badge();
            b.root = NewRect("Badge", rect);
            b.root.anchorMin = b.root.anchorMax = new Vector2(0.5f, 0.5f);
            b.root.pivot = new Vector2(0.5f, 0f);
            b.root.sizeDelta = Vector2.zero;

            // The key cap at the bottom (pivot = its bottom), the tag above it.
            float cap = keySize + 22f;
            b.key = NewRect("Key", b.root);
            b.key.pivot = new Vector2(0.5f, 0f);
            b.key.anchoredPosition = Vector2.zero;
            b.key.sizeDelta = new Vector2(cap, cap);
            var keyShadow = Img(b.key, inkColor);
            keyShadow.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            Img(b.key, inkColor);
            var face = Img(b.key, Color.white);
            face.rectTransform.offsetMin = new Vector2(4f, 6f);
            face.rectTransform.offsetMax = new Vector2(-4f, -3f);
            b.keyLetter = Txt(b.key, keySize, inkColor);
            b.keyLetter.rectTransform.offsetMin = new Vector2(0f, 4f);

            b.tag = NewRect("Tag", b.root);
            b.tag.pivot = new Vector2(0.5f, 0f);
            b.tag.anchoredPosition = new Vector2(0f, cap + 6f);
            var tagShadow = Img(b.tag, inkColor);
            tagShadow.rectTransform.offsetMin = new Vector2(-3f, -3f);
            tagShadow.rectTransform.offsetMax = new Vector2(3f, 3f);
            b.tagImage = Img(b.tag, tagColor);
            b.label = Txt(b.tag, labelSize, inkColor);
            b.root.gameObject.SetActive(false);
            return b;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            return r;
        }

        Image Img(RectTransform parent, Color c)
        {
            var r = NewRect("Image", parent);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = rounded;
            img.type = Image.Type.Sliced;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text Txt(RectTransform parent, int size, Color c)
        {
            var r = NewRect("Text", parent);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.color = c;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>A white rounded square (9-sliced), made in code so no texture asset is needed.</summary>
        static Sprite MakeRoundedSprite()
        {
            const int size = 32, radius = 10;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }
    }
}

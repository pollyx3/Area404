using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>
    /// Player-facing text: what's in the belly, what E / Q / F do right now (keyholes too), room hints,
    /// lock-melting progress, and short toasts (body found, glass cracked...).
    /// </summary>
    public class SwallowHUD : MonoBehaviour
    {
        public static SwallowHUD Instance { get; private set; }

        [SerializeField] Swallower swallower;
        [SerializeField] PowerUser powers;
        [SerializeField] Text bellyLabel;
        [SerializeField] Text promptLabel;
        [SerializeField] Text toastLabel;
        [SerializeField] Text hintLabel;
        [SerializeField, Min(0.5f)] float toastSeconds = 2.5f;
        [SerializeField, Min(0.5f)] float lockProgressRange = 3.5f;

        float toastUntil;
        HintZone hint;
        float hintSeenAt = -1f;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable() => UnconsciousBody.Discovered += OnBodyDiscovered;
        void OnDisable() => UnconsciousBody.Discovered -= OnBodyDiscovered;

        void OnBodyDiscovered(UnconsciousBody body, Guard by) => Toast("A guard found a body!");

        public void Toast(string text)
        {
            if (toastLabel == null) return;
            toastLabel.text = text;
            toastLabel.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + toastSeconds;
        }

        public string CurrentHint => hint != null && hintLabel != null && hintLabel.gameObject.activeSelf ? hintLabel.text : null;
        public string CurrentPrompt => promptLabel != null ? promptLabel.text : null;
        /// <summary>The message showing right now (for tests), or null.</summary>
        public string CurrentToast => toastLabel != null && toastLabel.gameObject.activeSelf ? toastLabel.text : null;

        public void ShowHint(HintZone zone)
        {
            hint = zone;
            hintSeenAt = Time.time;
        }

        public void ClearHint(HintZone zone)
        {
            if (hint == zone) hint = null;
        }

        void Update()
        {
            if (swallower == null) return;
            var held = swallower.Held;
            if (bellyLabel != null)
                bellyLabel.text = held != null ? $"Belly: {held.DisplayName}" : "Belly: empty";

            if (promptLabel != null) promptLabel.text = BuildPrompt(held);

            if (hintLabel != null)
            {
                bool show = hint != null && Time.time - hintSeenAt < 0.25f && hint.StillRelevant();
                if (show) hintLabel.text = hint.Hint;
                if (hintLabel.gameObject.activeSelf != show) hintLabel.gameObject.SetActive(show);
            }

            if (toastLabel != null && toastLabel.gameObject.activeSelf && Time.unscaledTime > toastUntil)
                toastLabel.gameObject.SetActive(false);
        }

        string BuildPrompt(Swallowable held)
        {
            string prompt = "";
            void Add(string s) { if (!string.IsNullOrEmpty(s)) prompt += (prompt.Length > 0 ? "      " : "") + s; }

            var target = swallower.Target;
            if (target != null) Add(swallower.TargetBlockedReason ?? $"E  Swallow {target.DisplayName}");
            if (held != null) Add($"Q  Spit out {held.DisplayName}");

            var power = powers != null ? powers.Current : null;
            if (power != null) Add($"F  {power.PromptLabel}");

            var keyhole = Keyhole.NearestInRange(swallower.transform.position);
            if (keyhole != null) Add(keyhole.Prompt(swallower));

            var slot = CartridgeSlot.NearestInRange(swallower.transform.position);
            if (slot != null) Add(slot.Prompt(swallower));

            var lockNear = NearestLock();
            if (lockNear != null) Add($"Lock melted: {lockNear.Progress * 100f:0}%");
            return prompt;
        }

        MeltableLock NearestLock()
        {
            var locks = MeltableLock.All;
            Vector3 p = swallower.transform.position;
            for (int i = 0; i < locks.Count; i++)
            {
                var l = locks[i];
                if (l.IsMelted || l.Progress <= 0f) continue;
                if ((l.transform.position - p).sqrMagnitude <= lockProgressRange * lockProgressRange) return l;
            }
            return null;
        }
    }
}

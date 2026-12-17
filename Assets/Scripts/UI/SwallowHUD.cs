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
        [Tooltip("With the hammer in the belly, F shows on a smashable thing (a fan) this close.")]
        [SerializeField, Min(0.5f)] float hammerPromptRange = 3.5f;

        float toastUntil;
        HintZone hint;
        float hintSeenAt = -1f;

        KeyPrompts keys;

        /// <summary>The key badges next to objects (E, F, Q...).</summary>
        public KeyPrompts Keys => keys;

        void Awake()
        {
            Instance = this;
            // The key badges replace the line of prompts at the bottom; its text is still kept up to date.
            var go = new GameObject("KeyPrompts", typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(transform, false);
            r.SetAsFirstSibling();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            keys = go.AddComponent<KeyPrompts>();
            // Time-to-wake-up circles over unconscious guards, under the key badges.
            var w = new GameObject("WakeUpIndicators", typeof(RectTransform));
            var wr = (RectTransform)w.transform;
            wr.SetParent(transform, false);
            wr.SetAsFirstSibling();
            wr.anchorMin = Vector2.zero;
            wr.anchorMax = Vector2.one;
            wr.offsetMin = wr.offsetMax = Vector2.zero;
            w.AddComponent<WakeUpIndicators>();
            if (promptLabel != null) { keys.SetFont(promptLabel.font); promptLabel.enabled = false; }
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable() => UnconsciousBody.Discovered += OnBodyDiscovered;
        void OnDisable() => UnconsciousBody.Discovered -= OnBodyDiscovered;

        void OnBodyDiscovered(UnconsciousBody body, Guard by) => Toast("A guard found a body!");

        public void Toast(string text)
        {
            if (toastLabel == null) return;
            toastLabel.text = ControlScheme.Apply(text);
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
            ShowKeys(held);

            if (hintLabel != null)
            {
                bool show = hint != null && Time.time - hintSeenAt < 0.25f && hint.StillRelevant();
                if (show) hintLabel.text = ControlScheme.Apply(hint.Hint);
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
            if (target != null) Add(swallower.TargetBlockedReason ?? (swallower.WouldSwap ? $"E  Swap for {target.DisplayName}" : $"E  Swallow {target.DisplayName}"));
            if (held != null) Add($"Q  Spit out {held.DisplayName}");

            var power = powers != null ? powers.Current : null;
            if (power != null) Add($"F  {power.PromptLabel}");

            var keyhole = Keyhole.NearestInRange(swallower.transform.position);
            if (keyhole != null) Add(keyhole.Prompt(swallower));

            var slot = CartridgeSlot.NearestInRange(swallower.transform.position);
            if (slot != null) Add(slot.Prompt(swallower));

            var reader = AccessKeyReader.NearestInRange(swallower.transform.position);
            if (reader != null) Add(reader.Prompt(swallower));

            var lockNear = NearestLock();
            if (lockNear != null) Add($"Lock melted: {lockNear.Progress * 100f:0}%");
            return prompt;
        }

        /// <summary>The key badges for this frame, next to the things they're about.</summary>
        void ShowKeys(Swallowable held)
        {
            if (keys == null) return;
            keys.Clear();
            if (GameplayLock.Locked || (LossHandler.Instance != null && LossHandler.Instance.IsRunning)) return;
            // Only keys you can press here, on the thing they're for: E over what can be swallowed right now,
            // F at what the thing in the belly is used on (a lock to melt, a fan to smash, a door, the slot).
            var target = swallower.Target;
            if (target != null && swallower.TargetBlockedReason == null)
                keys.Show(TopOf(target), "E", swallower.WouldSwap ? $"Swap for {target.DisplayName}" : $"Swallow {target.DisplayName}");

            Vector3 p = swallower.transform.position;
            var keyhole = Keyhole.NearestInRange(p);
            if (keyhole != null) ShowKeyOnly(keyhole.transform.position + Vector3.up * 0.5f, keyhole.Prompt(swallower));
            var slot = CartridgeSlot.NearestInRange(p);
            if (slot != null) ShowKeyOnly(slot.transform.position + Vector3.up * 0.55f, slot.Prompt(swallower));
            var reader = AccessKeyReader.NearestInRange(p);
            if (reader != null) ShowKeyOnly(reader.transform.position + Vector3.up * 0.55f, reader.Prompt(swallower));

            // The tray rack's hook: Up arrow (grow big and heavy) while standing at it.
            foreach (var rack in FindObjectsByType<TrayRack>(FindObjectsSortMode.None))
            {
                if (!rack.IsHanging || rack.HookPlate == null) continue;
                var player = swallower.GetComponent<PlayerController>();
                Vector3 plate = rack.HookPlate.bounds.center;
                plate.y = rack.HookPlate.bounds.max.y;
                Vector3 d = plate - p;
                if (Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).magnitude < 2.2f && player != null && player.Meter != null && player.Meter.Value < rack.HeavyValue)
                    keys.Show(plate + Vector3.up * 0.3f, ControlScheme.GrowBadge, "Grow heavy on the hook");
            }

            var power = powers != null ? powers.Current : null;
            if (power == null) return;
            if (power is CatPower cat)
            {
                var horn = cat.HornTarget();
                if (horn != null) { keys.Show(horn.transform.position + Vector3.up * 1.4f, "F", "Honk the horn"); return; }
                var swat = cat.SwatTarget();
                if (swat != null) { keys.Show(TopOf(swat), "F", $"Swat the {swat.DisplayName}"); return; }
                if (cat.Perch(out Vector3 landing) != null) keys.Show(landing + Vector3.up * 0.4f, "F", "Pounce up");
                return;
            }
            if (power.Type == PowerType.Flamethrower)
            {
                // The lock: F to melt it, and how far it has melted.
                var lockNear = NearestLock(true);
                if (lockNear != null)
                    keys.Show(lockNear.transform.position + Vector3.up * 0.45f, "F", $"Melt the lock  {lockNear.Progress * 100f:0}%");
            }
            else if (power.Type == PowerType.Hammer)
            {
                var hammerable = NearestHammerable(p);
                if (hammerable != null) keys.Show(TopOf(hammerable), "F", "Smash");
            }
        }

        /// <summary>Show a prompt like "F  Insert the red cartridge" only if it has a key to press.</summary>
        void ShowKeyOnly(Vector3 at, string prompt)
        {
            if (!string.IsNullOrEmpty(prompt) && prompt.Length > 3 && prompt[1] == ' ' && prompt[2] == ' ') keys.ShowPrompt(at, prompt);
        }

        readonly Collider[] near = new Collider[32];

        /// <summary>Something the hammer can smash (a fan), close by.</summary>
        Component NearestHammerable(Vector3 p)
        {
            int n = Physics.OverlapSphereNonAlloc(p, hammerPromptRange, near, ~0, QueryTriggerInteraction.Collide);
            Component best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (!(near[i].GetComponentInParent<IHammerable>() is Component c) || !c.gameObject.activeInHierarchy) continue;
                if (c is BreakableFan fan && fan.IsBroken) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        /// <summary>A point just above an object (the top of what's drawn of it).</summary>
        static Vector3 TopOf(Component c)
        {
            bool any = false;
            Bounds b = default;
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r.GetComponentInParent<VisionCone>() != null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return c.transform.position + Vector3.up * 0.6f;
            return new Vector3(b.center.x, b.max.y + 0.25f, b.center.z);
        }

        MeltableLock NearestLock(bool evenUntouched = false)
        {
            var locks = MeltableLock.All;
            Vector3 p = swallower.transform.position;
            for (int i = 0; i < locks.Count; i++)
            {
                var l = locks[i];
                if (l.IsMelted || (l.Progress <= 0f && !evenUntouched)) continue;
                if ((l.transform.position - p).sqrMagnitude <= lockProgressRange * lockProgressRange) return l;
            }
            return null;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Area404
{
    /// <summary>Shows what's in the belly, what E/Q would do right now, and a toast when a body is found.</summary>
    public class SwallowHUD : MonoBehaviour
    {
        [SerializeField] Swallower swallower;
        [SerializeField] Text bellyLabel;
        [SerializeField] Text promptLabel;
        [SerializeField] Text toastLabel;
        [SerializeField, Min(0.5f)] float toastSeconds = 2.5f;

        float toastUntil;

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

        void Update()
        {
            if (swallower == null) return;
            var held = swallower.Held;
            if (bellyLabel != null)
                bellyLabel.text = held != null ? $"Belly: {held.DisplayName}" : "Belly: empty";

            if (promptLabel != null)
            {
                string prompt = "";
                var target = swallower.Target;
                if (target != null)
                    prompt = swallower.TargetBlockedReason ?? $"E  Swallow {target.DisplayName}";
                if (held != null)
                    prompt += (prompt.Length > 0 ? "      " : "") + $"Q  Spit out {held.DisplayName}";
                promptLabel.text = prompt;
            }

            if (toastLabel != null && toastLabel.gameObject.activeSelf && Time.unscaledTime > toastUntil)
                toastLabel.gameObject.SetActive(false);
        }
    }
}

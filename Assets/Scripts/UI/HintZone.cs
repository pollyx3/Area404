using UnityEngine;

namespace Area404
{
    /// <summary>Shows a hint on screen while the player stands in this trigger.</summary>
    [RequireComponent(typeof(Collider))]
    public class HintZone : MonoBehaviour
    {
        [SerializeField, TextArea] string hint;
        [Tooltip("Optional: stop showing the hint once this object is gone/disabled (e.g. the tank glass).")]
        [SerializeField] GameObject onlyWhileActive;
        [Tooltip("Optional: stop showing the hint once this is in the belly.")]
        [SerializeField] Swallowable untilSwallowed;

        public string Hint => hint;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        public bool StillRelevant()
        {
            if (onlyWhileActive != null && !onlyWhileActive.activeInHierarchy) return false;
            if (untilSwallowed != null && !untilSwallowed.gameObject.activeInHierarchy) return false;
            return true;
        }

        void OnTriggerStay(Collider other)
        {
            if (SwallowHUD.Instance == null || PlayerController.FromCollider(other) == null) return;
            if (StillRelevant()) SwallowHUD.Instance.ShowHint(this);
        }

        void OnTriggerExit(Collider other)
        {
            if (SwallowHUD.Instance != null && PlayerController.FromCollider(other) != null)
                SwallowHUD.Instance.ClearHint(this);
        }

        void OnDisable() { if (SwallowHUD.Instance != null) SwallowHUD.Instance.ClearHint(this); }
    }
}

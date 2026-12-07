using System;
using UnityEngine;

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
        public static GuardAlert Current { get; private set; }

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

        public bool IsActive { get; private set; }
        public float SpeedMultiplier => IsActive ? speedMultiplier : 1f;
        public float ViewRangeMultiplier => IsActive ? viewRangeMultiplier : 1f;
        public float SideLookAngle => sideLookAngle;
        public bool AlternateSides => alternateSides;
        public float SideLookSeconds => sideLookSeconds;

        /// <summary>Raised once, when the alert starts.</summary>
        public event Action Raised;

        void Awake()
        {
            Current = this;
            if (alarmLight != null) alarmLight.enabled = false;
        }

        void OnDestroy() { if (Current == this) Current = null; }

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

        void OnBodyDiscovered(UnconsciousBody body, Guard by) => Raise();
        // Same alarm when a guard notices what the alien broke (shattered tank, smashed crate with the hammer gone...).
        void OnEvidenceDiscovered(Evidence evidence, Guard by) => Raise();

        /// <summary>Start the alert (does nothing if it is already on).</summary>
        public void Raise()
        {
            if (IsActive) return;
            IsActive = true;
            Debug.Log("[Area404] Alert mode");
            if (alarmLight != null) alarmLight.enabled = true;
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast(alertToast);
            Raised?.Invoke();
        }
    }
}

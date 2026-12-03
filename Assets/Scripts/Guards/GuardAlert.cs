using System;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The room's alarm. Put one in a room to give it an alert mode: when a guard finds an
    /// unconscious body, every guard in the room keeps its patrol but walks faster, and now and
    /// then turns around to look behind it. Only leaving the room ends the alert.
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
        [Tooltip("Chance (0-1) that a guard turns around, rolled once every 'Look Back Check Seconds'.")]
        [SerializeField, Range(0f, 1f)] float lookBackChance = 0.1f;
        [Tooltip("How often each guard rolls the look-back chance.")]
        [SerializeField, Min(0.1f)] float lookBackCheckSeconds = 1f;
        [Tooltip("How long a guard keeps looking behind it before turning back.")]
        [SerializeField, Min(0.1f)] float lookBackSeconds = 2f;

        [Header("Look")]
        [Tooltip("Optional: this light turns on (red alarm light) when the alert starts.")]
        [SerializeField] Light alarmLight;
        [SerializeField] string alertToast = "ALARM! The guards are on alert";

        public bool IsActive { get; private set; }
        public float SpeedMultiplier => IsActive ? speedMultiplier : 1f;
        public float ViewRangeMultiplier => IsActive ? viewRangeMultiplier : 1f;
        public float LookBackChance => lookBackChance;
        public float LookBackCheckSeconds => lookBackCheckSeconds;
        public float LookBackSeconds => lookBackSeconds;

        /// <summary>Raised once, when the alert starts.</summary>
        public event Action Raised;

        void Awake()
        {
            Current = this;
            if (alarmLight != null) alarmLight.enabled = false;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void OnEnable() => UnconsciousBody.Discovered += OnBodyDiscovered;
        void OnDisable() => UnconsciousBody.Discovered -= OnBodyDiscovered;

        void OnBodyDiscovered(UnconsciousBody body, Guard by) => Raise();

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

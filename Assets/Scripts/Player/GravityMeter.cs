using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Area404
{
    public enum GravityState { Light, Normal, Heavy }

    /// <summary>
    /// The instability meter IS the alien's gravity value (5%..100%).
    /// 50% = normal, lower = lighter, higher = heavier, 100% = black hole.
    /// It never moves on its own: Up Arrow raises it, Down Arrow lowers it.
    /// </summary>
    public class GravityMeter : MonoBehaviour
    {
        public const float MaxValue = 100f;

        [Header("Range")]
        [SerializeField, Range(1f, 49f)] float minValue = 5f;
        [SerializeField, Range(1f, 99f)] float normalValue = 50f;

        [Header("Input")]
        [Tooltip("How many percent one press moves the meter.")]
        [SerializeField, Min(0.5f)] float stepPerPress = 5f;
        [Tooltip("Seconds a key must be held before it starts repeating.")]
        [SerializeField, Min(0.05f)] float holdDelay = 0.35f;
        [Tooltip("Seconds between repeats while a key is held.")]
        [SerializeField, Min(0.02f)] float holdRepeat = 0.08f;

        [Header("Gravity multiplier")]
        [Tooltip("Gravity multiplier at the lowest value (lightest).")]
        [SerializeField, Range(0.1f, 1f)] float lightestMultiplier = 0.45f;
        [Tooltip("Gravity multiplier just before 100% (heaviest).")]
        [SerializeField, Range(1f, 6f)] float heaviestMultiplier = 3f;

        [Header("Events")]
        public UnityEvent<float> onValueChanged = new UnityEvent<float>();
        public UnityEvent onBlackHole = new UnityEvent();

        float value = float.NaN;
        InputAction upAction, downAction;
        int heldDir;
        Swallower swallower;
        float nextRepeatTime;

        public float MinValue => minValue;
        public float NormalValue => normalValue;
        public float Value => float.IsNaN(value) ? normalValue : value;
        public float Normalized => Mathf.InverseLerp(0f, MaxValue, Value);

        public GravityState State
        {
            get
            {
                float v = Value;
                if (v < normalValue - 0.01f) return GravityState.Light;
                if (v > normalValue + 0.01f) return GravityState.Heavy;
                return GravityState.Normal;
            }
        }

        /// <summary>Multiplier applied to the base gravity: 1 at normal.</summary>
        public float GravityMultiplier
        {
            get
            {
                float v = Value;
                if (v <= normalValue)
                    return Mathf.Lerp(lightestMultiplier, 1f, Mathf.InverseLerp(minValue, normalValue, v));
                return Mathf.Lerp(1f, heaviestMultiplier, Mathf.InverseLerp(normalValue, MaxValue, v));
            }
        }

        public void Step(int direction) => SetValue(Value + Math.Sign(direction) * stepPerPress);

        public void SetValue(float newValue)
        {
            newValue = Mathf.Clamp(newValue, minValue, MaxValue);
            if (Mathf.Approximately(newValue, Value) && !float.IsNaN(value)) return;
            value = newValue;
            onValueChanged.Invoke(value);
            if (value >= MaxValue) onBlackHole.Invoke();
        }

        public void ResetToNormal() => SetValue(normalValue);

        void Awake()
        {
            value = normalValue;

            upAction = new InputAction("GravityUp", InputActionType.Button);
            upAction.AddBinding("<Keyboard>/upArrow");
            upAction.AddBinding("<Gamepad>/rightShoulder");

            downAction = new InputAction("GravityDown", InputActionType.Button);
            downAction.AddBinding("<Keyboard>/downArrow");
            downAction.AddBinding("<Gamepad>/leftShoulder");
        }

        void OnEnable() { upAction?.Enable(); downAction?.Enable(); }
        void OnDisable() { upAction?.Disable(); downAction?.Disable(); }
        void OnDestroy() { upAction?.Dispose(); downAction?.Dispose(); }

        void Update()
        {
            // No gravity changes while swallowing or spitting.
            if (swallower == null) swallower = GetComponentInParent<Swallower>();
            if (GameplayLock.Locked || (swallower != null && swallower.IsLocked)) { heldDir = 0; return; }
            if (upAction.WasPressedThisFrame()) Press(+1);
            else if (downAction.WasPressedThisFrame()) Press(-1);

            bool stillHeld = (heldDir > 0 && upAction.IsPressed()) || (heldDir < 0 && downAction.IsPressed());
            if (!stillHeld) { heldDir = 0; return; }

            if (Time.unscaledTime >= nextRepeatTime)
            {
                Step(heldDir);
                nextRepeatTime = Time.unscaledTime + holdRepeat;
            }
        }

        void Press(int dir)
        {
            Step(dir);
            heldDir = dir;
            nextRepeatTime = Time.unscaledTime + holdDelay;
        }
    }
}

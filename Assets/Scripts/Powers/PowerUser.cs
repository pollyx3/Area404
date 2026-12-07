using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>
    /// F turns the current power on and off. The current power is the one given by the
    /// object in the belly; spitting it out turns the power off.
    /// </summary>
    [RequireComponent(typeof(Swallower))]
    public class PowerUser : MonoBehaviour
    {
        Swallower swallower;
        Power[] powers;
        InputAction toggleAction;

        public Power Current { get; private set; }
        public event Action<Power> Changed;

        void Awake()
        {
            swallower = GetComponent<Swallower>();
            powers = GetComponents<Power>();
            toggleAction = new InputAction("TogglePower", InputActionType.Button);
            toggleAction.AddBinding("<Keyboard>/f");
            toggleAction.AddBinding("<Gamepad>/rightTrigger");
        }

        void OnEnable()
        {
            toggleAction.Enable();
            swallower.HeldChanged += OnHeldChanged;
            OnHeldChanged(swallower.Held);
        }

        void OnDisable()
        {
            toggleAction.Disable();
            swallower.HeldChanged -= OnHeldChanged;
        }

        void OnDestroy() => toggleAction.Dispose();

        void Update()
        {
            if (Time.timeScale > 0f && !GameplayLock.Locked && !swallower.IsLocked && toggleAction.WasPressedThisFrame()) Toggle();
        }

        /// <summary>
        /// Same as pressing F: F is the key for every power. Instant powers (hammer) act;
        /// the others switch on/off. Returns the new on state, or whether the instant action happened.
        /// </summary>
        public bool Toggle()
        {
            if (Current == null) return false;
            if (Current.IsInstant)
            {
                bool used = Current.Use();
                Changed?.Invoke(Current);
                return used;
            }
            Current.SetOn(!Current.IsOn);
            Changed?.Invoke(Current);
            return Current.IsOn;
        }

        void OnHeldChanged(Swallowable held)
        {
            foreach (var p in powers) p.SetOn(false);
            Current = null;
            var type = held != null ? held.Power : PowerType.None;
            if (type != PowerType.None)
                foreach (var p in powers) if (p.Type == type) { Current = p; break; }
            Changed?.Invoke(Current);
        }
    }
}

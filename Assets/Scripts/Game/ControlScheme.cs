using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>Which keys move the alien and change its size (chosen in Settings on the title screen).</summary>
    public enum Controls
    {
        /// <summary>WASD to move, Up / Down arrows to grow / shrink.</summary>
        Classic = 0,
        /// <summary>Arrow keys to move, A to grow, Z to shrink.</summary>
        Arrows = 1,
    }

    /// <summary>
    /// The player's choice of keys, saved between sessions. The player's movement and the size meter bind their
    /// keys from here (and rebind when it changes); on-screen texts that name keys go through <see cref="Apply"/>.
    /// Space (jump), E (swallow), Q (spit) and F (power) are the same in both.
    /// </summary>
    public static class ControlScheme
    {
        const string PrefsKey = "Area404.Controls";
        static Controls? current;

        /// <summary>Raised when the choice changes.</summary>
        public static event Action Changed;

        public static Controls Current
        {
            get
            {
                if (current == null) current = (Controls)Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, 0), 0, 1);
                return current.Value;
            }
            set
            {
                bool changed = Current != value;
                current = value;
                PlayerPrefs.SetInt(PrefsKey, (int)value);
                PlayerPrefs.Save();
                if (changed) Changed?.Invoke();
            }
        }

        /// <summary>Use these controls for now without saving them (tests: whatever the player picked stays saved).</summary>
        public static void UseForNow(Controls value)
        {
            bool changed = Current != value;
            current = value;
            if (changed) Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { current = null; Changed = null; }

        /// <summary>The move action: the scheme's keys, plus the gamepad's left stick.</summary>
        public static InputAction MakeMoveAction()
        {
            var a = new InputAction("Move", InputActionType.Value);
            if (Current == Controls.Arrows)
                a.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                    .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            else
                a.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            a.AddBinding("<Gamepad>/leftStick");
            return a;
        }

        /// <summary>Grow (heavier) and shrink (lighter): the scheme's keys, plus the gamepad's shoulders.</summary>
        public static InputAction MakeGrowAction()
        {
            var a = new InputAction("GravityUp", InputActionType.Button);
            a.AddBinding(Current == Controls.Arrows ? "<Keyboard>/a" : "<Keyboard>/upArrow");
            a.AddBinding("<Gamepad>/rightShoulder");
            return a;
        }

        public static InputAction MakeShrinkAction()
        {
            var a = new InputAction("GravityDown", InputActionType.Button);
            a.AddBinding(Current == Controls.Arrows ? "<Keyboard>/z" : "<Keyboard>/downArrow");
            a.AddBinding("<Gamepad>/leftShoulder");
            return a;
        }

        /// <summary>The key badge for growing / shrinking.</summary>
        public static string GrowBadge => Current == Controls.Arrows ? "A" : "↑";
        public static string ShrinkBadge => Current == Controls.Arrows ? "Z" : "↓";

        /// <summary>A text that names keys (hints, the controls line), with the player's keys in it.</summary>
        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text) || Current == Controls.Classic) return text;
            return text
                .Replace("Up / Down arrows", "A / Z")
                .Replace("Up arrow", "A").Replace("Down arrow", "Z")
                .Replace("Up Arrow", "A").Replace("Down Arrow", "Z")
                .Replace("WASD", "Arrow keys")
                .Replace("↑", "A").Replace("↓", "Z");
        }
    }
}

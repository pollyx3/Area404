using UnityEngine;

namespace Area404
{
    public enum PowerType { None, Flamethrower, Magnet, Knife }

    /// <summary>Anything that reacts to fire (meltable locks, burnable obstacles).</summary>
    public interface IHeatable
    {
        void AddHeat(float seconds);
    }

    /// <summary>
    /// A power the alien gets from a swallowed object. Lives on the player;
    /// <see cref="PowerUser"/> turns it on/off (F) while the matching object is in the belly.
    /// </summary>
    public abstract class Power : MonoBehaviour
    {
        [Tooltip("The power switches itself off after this many seconds (0 = stays on until F is pressed again).")]
        [SerializeField, Min(0f)] float autoOffSeconds = 3f;

        float onSince;

        public abstract PowerType Type { get; }
        public bool IsOn { get; private set; }
        public float AutoOffSeconds => autoOffSeconds;

        /// <summary>Seconds left before it switches off by itself (0 when off or no limit).</summary>
        public float SecondsLeft => IsOn && autoOffSeconds > 0f ? Mathf.Max(0f, autoOffSeconds - (Time.time - onSince)) : 0f;

        public void SetOn(bool on)
        {
            if (on) onSince = Time.time;
            if (IsOn == on) return;
            IsOn = on;
            OnSwitched(on);
        }

        protected virtual void LateUpdate()
        {
            if (IsOn && autoOffSeconds > 0f && Time.time - onSince >= autoOffSeconds) SetOn(false);
        }

        protected abstract void OnSwitched(bool on);
    }
}

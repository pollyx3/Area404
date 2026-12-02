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
        public abstract PowerType Type { get; }
        public bool IsOn { get; private set; }

        public void SetOn(bool on)
        {
            if (IsOn == on) return;
            IsOn = on;
            OnSwitched(on);
        }

        protected abstract void OnSwitched(bool on);
    }
}

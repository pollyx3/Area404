using System;
using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Something a guard should not see: the shattered tank, a broken crate whose hammer is gone...
    /// When a guard sees it (like an unconscious guard) it raises <see cref="Discovered"/>,
    /// which the room's <see cref="GuardAlert"/> turns into alert mode.
    /// Added at runtime by the thing that can be broken, with the condition that makes it suspicious.
    /// </summary>
    public class Evidence : MonoBehaviour
    {
        static readonly List<Evidence> all = new List<Evidence>();
        public static IReadOnlyList<Evidence> All => all;

        /// <summary>Raised once per evidence when a guard sees it.</summary>
        public static event Action<Evidence, Guard> Discovered;

        Func<bool> condition;
        Vector3 offset;

        public string Description { get; private set; }
        public bool IsDiscovered { get; private set; }
        /// <summary>True while it is suspicious (e.g. the tank is broken).</summary>
        public bool IsActive => condition != null && condition();
        /// <summary>The point a guard has to see.</summary>
        public Vector3 Point => transform.position + offset;

        public static Evidence Attach(GameObject on, string description, Func<bool> isActive, Vector3 offset)
        {
            var e = on.AddComponent<Evidence>();
            e.Description = description;
            e.condition = isActive;
            e.offset = offset;
            return e;
        }

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        public void MarkDiscovered(Guard by)
        {
            if (IsDiscovered) return;
            IsDiscovered = true;
            Debug.Log($"[Area404] {by.name} noticed {Description}");
            Discovered?.Invoke(this, by);
        }
    }
}

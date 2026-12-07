using System;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Loud things (glass shattering, a crate smashing, a fan breaking) make noise.
    /// Patrolling guards that hear it leave their patrol and walk over to see what happened.
    /// </summary>
    public static class Noise
    {
        /// <summary>Raised with the position of the noise.</summary>
        public static event Action<Vector3> Made;

        static float lastToast = -10f;

        public static void Make(Vector3 position, string what)
        {
            Debug.Log($"[Area404] Noise: {what}");
            Made?.Invoke(position);
        }

        /// <summary>Called by a guard that heard it (one toast per noise).</summary>
        internal static void Heard()
        {
            if (Time.unscaledTime - lastToast < 1f) return;
            lastToast = Time.unscaledTime;
            if (SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("The guards heard that! Hide!");
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A guard that was spat out: lies on the floor unconscious. Other guards that see it
    /// raise <see cref="Discovered"/> (stage 5 turns that into the alert). Can be swallowed again to hide it.
    /// </summary>
    public class UnconsciousBody : MonoBehaviour
    {
        static readonly List<UnconsciousBody> all = new List<UnconsciousBody>();
        public static IReadOnlyList<UnconsciousBody> All => all;

        /// <summary>Raised once per body when a guard sees it.</summary>
        public static event Action<UnconsciousBody, Guard> Discovered;

        public bool IsDiscovered { get; private set; }

        /// <summary>Middle of the lying body (the pivot is at its feet).</summary>
        public Vector3 Center
        {
            get
            {
                var c = GetComponent<Collider>();
                return c != null && c.enabled ? c.bounds.center : transform.position;
            }
        }
        public GuardType Type { get; private set; }

        void Awake()
        {
            var g = GetComponent<Guard>();
            if (g != null) { Type = g.Type; g.enabled = false; }
        }

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        public void LieDown(Vector3 floorPoint, Vector3 forward)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            // Pivot is at the feet: tip the guard forward onto the floor, lift by its radius,
            // and shift back half its height so the body is centered on the drop point.
            forward.Normalize();
            transform.SetPositionAndRotation(floorPoint + Vector3.up * 0.4f - forward * 0.9f,
                Quaternion.LookRotation(forward) * Quaternion.Euler(90f, 0f, 0f));
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                // A body never moves: no interpolation, so it can't be pulled back to where it was stored.
                rb.interpolation = RigidbodyInterpolation.None;
                rb.isKinematic = true;
                rb.position = transform.position;
                rb.rotation = transform.rotation;
            }
            Physics.SyncTransforms();
            gameObject.layer = LayerMask.NameToLayer("Swallowable");
            var cone = GetComponentInChildren<VisionCone>(true);
            if (cone != null) cone.gameObject.SetActive(false);
        }

        /// <summary>Called by a guard that sees this body.</summary>
        public void MarkDiscovered(Guard by)
        {
            if (IsDiscovered) return;
            IsDiscovered = true;
            Debug.Log($"[Area404] {by.name} found an unconscious guard");
            Discovered?.Invoke(this, by);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A guard that was spat out: lies on the floor unconscious. Other guards that see it
    /// raise <see cref="Discovered"/> (the room's <see cref="GuardAlert"/> turns that into the alert).
    /// Can be swallowed again to hide it. After a while (Swallowable → Unconscious Seconds) it wakes up:
    /// it stands up where it lies, raises the alert, and goes on with its patrol from there.
    /// Every time a closing door hits the body (see <see cref="Door"/>) its time to wake up starts over,
    /// so a body a door keeps hitting stays knocked out. A circle over its head shows the time left
    /// (<see cref="WakeUpIndicators"/>).
    /// </summary>
    public class UnconsciousBody : MonoBehaviour
    {
        static readonly List<UnconsciousBody> all = new List<UnconsciousBody>();
        public static IReadOnlyList<UnconsciousBody> All => all;

        /// <summary>Raised once per body when a guard sees it.</summary>
        public static event Action<UnconsciousBody, Guard> Discovered;
        /// <summary>Raised when a body wakes up and becomes a guard again.</summary>
        public static event Action<Guard> WokeUp;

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
        /// <summary>
        /// The points a guard can spot: the middle and both ends (head and feet) of the lying body.
        /// Seeing any of them is enough, so a body only partly inside a guard's cone is still noticed.
        /// </summary>
        public Vector3[] SightPoints
        {
            get
            {
                Vector3 c = Center;
                float half = 0f;
                var cap = GetComponent<CapsuleCollider>();
                if (cap != null && cap.enabled)
                    half = Mathf.Max(0f, cap.height * 0.5f * transform.lossyScale.y - EndInset);
                Vector3 axis = transform.up; // lying down, the guard's up points along the body
                sightPoints[0] = c;
                sightPoints[1] = c + axis * half;
                sightPoints[2] = c - axis * half;
                return sightPoints;
            }
        }
        // How far in from the very tip of the head/feet a guard has to see.
        const float EndInset = 0.15f;
        readonly Vector3[] sightPoints = new Vector3[3];

        public GuardType Type { get; private set; }
        /// <summary>Seconds left until it wakes up (counts only while it lies on the floor).</summary>
        public float SecondsLeft { get; private set; } = float.PositiveInfinity;
        /// <summary>How long it stays out in all (when spat out, and again after each door hit).</summary>
        public float WakeSeconds { get; private set; } = float.PositiveInfinity;
        /// <summary>How much of the time to wake up is left: 1 = all of it, 0 = waking up now.</summary>
        public float WakeFraction => float.IsPositiveInfinity(WakeSeconds) || WakeSeconds <= 0f ? 1f : Mathf.Clamp01(SecondsLeft / WakeSeconds);
        /// <summary>True if it will wake up by itself (a timer is running).</summary>
        public bool WillWakeUp => !float.IsPositiveInfinity(SecondsLeft);
        /// <summary>The head end of the lying body.</summary>
        public Vector3 Head => SightPoints[1];

        int guardLayer;
        float floorY;
        Vector3 lyingForward = Vector3.forward;

        void Awake()
        {
            guardLayer = gameObject.layer;
            var g = GetComponent<Guard>();
            if (g != null) { Type = g.Type; g.enabled = false; }
        }

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        public void LieDown(Vector3 floorPoint, Vector3 forward, float wakeAfterSeconds = float.PositiveInfinity)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            // Pivot is at the feet: tip the guard forward onto the floor, lift by its radius,
            // and shift back half its height so the body is centered on the drop point.
            forward.Normalize();
            lyingForward = forward;
            floorY = floorPoint.y;
            SecondsLeft = wakeAfterSeconds;
            WakeSeconds = wakeAfterSeconds;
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

        float pinnedUntil = -1f;
        /// <summary>True while a door keeps hitting the body (it was hit within the last few seconds).</summary>
        public bool IsPinned => Time.time < pinnedUntil;

        /// <summary>A door hit the body: its time to wake up starts over (the circle fills up again).</summary>
        public void Pin(float seconds)
        {
            pinnedUntil = Mathf.Max(pinnedUntil, Time.time + seconds);
            if (WillWakeUp) SecondsLeft = WakeSeconds;
        }

        void Update()
        {
            if (!WillWakeUp) return;
            SecondsLeft -= Time.deltaTime;
            if (SecondsLeft <= 0f) WakeUp();
        }

        /// <summary>Stand up where the body lies (facing where its head pointed) and go back to patrolling.</summary>
        public void WakeUp()
        {
            var guard = GetComponent<Guard>();
            if (guard == null) return;
            // The body is centered on the drop point; stand up there.
            Vector3 center = transform.position + Vector3.up * -0.4f + lyingForward * 0.9f;
            Vector3 feet = new Vector3(center.x, floorY, center.z);

            gameObject.layer = guardLayer;
            var cone = GetComponentInChildren<VisionCone>(true);
            if (cone != null) cone.gameObject.SetActive(true);
            Destroy(this);
            enabled = false; // leave the list now (Destroy waits for the end of the frame)
            guard.enabled = true;
            guard.ResumeAt(feet, Quaternion.LookRotation(lyingForward));
            Debug.Log($"[Area404] {name} woke up");

            WokeUp?.Invoke(guard);
            // Only in the room the player is in (in the facility the room left behind stays loaded).
            if (!FacilityDirector.IsCurrentRoom(gameObject.scene)) return;
            var alert = GuardAlert.For(gameObject.scene);
            bool wasActive = alert != null && alert.IsActive;
            if (alert != null) alert.Raise();
            if ((alert == null || wasActive) && SwallowHUD.Instance != null) SwallowHUD.Instance.Toast("A guard woke up!");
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

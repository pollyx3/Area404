using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Area404
{
    /// <summary>
    /// Something sitting on a ledge that the cat power's swat (F) knocks off: it gets a push away from the
    /// alien and falls. <see cref="PutBack"/> returns it to where it sat (e.g. the cook hangs the ladle back up).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Swattable : MonoBehaviour, IRoomShiftable
    {
        static readonly List<Swattable> all = new List<Swattable>();
        public static IReadOnlyList<Swattable> All => all;

        [Tooltip("Name shown on the key badge (\"Swat the ...\").")]
        [SerializeField] string displayName = "ladle";
        [SerializeField, Min(0f)] float pushSpeed = 2.2f;
        [SerializeField, Min(0f)] float upSpeed = 1f;
        public UnityEvent onSwatted = new UnityEvent();

        Rigidbody body;
        Vector3 homePos;
        Quaternion homeRot;

        public string DisplayName => displayName;
        public bool IsSwatted { get; private set; }
        public bool CanBeSwatted => !IsSwatted && isActiveAndEnabled;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            homePos = transform.position;
            homeRot = transform.rotation;
        }

        public void OnRoomShifted(Vector3 delta) => homePos += delta;

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        /// <summary>Knock it off its ledge, away from `from`.</summary>
        public void Swat(Vector3 from)
        {
            if (IsSwatted) return;
            IsSwatted = true;
            Vector3 away = transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward;
            body.isKinematic = false;
            body.linearVelocity = away * pushSpeed + Vector3.up * upSpeed;
            body.angularVelocity = Random.insideUnitSphere * 6f;
            Debug.Log($"[Area404] The cat swatted the {displayName} off its ledge");
            onSwatted.Invoke();
        }

        /// <summary>Back where it sat, ready to be swatted again.</summary>
        public void PutBack()
        {
            body.isKinematic = true;
            body.position = homePos;
            body.rotation = homeRot;
            transform.SetPositionAndRotation(homePos, homeRot);
            IsSwatted = false;
        }
    }
}

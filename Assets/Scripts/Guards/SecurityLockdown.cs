using System;
using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// What happens when the access key goes into the reader (Room_05): every security camera shuts down,
    /// the room's alarm goes off (alert mode) and guards come in through the exit door, one after another.
    /// The guards wait in the scene switched off (inactive); each one is switched on in the doorway and walks
    /// in along its Guard's Entry Route, then starts its patrol.
    /// </summary>
    public class SecurityLockdown : MonoBehaviour
    {
        [Tooltip("The cameras to shut down. Empty = every camera in the room.")]
        [SerializeField] SecurityCamera[] cameras = new SecurityCamera[0];
        [Tooltip("The room's alarm: it goes off (alert mode) when the cameras shut down.")]
        [SerializeField] GuardAlert alarm;
        [Tooltip("Guards that come in, in this order (inactive in the scene until then).")]
        [SerializeField] Guard[] incomingGuards = new Guard[0];
        [Tooltip("Seconds from the key going in to the first guard appearing in the doorway.")]
        [SerializeField, Min(0f)] float firstGuardDelay = 0f;
        [Tooltip("Seconds between one guard and the next.")]
        [SerializeField, Min(0f)] float secondsBetweenGuards = 1.5f;

        public bool HasBegun { get; private set; }
        /// <summary>How many of the incoming guards are in the room so far.</summary>
        public int GuardsIn { get; private set; }
        public event Action Began;

        void Awake()
        {
            foreach (var g in incomingGuards) if (g != null) g.gameObject.SetActive(false);
        }

        public void Begin()
        {
            if (HasBegun) return;
            HasBegun = true;
            var cams = cameras != null && cameras.Length > 0 ? (System.Collections.Generic.IReadOnlyList<SecurityCamera>)cameras : new System.Collections.Generic.List<SecurityCamera>(SecurityCamera.All);
            foreach (var c in cams) if (c != null) c.ShutDown();
            if (alarm != null) alarm.Raise();
            Debug.Log("[Area404] Lockdown: cameras off, guards coming in");
            Began?.Invoke();
            StartCoroutine(SendGuards());
        }

        IEnumerator SendGuards()
        {
            if (firstGuardDelay > 0f) yield return new WaitForSeconds(firstGuardDelay);
            for (int i = 0; i < incomingGuards.Length; i++)
            {
                if (i > 0 && secondsBetweenGuards > 0f) yield return new WaitForSeconds(secondsBetweenGuards);
                var g = incomingGuards[i];
                if (g == null) continue;
                g.gameObject.SetActive(true);
                GuardsIn++;
                Debug.Log($"[Area404] {g.name} comes in");
            }
        }
    }
}

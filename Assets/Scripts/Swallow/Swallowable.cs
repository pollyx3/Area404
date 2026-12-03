using UnityEngine;

namespace Area404
{
    public enum SwallowKind { Object, Guard }

    /// <summary>
    /// Something the alien can swallow: an object, an awake guard (only from behind),
    /// or an unconscious guard body. Powers per object come in stage 5.
    /// </summary>
    public class Swallowable : MonoBehaviour
    {
        [SerializeField] string displayName = "Object";
        [SerializeField] SwallowKind kind = SwallowKind.Object;
        [Tooltip("The power this object gives while it's in the belly.")]
        [SerializeField] PowerType power = PowerType.None;
        [Tooltip("For guards: the player must be at least this many degrees away from where the guard is facing.")]
        [SerializeField, Range(90f, 180f)] float behindAngle = 100f;
        [Tooltip("For guards: how long a spat-out guard stays unconscious before it wakes up (and raises the alarm).")]
        [SerializeField, Min(0.5f)] float unconsciousSeconds = 15f;

        public SwallowKind Kind => kind;
        public string DisplayName => displayName;
        public PowerType Power => power;

        /// <summary>The guard type carried by a swallowed guard or body (for immunity in stage 5).</summary>
        public GuardType GuardType
        {
            get
            {
                var g = GetComponent<Guard>();
                if (g != null) return g.Type;
                var b = GetComponent<UnconsciousBody>();
                return b != null ? b.Type : null;
            }
        }

        /// <summary>Can the player at this position swallow it right now? Returns why not, or null.</summary>
        public string WhyNot(Vector3 playerPosition)
        {
            if (kind != SwallowKind.Guard) return null;
            var guard = GetComponent<Guard>();
            if (guard == null || !guard.enabled) return null; // unconscious body: always
            if (guard.CanSee(playerPosition)) return "The guard can see you";
            Vector3 toPlayer = playerPosition - transform.position;
            toPlayer.y = 0f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (Vector3.Angle(forward, toPlayer) < behindAngle) return "Get behind the guard";
            return null;
        }

        /// <summary>Called when the swallow starts: stop being solid and stop acting.</summary>
        public void OnSwallowed()
        {
            var guard = GetComponent<Guard>();
            if (guard != null) guard.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; }
            var cone = GetComponentInChildren<VisionCone>(true);
            if (cone != null) cone.gameObject.SetActive(false);
        }

        /// <summary>Called when spat out at a floor point, facing a direction.</summary>
        public void OnSpat(Vector3 floorPoint, Vector3 forward)
        {
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = true;
            if (kind == SwallowKind.Guard)
            {
                var body = GetComponent<UnconsciousBody>();
                if (body == null) body = gameObject.AddComponent<UnconsciousBody>();
                body.LieDown(floorPoint, forward, unconsciousSeconds);
                return;
            }
            // Place the PHYSICS body too: while swallowed the object sat inside the belly (at the
            // persistent Core's origin = middle of the room), and an interpolated rigidbody would
            // otherwise be put back there on the next physics step.
            Vector3 pos = floorPoint + Vector3.up * 0.4f;
            Quaternion rot = Quaternion.LookRotation(forward);
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                var interpolation = rb.interpolation;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.isKinematic = false;
                rb.position = pos;
                rb.rotation = rot;
                rb.angularVelocity = Vector3.zero;
                rb.linearVelocity = forward * 1.5f;
                if (interpolation != RigidbodyInterpolation.None) StartCoroutine(RestoreInterpolation(rb, interpolation));
            }
            transform.SetPositionAndRotation(pos, rot);
            Physics.SyncTransforms();
        }

        System.Collections.IEnumerator RestoreInterpolation(Rigidbody rb, RigidbodyInterpolation mode)
        {
            yield return new WaitForFixedUpdate();
            if (rb != null) rb.interpolation = mode;
        }
    }
}

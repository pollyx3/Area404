using System;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// While on, the alien breathes fire from its mouth. Whatever the flame touches that is
    /// <see cref="IHeatable"/> (e.g. a metal lock) heats up. Walls stop the flame.
    /// </summary>
    public class FlamethrowerPower : Power
    {
        [SerializeField] ParticleSystem fire;
        [SerializeField] Light fireLight;
        [Tooltip("Where the flame starts (the mouth).")]
        [SerializeField] Transform mouth;
        [SerializeField, Min(0.5f)] float range = 2.6f;
        [SerializeField, Min(0.05f)] float radius = 0.3f;
        [Tooltip("How far above or below the mouth the flame still reaches a lock (the alien's size moves its mouth).")]
        [SerializeField, Min(0f)] float spread = 0.9f;
        [Tooltip("How far to the side of straight ahead the flame still reaches (degrees).")]
        [SerializeField, Range(5f, 60f)] float coneAngle = 30f;
        [SerializeField] LayerMask hitMask = (1 << 0) | (1 << 6) | (1 << 8) | (1 << 10); // Default, Ground, Guard, Swallowable

        /// <summary>Raised every frame the flame is on (for smoke detectors later).</summary>
        public static event Action<Vector3> Burning;

        public override PowerType Type => PowerType.Flamethrower;
        public override string PromptLabel => $"Fire {(IsOn ? "OFF" : "ON")}";

        /// <summary>What the flame touched last frame (null if nothing heatable).</summary>
        public IHeatable LastHeated { get; private set; }

        protected override void OnSwitched(bool on)
        {
            if (fire != null) { if (on) fire.Play(); else fire.Stop(); }
            if (fireLight != null) fireLight.enabled = on;
            if (!on) LastHeated = null;
        }

        void Update()
        {
            if (!IsOn || Time.timeScale == 0f) return;
            Vector3 dir = transform.forward;
            dir.y = 0f;
            dir.Normalize();
            // Cast from inside the body (not the mouth) so something pressed right up against
            // the alien's face is still hit; the reach is measured from the mouth.
            float mouthHeight = mouth != null ? mouth.position.y - transform.position.y : 0.3f;
            float mouthForward = mouth != null ? Vector3.Dot(mouth.position - transform.position, dir) : 0.4f;
            Vector3 origin = transform.position + Vector3.up * mouthHeight;
            LastHeated = null;
            if (Physics.SphereCast(origin, radius, dir, out RaycastHit hit, range + mouthForward, hitMask, QueryTriggerInteraction.Ignore))
                LastHeated = hit.collider.GetComponentInParent<IHeatable>();
            // The flame is a cone, not a thin beam: a small (or big) alien's mouth is lower (or higher) than
            // the lock, so also heat a heatable thing the flame reaches a little above or below the mouth.
            if (LastHeated == null) LastHeated = HeatableInFlame(origin, dir, range + mouthForward);
            LastHeated?.AddHeat(Time.deltaTime);
            Burning?.Invoke(origin + dir * (mouthForward + range * 0.5f));
            if (fireLight != null) fireLight.intensity = 2f + Mathf.PerlinNoise(Time.time * 12f, 0f) * 1.5f;
        }

        readonly Collider[] near = new Collider[16];

        /// <summary>The closest meltable lock inside the flame (up to `spread` above or below the mouth,
        /// within `coneAngle` of straight ahead) that nothing else blocks.</summary>
        IHeatable HeatableInFlame(Vector3 origin, Vector3 dir, float reach)
        {
            int n = Physics.OverlapCapsuleNonAlloc(origin + dir * (reach * 0.5f) + Vector3.down * spread,
                origin + dir * (reach * 0.5f) + Vector3.up * spread, reach * 0.5f + radius, near, hitMask, QueryTriggerInteraction.Ignore);
            MeltableLock best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                // Only locks: burnable things (the crate) still catch fire only when the flame really hits them.
                var h = near[i].GetComponentInParent<MeltableLock>();
                if (h == null) continue;
                Vector3 p = near[i].ClosestPoint(origin);
                Vector3 to = p - origin;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.magnitude > reach || Mathf.Abs(to.y) > spread + radius) continue;
                if (flat.sqrMagnitude > 0.0001f && Vector3.Angle(dir, flat) > coneAngle) continue;
                // Nothing in between (a ray that hits the thing itself first is fine).
                Vector3 c = near[i].bounds.center;
                if (Physics.Raycast(origin, (c - origin).normalized, out RaycastHit first, (c - origin).magnitude, hitMask, QueryTriggerInteraction.Ignore)
                    && first.collider.GetComponentInParent<MeltableLock>() != h) continue;
                if (flat.magnitude < bestDist) { bestDist = flat.magnitude; best = h; }
            }
            return best;
        }
    }
}

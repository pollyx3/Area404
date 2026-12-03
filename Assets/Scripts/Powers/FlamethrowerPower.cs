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
            {
                LastHeated = hit.collider.GetComponentInParent<IHeatable>();
                LastHeated?.AddHeat(Time.deltaTime);
            }
            Burning?.Invoke(origin + dir * (mouthForward + range * 0.5f));
            if (fireLight != null) fireLight.intensity = 2f + Mathf.PerlinNoise(Time.time * 12f, 0f) * 1.5f;
        }
    }
}

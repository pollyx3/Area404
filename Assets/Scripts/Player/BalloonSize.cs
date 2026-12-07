using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The meter no longer means gravity: it is the alien's SIZE, like a balloon.
    /// Bigger = heavier, smaller = lighter. Only the drawn body changes size — the collision body
    /// stays the same, so every room plays exactly as before. The body inflates/deflates from the
    /// feet up with a soft overshoot, and bounces (wider + shorter, then back) on every change.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class BalloonSize : MonoBehaviour
    {
        [SerializeField] GravityMeter meter;
        [Tooltip("The drawn body (child of the player) that grows and shrinks.")]
        [SerializeField] Transform bodyVisual;

        [Header("Size at the meter's ends (1 = normal at 50%)")]
        [SerializeField, Range(0.3f, 1f)] float smallestSize = 0.65f;
        [SerializeField, Range(1f, 2f)] float biggestSize = 1.35f;

        [Header("Balloon feel")]
        [Tooltip("How stiff the inflate/deflate spring is (higher = faster).")]
        [SerializeField, Min(1f)] float stiffness = 90f;
        [Tooltip("How quickly the overshoot settles (lower = more wobble).")]
        [SerializeField, Min(0f)] float damping = 11f;
        [Tooltip("How much the body squashes (wider and shorter) on each size change.")]
        [SerializeField, Range(0f, 0.5f)] float squashAmount = 0.18f;
        [SerializeField, Min(1f)] float squashStiffness = 160f;
        [SerializeField, Min(0f)] float squashDamping = 9f;

        CapsuleCollider capsule;
        float size = 1f, sizeVelocity;
        float squash, squashVelocity;
        float lastTarget = -1f;

        /// <summary>Current drawn size (1 = normal).</summary>
        public float Size => size;
        /// <summary>The size the meter asks for right now.</summary>
        public float TargetSize => meter != null ? SizeFor(meter.Value) : 1f;
        /// <summary>The drawn body's current balloon bounce (0 = at rest).</summary>
        public float Squash => squash;
        /// <summary>The drawn body (for its bounds).</summary>
        public Transform BodyVisual => bodyVisual;

        // The collision body never changes size; kept for callers that place the player by its feet.
        public float BaseHalfHeight => capsule.height * 0.5f * Mathf.Abs(transform.lossyScale.y);
        public float CurrentHalfHeight => BaseHalfHeight;

        void Awake()
        {
            capsule = GetComponent<CapsuleCollider>();
            if (meter == null) meter = GetComponent<GravityMeter>();
        }

        public float SizeFor(float meterValue)
        {
            if (meter == null) return 1f;
            float normal = meter.NormalValue;
            if (meterValue <= normal)
                return Mathf.Lerp(smallestSize, 1f, Mathf.InverseLerp(meter.MinValue, normal, meterValue));
            return Mathf.Lerp(1f, biggestSize, Mathf.InverseLerp(normal, GravityMeter.MaxValue, meterValue));
        }

        /// <summary>Jump straight to the meter's size (no animation).</summary>
        public void SnapToTarget()
        {
            size = TargetSize;
            sizeVelocity = 0f;
            squash = squashVelocity = 0f;
            lastTarget = size;
            ApplyVisual();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float target = TargetSize;
            if (lastTarget >= 0f && !Mathf.Approximately(target, lastTarget))
                squashVelocity += (target > lastTarget ? 1f : -1f) * squashAmount * 12f; // puff on every press
            lastTarget = target;

            // Spring toward the target: a soft balloon overshoot.
            sizeVelocity += (stiffness * (target - size) - damping * sizeVelocity) * dt;
            size = Mathf.Max(0.1f, size + sizeVelocity * dt);

            // Bounce: wider + shorter, then back.
            squashVelocity += (-squashStiffness * squash - squashDamping * squashVelocity) * dt;
            squash = Mathf.Clamp(squash + squashVelocity * dt, -0.4f, 0.4f);

            ApplyVisual();
        }

        void ApplyVisual()
        {
            if (bodyVisual == null || capsule == null) return;
            float wide = 1f + squash;
            float tall = Mathf.Max(0.5f, 1f / Mathf.Sqrt(Mathf.Max(0.2f, wide)) - (wide - 1f) * 0.5f);
            Vector3 s = new Vector3(size * wide, size * tall, size * wide);
            bodyVisual.localScale = s;
            // Grow from the feet: keep the bottom of the drawn body where the collider's bottom is.
            float half = capsule.height * 0.5f;
            bodyVisual.localPosition = capsule.center + new Vector3(0f, (s.y - 1f) * half, 0f);
        }
    }
}

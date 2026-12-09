using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The meter is the alien's SIZE, like a balloon: bigger = heavier, smaller = lighter.
    /// The whole alien grows and shrinks — its collision body too, so a big alien really bumps into
    /// shelves, walls and guards — from the feet up, with a soft spring. It never goes past its limits:
    /// at most 1.5x the normal size, at least the smallest size. On every change the drawn body also
    /// bounces (wider + shorter, then back), always within those limits.
    /// </summary>
    [DefaultExecutionOrder(-10)] // resize before the player controller moves the body
    [RequireComponent(typeof(PlayerController))]
    public class BalloonSize : MonoBehaviour
    {
        [SerializeField] GravityMeter meter;
        [Tooltip("The drawn body (child of the player). It gets the extra balloon bounce.")]
        [SerializeField] Transform bodyVisual;

        [Header("Size at the meter's ends (1 = normal at 50%)")]
        [SerializeField, Range(0.3f, 1f)] float smallestSize = 0.65f;
        [Tooltip("The biggest the alien ever gets (1.5 = one and a half times the normal size). Never exceeded, not even by the bounce. " +
                 "Room_01's glass tank shatters when the alien's head reaches its lid, at about 1.5x: keep this at 1.5 or more.")]
        [SerializeField, Range(1f, 2f)] float biggestSize = 1.5f;

        [Header("Balloon feel")]
        [Tooltip("How stiff the inflate/deflate spring is (higher = faster).")]
        [SerializeField, Min(1f)] float stiffness = 90f;
        [Tooltip("How quickly the overshoot settles (lower = more wobble).")]
        [SerializeField, Min(0f)] float damping = 11f;
        [Tooltip("How much the body squashes (wider and shorter) on each size change.")]
        [SerializeField, Range(0f, 0.5f)] float squashAmount = 0.18f;
        [SerializeField, Min(1f)] float squashStiffness = 160f;
        [SerializeField, Min(0f)] float squashDamping = 9f;

        PlayerController player;
        CapsuleCollider capsule;
        Rigidbody body;
        Vector3 baseScale;
        bool initialized;
        float size = 1f, sizeVelocity;
        float squash, squashVelocity;
        float lastTarget = -1f;

        /// <summary>Current size (1 = normal), of the whole alien including its collision body.</summary>
        public float Size => size;
        /// <summary>The size the meter asks for right now.</summary>
        public float TargetSize => meter != null ? SizeFor(meter.Value) : 1f;
        public float BiggestSize => biggestSize;
        /// <summary>The drawn body's current balloon bounce (0 = at rest).</summary>
        public float Squash => squash;
        /// <summary>The drawn body (for its bounds).</summary>
        public Transform BodyVisual => bodyVisual;

        public float BaseHalfHeight { get { Init(); return capsule.height * 0.5f * Mathf.Abs(baseScale.y); } }
        public float CurrentHalfHeight { get { Init(); return capsule.height * 0.5f * Mathf.Abs(transform.localScale.y); } }

        void Awake() => Init();

        void Init()
        {
            if (initialized) return;
            initialized = true;
            player = GetComponent<PlayerController>();
            capsule = GetComponent<CapsuleCollider>();
            body = GetComponent<Rigidbody>();
            if (meter == null) meter = GetComponent<GravityMeter>();
            baseScale = transform.localScale;
        }

        public float SizeFor(float meterValue)
        {
            if (meter == null) return 1f;
            float normal = meter.NormalValue;
            if (meterValue <= normal)
                return Mathf.Lerp(smallestSize, 1f, Mathf.InverseLerp(meter.MinValue, normal, meterValue));
            return Mathf.Lerp(1f, biggestSize, Mathf.InverseLerp(normal, GravityMeter.MaxValue, meterValue));
        }

        /// <summary>Jump straight to the meter's size (no animation), e.g. on respawn.</summary>
        public void SnapToTarget()
        {
            Init();
            ApplySize(TargetSize);
            sizeVelocity = 0f;
            squash = squashVelocity = 0f;
            lastTarget = TargetSize;
            ApplyVisual();
        }

        void FixedUpdate()
        {
            float target = TargetSize;
            if (lastTarget >= 0f && !Mathf.Approximately(target, lastTarget))
                squashVelocity += (target > lastTarget ? 1f : -1f) * squashAmount * 12f; // puff on every press
            lastTarget = target;

            // Spring toward the target (soft balloon overshoot), but never past the limits.
            float dt = Time.fixedDeltaTime;
            sizeVelocity += (stiffness * (target - size) - damping * sizeVelocity) * dt;
            float next = size + sizeVelocity * dt;
            if (next > biggestSize) { next = biggestSize; sizeVelocity = 0f; }
            if (next < smallestSize) { next = smallestSize; sizeVelocity = 0f; }
            ApplySize(next);
        }

        void ApplySize(float next)
        {
            float oldHalf = CurrentHalfHeight;
            size = next;
            transform.localScale = baseScale * size;
            // Keep the feet where they are while standing (grow up, not into the floor).
            if (player.IsGrounded && body != null)
            {
                float dh = CurrentHalfHeight - oldHalf;
                if (Mathf.Abs(dh) > 0.0001f) body.position += Vector3.up * dh;
            }
        }

        void Update()
        {
            // Bounce on the drawn body only: wider + shorter, then back.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            squashVelocity += (-squashStiffness * squash - squashDamping * squashVelocity) * dt;
            squash = Mathf.Clamp(squash + squashVelocity * dt, -0.4f, 0.4f);
            ApplyVisual();
        }

        void ApplyVisual()
        {
            if (bodyVisual == null || capsule == null) return;
            // The bounce never makes the drawn alien bigger than the biggest size.
            float room = biggestSize / Mathf.Max(0.01f, size);
            float wide = Mathf.Min(1f + squash, room);
            float tall = Mathf.Min(Mathf.Max(0.5f, 1f / Mathf.Sqrt(Mathf.Max(0.2f, wide)) - (wide - 1f) * 0.5f), room);
            bodyVisual.localScale = new Vector3(wide, tall, wide);
            // Squash from the feet: keep the bottom of the drawn body where the collider's bottom is.
            bodyVisual.localPosition = capsule.center + new Vector3(0f, (tall - 1f) * capsule.height * 0.5f, 0f);
        }
    }
}

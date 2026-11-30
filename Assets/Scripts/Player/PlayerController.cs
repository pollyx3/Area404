using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>
    /// Moves the alien on the floor in every direction and jumps.
    /// Gravity is applied manually and scaled by the GravityMeter:
    /// light = high jumps and slow falls, heavy = low jumps and fast falls.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] GravityMeter meter;
        [Tooltip("Movement is relative to this camera. Defaults to Camera.main.")]
        [SerializeField] Transform cameraTransform;

        [Header("Movement")]
        [SerializeField, Min(0f)] float moveSpeed = 5f;
        [SerializeField, Min(0f)] float groundAcceleration = 50f;
        [SerializeField, Min(0f)] float airAcceleration = 25f;
        [SerializeField, Min(0f)] float turnSpeed = 720f;

        [Header("Jump & gravity")]
        [Tooltip("Gravity at normal (50%).")]
        [SerializeField, Min(0.1f)] float baseGravity = 25f;
        [Tooltip("Jump height at normal gravity. Light jumps higher, heavy lower.")]
        [SerializeField, Min(0.1f)] float normalJumpHeight = 1.4f;
        [Tooltip("Max fall speed at normal gravity, scaled by the gravity multiplier.")]
        [SerializeField, Min(1f)] float normalMaxFallSpeed = 18f;
        [SerializeField, Min(0f)] float coyoteTime = 0.1f;
        [SerializeField, Min(0f)] float jumpBufferTime = 0.12f;

        [Header("Ground check")]
        [SerializeField] LayerMask groundMask = 1 << 6;
        [SerializeField, Min(0.01f)] float groundCheckDistance = 0.12f;

        Rigidbody body;
        CapsuleCollider capsule;
        InputAction moveAction, jumpAction;
        Vector2 moveInput;
        float lastGroundedTime = -1f, lastJumpPressedTime = -1f;
        Vector3 spawnPosition;
        Quaternion spawnRotation;

        public bool IsGrounded { get; private set; }
        public float LastLandingSpeed { get; private set; }
        public GravityMeter Meter => meter;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            if (meter == null) meter = GetComponent<GravityMeter>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            body.useGravity = false;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            spawnPosition = transform.position;
            spawnRotation = transform.rotation;

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");

            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable() { moveAction.Enable(); jumpAction.Enable(); }
        void OnDisable() { moveAction.Disable(); jumpAction.Disable(); }
        void OnDestroy() { moveAction.Dispose(); jumpAction.Dispose(); }

        void Update()
        {
            moveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            if (jumpAction.WasPressedThisFrame()) RequestJump();
        }

        /// <summary>Queue a jump (same as pressing the jump key).</summary>
        public void RequestJump() => lastJumpPressedTime = Time.time;

        void FixedUpdate()
        {
            float gravityMul = meter != null ? meter.GravityMultiplier : 1f;
            float gravity = baseGravity * gravityMul;
            Vector3 velocity = body.linearVelocity;

            bool wasGrounded = IsGrounded;
            IsGrounded = CheckGround();
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                if (!wasGrounded) LastLandingSpeed = -velocity.y;
            }

            // Horizontal movement, relative to the camera's facing on the floor plane.
            Vector3 wishDir = CameraRelative(moveInput);
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            horizontal = Vector3.MoveTowards(horizontal, wishDir * moveSpeed, accel * Time.fixedDeltaTime);
            velocity.x = horizontal.x;
            velocity.z = horizontal.z;

            // Jump: same take-off speed for every state, so height = normalJumpHeight / gravityMul.
            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (jumpBuffered && canJump)
            {
                velocity.y = Mathf.Sqrt(2f * baseGravity * normalJumpHeight);
                lastJumpPressedTime = -1f;
                lastGroundedTime = -1f;
                IsGrounded = false;
            }

            // Gravity, with a fall-speed cap that is lower when light (slow fall) and higher when heavy.
            if (!IsGrounded || velocity.y > 0f)
            {
                velocity.y -= gravity * Time.fixedDeltaTime;
                velocity.y = Mathf.Max(velocity.y, -normalMaxFallSpeed * gravityMul);
            }
            else
            {
                velocity.y = Mathf.Min(velocity.y, 0f);
            }

            body.linearVelocity = velocity;

            if (wishDir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(wishDir, Vector3.up);
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, look, turnSpeed * Time.fixedDeltaTime));
            }
        }

        bool CheckGround()
        {
            // Work in world units so a scaled player still checks from inside its own capsule.
            Vector3 scale = transform.lossyScale;
            float worldRadius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float worldHalfHeight = Mathf.Max(capsule.height * 0.5f * Mathf.Abs(scale.y), worldRadius);
            Vector3 center = transform.TransformPoint(capsule.center);
            const float skin = 0.05f;
            // Sphere sits at the bottom of the capsule, lifted by `skin` so it starts above the floor.
            Vector3 origin = center + Vector3.down * (worldHalfHeight - worldRadius) + Vector3.up * skin;
            return Physics.SphereCast(origin, worldRadius * 0.95f, Vector3.down, out _, groundCheckDistance + skin,
                groundMask, QueryTriggerInteraction.Ignore);
        }

        Vector3 CameraRelative(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;
            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }
            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        /// <summary>Temporary respawn until checkpoints exist (stage 2).</summary>
        public void Respawn()
        {
            body.position = spawnPosition;
            body.rotation = spawnRotation;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            body.linearVelocity = Vector3.zero;
        }
    }
}

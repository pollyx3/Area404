using UnityEngine;
using UnityEngine.InputSystem;

namespace Area404
{
    /// <summary>Anything that wants to know when the player lands on it (e.g. a weak floor).</summary>
    public interface ILandingReceiver
    {
        void OnPlayerLanded(PlayerController player, float landingSpeed);
    }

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
        Swallower swallower;
        InputAction moveAction, jumpAction;
        Vector2 moveInput;
        float lastGroundedTime = -1f, lastJumpPressedTime = -1f;
        Vector3 pendingPush;
        bool restoreInterpolation;

        public bool IsGrounded { get; private set; }
        /// <summary>True from a <see cref="Launch"/> until the player lands: it flies its arc, no steering.</summary>
        public bool IsLaunched { get; private set; }
        float launchedAt;
        /// <summary>Gravity right now (m/s²), with the size meter's multiplier.</summary>
        public float CurrentGravity => baseGravity * (meter != null ? meter.GravityMultiplier : 1f);
        /// <summary>Last time the player was standing on the ground (not reset by jumping).</summary>
        public float LastTimeOnGround { get; private set; } = -1f;
        public float LastLandingSpeed { get; private set; }
        public GravityMeter Meter => meter;
        public Collider Collider => capsule;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            if (meter == null) meter = GetComponent<GravityMeter>();
            swallower = GetComponent<Swallower>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            body.useGravity = false;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.sleepThreshold = 0f; // keep trigger callbacks (wind, plates) running while standing still

            // WASD (and the arrows change size), or the arrows (and A / Z change size): see ControlScheme.
            moveAction = ControlScheme.MakeMoveAction();
            ControlScheme.Changed += RebindMove;

            jumpAction = new InputAction("Jump", InputActionType.Button);
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable() { moveAction.Enable(); jumpAction.Enable(); }
        void OnDisable() { moveAction.Disable(); jumpAction.Disable(); }
        void OnDestroy() { ControlScheme.Changed -= RebindMove; moveAction.Dispose(); jumpAction.Dispose(); }

        /// <summary>The player picked other keys in Settings.</summary>
        void RebindMove()
        {
            bool on = moveAction.enabled;
            moveAction.Dispose();
            moveAction = ControlScheme.MakeMoveAction();
            if (on) moveAction.Enable();
        }

        /// <summary>True while swallowing or spitting: no moving or jumping (gravity still pulls).</summary>
        public bool IsLocked => GameplayLock.Locked || (swallower != null && swallower.IsLocked);

        void Update()
        {
            if (IsLocked) { moveInput = Vector2.zero; return; }
            moveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            if (jumpAction.WasPressedThisFrame()) RequestJump();
        }

        /// <summary>Queue a jump (same as pressing the jump key).</summary>
        public void RequestJump() => lastJumpPressedTime = Time.time;

        /// <summary>Push the player this physics step (wind). Call every step while it applies.</summary>
        public void AddPush(Vector3 velocity)
        {
            velocity.y = 0f;
            pendingPush += velocity;
        }

        /// <summary>
        /// Throw the player along an arc (the cat's pounce): set this velocity and fly it without steering
        /// until landing. Gravity still pulls as usual.
        /// </summary>
        public void Launch(Vector3 velocity)
        {
            body.linearVelocity = velocity;
            IsLaunched = true;
            launchedAt = Time.time;
            IsGrounded = false;
            lastGroundedTime = -1f;
            lastJumpPressedTime = -1f;
        }

        /// <summary>True while being carried through a wall (a vent).</summary>
        public bool IsSqueezing { get; private set; }

        /// <summary>
        /// Carry the player in a straight line to `to` over `seconds`, through anything in the way
        /// (a jelly squeezing through a vent), then let it fall from there.
        /// </summary>
        public void SqueezeThrough(Vector3 to, float seconds)
        {
            if (IsSqueezing) return;
            StartCoroutine(Squeeze(to, seconds));
        }

        System.Collections.IEnumerator Squeeze(Vector3 to, float seconds)
        {
            IsSqueezing = true;
            capsule.enabled = false;
            body.isKinematic = true;
            Vector3 from = body.position;
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                body.MovePosition(Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return new WaitForFixedUpdate();
            }
            body.position = to;
            transform.position = to;
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            capsule.enabled = true;
            IsGrounded = false;
            IsSqueezing = false;
        }

        /// <summary>Instantly move the player (spawns, room changes, checkpoints).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Quaternion yaw = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
            // Spawn points are the center of a normal-size alien; keep the feet at the same height at any size.
            var balloon = GetComponent<BalloonSize>();
            if (balloon != null) position.y += balloon.CurrentHalfHeight - balloon.BaseHalfHeight;
            // Interpolation would otherwise slide the player from the old spot for a frame.
            body.interpolation = RigidbodyInterpolation.None;
            restoreInterpolation = true;
            body.position = position;
            body.rotation = yaw;
            transform.SetPositionAndRotation(position, yaw);
            body.linearVelocity = Vector3.zero;
            pendingPush = Vector3.zero;
            lastJumpPressedTime = -1f;
            IsGrounded = false;
            IsLaunched = false;
        }

        void FixedUpdate()
        {
            if (body.isKinematic) return; // posed by a cutscene
            if (restoreInterpolation) { body.interpolation = RigidbodyInterpolation.Interpolate; restoreInterpolation = false; }
            float gravityMul = meter != null ? meter.GravityMultiplier : 1f;
            float gravity = baseGravity * gravityMul;
            Vector3 velocity = body.linearVelocity;

            bool wasGrounded = IsGrounded;
            IsGrounded = CheckGround(out RaycastHit groundHit);
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                LastTimeOnGround = Time.time;
                if (!wasGrounded)
                {
                    LastLandingSpeed = Mathf.Max(0f, -velocity.y);
                    var receiver = groundHit.collider.GetComponentInParent<ILandingReceiver>();
                    receiver?.OnPlayerLanded(this, LastLandingSpeed);
                }
            }

            // A pounce flies its arc until it lands (a moment after take-off, so the take-off isn't a landing).
            if (IsLaunched && IsGrounded && Time.time - launchedAt > 0.15f) IsLaunched = false;
            if (IsLaunched)
            {
                pendingPush = Vector3.zero;
                velocity.y -= gravity * Time.fixedDeltaTime;
                velocity.y = Mathf.Max(velocity.y, -normalMaxFallSpeed * gravityMul);
                body.linearVelocity = velocity;
                return;
            }

            // Horizontal movement relative to the camera, plus any push (wind) from last step.
            Vector3 wishDir = CameraRelative(moveInput);
            Vector3 target = wishDir * moveSpeed + pendingPush;
            pendingPush = Vector3.zero;
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            horizontal = Vector3.MoveTowards(horizontal, target, accel * Time.fixedDeltaTime);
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

        bool CheckGround(out RaycastHit hit)
        {
            // Work in world units so a scaled player still checks from inside its own capsule.
            Vector3 scale = transform.lossyScale;
            float worldRadius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float worldHalfHeight = Mathf.Max(capsule.height * 0.5f * Mathf.Abs(scale.y), worldRadius);
            Vector3 center = transform.TransformPoint(capsule.center);
            const float skin = 0.05f;
            // Sphere sits at the bottom of the capsule, lifted by `skin` so it starts above the floor.
            Vector3 origin = center + Vector3.down * (worldHalfHeight - worldRadius) + Vector3.up * skin;
            return Physics.SphereCast(origin, worldRadius * 0.95f, Vector3.down, out hit, groundCheckDistance + skin,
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

        /// <summary>Finds the player on a collider that entered a trigger.</summary>
        public static PlayerController FromCollider(Collider other)
        {
            if (other == null) return null;
            var rb = other.attachedRigidbody;
            return rb != null ? rb.GetComponent<PlayerController>() : other.GetComponentInParent<PlayerController>();
        }
    }
}

using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Visual-only animation that makes the alien feel like jelly and walk instead of slide:
    /// - walking: a little hop on every step with squash and stretch, the leaf feet step in turn,
    ///   the floating hands swing, the body leans into the walk and waddles side to side;
    /// - jelly: the body wobbles on a spring when it starts, stops, turns, jumps and lands,
    ///   the ears flop, and it "breathes" gently while standing still.
    /// Only the alien model (a child of the bouncing Body) and its parts are moved: the collider,
    /// physics and gameplay don't change. The meter's grow/shrink (BalloonSize) stacks on top of this.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class AlienJelly : MonoBehaviour
    {
        [Tooltip("The alien model (found by name 'AlienModel' if empty).")]
        [SerializeField] Transform model;

        [Header("Walk")]
        [SerializeField, Min(0.1f)] float stepsPerMeter = 0.9f;
        [Tooltip("Hop height of each step (model units, ~meters).")]
        [SerializeField, Min(0f)] float hopHeight = 0.08f;
        [SerializeField, Min(0f)] float footLift = 0.1f;
        [SerializeField, Min(0f)] float footStride = 0.14f;
        [SerializeField, Min(0f)] float handSwing = 0.1f;
        [Tooltip("How far it leans into the walk at full speed (degrees).")]
        [SerializeField, Range(0f, 30f)] float walkLean = 9f;
        [SerializeField, Range(0f, 20f)] float waddle = 6f;
        [SerializeField, Min(0.1f)] float fullSpeed = 5f;

        [Header("Jelly")]
        [SerializeField, Min(1f)] float stiffness = 120f;
        [SerializeField, Min(0f)] float damping = 7f;
        [Tooltip("How much speed changes tip the body (degrees per m/s).")]
        [SerializeField, Min(0f)] float wobbleKick = 5f;
        [Tooltip("Squash per m/s of landing speed.")]
        [SerializeField, Min(0f)] float landSquash = 0.045f;
        [SerializeField, Min(0f)] float jumpStretch = 0.03f;
        [SerializeField, Range(0f, 0.1f)] float breathe = 0.022f;
        [SerializeField, Range(0f, 60f)] float earFlop = 25f;

        struct Part
        {
            public Transform t;
            public Vector3 pos;
            public Quaternion rot;
            public float side;   // -1 / +1 (left / right in the model)
        }

        Rigidbody rb;
        PlayerController controller;
        Vector3 basePos, baseScale;
        Quaternion baseRot;
        Part[] feet = new Part[0], hands = new Part[0], ears = new Part[0];

        float phase;             // walk cycle (one step per half turn)
        float walk;              // 0 = standing, 1 = walking
        Vector2 tip, tipVel;     // jelly lean (x = sideways, y = forward), degrees
        float squash, squashVel; // jelly squash (+ = taller)
        float ear, earVel;       // ear flop, degrees
        Vector3 lastVelocity;
        bool wasGrounded = true;
        float lastHop;

        /// <summary>0 while standing, 1 while walking (for tests).</summary>
        public float WalkAmount => walk;
        /// <summary>Current hop of the step (model units, for tests).</summary>
        public float Hop { get; private set; }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            controller = GetComponent<PlayerController>();
            if (model == null)
            {
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name == "AlienModel") { model = t; break; }
            }
            if (model == null) { enabled = false; return; }
            basePos = model.localPosition;
            baseRot = model.localRotation;
            baseScale = model.localScale;
            feet = FindParts("Foot_");
            hands = FindParts("Hand_");
            ears = FindParts("Ear_");
            if (rb != null) lastVelocity = rb.linearVelocity;
        }

        Part[] FindParts(string prefix)
        {
            var list = new System.Collections.Generic.List<Part>();
            foreach (Transform c in model)
            {
                if (!c.name.StartsWith(prefix)) continue;
                // Which side: from the part's own position, else from its name (Foot_-1 / Foot_1).
                float side = Mathf.Abs(c.localPosition.x) > 0.01f ? Mathf.Sign(c.localPosition.x)
                           : (c.name.EndsWith("-1") ? -1f : 1f);
                list.Add(new Part { t = c, pos = c.localPosition, rot = c.localRotation, side = side });
            }
            // Keep a fixed order so the two feet are always half a step apart.
            list.Sort((a, b) => a.side.CompareTo(b.side));
            return list.ToArray();
        }

        void FixedUpdate()
        {
            if (rb == null) return;
            // Speed changes kick the jelly: speeding up tips it back, braking tips it forward.
            Vector3 v = rb.linearVelocity;
            Vector3 dv = transform.InverseTransformDirection(v - lastVelocity);
            tipVel += new Vector2(dv.x, -dv.z) * wobbleKick * 8f;

            bool grounded = controller == null || controller.IsGrounded;
            if (grounded && !wasGrounded && lastVelocity.y < -1f)
                squashVel -= -lastVelocity.y * landSquash * 12f;   // landing splat
            if (!grounded && wasGrounded && v.y > 1f)
                squashVel += v.y * jumpStretch * 12f;             // take-off stretch
            wasGrounded = grounded;
            lastVelocity = v;
        }

        void LateUpdate()
        {
            if (model == null || !model.gameObject.activeInHierarchy) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f) return;

            // ---- walk cycle ----
            Vector3 v = rb != null ? rb.linearVelocity : Vector3.zero;
            float speed = new Vector2(v.x, v.z).magnitude;
            bool grounded = controller == null || controller.IsGrounded;
            float target = grounded && speed > 0.4f ? 1f : 0f;
            walk = Mathf.MoveTowards(walk, target, dt * (target > walk ? 6f : 4f));
            if (walk > 0f) phase += Mathf.Max(speed, 1.5f) * stepsPerMeter * Mathf.PI * dt;
            else phase = 0f;

            float step = Mathf.Abs(Mathf.Sin(phase));             // 0 at foot contact, 1 mid-step
            Hop = step * hopHeight * walk;
            float hopVel = (Hop - lastHop) / dt;
            lastHop = Hop;
            float stepSquash = (step - 0.55f) * 0.09f * walk;     // stretch up, squash down

            // ---- jelly springs ----
            tipVel += (-stiffness * tip - damping * tipVel) * dt;
            tip += tipVel * dt;
            tip = Vector2.ClampMagnitude(tip, 18f);
            squashVel += (-stiffness * squash - damping * squashVel) * dt;
            squash = Mathf.Clamp(squash + squashVel * dt, -0.25f, 0.2f);
            float earTarget = -Mathf.Clamp(hopVel * 0.12f + squashVel * 0.6f, -1f, 1f) * earFlop;
            earVel += (-stiffness * 0.6f * (ear - earTarget) - damping * 0.7f * earVel) * dt;
            ear += earVel * dt;

            // ---- body ----
            float breath = Mathf.Sin(Time.time * 2.3f) * breathe * (1f - walk);
            float sy = 1f + squash + stepSquash + breath;
            float sxz = 1f / Mathf.Sqrt(Mathf.Max(0.3f, sy));    // keep the volume: squash = wider
            model.localScale = Vector3.Scale(baseScale, new Vector3(sxz, sy, sxz));
            model.localPosition = basePos + Vector3.up * Hop * baseScale.y;   // Hop is in model units

            float forward = walkLean * walk * Mathf.Clamp01(speed / fullSpeed) + tip.y;
            float roll = Mathf.Sin(phase) * waddle * walk - tip.x;
            model.localRotation = Quaternion.Euler(forward, 0f, roll) * baseRot;

            // ---- feet: step in turn ----
            for (int i = 0; i < feet.Length; i++)
            {
                float ph = phase + (i % 2 == 0 ? 0f : Mathf.PI);
                float lift = Mathf.Max(0f, Mathf.Sin(ph)) * footLift * walk;
                float stride = Mathf.Cos(ph) * footStride * walk;
                feet[i].t.localPosition = feet[i].pos + new Vector3(0f, lift, stride);
                feet[i].t.localRotation = Quaternion.Euler(-lift * 250f, 0f, 0f) * feet[i].rot;
            }

            // ---- hands: float and swing opposite to the feet ----
            for (int i = 0; i < hands.Length; i++)
            {
                float ph = phase + (i % 2 == 0 ? Mathf.PI : 0f);
                float bob = Mathf.Sin(Time.time * 2.6f + i * 1.7f) * 0.03f;
                hands[i].t.localPosition = hands[i].pos + new Vector3(0f, bob - Hop * 0.4f, Mathf.Cos(ph) * handSwing * walk);
            }

            // ---- ears flop with the bounce ----
            for (int i = 0; i < ears.Length; i++)
                ears[i].t.localRotation = Quaternion.AngleAxis(ear * ears[i].side, Vector3.forward) * ears[i].rot;
        }
    }
}

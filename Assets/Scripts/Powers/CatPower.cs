using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The swallowed cat's power. F does what a cat does:
    /// - next to the lunch horn (<see cref="LunchHorn"/>): honk it;
    /// - next to something on a ledge that a cat would knock off (<see cref="Swattable"/>): swat it off;
    /// - otherwise, with a high perch in range (<see cref="PouncePerch"/>): pounce up onto it, much higher
    ///   than any jump (the arc is the same at every size);
    /// - otherwise: a short hop forward.
    /// </summary>
    public class CatPower : Power
    {
        [Header("Pounce")]
        [Tooltip("How far (flat) a perch can be for a pounce.")]
        [SerializeField, Min(1f)] float pounceRange = 6f;
        [Tooltip("How much higher than the alien's feet a perch can be.")]
        [SerializeField, Min(1f)] float pounceMaxRise = 4.8f;
        [Tooltip("The arc goes this much higher than the higher of the start and the landing.")]
        [SerializeField, Min(0.2f)] float apexAbove = 0.9f;
        [Tooltip("With no perch in range: a hop this far forward.")]
        [SerializeField, Min(0.5f)] float hopDistance = 3f;
        [Tooltip("What a pounce can't go through: Ground (walls) and Ignore Raycast (invisible walls).")]
        [SerializeField] LayerMask blockers = (1 << 6) | (1 << 2);
        [SerializeField, Min(0.2f)] float hopHeight = 1.2f;

        [Header("Swat")]
        [Tooltip("A swattable thing this close (flat, from the alien's center) gets swatted instead of pouncing.")]
        [SerializeField, Min(0.3f)] float swatReach = 1.5f;
        [SerializeField, Min(0.05f)] float cooldown = 0.5f;

        float nextUse;
        PlayerController player;

        public override PowerType Type => PowerType.Cat;
        public override bool IsInstant => true;
        public override string PromptLabel
        {
            get
            {
                if (HornTarget() != null) return "Honk";
                if (SwatTarget() != null) return "Swat";
                return Perch(out _) != null ? "Pounce" : "Hop";
            }
        }

        /// <summary>What the last F did: "honk", "swat", "pounce", "hop" (or null).</summary>
        public string LastAction { get; private set; }

        /// <summary>Every cat trick (swat, pounce, hop), where the alien was. The cafeteria guards eating lunch
        /// jump up at the first one (<see cref="LunchBreak"/>).</summary>
        public static event System.Action<Vector3> Mischief;

        bool Did(string action)
        {
            LastAction = action;
            Mischief?.Invoke(transform.position);
            return true;
        }

        protected override void OnSwitched(bool on) { }

        PlayerController Player => player != null ? player : (player = GetComponent<PlayerController>());

        Vector3 Feet
        {
            get
            {
                var c = Player.Collider;
                return c != null ? new Vector3(transform.position.x, c.bounds.min.y, transform.position.z) : transform.position;
            }
        }

        /// <summary>The lunch horn within a paw's reach (at about the same height), or null.</summary>
        public LunchHorn HornTarget()
        {
            Vector3 p = transform.position;
            foreach (var h in LunchHorn.All)
            {
                if (!h.CanHonk) continue;
                Vector3 d = h.transform.position - p;
                if (Mathf.Abs(d.y) > 1.6f) continue;
                d.y = 0f;
                if (d.magnitude < swatReach) return h;
            }
            return null;
        }

        /// <summary>The swattable thing within reach (nearest), or null.</summary>
        public Swattable SwatTarget()
        {
            Swattable best = null;
            float bestD = swatReach;
            Vector3 p = transform.position;
            foreach (var s in Swattable.All)
            {
                if (!s.CanBeSwatted) continue;
                Vector3 d = s.transform.position - p;
                if (Mathf.Abs(d.y) > 1.6f) continue;
                d.y = 0f;
                if (d.magnitude < bestD) { bestD = d.magnitude; best = s; }
            }
            return best;
        }

        /// <summary>The perch to pounce onto from here (nearest in range), and the landing point (feet).</summary>
        public PouncePerch Perch(out Vector3 landing)
        {
            landing = default;
            PouncePerch best = null;
            float bestD = float.MaxValue;
            Vector3 feet = Feet;
            foreach (var perch in PouncePerch.All)
            {
                Vector3 l = perch.LandingPoint(feet);
                float rise = l.y - feet.y;
                if (rise < 0.6f || rise > pounceMaxRise) continue; // already up there (or too high)
                Vector3 flat = l - feet;
                flat.y = 0f;
                if (flat.magnitude > pounceRange || flat.magnitude >= bestD) continue;
                // A wall (or an invisible wall) in the way: no pounce through it.
                if (Physics.Linecast(feet + Vector3.up * 1.0f, l + Vector3.up * 0.5f, out RaycastHit hit, blockers, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponent<PouncePerch>() != perch && Vector3.Distance(hit.point, l) > 1.2f) continue;
                bestD = flat.magnitude;
                best = perch;
                landing = l;
            }
            return best;
        }

        public override bool Use()
        {
            if (Time.time < nextUse || Time.timeScale == 0f || Player == null) return false;
            var horn = HornTarget();
            if (horn != null)
            {
                nextUse = Time.time + cooldown;
                horn.Honk();
                return Did("honk");
            }
            var target = SwatTarget();
            if (target != null)
            {
                nextUse = Time.time + cooldown;
                target.Swat(transform.position);
                return Did("swat");
            }
            if (!Player.IsGrounded) return false;
            nextUse = Time.time + cooldown;
            Vector3 feet = Feet;
            if (Perch(out Vector3 landing) != null)
            {
                Jump(feet, landing);
                Debug.Log($"[Area404] Cat pounce onto the perch at {landing}");
                return Did("pounce");
            }
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            Jump(feet, feet + fwd * hopDistance, hopHeight);
            return Did("hop");
        }

        /// <summary>Fly from `from` to `to` (feet positions) over an arc `apexAbove` higher than the higher end.</summary>
        void Jump(Vector3 from, Vector3 to, float apex = -1f)
        {
            if (apex < 0f) apex = apexAbove;
            float g = Player.CurrentGravity;
            float top = Mathf.Max(from.y, to.y) + apex;
            float vy = Mathf.Sqrt(2f * g * (top - from.y));
            float t = vy / g + Mathf.Sqrt(2f * (top - to.y) / g);
            Vector3 flat = to - from;
            flat.y = 0f;
            Vector3 v = flat / t;
            v.y = vy;
            if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat.normalized);
            Player.Launch(v);
        }
    }
}

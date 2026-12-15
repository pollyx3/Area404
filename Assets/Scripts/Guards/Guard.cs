using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Patrols between points and catches the player instantly if the player is inside
    /// its vision cone. The cone is a flat triangle on the floor in front of the guard;
    /// tall objects (walls, pillars) block it. Guards don't hear footsteps, but a loud noise
    /// (something breaking) makes a patrolling guard leave its patrol and walk over to look.
    /// The pivot of the guard is at its feet.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Guard : MonoBehaviour
    {
        [SerializeField] GuardType type;
        [Tooltip("World positions the guard walks between, in order (loops back to the first).")]
        [SerializeField] Vector3[] patrolPoints = new Vector3[0];
        [Tooltip("Walk back and forth instead of looping.")]
        [SerializeField] bool pingPong;
        [Tooltip("Optional: world positions walked once, in order, before the patrol starts (e.g. coming into the room through a door). Empty = patrol right away.")]
        [SerializeField] Vector3[] entryRoute = new Vector3[0];
        [Tooltip("Height of the eyes. Obstacles lower than this do not block the view.")]
        [SerializeField, Min(0.1f)] float eyeHeight = 1.4f;
        [Tooltip("What blocks the view: Ground (walls, pillars) and Ignore Raycast (invisible room bounds). Triggers never block.")]
        [SerializeField] LayerMask obstacleMask = (1 << 6) | (1 << 2);
        [Tooltip("A wall closer than this in front of the walking guard makes it turn around (measured from its center).")]
        [SerializeField, Min(0.1f)] float wallCheckDistance = 0.7f;

        [Header("Gravity")]
        [Tooltip("What the guard stands on (and falls onto).")]
        [SerializeField] LayerMask groundMask = 1 << 6;
        [Tooltip("Falling acceleration (m/s²). The player's normal gravity is 25.")]
        [SerializeField, Min(0.1f)] float gravity = 25f;
        [SerializeField, Min(0.1f)] float maxFallSpeed = 18f;
        [Tooltip("Steps up or down this small are walked over; a bigger drop makes the guard fall.")]
        [SerializeField, Range(0.05f, 1f)] float stepHeight = 0.3f;

        [Header("Hearing")]
        [Tooltip("A loud noise (glass shattering, a crate smashing) this close makes a patrolling guard go and look.")]
        [SerializeField, Min(0f)] float hearingRange = 40f;
        [Tooltip("The guard stops this far from the noise and looks around.")]
        [SerializeField, Min(0.3f)] float investigateStopDistance = 1.8f;
        [Tooltip("How long the guard looks around (left, then right) where the noise was, before going back to its patrol.")]
        [SerializeField, Min(0.2f)] float searchSeconds = 3f;

        Rigidbody body;
        bool investigating, searching;
        int searchPhase;
        Vector3 investigatePoint;
        int index;
        int step = 1;
        float waitUntil = -1f;
        bool restoreInterpolation;
        float lookBackUntil = -1f;
        Quaternion lookBackRotation;
        Vector3 legStart;
        bool sideLookDone;
        int legCount;
        // After waking up somewhere else, the whole patrol is shifted by this much (same shape, new place).
        Vector3 patrolOffset;
        Vector3 stoppedAt;
        bool hasStopped;
        // Woke up on something high (a shelf, a pillar): first get down to the floor, then patrol.
        bool gettingDown;
        Vector3 downDir;
        float downFromY;
        float clearLeft; // after landing: walk this much more, away from the edge
        float fallSpeed;
        int entryIndex;

        /// <summary>True while the guard is falling (it doesn't walk or turn meanwhile).</summary>
        public bool IsFalling { get; private set; }

        public GuardType Type => type;
        /// <summary>True while a guard that woke up on something high walks to its edge to get down (before patrolling).</summary>
        public bool IsGettingDown => gettingDown;
        /// <summary>True while the guard has left its patrol to check a noise.</summary>
        public bool IsInvestigating => investigating;
        public Vector3 InvestigatePoint => investigatePoint;
        /// <summary>True while the guard walks its entry route (before its patrol starts).</summary>
        public bool IsWalkingIn => entryRoute != null && entryIndex < entryRoute.Length;
        public float ViewRange => type != null ? type.viewRange * AlertViewMultiplier : 0f;
        /// <summary>True while the guard has stopped to look somewhere else (alert side look, or a look back).</summary>
        public bool IsLookingBack => Time.time < lookBackUntil;
        /// <summary>How many side looks this guard has done (alert mode).</summary>
        public int SideLooks { get; private set; }

        static float AlertViewMultiplier => GuardAlert.Current != null ? GuardAlert.Current.ViewRangeMultiplier : 1f;
        public float HalfAngle => type != null ? type.viewAngle * 0.5f : 0f;
        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            legStart = transform.position;
        }

        /// <summary>Replace the patrol (empty = stand still). Used by tests and later by alert mode.</summary>
        public void SetPatrol(Vector3[] points)
        {
            patrolPoints = points ?? new Vector3[0];
            entryRoute = new Vector3[0];
            entryIndex = 0;
            patrolOffset = Vector3.zero;
            index = 0;
            step = 1;
            waitUntil = -1f;
            legStart = body != null ? body.position : transform.position;
            sideLookDone = false;
            investigating = searching = gettingDown = false; // a new (or no) patrol: forget any noise
        }

        void OnEnable() => Noise.Made += OnNoise;

        /// <summary>
        /// Heard something break: leave the patrol and walk over to look. Only patrolling guards react
        /// (a guard with no patrol stays at its post).
        /// </summary>
        void OnNoise(Vector3 where)
        {
            if (!isActiveAndEnabled || type == null || patrolPoints == null || patrolPoints.Length == 0) return;
            Vector3 d = where - transform.position;
            d.y = 0f;
            if (d.magnitude > hearingRange) return;
            investigating = true;
            searching = false;
            searchPhase = 0;
            investigatePoint = where;
            waitUntil = -1f;
            lookBackUntil = -1f;
            Debug.Log($"[Area404] {name} heard a noise {d.magnitude:0.0}m away and goes to look");
            Noise.Heard();
        }

        /// <summary>Walk to the noise, look left and right, then go back to the patrol. Returns true while doing that.</summary>
        bool Investigate()
        {
            if (!investigating) return false;
            if (searching)
            {
                if (searchPhase == 0) { searchPhase = 1; LookAround(120f, searchSeconds * 0.5f); return true; }
                // Done looking: back to the patrol, from here.
                investigating = searching = false;
                legStart = body.position;
                sideLookDone = false;
                waitUntil = -1f;
                return false;
            }

            Vector3 target = investigatePoint;
            target.y = body.position.y;
            Vector3 toTarget = target - body.position;
            if (toTarget.magnitude <= investigateStopDistance) { StartSearch(); return true; }

            Quaternion look = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 3f)
            {
                if (WallAhead(toTarget.normalized)) { StartSearch(); return true; } // can't get closer: look from here
                Vector3 next = Vector3.MoveTowards(body.position, target, MoveSpeed * Time.fixedDeltaTime);
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true;
                body.MovePosition(next);
            }
            return true;
        }

        void StartSearch()
        {
            searching = true;
            searchPhase = 0;
            LookAround(-60f, searchSeconds * 0.5f); // look to the left first, then (next phase) to the right
        }

        public void PlaceAt(Vector3 feetPosition, Quaternion rotation)
        {
            Quaternion yaw = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
            fallSpeed = 0f;
            if (body != null)
            {
                // Interpolation would otherwise slide the guard from its old pose for a frame.
                body.interpolation = RigidbodyInterpolation.None;
                body.position = feetPosition;
                body.rotation = yaw;
                restoreInterpolation = true;
            }
            transform.SetPositionAndRotation(feetPosition, yaw);
        }

        /// <summary>The current patrol point, shifted to where the guard woke up (if it was knocked out).</summary>
        public Vector3 PatrolPoint(int i) => patrolPoints[i] + patrolOffset;
        public Vector3 CurrentTarget => patrolPoints != null && patrolPoints.Length > 0 ? PatrolPoint(index) : transform.position;

        // Swallowed (or knocked out): remember where, so the patrol can continue from the new place.
        void OnDisable()
        {
            Noise.Made -= OnNoise;
            if (body == null) return;
            stoppedAt = body.position;
            hasStopped = true;
        }

        /// <summary>
        /// Wake up at a new place and go on with the patrol from there: the same walk (same shape,
        /// same next point), shifted by how far the guard was carried. A guard that wakes up on something
        /// high (a shelf, a pillar) first walks to the nearest edge and gets down to the floor; its patrol
        /// starts from where it lands.
        /// </summary>
        public void ResumeAt(Vector3 feetPosition, Quaternion rotation)
        {
            waitUntil = -1f;
            lookBackUntil = -1f;
            body.isKinematic = true;
            PlaceAt(feetPosition, rotation);
            gettingDown = false;
            if (entryRoute != null) entryIndex = entryRoute.Length; // knocked out on the way in: patrol from here
            if (hasStopped && feetPosition.y > stoppedAt.y + stepHeight)
            {
                gettingDown = true;
                downDir = Vector3.zero;
                clearLeft = 0.5f;
                Debug.Log($"[Area404] {name} woke up {feetPosition.y - stoppedAt.y:0.0}m up and gets down first");
                return;
            }
            ShiftPatrolTo(feetPosition);
        }

        /// <summary>The patrol goes on from here: shifted by how far the guard is from where it was knocked out.</summary>
        void ShiftPatrolTo(Vector3 feetPosition)
        {
            Vector3 shift = hasStopped ? feetPosition - stoppedAt : Vector3.zero;
            shift.y = 0f;
            patrolOffset += shift;
            legStart += shift;
            waitUntil = -1f;
        }

        /// <summary>
        /// Woke up on something high: walk straight to its nearest edge and step off (Fall() takes over).
        /// Once down on the floor, the patrol starts from there. Returns true while getting down.
        /// </summary>
        bool GetDown()
        {
            if (!gettingDown) return false;
            Vector3 pos = body.position;
            if (pos.y <= stoppedAt.y + stepHeight)
            {
                // Down: a few more steps, so it doesn't stand with its back in the shelf.
                if (clearLeft > 0f && downDir != Vector3.zero && !WallAhead(downDir))
                {
                    float stepLength = Mathf.Min(clearLeft, MoveSpeed * Time.fixedDeltaTime);
                    clearLeft -= stepLength;
                    body.MovePosition(pos + downDir * stepLength);
                    return true;
                }
                gettingDown = false;
                ShiftPatrolTo(pos);
                Debug.Log($"[Area404] {name} is down on the floor and patrols from here");
                return false;
            }
            // (Again) after landing on something lower that is still high.
            if (downDir == Vector3.zero || Mathf.Abs(pos.y - downFromY) > stepHeight)
            {
                downFromY = pos.y;
                if (!FindWayDown(pos, out downDir))
                {
                    gettingDown = false;
                    ShiftPatrolTo(pos);
                    Debug.Log($"[Area404] {name} can't get down and patrols from here");
                    return false;
                }
            }

            Quaternion look = Quaternion.LookRotation(downDir, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 3f)
            {
                Vector3 next = pos + downDir * MoveSpeed * Time.fixedDeltaTime;
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true; // past the edge: fall
                body.MovePosition(next);
            }
            return true;
        }

        /// <summary>The direction of the nearest edge the guard can walk to (no wall in between) with ground below it.</summary>
        bool FindWayDown(Vector3 pos, out Vector3 dir)
        {
            dir = Vector3.zero;
            float best = float.MaxValue;
            Vector3 waist = pos + Vector3.up * 0.9f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (float r = 0.1f; r <= 5f && r < best; r += 0.1f)
                {
                    if (Physics.Raycast(waist, d, r + 0.3f, obstacleMask, QueryTriggerInteraction.Ignore)) break; // a wall first
                    Vector3 p = pos + d * r;
                    if (GroundBelow(p, stepHeight, stepHeight, out _)) continue; // still on top
                    if (GroundBelow(p, 0.05f, 200f, out _)) { best = r; dir = d; }
                    break;
                }
            }
            return best < float.MaxValue;
        }

        void FixedUpdate()
        {
            if (restoreInterpolation) { body.interpolation = RigidbodyInterpolation.Interpolate; restoreInterpolation = false; }
            if (type == null) return;
            if (Fall()) return;
            if (GameplayLock.Locked) return; // intro playing: the guard waits
            if (GetDown()) return;
            if (UpdateLookBack()) return;
            if (Investigate()) return;
            if (WalkIn()) return;
            if (patrolPoints == null || patrolPoints.Length == 0) return;

            Vector3 target = PatrolPoint(index);
            target.y = body.position.y;
            Vector3 toTarget = target - body.position;

            if (toTarget.sqrMagnitude < 0.0025f)
            {
                if (waitUntil < 0f) waitUntil = Time.time + type.waitAtPoint;
                if (Time.time >= waitUntil) { NextPoint(); waitUntil = -1f; }
                return;
            }

            // Turn first, then walk, so the cone sweeps visibly before the guard moves on.
            Quaternion look = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 3f)
            {
                if (WallAhead(toTarget.normalized)) { TurnAround(); return; }
                Vector3 next = Vector3.MoveTowards(body.position, target, MoveSpeed * Time.fixedDeltaTime);
                // Follow small steps up and down; past a bigger drop, Fall() takes over next step.
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true; // stepped off an edge
                body.MovePosition(next);
                MaybeSideLook(target);
            }
        }

        /// <summary>
        /// The entry route: walk to each of its points once, in order (turn first, then walk, like the patrol),
        /// then start the patrol from there. Returns true while walking in.
        /// </summary>
        bool WalkIn()
        {
            if (!IsWalkingIn) return false;
            Vector3 target = entryRoute[entryIndex];
            target.y = body.position.y;
            Vector3 toTarget = target - body.position;
            if (toTarget.sqrMagnitude < 0.0025f) { NextEntryPoint(); return true; }

            Quaternion look = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 3f)
            {
                if (WallAhead(toTarget.normalized)) { NextEntryPoint(); return true; } // can't get there: on to the next one
                Vector3 next = Vector3.MoveTowards(body.position, target, MoveSpeed * Time.fixedDeltaTime);
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true;
                body.MovePosition(next);
            }
            return true;
        }

        void NextEntryPoint()
        {
            entryIndex++;
            if (IsWalkingIn) return;
            // In: the patrol starts here, with its first point.
            legStart = body.position;
            sideLookDone = false;
            waitUntil = -1f;
            Debug.Log($"[Area404] {name} is in and starts its patrol");
        }

        /// <summary>The top of the ground under a point, looking from `above` over it down to `below` under it.</summary>
        bool GroundBelow(Vector3 feet, float above, float below, out float groundY)
        {
            groundY = feet.y;
            if (!Physics.Raycast(feet + Vector3.up * above, Vector3.down, out RaycastHit hit, above + below, groundMask, QueryTriggerInteraction.Ignore))
                return false;
            groundY = hit.point.y;
            return true;
        }

        /// <summary>
        /// Gravity: with no ground right under its feet (e.g. it woke up on a high shelf and walked off,
        /// or was spat out in the air) the guard falls until it lands. Returns true while falling.
        /// </summary>
        bool Fall()
        {
            Vector3 pos = body.position;
            if (GroundBelow(pos, stepHeight, 0.05f, out _)) { fallSpeed = 0f; IsFalling = false; return false; }
            // Nothing at all below (outside the level): stay put rather than fall forever.
            if (!GroundBelow(pos, 0.05f, 200f, out float landY)) { fallSpeed = 0f; IsFalling = false; return false; }

            IsFalling = true;
            fallSpeed = Mathf.Min(fallSpeed + gravity * Time.fixedDeltaTime, maxFallSpeed);
            pos.y = Mathf.Max(landY, pos.y - fallSpeed * Time.fixedDeltaTime);
            if (pos.y <= landY) { fallSpeed = 0f; IsFalling = false; }
            body.MovePosition(pos);
            return true;
        }

        float MoveSpeed => type.moveSpeed * (GuardAlert.Current != null ? GuardAlert.Current.SpeedMultiplier : 1f);

        /// <summary>While looking somewhere else (side look or look back) the guard turns and doesn't walk.</summary>
        bool UpdateLookBack()
        {
            if (!IsLookingBack) return false;
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, lookBackRotation, type.turnSpeed * Time.fixedDeltaTime));
            return true;
        }

        /// <summary>
        /// Alert mode: halfway along each leg of the patrol, stop and look to the side (90 degrees by
        /// default, alternating right and left), then turn back and walk on. Same spots every time.
        /// </summary>
        void MaybeSideLook(Vector3 target)
        {
            var alert = GuardAlert.Current;
            if (sideLookDone || alert == null || !alert.IsActive) return;
            Vector3 leg = target - legStart, left = target - body.position;
            leg.y = 0f; left.y = 0f;
            if (leg.sqrMagnitude < 1f || left.sqrMagnitude > leg.sqrMagnitude * 0.25f) return; // not halfway yet
            sideLookDone = true;
            float angle = alert.SideLookAngle;
            if (alert.AlternateSides && legCount % 2 == 1) angle = -angle;
            SideLooks++;
            LookAround(angle, alert.SideLookSeconds);
        }

        /// <summary>Turn around (180 degrees) and look behind for some seconds. Used by alert mode and tests.</summary>
        public void LookBack(float seconds) => LookAround(180f, seconds);

        /// <summary>Stop, turn by `degrees` (positive = right) and look that way for some seconds.</summary>
        public void LookAround(float degrees, float seconds)
        {
            lookBackRotation = Quaternion.Euler(0f, body.rotation.eulerAngles.y + degrees, 0f);
            lookBackUntil = Time.time + seconds;
        }

        void NextPoint()
        {
            legStart = body.position;
            sideLookDone = false;
            legCount++;
            int n = patrolPoints.Length;
            if (n < 2) return;
            if (!pingPong) { index = ((index + step) % n + n) % n; return; }
            if (index + step < 0 || index + step >= n) step = -step;
            index += step;
        }

        /// <summary>A wall (or invisible wall) right in front, at body height? Guards are kinematic and would walk through it.</summary>
        bool WallAhead(Vector3 direction)
        {
            Vector3 origin = body.position + Vector3.up * 0.9f;
            return Physics.Raycast(origin, direction, wallCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Blocked by a wall: walk the patrol the other way, starting back toward the point it came from.</summary>
        void TurnAround()
        {
            int n = patrolPoints.Length;
            if (n < 2)
            {
                // Nowhere else to go: this spot is the new patrol point.
                patrolOffset += body.position - PatrolPoint(index);
                patrolOffset.y = 0f;
                return;
            }
            step = -step;
            if (pingPong && (index + step < 0 || index + step >= n)) step = -step; // at an end: the only way back
            index = ((index + step) % n + n) % n;
            legStart = body.position;
            sideLookDone = false;
            waitUntil = -1f;
            Debug.Log($"[Area404] {name} hit a wall and turned around");
        }

        void Update()
        {
            var gm = GameManager.Instance;
            var loss = LossHandler.Instance;
            if (gm == null || gm.Player == null || loss == null || loss.IsRunning || GameplayLock.Locked) return;
            if (CanSee(gm.Player.transform.position) && !FooledBy(gm.Player))
            {
                Vector3 toPlayer = gm.Player.transform.position - transform.position;
                toPlayer.y = 0f;
                Debug.Log($"[Area404] {name} caught the player at {toPlayer.magnitude:0.0}m");
                if (toPlayer.sqrMagnitude > 0.001f) PlaceAt(transform.position, Quaternion.LookRotation(toPlayer));
                loss.Lose("CAUGHT!", "Back to checkpoint");
                return;
            }

            // Spot unconscious guards lying in view (a GuardAlert in the room turns this into the alert).
            var bodies = UnconsciousBody.All;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                var b = bodies[i];
                if (b == null || b.IsDiscovered || b.gameObject == gameObject) continue;
                // Any part of the body in view is enough (head, middle or feet).
                foreach (var point in b.SightPoints)
                    if (CanSee(point)) { b.MarkDiscovered(this); break; }
            }

            // Notice what the alien broke (shattered tank, smashed crate with the hammer gone...): same alarm.
            var evidence = Evidence.All;
            for (int i = evidence.Count - 1; i >= 0; i--)
            {
                var e = evidence[i];
                if (e == null || e.IsDiscovered || !e.IsActive) continue;
                if (CanSee(e.Point)) e.MarkDiscovered(this);
            }
        }

        /// <summary>True if the player is disguised as a guard of this guard's type.</summary>
        bool FooledBy(PlayerController player)
        {
            var disguise = player.GetComponent<Disguise>();
            return disguise != null && disguise.Fools(this);
        }

        /// <summary>True if a point is inside the cone as drawn on the floor (range, angle, not blocked).</summary>
        public bool CanSee(Vector3 point)
        {
            if (type == null) return false;
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist > ViewRange) return false;
            if (dist < 0.01f) return true;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (Vector3.Angle(forward, flat) > HalfAngle) return false;

            // Up/down limit, like a human eye: high jumps and high shelves near the guard are out of view.
            Vector3 eye = EyePosition;
            float elevation = Mathf.Atan2(point.y - eye.y, dist) * Mathf.Rad2Deg;
            if (elevation > type.lookUpAngle || elevation < -type.lookDownAngle) return false;

            // Blocked along the floor cone (as drawn)...
            if (ViewDistance(flat / dist) < dist) return false;
            // ...and along the straight 3D line from the eyes (e.g. under a shelf, behind a ledge).
            Vector3 toPoint = point - eye;
            float len = toPoint.magnitude;
            return !Physics.Raycast(eye, toPoint / len, len - 0.05f, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>How far the guard sees in a flat direction before something blocks it.</summary>
        public float ViewDistance(Vector3 flatDirection)
        {
            if (Physics.Raycast(EyePosition, flatDirection, out RaycastHit hit, ViewRange, obstacleMask, QueryTriggerInteraction.Ignore))
                return hit.distance;
            return ViewRange;
        }

        void OnDrawGizmos()
        {
            if (entryRoute != null && entryRoute.Length > 0)
            {
                Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
                for (int i = 0; i < entryRoute.Length; i++)
                {
                    Gizmos.DrawWireSphere(entryRoute[i], 0.15f);
                    if (i + 1 < entryRoute.Length) Gizmos.DrawLine(entryRoute[i], entryRoute[i + 1]);
                }
            }
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                Gizmos.DrawWireSphere(patrolPoints[i], 0.2f);
                if (i + 1 < patrolPoints.Length) Gizmos.DrawLine(patrolPoints[i], patrolPoints[i + 1]);
                else if (!pingPong && patrolPoints.Length > 2) Gizmos.DrawLine(patrolPoints[i], patrolPoints[0]);
            }
        }
    }
}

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
    public class Guard : MonoBehaviour, IRoomShiftable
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

        [Header("Seated (e.g. eating lunch)")]
        [Tooltip("Starts the room sitting at its place (a bench, a stool): it doesn't patrol until StandUp() (it still sees).")]
        [SerializeField] bool seatedAtStart;
        [Tooltip("Where it steps to when it stands up (out from the table). Then it walks to its patrol: to the last patrol point, its post from then on.")]
        [SerializeField] Vector3 standSpot;
        [Tooltip("Sitting: how much higher the body is, and how far forward the legs go (under the table).")]
        [SerializeField] float seatLift = 0.12f, legsForward = 0.3f;
        [SerializeField, Min(0.05f)] float standUpSeconds = 0.4f;

        [Header("The alien cat")]
        [Tooltip("With the cat swallowed, guards don't know it's the alien: seeing it doesn't catch it, they chase the annoying cat. Only a touch (this close) catches it.")]
        [SerializeField, Min(0.1f)] float catchReach = 0.9f;
        [Tooltip("Chasing runs this many times faster than walking.")]
        [SerializeField, Min(1f)] float chaseSpeed = 1.5f;
        [Tooltip("Out of sight this long, the guard gives up, looks around where it last saw the cat, then goes back to its patrol.")]
        [SerializeField, Min(0.1f)] float chaseMemory = 2.5f;
        [Tooltip("A guard with no patrol (holding a post, like a door) steps at most this far from its post after a cat.")]
        [SerializeField, Min(0f)] float postLeash = 1.3f;

        Rigidbody body;
        bool investigating, searching, returning;
        System.Collections.Generic.List<Vector3> route; // the way back to its post (corners), after the lunch line
        int routeIndex;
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
        // Where the guard stands when the room starts (or, after getting up from lunch, the end of its patrol).
        Vector3 homePosition;
        Quaternion homeRotation;
        // Where a guard walking back is going: its post, or (with no way back) its patrol or another guard.
        Vector3 returnGoal;
        bool goalIsPost = true;
        bool chasing;
        Vector3 catSeenAt;
        float catSeenTime;
        System.Collections.Generic.List<Vector3> chaseRoute;
        int chaseIndex;
        float chaseRepathAt;
        static float lastShooToast = -100f;
        float chaseStuckSince = -1f;  // can't get any closer to the cat (no way there, or a wall ahead) since then
        float ignoreCatUntil = -1f;   // gave up on a cat it can't reach: leave it alone for a while
        int entryIndex;               // how far along its entry route (walked once, before the patrol)

        /// <summary>True while the guard is falling (it doesn't walk or turn meanwhile).</summary>
        public bool IsFalling { get; private set; }

        public GuardType Type => type;
        /// <summary>True while a guard that woke up on something high walks to its edge to get down (before patrolling).</summary>
        public bool IsGettingDown => gettingDown;
        /// <summary>True while it walks back to its post (after the lunch line, after getting up from lunch).</summary>
        public bool IsReturning => returning;
        /// <summary>True while the guard has left its patrol to check a noise.</summary>
        public bool IsInvestigating => investigating;
        /// <summary>True while the guard runs after the (alien) cat.</summary>
        public bool IsChasing => chasing;
        public Vector3 InvestigatePoint => investigatePoint;
        /// <summary>True while the guard walks its entry route (before its patrol starts).</summary>
        public bool IsWalkingIn => entryRoute != null && entryIndex < entryRoute.Length;
        public float ViewRange => type != null ? type.viewRange * AlertViewMultiplier : 0f;
        /// <summary>True while the guard has stopped to look somewhere else (alert side look, or a look back).</summary>
        public bool IsLookingBack => Time.time < lookBackUntil;
        /// <summary>How many side looks this guard has done (alert mode).</summary>
        public int SideLooks { get; private set; }

        float AlertViewMultiplier => Alert != null ? Alert.ViewRangeMultiplier : 1f;
        /// <summary>The alarm of this guard's own room (several rooms can be loaded at once), or null.</summary>
        public GuardAlert Alert => GuardAlert.For(gameObject.scene);
        public float HalfAngle => type != null ? type.viewAngle * 0.5f : 0f;
        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            legStart = transform.position;
            homePosition = transform.position;
            homeRotation = transform.rotation;
            seatPosition = transform.position;
            seatRotation = transform.rotation;
            if (seatedAtStart) { seated = true; SetSeatPose(true); }
        }

        /// <summary>The room was moved to its place in the facility (before Start): move the way in and the patrol along.</summary>
        public void OnRoomShifted(Vector3 delta)
        {
            if (patrolPoints != null) for (int i = 0; i < patrolPoints.Length; i++) patrolPoints[i] += delta;
            if (entryRoute != null) for (int i = 0; i < entryRoute.Length; i++) entryRoute[i] += delta;
            standSpot += delta;
            legStart += delta;
            homePosition += delta;
            seatPosition += delta;
        }

        // ---------- Sitting (eating lunch): no patrol until it stands up ----------
        bool seated, standing;
        float standT;
        Vector3 standFrom, standGoal;
        Transform[] poseParts;
        Vector3[] posePos;
        Quaternion[] poseRot;

        /// <summary>True while it sits (or is getting up).</summary>
        public bool IsSeated => seated || standing;
        public Vector3 StandSpot => standSpot;

        /// <summary>Sitting pose: the body a little higher (on the bench), the legs forward (under the table).</summary>
        void SetSeatPose(bool sit)
        {
            if (poseParts == null)
            {
                var list = new System.Collections.Generic.List<Transform>();
                foreach (Transform c in transform)
                    if (c.name != "VisionCone") list.Add(c); // the drawn guard (the cone stays on the floor)
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Boot_") || t.name.StartsWith("Leg_") || t.name.StartsWith("Knee_")) list.Add(t);
                poseParts = list.ToArray();
                posePos = new Vector3[poseParts.Length];
                poseRot = new Quaternion[poseParts.Length];
                for (int i = 0; i < poseParts.Length; i++) { posePos[i] = poseParts[i].localPosition; poseRot[i] = poseParts[i].localRotation; }
            }
            for (int i = 0; i < poseParts.Length; i++) poseParts[i].SetLocalPositionAndRotation(posePos[i], poseRot[i]);
            if (!sit) return;
            Vector3 up = Vector3.up, fwd = transform.forward, right = transform.right;
            foreach (var p in poseParts)
            {
                if (p.parent == transform) { p.position += up * seatLift; continue; }
                if (p.name.StartsWith("Leg_")) { p.rotation = Quaternion.AngleAxis(90f, right) * p.rotation; p.position += fwd * legsForward * 0.5f + up * 0.13f; }
                else if (p.name.StartsWith("Knee_")) p.position += fwd * legsForward + up * 0.12f;
                else p.position += fwd * legsForward - up * seatLift; // boots on the floor in front
            }
        }

        /// <summary>Get up from the seat: step out to the stand spot, then walk to the patrol and patrol.</summary>
        public void StandUp()
        {
            if (EndBreak()) return;
            if (!seated) return;
            seated = false;
            standing = true;
            standT = 0f;
            SetSeatPose(false);
            standFrom = body.position;
            standGoal = new Vector3(standSpot.x, body.position.y, standSpot.z);
            Debug.Log($"[Area404] {name} stands up");
        }

        /// <summary>Stand up at once (no step animation).</summary>
        public void StandUpNow()
        {
            if (EndBreak()) { if (standing) { standing = false; PlaceAt(new Vector3(standSpot.x, body.position.y, standSpot.z), body.rotation); } return; }
            if (!seated && !standing) return;
            seated = standing = false;
            SetSeatPose(false);
            PlaceAt(new Vector3(standSpot.x, body.position.y, standSpot.z), body.rotation);
            AfterStandUp();
        }

        bool Seated()
        {
            if (seated) return true;
            if (!standing) return false;
            standT += Time.fixedDeltaTime / standUpSeconds;
            body.MovePosition(Vector3.Lerp(standFrom, standGoal, Mathf.SmoothStep(0f, 1f, standT)));
            if (standT >= 1f) { standing = false; if (!onBreak) AfterStandUp(); }
            return true;
        }

        /// <summary>Its post from now on: the last patrol point, facing the first (it walks there, then patrols);
        /// with no patrol, where it stood up.</summary>
        void AfterStandUp()
        {
            int n = patrolPoints != null ? patrolPoints.Length : 0;
            if (n == 0) { homePosition = body.position; homeRotation = body.rotation; return; }
            homePosition = PatrolPoint(n - 1);
            homePosition.y = body.position.y;
            Vector3 d = PatrolPoint(0) - PatrolPoint(n - 1);
            d.y = 0f;
            homeRotation = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : body.rotation;
            index = 0;
            step = 1;
            waitUntil = -1f;
            returning = true;
            route = null;
            returnGoal = homePosition;
            goalIsPost = true;
        }

        // ---------- A break from lunch (seconds at the counter, a snack, a stretch): then it sits back down ----------
        bool onBreak, sittingBack;
        Vector3 seatPosition;
        Quaternion seatRotation;

        /// <summary>True from <see cref="TakeABreak"/> until it sits back down (or the lunch break is over).</summary>
        public bool IsOnBreak => onBreak;

        /// <summary>
        /// A seated guard gets up, walks to `spot` (around the tables), faces `faceYaw` for `seconds`, walks back and
        /// sits down again. It sees (and catches) the alien all the while, like any guard on its feet.
        /// </summary>
        public void TakeABreak(Vector3 spot, float faceYaw, float seconds)
        {
            if (!seated) return;
            seated = false;
            standing = true;
            standT = 0f;
            SetSeatPose(false);
            standFrom = body.position;
            standGoal = new Vector3(standSpot.x, body.position.y, standSpot.z);
            onBreak = true;
            sittingBack = false;
            summoned = true;
            summonArrived = false;
            summonSpot = spot;
            summonYaw = faceYaw;
            summonSeconds = seconds;
            summonRoute = null;
            returning = false;
            route = null;
            waitUntil = -1f;
            lookBackUntil = -1f;
            Debug.Log($"[Area404] {name} gets up from lunch for a moment");
        }

        /// <summary>Called off a break (the lunch break is over, the horn, a knock-out): it stays up. True if it was on one.</summary>
        bool EndBreak()
        {
            if (!onBreak) return false;
            onBreak = sittingBack = false;
            summoned = summonArrived = false;
            AfterStandUp();
            return true;
        }

        /// <summary>Back at its stand spot after a break: sit down again, as at the start.</summary>
        void SitBackDown()
        {
            onBreak = sittingBack = false;
            returning = false;
            route = null;
            PlaceAt(seatPosition, seatRotation);
            seated = true;
            SetSeatPose(true);
            Debug.Log($"[Area404] {name} sits back down");
        }

        /// <summary>Where the guard started (its post): it goes back here when it wakes up.</summary>
        public Vector3 HomePosition => homePosition;
        public Quaternion HomeRotation => homeRotation;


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
            investigating = searching = gettingDown = returning = chasing = false; // a new (or no) patrol: forget any noise or walk home
            onBreak = sittingBack = false;
        }

        void OnEnable() => Noise.Made += OnNoise;

        /// <summary>
        /// Heard something break: leave the patrol and walk over to look. Only patrolling guards react
        /// (a guard with no patrol stays at its post).
        /// </summary>
        void OnNoise(Vector3 where)
        {
            if (!isActiveAndEnabled || type == null || patrolPoints == null || patrolPoints.Length == 0 || summoned || IsSeated) return;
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
            // Knocked out while eating or while called to the lunch line: that's over. A guard that had been
            // called away (the cafeteria) walks back to its post, around the tables, then patrols on.
            bool wasCalled = summoned || IsSeated;
            if (onBreak) { EndBreak(); seated = standing = false; SetSeatPose(false); }
            if (IsSeated) { seated = standing = false; SetSeatPose(false); AfterStandUp(); }
            summoned = summonArrived = chasing = investigating = searching = returning = false;
            if (wasCalled && feetPosition.y <= homePosition.y + stepHeight)
            {
                waitUntil = -1f;
                lookBackUntil = -1f;
                body.isKinematic = true;
                PlaceAt(feetPosition, rotation);
                gettingDown = false;
                returning = true;
                route = null;
                returnGoal = homePosition;
                goalIsPost = true;
                return;
            }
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

        /// <summary>
        /// Walk back to the post (along a route around walls and pillars), then turn to face the way the
        /// guard faced at the start; the patrol starts over from there. A guard up on something (it woke
        /// on a pillar) first walks straight toward the post until it drops to the floor. With no way
        /// back it gives up and patrols from where it is. Returns true while doing that.
        /// </summary>
        bool ReturnToPost()
        {
            if (!returning) return false;
            float stepLength = MoveSpeed * Time.fixedDeltaTime;
            Vector3 pos = body.position;
            Vector3 flatToHome = returnGoal - pos;
            flatToHome.y = 0f;

            if (flatToHome.magnitude < 0.02f)
            {
                if (sittingBack) { SitBackDown(); return true; }
                if (!goalIsPost) { EndReturn("joined in and patrols from here"); return false; }
                // At the post: face the start direction, then patrol.
                Quaternion face = Quaternion.Euler(0f, homeRotation.eulerAngles.y, 0f);
                Quaternion turned = Quaternion.RotateTowards(body.rotation, face, type.turnSpeed * Time.fixedDeltaTime);
                body.MoveRotation(turned);
                if (Quaternion.Angle(turned, face) < 1f) EndReturn("is back at its post");
                return true;
            }

            Vector3 target;
            if (pos.y > returnGoal.y + stepHeight)
            {
                // Up on something: head for the post until it walks off the edge and lands.
                if (WallAhead(flatToHome.normalized)) { EndReturn("is stuck up high and patrols from here"); return false; }
                target = returnGoal;
            }
            else
            {
                if (route == null)
                {
                    route = GuardPath.FindFrom(pos, returnGoal, obstacleMask, groundMask, 0.35f, 1.7f, stepHeight);
                    routeIndex = 0;
                    if (route == null && JoinOthers(pos)) return true;
                    if (route == null) { EndReturn("can't find a way back and patrols from here"); return false; }
                }
                target = route[routeIndex];
                Vector3 toWaypoint = target - pos;
                toWaypoint.y = 0f;
                if (toWaypoint.magnitude < 0.02f && routeIndex < route.Count - 1) target = route[++routeIndex];
            }

            Vector3 toTarget = target - pos;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f) return true;
            Vector3 dir = toTarget.normalized;
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 3f)
            {
                Vector3 next = pos + dir * Mathf.Min(stepLength, toTarget.magnitude);
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true; // walked off a ledge: fall, then keep going
                body.MovePosition(next);
            }
            return true;
        }

        /// <summary>
        /// No way back to the post: walk instead to the nearest point of its own patrol it can reach, or else
        /// to the nearest other guard (and patrol on from there). Returns true if it found somewhere to go.
        /// </summary>
        bool JoinOthers(Vector3 pos)
        {
            var goals = new System.Collections.Generic.List<Vector3>();
            if (patrolPoints != null)
                for (int i = 0; i < patrolPoints.Length; i++) goals.Add(new Vector3(patrolPoints[i].x, homePosition.y, patrolPoints[i].z));
            int own = goals.Count;
            foreach (var g in FindObjectsByType<Guard>(FindObjectsSortMode.None))
                if (g != this && g.isActiveAndEnabled && g.gameObject.scene == gameObject.scene) goals.Add(g.body != null ? g.body.position : g.transform.position);
            // Own patrol first, nearest first; then the other guards, nearest first.
            int Order(int a, int b)
            {
                bool ownA = a < own, ownB = b < own;
                if (ownA != ownB) return ownA ? -1 : 1;
                return (goals[a] - pos).sqrMagnitude.CompareTo((goals[b] - pos).sqrMagnitude);
            }
            var order = new System.Collections.Generic.List<int>();
            for (int i = 0; i < goals.Count; i++) order.Add(i);
            order.Sort(Order);
            foreach (int i in order)
            {
                var r = GuardPath.FindFrom(pos, goals[i], obstacleMask, groundMask, 0.35f, 1.7f, stepHeight);
                if (r == null) continue;
                // Walk there, then patrol on (the "post" is now that spot).
                route = r;
                routeIndex = 0;
                returnGoal = new Vector3(goals[i].x, homePosition.y, goals[i].z);
                goalIsPost = false;
                Debug.Log($"[Area404] {name} can't get back to its post and walks to {(i < own ? "its patrol" : "another guard")} instead");
                return true;
            }
            return false;
        }

        // ---------- Called somewhere (the lunch horn): walk to a spot, wait there, then back to the post ----------
        bool summoned, summonArrived;
        Vector3 summonSpot;
        float summonYaw, summonSeconds, summonUntil;
        System.Collections.Generic.List<Vector3> summonRoute;
        int summonIndex;
        // Milling around the spot while waiting (the lunch horn): where it heads next, and its stop there.
        Vector2 millSize;
        Vector3 millTarget;
        float millPauseUntil = -1f, millLookYaw;
        bool millWalking;

        /// <summary>True from <see cref="Summon"/> until the guard is done waiting at its spot.</summary>
        public bool IsSummoned => summoned;
        /// <summary>True while it stands at its spot and waits (e.g. in the lunch line).</summary>
        public bool IsWaitingAtSpot => summoned && summonArrived;
        public Vector3 SummonSpot => summonSpot;

        /// <summary>
        /// Leave the patrol, walk to `spot` (around tables and walls), face `faceYaw`, wait there `seconds`,
        /// then walk back to the post and patrol on. Every guard answers, also one that stands at a post.
        /// </summary>
        public void Summon(Vector3 spot, float faceYaw, float seconds) => Summon(spot, faceYaw, seconds, Vector2.zero);

        /// <summary>Like <see cref="Summon(Vector3, float, float)"/>, but while it waits it mills around the spot (a few
        /// steps, a stop, a look around), at most `mill.x` across and `mill.y` front to back (in the spot's facing).</summary>
        public void Summon(Vector3 spot, float faceYaw, float seconds, Vector2 mill)
        {
            millSize = mill;
            millTarget = spot;
            millPauseUntil = -1f;
            millWalking = false;
            millLookYaw = faceYaw;
            StandUpNow(); // a guard still eating (or up for a moment) jumps up
            summoned = true;
            summonArrived = false;
            summonSpot = spot;
            summonYaw = faceYaw;
            summonSeconds = seconds;
            summonRoute = null;
            chasing = false;
            investigating = searching = returning = false;
            route = null;
            waitUntil = -1f;
            lookBackUntil = -1f;
            Debug.Log($"[Area404] {name} was called to {spot}");
        }

        bool Summoned()
        {
            if (!summoned) return false;
            Vector3 pos = body.position;
            if (summonArrived)
            {
                if (Time.time < summonUntil)
                {
                    if (millSize.x > 0f || millSize.y > 0f) Mill(pos);
                    else body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.Euler(0f, summonYaw, 0f), type.turnSpeed * Time.fixedDeltaTime));
                    return true;
                }
                // Done waiting: back to the post (like after waking up, but calm); from a break, back to its seat.
                summoned = summonArrived = false;
                returning = true;
                route = null;
                sittingBack = onBreak;
                returnGoal = onBreak ? new Vector3(standSpot.x, pos.y, standSpot.z) : homePosition;
                goalIsPost = true;
                Debug.Log($"[Area404] {name} is done waiting and walks back to its post");
                return false;
            }

            Vector3 goal = new Vector3(summonSpot.x, pos.y, summonSpot.z);
            if (summonRoute == null)
            {
                summonRoute = GuardPath.FindFrom(pos, goal, obstacleMask, groundMask, 0.35f, 1.7f, stepHeight)
                              ?? new System.Collections.Generic.List<Vector3> { goal };
                summonIndex = 0;
            }
            Vector3 target = summonRoute[summonIndex];
            Vector3 toTarget = target - pos;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.02f)
            {
                if (summonIndex < summonRoute.Count - 1) { summonIndex++; return true; }
                summonArrived = true;
                millPauseUntil = Time.time + 1f;
                summonUntil = Time.time + summonSeconds;
                Debug.Log($"[Area404] {name} is waiting at its spot");
                return true;
            }
            Vector3 dir = toTarget.normalized;
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 3f)
            {
                Vector3 next = pos + dir * Mathf.Min(MoveSpeed * Time.fixedDeltaTime, toTarget.magnitude);
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true;
                body.MovePosition(next);
            }
            return true;
        }

        /// <summary>Waiting at its spot without standing to attention: a few slow steps to somewhere close by, a stop
        /// with a look around (mostly toward where it was told to face), then somewhere else.</summary>
        void Mill(Vector3 pos)
        {
            if (!millWalking)
            {
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.Euler(0f, millLookYaw, 0f), type.turnSpeed * 0.6f * Time.fixedDeltaTime));
                if (Time.time < millPauseUntil) return;
                // Somewhere else around the spot (not right where it stands), in the spot's own axes.
                Quaternion axes = Quaternion.Euler(0f, summonYaw, 0f);
                Vector3 next = pos;
                for (int i = 0; i < 6 && (next - pos).sqrMagnitude < 0.25f * 0.25f; i++)
                    next = summonSpot + axes * new Vector3(Random.Range(-millSize.x, millSize.x), 0f, Random.Range(-millSize.y, millSize.y));
                next.y = pos.y;
                Vector3 path = next - pos;
                path.y = 0f;
                if (path.magnitude < 0.1f || Physics.Raycast(pos + Vector3.up * 0.9f, path.normalized, path.magnitude + 0.35f, obstacleMask, QueryTriggerInteraction.Ignore))
                {
                    millPauseUntil = Time.time + 0.5f;
                    return;
                }
                millTarget = next;
                millWalking = true;
            }
            Vector3 to = millTarget - pos;
            to.y = 0f;
            if (to.magnitude < 0.03f)
            {
                millWalking = false;
                millPauseUntil = Time.time + Random.Range(0.8f, 2.2f);
                millLookYaw = summonYaw + Random.Range(-80f, 80f);
                return;
            }
            Vector3 dir = to.normalized;
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 20f)
                body.MovePosition(pos + dir * Mathf.Min(MoveSpeed * 0.5f * Time.fixedDeltaTime, to.magnitude));
        }

        void EndReturn(string what)
        {
            returning = false;
            route = null;
            legStart = body.position;
            sideLookDone = false;
            waitUntil = -1f;
            Debug.Log($"[Area404] {name} {what}");
        }

        void FixedUpdate()
        {
            if (restoreInterpolation) { body.interpolation = RigidbodyInterpolation.Interpolate; restoreInterpolation = false; }
            if (type == null) return;
            if (Fall()) return;
            if (GameplayLock.Locked) return; // intro playing: the guard waits
            if (GetDown()) return;
            if (Seated()) return;
            if (UpdateLookBack()) return;
            if (Summoned()) return;
            if (Chase()) return;
            if (Investigate()) return;
            if (ReturnToPost()) return;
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

        float MoveSpeed => type.moveSpeed * (Alert != null ? Alert.SpeedMultiplier : 1f);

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
            var alert = Alert;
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
            if (PlayerIsCat(gm.Player))
            {
                // The guards don't know the cat is the alien: only grabbing it catches it.
                Vector3 cat = gm.Player.transform.position;
                if (Touches(cat))
                {
                    Vector3 toCat = cat - transform.position;
                    toCat.y = 0f;
                    Debug.Log($"[Area404] {name} grabbed the cat");
                    if (toCat.sqrMagnitude > 0.001f) PlaceAt(transform.position, Quaternion.LookRotation(toCat));
                    loss.Lose("CAUGHT!", "Back to checkpoint");
                    return;
                }
                if (!IsSeated && !summoned && Time.time >= ignoreCatUntil && CanSee(cat)) SpotCat(cat);
            }
            else if (CanSee(gm.Player.transform.position) && !FooledBy(gm.Player))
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

        /// <summary>True while the alien has the cat in its belly (and looks like a cat).</summary>
        public static bool PlayerIsCat(PlayerController player)
        {
            var s = player != null ? player.GetComponent<Swallower>() : null;
            return s != null && s.Held != null && s.Held.Power == PowerType.Cat;
        }

        /// <summary>Close enough to grab (at about the same height: not up on a rail or a counter).</summary>
        bool Touches(Vector3 point)
        {
            Vector3 d = point - transform.position;
            if (d.y < -0.6f || d.y > 1.5f) return false;
            d.y = 0f;
            return d.magnitude <= catchReach;
        }

        void SpotCat(Vector3 where)
        {
            if (!chasing)
            {
                chasing = true;
                chaseRoute = null;
                chaseStuckSince = -1f;
                investigating = searching = returning = false;
                route = null;
                waitUntil = -1f;
                lookBackUntil = -1f;
                Debug.Log($"[Area404] {name} sees a cat and chases it");
                if (Time.time - lastShooToast > 6f && SwallowHUD.Instance != null)
                {
                    lastShooToast = Time.time;
                    SwallowHUD.Instance.Toast("\"Hey! Shoo, cat!\" A guard is after the cat");
                }
            }
            catSeenAt = where;
            catSeenTime = Time.time;
        }

        /// <summary>Run to where the cat was last seen (around tables). Returns true while chasing.</summary>
        bool Chase()
        {
            if (!chasing) return false;
            Vector3 pos = body.position;
            bool holdsPost = patrolPoints == null || patrolPoints.Length == 0;
            var gm = GameManager.Instance;
            bool stillCat = gm != null && PlayerIsCat(gm.Player);
            if (!stillCat || Time.time - catSeenTime > chaseMemory) { EndChase(holdsPost, "lost the cat"); return false; }
            // Can't get any closer for a while (it's up somewhere, or behind a wall): give up and leave it be.
            if (chaseStuckSince >= 0f && Time.time - chaseStuckSince > 2f)
            {
                ignoreCatUntil = Time.time + 4f;
                EndChase(holdsPost, "can't get to the cat and gives up");
                return false;
            }

            Vector3 goal = new Vector3(catSeenAt.x, pos.y, catSeenAt.z);
            if (holdsPost)
            {
                Vector3 home = new Vector3(homePosition.x, pos.y, homePosition.z);
                Vector3 off = goal - home;
                if (off.magnitude > postLeash) goal = home + off.normalized * postLeash;
            }
            if (chaseRoute == null || Time.time >= chaseRepathAt)
            {
                chaseRoute = RouteNear(pos, goal, holdsPost);
                chaseIndex = 0;
                chaseRepathAt = Time.time + (chaseRoute != null ? 0.35f : 1f);
            }
            if (chaseRoute == null) { GlareAtCat(pos); return true; } // no way there: never walk through walls
            Vector3 target = chaseRoute[chaseIndex];
            Vector3 toTarget = target - pos;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.05f)
            {
                if (chaseIndex < chaseRoute.Count - 1) { chaseIndex++; return true; }
                // There (as close as it gets): face the cat, it may be up somewhere out of reach.
                GlareAtCat(pos);
                return true;
            }
            Vector3 dir = toTarget.normalized;
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion rot = Quaternion.RotateTowards(body.rotation, look, type.turnSpeed * 2f * Time.fixedDeltaTime);
            body.MoveRotation(rot);
            if (Quaternion.Angle(rot, look) < 50f)
            {
                float stepLen = Mathf.Min(MoveSpeed * chaseSpeed * Time.fixedDeltaTime, toTarget.magnitude);
                // Never into a wall (guards are kinematic: nothing else would stop them).
                if (Physics.Raycast(pos + Vector3.up * 0.9f, dir, stepLen + 0.3f, obstacleMask, QueryTriggerInteraction.Ignore))
                {
                    chaseRoute = null;
                    if (chaseStuckSince < 0f) chaseStuckSince = Time.time;
                    return true;
                }
                chaseStuckSince = -1f;
                Vector3 next = pos + dir * stepLen;
                if (GroundBelow(next, stepHeight, stepHeight, out float groundY)) next.y = groundY;
                else IsFalling = true;
                body.MovePosition(next);
            }
            return true;
        }

        /// <summary>Stand and face the cat; counts as not getting any closer.</summary>
        void GlareAtCat(Vector3 pos)
        {
            Vector3 toCat = catSeenAt - pos;
            toCat.y = 0f;
            if (toCat.sqrMagnitude > 0.01f)
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(toCat), type.turnSpeed * 2f * Time.fixedDeltaTime));
            // Standing here (as close as it gets, or no way there) without grabbing the cat: it is out of reach.
            if (chaseStuckSince < 0f) chaseStuckSince = Time.time;
        }

        /// <summary>
        /// A walking route to the cat, or (when the spot under it can't be walked to: it's up on furniture, or a
        /// post guard's reach ends inside a wall) to the nearest spot around it that can. A guard holding a post
        /// only goes to spots near its post. Null if there is no way.
        /// </summary>
        System.Collections.Generic.List<Vector3> RouteNear(Vector3 pos, Vector3 goal, bool holdsPost)
        {
            var r = GuardPath.FindFrom(pos, goal, obstacleMask, groundMask, 0.35f, 1.7f, stepHeight);
            if (r != null) return r;
            Vector3 home = new Vector3(homePosition.x, pos.y, homePosition.z);
            for (float ring = 0.6f; ring <= 2.41f; ring += 0.6f)
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    Vector3 p = goal + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring;
                    if (holdsPost && (p - home).magnitude > postLeash + 0.3f) continue;
                    r = GuardPath.Find(pos, p, obstacleMask, groundMask, 0.35f, 1.7f, stepHeight);
                    if (r != null) return r;
                }
            }
            return null;
        }

        void EndChase(bool holdsPost, string why)
        {
            chasing = false;
            chaseRoute = null;
            chaseStuckSince = -1f;
            route = null;
            waitUntil = -1f;
            if (holdsPost) { returning = true; returnGoal = homePosition; goalIsPost = true; }
            else { investigating = true; searching = false; searchPhase = 0; investigatePoint = catSeenAt; }
            Debug.Log($"[Area404] {name} {why}");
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
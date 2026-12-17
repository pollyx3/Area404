using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The cafeteria's cat (swallow it for the cat power). When the room starts it leaps up onto the ceiling rail,
    /// so the player sees that only a cat gets up there; then it jumps down and wanders around the kitchen and the
    /// lunch line, stopping here and there. It's skittish: when the alien comes close it bolts away (faster than the
    /// alien runs) to the far side, then sits down for a moment to catch its breath. That's the moment to grab it,
    /// or corner it where it has nowhere to run.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KitchenCat : MonoBehaviour, IRoomShiftable
    {
        public enum State { Waiting, JumpingUp, OnRail, JumpingDown, Walking, Pausing, Fleeing, Resting, Cornered, Dropped }

        [Header("The leap at the start")]
        [Tooltip("Where it lands up on the ceiling rail (on top of it).")]
        [SerializeField] Vector3 railSpot;
        [Tooltip("Where it lands back on the floor.")]
        [SerializeField] Vector3 landSpot;
        [SerializeField, Min(0f)] float leapAfter = 1.2f;
        [SerializeField, Min(0f)] float railSeconds = 4f;
        [SerializeField, Min(0.1f)] float leapSeconds = 0.8f;
        [SerializeField] string leapMessage = "The cat leaps up onto the ceiling rail. Only a cat jumps that high!";

        [Header("Wandering")]
        [Tooltip("The spots it wanders between (on the floor).")]
        [SerializeField] Vector3[] spots = new Vector3[0];
        [SerializeField, Min(0.1f)] float walkSpeed = 1.5f;
        [Tooltip("How long it stops at a spot (random, x to y seconds).")]
        [SerializeField] Vector2 pauseSeconds = new Vector2(1.5f, 3.5f);

        [Header("Skittish")]
        [Tooltip("The alien this close (and not up high above it): it bolts.")]
        [SerializeField, Min(0.5f)] float fleeRadius = 2.8f;
        [Tooltip("Running away: faster than the alien.")]
        [SerializeField, Min(0.1f)] float runSpeed = 6.5f;
        [Tooltip("After a dash it sits to catch its breath this long (it doesn't run meanwhile).")]
        [SerializeField, Min(0f)] float restSeconds = 1.8f;
        [Tooltip("Cornered, it darts past the alien if it can keep at least this far from it.")]
        [SerializeField, Min(0f)] float dodgeGap = 1.0f;

        [Header("Look")]
        [SerializeField] Transform[] legs = new Transform[0]; // front left, front right, back left, back right
        [SerializeField] Transform tail;
        [SerializeField] Transform model;

        [SerializeField] LayerMask obstacleMask = (1 << 6) | (1 << 2);
        [SerializeField] LayerMask groundMask = 1 << 6;

        public State Current => state;
        /// <summary>Times it ran away from the alien.</summary>
        public int Dashes { get; private set; }
        public bool OnTheRail => state == State.OnRail;
        public bool HasBeenOnTheRail { get; private set; }
        /// <summary>True while it can't run: it sits catching its breath, or it's cornered.</summary>
        public bool IsCatchable => state == State.Resting || state == State.Cornered;
        public Vector3 RailSpot => railSpot;
        public IReadOnlyList<Vector3> Spots => spots;

        State state = State.Waiting;
        Rigidbody body;
        float stateTime, until;
        Vector3 leapFrom, leapTo;
        float leapHeight;
        List<Vector3> route;
        int routeIndex;
        int spotIndex = -1;
        float speed;
        float gait;
        Vector3[] legRest;
        Quaternion tailRest;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (legs != null)
            {
                legRest = new Vector3[legs.Length];
                for (int i = 0; i < legs.Length; i++) if (legs[i] != null) legRest[i] = legs[i].localPosition;
            }
            if (tail != null) tailRest = tail.localRotation;
        }

        /// <summary>The room was moved to its place in the facility: move the spots along.</summary>
        public void OnRoomShifted(Vector3 delta)
        {
            railSpot += delta;
            landSpot += delta;
            if (spots != null) for (int i = 0; i < spots.Length; i++) spots[i] += delta;
        }

        /// <summary>Skip the leap at the start: it's on the floor (at `at`, or its landing spot) and wanders. For tests.</summary>
        public void SkipIntro(Vector3? at = null)
        {
            HasBeenOnTheRail = true;
            Place(at ?? landSpot, transform.rotation);
            Enter(State.Pausing);
            until = Time.time + 0.5f;
        }

        /// <summary>Stop wandering and running (it sits where it is). For tests.</summary>
        public void Freeze() { Enter(State.Resting); until = float.MaxValue; }

        void Enter(State s)
        {
            state = s;
            stateTime = 0f;
            route = null;
        }

        void Place(Vector3 pos, Quaternion rot)
        {
            var interp = body.interpolation;
            body.interpolation = RigidbodyInterpolation.None;
            body.position = pos;
            body.rotation = rot;
            transform.SetPositionAndRotation(pos, rot);
            body.interpolation = interp;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            stateTime += dt;
            speed = 0f;
            // Spat back out (it was swallowed): a ball of fur tumbling on the floor for a moment, then it gets up.
            if (!body.isKinematic && state != State.Dropped) Enter(State.Dropped);
            Vector3 alien = AlienPosition(out bool hasAlien);
            switch (state)
            {
                case State.Waiting:
                    if (GameplayLock.Locked) { stateTime = 0f; break; }
                    if (hasAlien) Face(alien - body.position, 360f);
                    if (stateTime >= leapAfter) StartLeap(railSpot, State.JumpingUp, 2.2f);
                    break;
                case State.JumpingUp:
                case State.JumpingDown:
                    Leap();
                    break;
                case State.OnRail:
                    if (hasAlien) Face(alien - body.position, 200f);
                    if (stateTime >= railSeconds) StartLeap(landSpot, State.JumpingDown, 0.6f);
                    break;
                case State.Pausing:
                    if (Spooked(alien, hasAlien)) break;
                    if (Time.time >= until) PickNextSpot();
                    break;
                case State.Walking:
                    if (Spooked(alien, hasAlien)) break;
                    if (FollowRoute(walkSpeed)) { Enter(State.Pausing); until = Time.time + Random.Range(pauseSeconds.x, pauseSeconds.y); }
                    break;
                case State.Fleeing:
                    if (FollowRoute(runSpeed)) { Enter(State.Resting); until = Time.time + restSeconds; }
                    break;
                case State.Resting:
                    if (hasAlien) Face(alien - body.position, 180f);
                    if (Time.time >= until && !Spooked(alien, hasAlien)) { Enter(State.Pausing); until = Time.time + 0.3f; }
                    break;
                case State.Cornered:
                    // Nowhere to run: it stays put (hissing) until the alien steps back, or grabs it.
                    if (hasAlien) Face(alien - body.position, 300f);
                    if (stateTime > 0.6f && (!hasAlien || Flat(alien - body.position) > fleeRadius + 0.5f)) { Enter(State.Pausing); until = Time.time + 0.5f; }
                    else if (stateTime > 1.5f) { Enter(State.Pausing); until = 0f; Spooked(alien, hasAlien); }
                    break;
                case State.Dropped:
                    if (!body.isKinematic && stateTime < 0.8f) break;
                    if (!body.isKinematic)
                    {
                        body.isKinematic = true;
                        Vector3 f = transform.forward;
                        f.y = 0f;
                        Vector3 p = body.position;
                        if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, groundMask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                        Place(p, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward));
                    }
                    Enter(State.Pausing);
                    until = 0f;
                    Spooked(alien, hasAlien);
                    break;
            }
            Animate(dt);
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        Vector3 AlienPosition(out bool has)
        {
            var gm = GameManager.Instance;
            has = gm != null && gm.Player != null && gm.Player.isActiveAndEnabled;
            return has ? gm.Player.transform.position : Vector3.zero;
        }

        /// <summary>The alien came too close: bolt to the spot farthest from it (not past it). Returns true if it reacted.</summary>
        bool Spooked(Vector3 alien, bool hasAlien)
        {
            if (!hasAlien) return false;
            Vector3 pos = body.position;
            if (Flat(alien - pos) > fleeRadius || Mathf.Abs(alien.y - pos.y) > 1.6f) return false;
            Vector3 away = pos - alien;
            away.y = 0f;
            var order = new List<int>();
            for (int i = 0; i < spots.Length; i++) order.Add(i);
            order.Sort((a, b) => Flat(spots[b] - alien).CompareTo(Flat(spots[a] - alien)));
            // First away from the alien; with nowhere to go that way (a corner), it darts past it, just out of reach.
            for (int pass = 0; pass < 2; pass++)
            foreach (int i in order)
            {
                Vector3 s = new Vector3(spots[i].x, pos.y, spots[i].z);
                Vector3 to = s - pos;
                to.y = 0f;
                if (to.magnitude < 2f || Flat(s - alien) < (pass == 0 ? Flat(pos - alien) + 1.5f : 3.5f)) continue; // not far enough
                if (pass == 0 && Vector3.Angle(to, away) > 75f) continue; // not past the alien (yet)
                var r = FindRoute(pos, s);
                if (r == null || RoutePassesNear(pos, r, alien, pass == 0 ? 1.3f : dodgeGap)) continue;
                route = r;
                routeIndex = 0;
                spotIndex = i;
                state = State.Fleeing;
                stateTime = 0f;
                Dashes++;
                Debug.Log($"[Area404] The cat bolts away from the alien to {s}");
                return true;
            }
            if (state != State.Cornered)
            {
                Enter(State.Cornered);
                Debug.Log("[Area404] The cat is cornered");
            }
            return true;
        }

        bool RoutePassesNear(Vector3 from, List<Vector3> r, Vector3 alien, float gap)
        {
            Vector3 a = from;
            foreach (var b in r)
            {
                Vector3 ab = b - a, aa = alien - a;
                ab.y = aa.y = 0f;
                float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(aa, ab) / ab.sqrMagnitude) : 0f;
                if (Flat(alien - (a + ab * t)) < gap) return true;
                a = b;
            }
            return false;
        }

        void PickNextSpot()
        {
            Vector3 pos = body.position;
            for (int tries = 0; tries < 6 && spots.Length > 1; tries++)
            {
                int i = Random.Range(0, spots.Length);
                if (i == spotIndex) continue;
                Vector3 s = new Vector3(spots[i].x, pos.y, spots[i].z);
                if (Flat(s - pos) > 8f) continue; // not across the whole room at once
                var r = FindRoute(pos, s);
                if (r == null) continue;
                route = r;
                routeIndex = 0;
                spotIndex = i;
                state = State.Walking;
                stateTime = 0f;
                return;
            }
            until = Time.time + 0.5f; // nowhere this time: try again soon
        }

        List<Vector3> FindRoute(Vector3 from, Vector3 to) =>
            GuardPath.Find(from, to, obstacleMask, groundMask, 0.22f, 0.8f, 0.1f);

        /// <summary>Walk (or run) along the route. True when it got to the end.</summary>
        bool FollowRoute(float v)
        {
            if (route == null || route.Count == 0) return true;
            Vector3 pos = body.position;
            Vector3 target = route[routeIndex];
            Vector3 to = target - pos;
            to.y = 0f;
            if (to.magnitude < 0.03f)
            {
                if (routeIndex >= route.Count - 1) return true;
                routeIndex++;
                return false;
            }
            Vector3 dir = to.normalized;
            Face(dir, v > walkSpeed ? 900f : 400f);
            float stepLen = Mathf.Min(v * Time.fixedDeltaTime, to.magnitude);
            if (Physics.Raycast(pos + Vector3.up * 0.25f, dir, stepLen + 0.2f, obstacleMask, QueryTriggerInteraction.Ignore))
                return true; // something in the way after all: stop here
            Vector3 next = pos + dir * stepLen;
            if (Physics.Raycast(next + Vector3.up * 0.3f, Vector3.down, out var hit, 0.6f, groundMask, QueryTriggerInteraction.Ignore)) next.y = hit.point.y;
            body.MovePosition(next);
            speed = v;
            return false;
        }

        void Face(Vector3 dir, float degPerSec)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(dir), degPerSec * Time.fixedDeltaTime));
        }

        void StartLeap(Vector3 to, State s, float height)
        {
            leapFrom = body.position;
            leapTo = to;
            leapHeight = height;
            Enter(s);
            Debug.Log($"[Area404] The cat leaps {(s == State.JumpingUp ? "up onto the rail" : "down")}");
        }

        void Leap()
        {
            float t = Mathf.Clamp01(stateTime / leapSeconds);
            Vector3 p = Vector3.Lerp(leapFrom, leapTo, t);
            float top = Mathf.Max(leapFrom.y, leapTo.y) + leapHeight * 0.35f;
            // A parabola through both ends that rises to `top`.
            float a = leapFrom.y, b = leapTo.y;
            float mid = top;
            p.y = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * (2 * mid - 0.5f * (a + b)) + t * t * b;
            Face(leapTo - leapFrom, 720f);
            body.MovePosition(p);
            speed = 3f;
            if (t < 1f) return;
            if (state == State.JumpingUp)
            {
                Enter(State.OnRail);
                HasBeenOnTheRail = true;
                if (SwallowHUD.Instance != null && !string.IsNullOrEmpty(leapMessage)) SwallowHUD.Instance.Toast(leapMessage);
            }
            else
            {
                Enter(State.Pausing);
                until = Time.time + 0.8f;
            }
        }

        /// <summary>Trots (legs step in diagonal pairs, a little bob), the tail sways; sitting, it breathes.</summary>
        void Animate(float dt)
        {
            if (speed > 0.01f) gait += dt * speed * 7f;
            float swing = speed > 0.01f ? 1f : 0f;
            if (legs != null && legRest != null)
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    float ph = gait + ((i == 0 || i == 3) ? 0f : Mathf.PI);
                    float lift = Mathf.Max(0f, Mathf.Sin(ph)) * 0.06f * swing;
                    float fwd = Mathf.Cos(ph) * 0.06f * swing;
                    legs[i].localPosition = legRest[i] + new Vector3(0f, lift, fwd);
                }
            if (model != null)
            {
                bool resting = state == State.Resting || state == State.Pausing || state == State.OnRail || state == State.Waiting;
                float bob = speed > 0.01f ? Mathf.Abs(Mathf.Sin(gait)) * 0.03f : 0f;
                float breathe = resting ? 1f + Mathf.Sin(Time.time * (state == State.Resting ? 9f : 2.5f)) * (state == State.Resting ? 0.04f : 0.015f) : 1f;
                model.localPosition = new Vector3(0f, bob, 0f);
                model.localScale = new Vector3(1f, breathe, 1f);
            }
            if (tail != null)
            {
                float wag = state == State.Cornered ? Mathf.Sin(Time.time * 14f) * 25f : Mathf.Sin(Time.time * (speed > 2f ? 10f : 3f)) * 15f;
                tail.localRotation = tailRest * Quaternion.Euler(0f, wag, 0f);
            }
        }
    }
}

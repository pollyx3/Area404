using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A security camera on a wall (Room_05). It sees like a guard that can't walk: a flat cone on the
    /// floor in front of it, cut short by walls and pillars, and the player in that cone is caught just as a
    /// guard would catch it. The camera turns from side to side in its own pattern (how far, how fast, how long
    /// it stops at each end, where in the pattern it starts), always the same, so the player can learn it.
    /// Cameras don't fall for a guard disguise. <see cref="ShutDown"/> switches it off for good (cone gone,
    /// light off, the head droops).
    /// Put it on the mount point (on the wall, at the camera's height), with its forward (blue arrow) pointing
    /// into the room: that is the middle of the sweep.
    /// </summary>
    public class SecurityCamera : MonoBehaviour, IRoomShiftable
    {
        static readonly List<SecurityCamera> all = new List<SecurityCamera>();
        public static IReadOnlyList<SecurityCamera> All => all;

        [Header("Parts")]
        [Tooltip("The part that turns (the camera head). Its rotation is set every frame.")]
        [SerializeField] Transform head;
        [Tooltip("The floor cone: an object with a MeshFilter and MeshRenderer (the VisionCone material). Rebuilt every frame.")]
        [SerializeField] MeshFilter cone;
        [Tooltip("The little status light: blinks red while on, goes dark when the camera is shut down.")]
        [SerializeField] Renderer statusLight;

        [Header("Sight")]
        [Tooltip("How far the cone reaches along the floor (meters).")]
        [SerializeField, Min(0.5f)] float viewRange = 8f;
        [Tooltip("Full width of the cone in degrees.")]
        [SerializeField, Range(10f, 170f)] float viewAngle = 50f;
        [Tooltip("The cone starts this far out from the wall (meters), in front of the camera.")]
        [SerializeField, Min(0f)] float floorOffset = 0.3f;
        [Tooltip("Things at least this tall (meters) block the cone (walls, pillars, racks). Lower things don't.")]
        [SerializeField, Min(0.1f)] float sightHeight = 1.2f;
        [Tooltip("What blocks the view: Ground (walls, pillars) and Ignore Raycast (invisible walls). Triggers never block.")]
        [SerializeField] LayerMask obstacleMask = (1 << 6) | (1 << 2);

        [Header("Sweep pattern (each camera its own)")]
        [Tooltip("How far it turns to each side of the middle, in degrees (positive = to the camera's right).")]
        [SerializeField, Range(0f, 90f)] float sweepAngle = 45f;
        [Tooltip("Turning speed in degrees per second (on average: it eases in and out at the ends).")]
        [SerializeField, Min(1f)] float turnSpeed = 30f;
        [Tooltip("Seconds it stops when turned all the way to its left.")]
        [SerializeField, Min(0f)] float pauseLeft = 1f;
        [Tooltip("Seconds it stops when turned all the way to its right.")]
        [SerializeField, Min(0f)] float pauseRight = 1f;
        [Tooltip("Where in its pattern it starts, in seconds (0 = at the start of the stop on the left).")]
        [SerializeField, Min(0f)] float startTime;

        [Header("Look")]
        [SerializeField] Color coneColor = new Color(0.35f, 0.78f, 1f, 0.3f);
        [SerializeField] Color lightOnColor = new Color(1f, 0.1f, 0.08f);
        [SerializeField] Color lightOffColor = new Color(0.15f, 0.15f, 0.17f);
        [Tooltip("How fast the status light blinks while on (blinks per second).")]
        [SerializeField, Min(0f)] float blinksPerSecond = 1.2f;
        [Tooltip("How far the head tilts down, in degrees, while on.")]
        [SerializeField, Range(0f, 60f)] float tilt = 25f;
        [Tooltip("How far the head droops, in degrees, once shut down.")]
        [SerializeField, Range(0f, 90f)] float droopTilt = 60f;
        [SerializeField, Range(4, 64)] int segments = 32;

        [Header("Caught")]
        [SerializeField] string caughtTitle = "CAUGHT!";
        [SerializeField] string caughtSubtitle = "A security camera spotted you";

        float patternTime;
        float yaw;            // degrees from the middle of the sweep, positive = right
        float currentTilt;
        Mesh mesh;
        Vector3[] vertices;
        MaterialPropertyBlock block;

        /// <summary>True while the camera watches (false once shut down).</summary>
        public bool IsOn { get; private set; } = true;
        public float ViewRange => viewRange;
        public float HalfAngle => viewAngle * 0.5f;
        public float SweepAngle => sweepAngle;
        /// <summary>Degrees the camera is turned away from the middle of its sweep right now (positive = to its right).</summary>
        public float Yaw => yaw;
        /// <summary>One full cycle of the pattern, in seconds (left stop, turn right, right stop, turn back).</summary>
        public float Period => 2f * TravelSeconds + pauseLeft + pauseRight;
        float TravelSeconds => sweepAngle <= 0f ? 0f : 2f * sweepAngle / turnSpeed;

        /// <summary>The direction the camera looks right now, flat on the floor.</summary>
        public Vector3 Facing => Quaternion.Euler(0f, yaw, 0f) * Flat(transform.forward);
        /// <summary>Where the cone starts, on the floor.</summary>
        public Vector3 FloorOrigin
        {
            get
            {
                Vector3 p = transform.position + Flat(transform.forward) * floorOffset;
                p.y = 0f;
                return p;
            }
        }
        Vector3 SightOrigin => FloorOrigin + Vector3.up * sightHeight;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            currentTilt = tilt;
            patternTime = startTime;
            yaw = YawAt(patternTime);
            if (cone != null)
            {
                mesh = new Mesh { name = "CameraCone" };
                mesh.MarkDynamic();
                cone.sharedMesh = mesh;
                vertices = new Vector3[segments + 2];
                var tris = new int[segments * 3];
                for (int i = 0; i < segments; i++) { tris[i * 3] = 0; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = i + 2; }
                mesh.vertices = vertices;
                mesh.triangles = tris;
                var r = cone.GetComponent<Renderer>();
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", coneColor);
                r.SetPropertyBlock(block);
            }
            ApplyHead();
        }

        /// <summary>
        /// The room was moved to its place in the facility. It may stand still (frozen) until the player walks in, so
        /// draw the cone now: the player sees it from the room before.
        /// </summary>
        public void OnRoomShifted(Vector3 delta)
        {
            Physics.SyncTransforms();
            if (IsOn) RebuildCone();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>
        /// The sweep: stop at the left, turn to the right, stop at the right, turn back to the left. The turns
        /// ease in and out. Same every time.
        /// </summary>
        public float YawAt(float time)
        {
            if (sweepAngle <= 0f) return 0f;
            float period = Period;
            float t = period > 0f ? Mathf.Repeat(time, period) : 0f;
            float travel = TravelSeconds;
            if (t < pauseLeft) return -sweepAngle;
            t -= pauseLeft;
            if (t < travel) return Mathf.Lerp(-sweepAngle, sweepAngle, Mathf.SmoothStep(0f, 1f, t / travel));
            t -= travel;
            if (t < pauseRight) return sweepAngle;
            t -= pauseRight;
            return Mathf.Lerp(sweepAngle, -sweepAngle, Mathf.SmoothStep(0f, 1f, t / travel));
        }

        /// <summary>Jump to a point in the pattern (seconds). For tests.</summary>
        public void SetPatternTime(float time)
        {
            patternTime = time;
            yaw = YawAt(patternTime);
            ApplyHead();
        }

        /// <summary>Switch the camera off for good: it stops turning and watching, its cone and light go out.</summary>
        public void ShutDown()
        {
            if (!IsOn) return;
            IsOn = false;
            if (cone != null) cone.gameObject.SetActive(false);
            SetLight(lightOffColor);
            Debug.Log($"[Area404] {name} shut down");
        }

        void Update()
        {
            if (!IsOn)
            {
                // Droop.
                currentTilt = Mathf.MoveTowards(currentTilt, droopTilt, 60f * Time.deltaTime);
                ApplyHead();
                return;
            }
            if (!GameplayLock.Locked) patternTime += Time.deltaTime;
            yaw = YawAt(patternTime);
            ApplyHead();
            bool blinkOn = blinksPerSecond <= 0f || Mathf.Repeat(Time.time * blinksPerSecond, 1f) < 0.5f;
            SetLight(blinkOn ? lightOnColor : lightOffColor);

            var gm = GameManager.Instance;
            var loss = LossHandler.Instance;
            if (gm == null || gm.Player == null || loss == null || loss.IsRunning || GameplayLock.Locked) return;
            if (CanSee(gm.Player.transform.position))
            {
                Debug.Log($"[Area404] {name} spotted the player");
                loss.Lose(caughtTitle, caughtSubtitle);
            }
        }

        void LateUpdate()
        {
            if (IsOn) RebuildCone();
        }

        void ApplyHead()
        {
            if (head != null) head.localRotation = Quaternion.Euler(currentTilt, yaw, 0f);
        }

        void SetLight(Color c)
        {
            if (statusLight == null) return;
            statusLight.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            statusLight.SetPropertyBlock(block);
        }

        /// <summary>True if a point is inside the cone as drawn on the floor (range, angle, not blocked). Any height.</summary>
        public bool CanSee(Vector3 point)
        {
            if (!IsOn) return false;
            Vector3 flat = point - FloorOrigin;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist > viewRange) return false;
            if (dist < 0.01f) return true;
            if (Vector3.Angle(Facing, flat) > HalfAngle) return false;
            return ViewDistance(flat / dist) >= dist;
        }

        /// <summary>How far the camera sees in a flat direction before something blocks it.</summary>
        public float ViewDistance(Vector3 flatDirection)
        {
            if (Physics.Raycast(SightOrigin, flatDirection, out RaycastHit hit, viewRange, obstacleMask, QueryTriggerInteraction.Ignore))
                return hit.distance;
            return viewRange;
        }

        void RebuildCone()
        {
            if (mesh == null) return;
            var t = cone.transform;
            t.position = FloorOrigin + Vector3.up * 0.03f;
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one;
            Vector3 facing = Facing;
            vertices[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-HalfAngle, HalfAngle, i / (float)segments);
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * facing;
                vertices[i + 1] = dir * ViewDistance(dir);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        void OnDrawGizmosSelected()
        {
            Vector3 o = Application.isPlaying ? FloorOrigin : new Vector3(transform.position.x, 0f, transform.position.z) + Flat(transform.forward) * floorOffset;
            Vector3 mid = Flat(transform.forward);
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            foreach (float a in new[] { -sweepAngle - HalfAngle, -sweepAngle + HalfAngle, sweepAngle - HalfAngle, sweepAngle + HalfAngle })
                Gizmos.DrawLine(o, o + Quaternion.Euler(0f, a, 0f) * mid * viewRange);
        }
    }
}

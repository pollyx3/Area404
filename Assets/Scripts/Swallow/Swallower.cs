using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Area404
{
    /// <summary>
    /// The alien's swallowing: E swallows the nearest thing in front, Q spits it out.
    /// The belly holds ONE thing (object or guard): with something inside, spit it out (Q) before
    /// swallowing something new. Swallowing and spitting each lock the alien for a moment
    /// (<see cref="IsLocked"/>): no moving, jumping, gravity or powers, only swallow/spit.
    /// What's in the belly travels with the player between rooms.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class Swallower : MonoBehaviour
    {
        [Tooltip("Where swallowed things are kept (a child of the persistent Core).")]
        [SerializeField] Transform belly;
        [SerializeField, Min(0.5f)] float reach = 1.6f;
        [Tooltip("Targets must be within this angle of where the alien faces.")]
        [SerializeField, Range(10f, 180f)] float maxAngle = 75f;
        [SerializeField] LayerMask targetMask = (1 << 8) | (1 << 10);   // Guard, Swallowable
        [SerializeField] LayerMask wallMask = (1 << 6) | (1 << 2);      // Ground, room bounds
        [SerializeField, Min(0.3f)] float spitDistance = 1.3f;
        [Header("Animation lock")]
        [Tooltip("How long swallowing takes (the thing shrinks into the alien). The alien can't do anything else meanwhile.")]
        [SerializeField, Min(0f)] float swallowSeconds = 0.5f;
        [Tooltip("How long spitting locks the alien (can't move, jump, change gravity or use powers).")]
        [SerializeField, Min(0f)] float spitSeconds = 0.5f;

        PlayerController player;
        InputAction swallowAction, spitAction;
        readonly Collider[] hits = new Collider[16];
        bool busy;
        float lockedUntil = -1f;

        public Swallowable Held { get; private set; }
        /// <summary>What is being swallowed right now (during the short swallow animation), or null.</summary>
        public Swallowable Swallowing { get; private set; }
        public Swallowable Target { get; private set; }
        /// <summary>Why the current target can't be swallowed (null = it can).</summary>
        public string TargetBlockedReason { get; private set; }
        /// <summary>True during the swallow/spit animation: only swallowing and spitting are allowed.</summary>
        public bool IsLocked => busy || Time.time < lockedUntil;

        public event Action<Swallowable> HeldChanged;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            swallowAction = new InputAction("Swallow", InputActionType.Button);
            swallowAction.AddBinding("<Keyboard>/e");
            swallowAction.AddBinding("<Gamepad>/buttonWest");
            spitAction = new InputAction("Spit", InputActionType.Button);
            spitAction.AddBinding("<Keyboard>/q");
            spitAction.AddBinding("<Gamepad>/buttonNorth");
        }

        void OnEnable() { swallowAction.Enable(); spitAction.Enable(); }
        void OnDisable() { swallowAction.Disable(); spitAction.Disable(); }
        void OnDestroy() { swallowAction.Dispose(); spitAction.Dispose(); }

        void Update()
        {
            FindTarget();
            if (Time.timeScale == 0f || busy) return;
            if (swallowAction.WasPressedThisFrame()) TrySwallowTarget();
            else if (spitAction.WasPressedThisFrame()) Spit();
        }

        void FindTarget()
        {
            Target = null;
            TargetBlockedReason = null;
            Vector3 pos = transform.position;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            int n = Physics.OverlapSphereNonAlloc(pos, reach, hits, targetMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var s = hits[i].GetComponentInParent<Swallowable>();
                if (s == null || s == Held || !s.gameObject.activeInHierarchy) continue;
                Vector3 to = s.transform.position - pos;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > 0.05f && Vector3.Angle(forward, to) > maxAngle) continue;
                if (dist < best) { best = dist; Target = s; }
            }
            if (Target == null) return;
            TargetBlockedReason = Held != null ? $"Spit out {Held.DisplayName} first (Q)" : Target.WhyNot(pos);
        }

        /// <summary>Same as pressing E. Returns true if a swallow started.</summary>
        public bool TrySwallowTarget()
        {
            FindTarget();
            if (Target == null || TargetBlockedReason != null || busy || Held != null) return false;
            StartCoroutine(SwallowRoutine(Target));
            return true;
        }

        IEnumerator SwallowRoutine(Swallowable s)
        {
            busy = true;
            EndPop(); // swallowed again right after spitting: start from its real size
            Swallowing = s;
            s.OnSwallowed();
            Vector3 startPos = s.transform.position;
            Vector3 startScale = s.transform.localScale;
            for (float t = 0f; t < swallowSeconds; t += Time.deltaTime)
            {
                float k = t / swallowSeconds;
                s.transform.position = Vector3.Lerp(startPos, transform.position, k);
                s.transform.localScale = Vector3.Lerp(startScale, startScale * 0.2f, k);
                yield return null;
            }
            s.transform.localScale = startScale;
            s.transform.SetParent(belly != null ? belly : transform, false);
            s.transform.localPosition = Vector3.zero;
            s.gameObject.SetActive(false);
            Held = s;
            Swallowing = null;
            busy = false;
            HeldChanged?.Invoke(Held);
        }

        /// <summary>Same as pressing Q: put what's in the belly on the floor in front.</summary>
        public void Spit()
        {
            if (Held == null || busy) return;
            lockedUntil = Time.time + spitSeconds;
            var s = Held;
            Held = null;

            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            // Bodies lie lengthwise (1.8 long) centered on the drop point; keep them clear of walls.
            bool isGuard = s.Kind == SwallowKind.Guard;
            float halfLength = isGuard ? 0.9f : 0.35f;
            float dist = spitDistance + (isGuard ? 0.6f : 0f);
            Vector3 origin = transform.position;
            if (Physics.Raycast(origin, forward, out RaycastHit wall, dist + halfLength + 0.1f, wallMask, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.3f, wall.distance - halfLength - 0.1f);
            Vector3 drop = origin + forward * dist;
            float floorY = transform.position.y - 0.8f;
            if (Physics.Raycast(drop + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 5f, 1 << 6, QueryTriggerInteraction.Ignore))
                floorY = floor.point.y;

            s.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(s.gameObject, SceneManager.GetActiveScene());
            s.gameObject.SetActive(true);
            s.OnSpat(new Vector3(drop.x, floorY, drop.z), forward);
            popRoutine = StartCoroutine(PopOut(s));
            HeldChanged?.Invoke(null);
        }

        Coroutine popRoutine;
        Transform popping;
        Vector3 poppingScale;

        /// <summary>The spat thing grows back to full size over the spit lock.</summary>
        IEnumerator PopOut(Swallowable s)
        {
            popping = s.transform;
            poppingScale = popping.localScale;
            for (float t = 0f; t < spitSeconds && popping != null; t += Time.deltaTime)
            {
                popping.localScale = poppingScale * Mathf.Lerp(0.3f, 1f, t / spitSeconds);
                yield return null;
            }
            EndPop();
        }

        void EndPop()
        {
            if (popRoutine != null) { StopCoroutine(popRoutine); popRoutine = null; }
            if (popping != null) popping.localScale = poppingScale;
            popping = null;
        }

        /// <summary>Empty the belly without spitting (on loss: the room reloads with its originals).</summary>
        public void ClearBelly()
        {
            if (Held == null) return;
            Destroy(Held.gameObject);
            Held = null;
            lockedUntil = -1f;
            HeldChanged?.Invoke(null);
        }
    }
}

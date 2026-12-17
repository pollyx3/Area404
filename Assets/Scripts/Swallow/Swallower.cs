using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Area404
{
    /// <summary>
    /// The alien's swallowing: E swallows the nearest thing within reach (in any direction:
    /// the alien doesn't have to face it), Q spits it out.
    /// The belly holds ONE thing (object or guard): with something inside, spit it out (Q) before
    /// swallowing something new. Swallowing and spitting each lock the alien while the belly-mouth
    /// animation plays (<see cref="IsLocked"/>): no moving, jumping, gravity or powers, only swallow/spit.
    /// What's in the belly travels with the player between rooms.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class Swallower : MonoBehaviour
    {
        [Tooltip("Where swallowed things are kept (a child of the persistent Core).")]
        [SerializeField] Transform belly;
        [SerializeField, Min(0.5f)] float reach = 1.6f;
        [SerializeField] LayerMask targetMask = (1 << 8) | (1 << 10);   // Guard, Swallowable
        [SerializeField] LayerMask wallMask = (1 << 6) | (1 << 2);      // Ground, room bounds
        [SerializeField, Min(0.3f)] float spitDistance = 1.3f;
        [Tooltip("How long the swallowed thing takes to fly into the mouth. The alien is locked meanwhile (only swallow/spit).")]
        [SerializeField, Min(0f)] float swallowSeconds = 0.5f;

        [Header("Belly mouth animation")]
        [Tooltip("A mouth on the alien's belly: hidden when closed, opens to swallow and to spit.")]
        [SerializeField] Transform bellyMouth;
        [Tooltip("How long the mouth takes to open.")]
        [SerializeField, Min(0.01f)] float mouthOpenSeconds = 0.08f;
        [Tooltip("How long the mouth takes to close again (the gulp).")]
        [SerializeField, Min(0.01f)] float mouthCloseSeconds = 0.15f;
        [Tooltip("How long a spat-out thing takes to fly from the mouth to where it lands. The alien is locked meanwhile (only swallow/spit).")]
        [SerializeField, Min(0f)] float spitSeconds = 0.5f;

        PlayerController player;
        InputAction swallowAction, spitAction;
        readonly Collider[] hits = new Collider[16];
        bool busy;
        Vector3 mouthOpenScale = Vector3.one;
        int mouthUsers;
        Coroutine mouthAnim;

        public Swallowable Held { get; private set; }
        /// <summary>What is being swallowed right now (during the short swallow animation), or null.</summary>
        public Swallowable Swallowing { get; private set; }
        public Swallowable Target { get; private set; }
        /// <summary>Why the current target can't be swallowed (null = it can).</summary>
        public string TargetBlockedReason { get; private set; }

        public event Action<Swallowable> HeldChanged;

        /// <summary>True while the belly mouth is (partly) open.</summary>
        public bool MouthOpen => bellyMouth != null && bellyMouth.gameObject.activeSelf;
        /// <summary>What is flying out of the mouth right now (during the spit animation), or null.</summary>
        public Swallowable Spitting { get; private set; }
        /// <summary>True during the swallow/spit animation: no moving, jumping, gravity or powers.</summary>
        public bool IsLocked => busy || Spitting != null;

        void Awake()
        {
            if (bellyMouth != null)
            {
                mouthOpenScale = bellyMouth.localScale;
                bellyMouth.gameObject.SetActive(false);
            }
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
            if (Time.timeScale == 0f || busy || GameplayLock.Locked) return;
            if (swallowAction.WasPressedThisFrame()) TrySwallowTarget();
            else if (spitAction.WasPressedThisFrame()) Spit();
        }

        void FindTarget()
        {
            Target = null;
            TargetBlockedReason = null;
            Vector3 pos = transform.position;
            int n = Physics.OverlapSphereNonAlloc(pos, reach, hits, targetMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var s = hits[i].GetComponentInParent<Swallowable>();
                if (s == null || s == Held || !s.gameObject.activeInHierarchy) continue;
                Vector3 to = s.transform.position - pos;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist < best) { best = dist; Target = s; }
            }
            if (Target == null) return;
            // With something already in the belly, E swaps: out with the old, in with the new.
            TargetBlockedReason = Target.WhyNot(pos);
        }

        /// <summary>True if E would swap: something is in the belly and something else is in reach.</summary>
        public bool WouldSwap => Held != null && Target != null;

        /// <summary>
        /// Same as pressing E. Returns true if a swallow started. With something already in the belly, it is spat
        /// out first (to the side away from the new thing, so it doesn't land on it) and the new thing goes in.
        /// </summary>
        public bool TrySwallowTarget()
        {
            FindTarget();
            if (Target == null || TargetBlockedReason != null || busy || Spitting != null) return false;
            var next = Target;
            if (Held != null)
            {
                Vector3 away = transform.position - next.transform.position;
                away.y = 0f;
                SpitToward(away.sqrMagnitude > 0.001f ? away.normalized : -transform.forward);
            }
            StartCoroutine(SwallowRoutine(next));
            return true;
        }

        IEnumerator SwallowRoutine(Swallowable s)
        {
            busy = true;
            Swallowing = s;
            s.OnSwallowed();
            OpenMouth();
            Vector3 startPos = s.transform.position;
            Vector3 startScale = s.transform.localScale;
            // It flies into the open mouth, shrinking to nothing.
            for (float t = 0f; t < swallowSeconds; t += Time.deltaTime)
            {
                if (s == null) break;
                float k = t / swallowSeconds;
                k = k * k; // speeds up as it's sucked in
                s.transform.position = Vector3.Lerp(startPos, MouthPosition, k);
                s.transform.localScale = Vector3.Lerp(startScale, startScale * 0.05f, k);
                yield return null;
            }
            CloseMouth();
            if (s == null) { Swallowing = null; busy = false; yield break; }
            s.transform.localScale = startScale;
            s.transform.SetParent(belly != null ? belly : transform, false);
            s.transform.localPosition = Vector3.zero;
            s.gameObject.SetActive(false);
            Held = s;
            Swallowing = null;
            busy = false;
            HeldChanged?.Invoke(Held);
        }

        /// <summary>
        /// Hand over what's in the belly (e.g. a cartridge put into its slot): it leaves the belly at once,
        /// with no spit. It comes back inactive, in the room's scene; the caller places it. Null if nothing.
        /// </summary>
        public Swallowable Release()
        {
            if (Held == null || busy) return null;
            var s = Held;
            Held = null;
            s.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(s.gameObject, SceneManager.GetActiveScene());
            HeldChanged?.Invoke(null);
            return s;
        }

        /// <summary>Same as pressing Q: put what's in the belly on the floor in front.</summary>
        public void Spit()
        {
            if (Held == null || busy) return;
            SpitToward(transform.forward);
        }

        void SpitToward(Vector3 forward)
        {
            var s = Held;
            Held = null;

            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            // Bodies lie lengthwise (1.8 long) centered on the drop point; keep them clear of walls.
            bool isGuard = s.Kind == SwallowKind.Guard;
            float halfLength = isGuard ? 0.9f : s.FootprintRadius;
            float dist = spitDistance + (isGuard ? 0.6f : Mathf.Max(0f, s.FootprintRadius - 0.35f));
            Vector3 origin = transform.position;
            if (Physics.Raycast(origin, forward, out RaycastHit wall, dist + halfLength + 0.1f, wallMask, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.3f, wall.distance - halfLength - 0.1f);
            Vector3 drop = origin + forward * dist;
            float floorY = transform.position.y - 0.8f;
            if (Physics.Raycast(drop + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 5f, 1 << 6, QueryTriggerInteraction.Ignore))
                floorY = floor.point.y;

            s.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(s.gameObject, SceneManager.GetActiveScene());
            HeldChanged?.Invoke(null);
            StartCoroutine(SpitRoutine(s, new Vector3(drop.x, floorY, drop.z), forward));
        }

        /// <summary>The mouth opens and the thing flies out of it, growing back, to where it lands.</summary>
        IEnumerator SpitRoutine(Swallowable s, Vector3 floorPoint, Vector3 forward)
        {
            Spitting = s;
            OpenMouth();
            Vector3 fullScale = s.transform.localScale;
            Vector3 from = MouthPosition;
            Vector3 to = floorPoint + Vector3.up * 0.4f;
            s.transform.SetPositionAndRotation(from, Quaternion.LookRotation(forward));
            s.transform.localScale = fullScale * 0.05f;
            s.gameObject.SetActive(true);
            for (float t = 0f; t < spitSeconds; t += Time.deltaTime)
            {
                if (s == null) break;
                float k = t / spitSeconds;
                Vector3 p = Vector3.Lerp(from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.4f; // a little arc
                s.transform.position = p;
                s.transform.localScale = Vector3.Lerp(fullScale * 0.05f, fullScale, Mathf.Sqrt(k));
                yield return null;
            }
            CloseMouth();
            if (Spitting == s) Spitting = null;
            if (s == null) yield break;
            s.transform.localScale = fullScale;
            s.OnSpat(floorPoint, forward);
        }

        Vector3 MouthPosition => bellyMouth != null ? bellyMouth.position : transform.position;

        void OpenMouth()
        {
            mouthUsers++;
            AnimateMouth(true);
        }

        void CloseMouth()
        {
            mouthUsers = Mathf.Max(0, mouthUsers - 1);
            if (mouthUsers == 0) AnimateMouth(false);
        }

        void AnimateMouth(bool open)
        {
            if (bellyMouth == null || !isActiveAndEnabled) return;
            if (mouthAnim != null) StopCoroutine(mouthAnim);
            mouthAnim = StartCoroutine(MouthRoutine(open));
        }

        IEnumerator MouthRoutine(bool open)
        {
            bellyMouth.gameObject.SetActive(true);
            float seconds = open ? mouthOpenSeconds : mouthCloseSeconds;
            Vector3 from = bellyMouth.localScale, to = open ? mouthOpenScale : Vector3.zero;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                bellyMouth.localScale = Vector3.Lerp(from, to, t / seconds);
                yield return null;
            }
            bellyMouth.localScale = to;
            if (!open) bellyMouth.gameObject.SetActive(false);
            mouthAnim = null;
        }

        /// <summary>Empty the belly without spitting (on loss: the room reloads with its originals).</summary>
        public void ClearBelly()
        {
            StopAllCoroutines();
            busy = false;
            Swallowing = null;
            Spitting = null;
            mouthUsers = 0;
            mouthAnim = null;
            if (bellyMouth != null) { bellyMouth.localScale = Vector3.zero; bellyMouth.gameObject.SetActive(false); }
            if (Held == null) return;
            Destroy(Held.gameObject);
            Held = null;
            HeldChanged?.Invoke(null);
        }
    }
}

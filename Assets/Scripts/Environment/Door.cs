using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A door that slides by an offset when opened (by default down into the floor).
    /// With <see cref="intoWall"/> it slides sideways into the wall next to it, however thin that wall is:
    /// the part that has gone into the wall is hidden (the door gets shorter from its far edge).
    /// With <see cref="bouncesWhenBlocked"/> it never closes on anything: if the player, a guard, a body
    /// or an object is in the way, it opens again and tries again a moment later, until the way is
    /// clear. An unconscious guard it keeps hitting stays knocked out (see <see cref="UnconsciousBody.Pin"/>).
    /// </summary>
    public class Door : MonoBehaviour
    {
        [Tooltip("Where the door goes when open. With Into Wall: sideways, by the door's own width, toward the wall it slides into.")]
        [SerializeField] Vector3 openOffset = new Vector3(0f, -3.05f, 0f);
        [SerializeField, Min(0.01f)] float duration = 0.6f;
        [Tooltip("Slides sideways into the wall next to it (the part inside the wall is hidden), even a thin one.")]
        [SerializeField] bool intoWall;

        [Header("Blocked doors")]
        [Tooltip("Closing stops if something is in the way: the door opens again and retries until it can close.")]
        [SerializeField] bool bouncesWhenBlocked;
        [Tooltip("What stops the door from closing: Player, Guard, Swallowable (bodies and objects).")]
        [SerializeField] LayerMask blockers = (1 << 7) | (1 << 8) | (1 << 10);
        [Tooltip("How long the door waits, open, before it tries to close again.")]
        [SerializeField, Min(0.1f)] float retrySeconds = 1.5f;

        Vector3 closedPosition, closedScale;
        Coroutine moving;
        bool initialized;
        BoxCollider box;
        Renderer[] renderers;
        Collider[] colliders;
        float openness; // 0 = shut, 1 = all the way open
        readonly Collider[] overlaps = new Collider[8];

        public bool IsOpen { get; private set; }
        /// <summary>True while the door wants to close but something is in the way.</summary>
        public bool IsBlocked { get; private set; }
        /// <summary>True once the door is all the way shut.</summary>
        public bool IsFullyClosed => !IsOpen && moving == null && openness <= 0f;
        /// <summary>How far open the door is: 0 = shut, 1 = all the way open.</summary>
        public float Openness => openness;
        public bool BouncesWhenBlocked => bouncesWhenBlocked;
        /// <summary>Which way (in the parent's space) and how far the door moves to open.</summary>
        public Vector3 OpenOffset => openOffset;
        public bool IntoWall => intoWall;

        void Awake() => Init();

        void Init()
        {
            if (initialized) return;
            closedPosition = transform.localPosition;
            closedScale = transform.localScale;
            box = GetComponent<BoxCollider>();
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            initialized = true;
        }

        public void Open() => SetOpen(true);
        public void Close() => SetOpen(false);

        public void SetOpen(bool open)
        {
            Init();
            if (IsOpen == open) return;
            IsOpen = open;
            IsBlocked = false;
            if (moving != null) StopCoroutine(moving);
            moving = null;
            if (!isActiveAndEnabled) { Apply(open ? 1f : 0f); return; }
            moving = StartCoroutine(!open && bouncesWhenBlocked ? CloseUnlessBlocked() : Slide(open ? 1f : 0f));
        }

        IEnumerator Slide(float to)
        {
            float from = openness;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
                yield return null;
            }
            Apply(to);
            moving = null;
        }

        /// <summary>Close at a steady speed; on anything in the way, open again, wait and retry.</summary>
        IEnumerator CloseUnlessBlocked()
        {
            float speed = 1f / duration;
            while (true)
            {
                bool hit = false;
                while (openness > 0f)
                {
                    float next = Mathf.MoveTowards(openness, 0f, speed * Time.deltaTime);
                    if (SomethingAt(next)) { hit = true; break; }
                    Apply(next);
                    yield return null;
                }
                if (!hit) break;

                IsBlocked = true;
                Debug.Log($"[Area404] {name} is blocked and opens again");
                while (openness < 1f)
                {
                    Apply(Mathf.MoveTowards(openness, 1f, speed * Time.deltaTime));
                    yield return null;
                }
                yield return new WaitForSeconds(retrySeconds);
            }
            Apply(0f);
            IsBlocked = false;
            moving = null;
        }

        // ---------- Where the door is for an openness ----------

        Vector3 LocalPosition(float t) => closedPosition + openOffset * (intoWall ? t * 0.5f : t);

        Vector3 LocalScale(float t)
        {
            if (!intoWall) return closedScale;
            // Shorter along the slide direction: the near edge (at the wall) stays, the far edge follows.
            Vector3 axis = openOffset.normalized;
            Vector3 s = closedScale;
            float k = Mathf.Max(1f - t, 0.001f);
            return new Vector3(
                Mathf.Lerp(s.x, s.x * k, Mathf.Abs(axis.x)),
                Mathf.Lerp(s.y, s.y * k, Mathf.Abs(axis.y)),
                Mathf.Lerp(s.z, s.z * k, Mathf.Abs(axis.z)));
        }

        void Apply(float t)
        {
            openness = Mathf.Clamp01(t);
            transform.localPosition = LocalPosition(openness);
            transform.localScale = LocalScale(openness);
            if (!intoWall) return;
            // All the way into the wall: nothing left to see or bump into.
            bool visible = openness < 0.999f;
            foreach (var r in renderers) if (r != null) r.enabled = visible;
            foreach (var c in colliders) if (c != null) c.enabled = visible;
        }

        /// <summary>Would the door overlap a blocker at this openness? Bodies it touches stay knocked out.</summary>
        bool SomethingAt(float t)
        {
            if (box == null) return false;
            var parent = transform.parent;
            Vector3 localPos = LocalPosition(t), localScale = LocalScale(t);
            Vector3 center = localPos + Vector3.Scale(box.center, localScale);
            Vector3 size = Vector3.Scale(box.size, localScale);
            Quaternion rot = transform.rotation;
            if (parent != null)
            {
                center = parent.TransformPoint(center);
                size = Vector3.Scale(size, parent.lossyScale);
            }
            Vector3 half = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;
            int n = Physics.OverlapBoxNonAlloc(center, half, overlaps, rot, blockers, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                if (overlaps[i].transform.IsChildOf(transform)) continue;
                blocked = true;
                var body = overlaps[i].GetComponentInParent<UnconsciousBody>();
                // Held down until well after the next try.
                if (body != null) body.Pin(retrySeconds + 2f * duration + 1f);
            }
            return blocked;
        }
    }
}

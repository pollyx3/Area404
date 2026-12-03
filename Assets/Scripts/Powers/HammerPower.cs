using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// F swings a hammer in front of the alien. Whatever it hits that is <see cref="IHammerable"/>
    /// (e.g. a vent fan) takes the blow: anything right in front at body height when F is pressed,
    /// and anything the hammer's head touches during the swing (what you see is what you hit).
    /// Works mid-air too.
    /// </summary>
    public class HammerPower : Power
    {
        [Tooltip("Hammer model shown during the swing (a child of the player).")]
        [SerializeField] Transform hammerVisual;
        [Tooltip("The hammer's head (a child of the visual). It hits whatever it touches during the swing.")]
        [SerializeField] Transform hammerHead;
        [Tooltip("Size of the head's hit area, as a fraction of the head's drawn size.")]
        [SerializeField, Min(0.1f)] float headHitScale = 0.6f;
        [SerializeField, Min(0.3f)] float reach = 1.3f;
        [SerializeField, Min(0.05f)] float radius = 0.3f;
        [SerializeField, Min(0.05f)] float cooldown = 0.45f;
        [Tooltip("How long the swing animation takes. Must be shorter than the cooldown.")]
        [SerializeField, Min(0.05f)] float swingSeconds = 0.18f;
        [Tooltip("How long the hammer stays visible at the end of the swing, so the hit reads clearly.")]
        [SerializeField, Min(0f)] float holdSeconds = 0.12f;
        [Tooltip("The hammer sweeps sideways in front of the alien, at body height, from -arc to +arc degrees.")]
        [SerializeField, Range(10f, 120f)] float swingArc = 70f;
        [SerializeField] LayerMask hitMask = (1 << 0) | (1 << 6) | (1 << 10); // Default, Ground, Swallowable

        float nextSwing;
        readonly RaycastHit[] hits = new RaycastHit[8];
        readonly Collider[] overlaps = new Collider[8];
        bool hitThisSwing;

        public override PowerType Type => PowerType.Hammer;
        public override bool IsInstant => true;
        public override string PromptLabel => "Swing hammer";

        /// <summary>What the last swing hit (null if nothing breakable).</summary>
        public IHammerable LastHit { get; private set; }

        protected override void OnSwitched(bool on) { }

        void Awake() { if (hammerVisual != null) hammerVisual.gameObject.SetActive(false); }

        public override bool Use()
        {
            if (Time.time < nextSwing || Time.timeScale == 0f) return false;
            nextSwing = Time.time + cooldown;
            if (hammerVisual != null) StartCoroutine(SwingAnimation());

            Vector3 dir = transform.forward;
            dir.y = 0f;
            dir.Normalize();
            LastHit = null;
            hitThisSwing = false;
            // Cast from inside the body so something right against the alien is still hit.
            int n = Physics.SphereCastNonAlloc(transform.position, radius, dir, hits, reach, hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var target = hits[i].collider.GetComponentInParent<IHammerable>();
                if (target == null) continue;
                Hit(target);
                break;
            }
            return true;
        }

        void Hit(IHammerable target)
        {
            hitThisSwing = true;
            LastHit = target;
            target.OnHammerHit(GetComponent<PlayerController>());
        }

        /// <summary>During the swing: whatever the drawn head touches takes the blow.</summary>
        void HeadHits()
        {
            if (hitThisSwing || HeadTransform == null) return;
            var head = HeadTransform;
            float r = Mathf.Max(head.lossyScale.x, head.lossyScale.y) * 0.5f * headHitScale;
            int n = Physics.OverlapSphereNonAlloc(head.position, Mathf.Max(radius, r), overlaps, hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var target = overlaps[i].GetComponentInParent<IHammerable>();
                if (target == null) continue;
                Hit(target);
                return;
            }
        }

        // The handle points forward (level), then turns sideways by `yaw`.
        static Quaternion SwingRotation(float yaw) => Quaternion.Euler(90f, yaw, 0f);

        Transform HeadTransform => hammerHead != null ? hammerHead : (hammerVisual != null ? hammerVisual.Find("Head") : null);

        IEnumerator SwingAnimation()
        {
            hammerVisual.gameObject.SetActive(true);
            for (float t = 0f; t < swingSeconds; t += Time.deltaTime)
            {
                hammerVisual.localRotation = SwingRotation(Mathf.Lerp(-swingArc, swingArc, t / swingSeconds));
                HeadHits();
                yield return null;
            }
            hammerVisual.localRotation = SwingRotation(swingArc);
            HeadHits();
            if (holdSeconds > 0f) yield return new WaitForSeconds(holdSeconds);
            hammerVisual.gameObject.SetActive(false);
        }
    }
}

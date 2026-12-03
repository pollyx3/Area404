using System.Collections;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// F swings a hammer in front of the alien, at body height. Whatever it hits that is
    /// <see cref="IHammerable"/> (e.g. a vent fan) takes the blow. Works mid-air too.
    /// </summary>
    public class HammerPower : Power
    {
        [Tooltip("Hammer model shown during the swing (a child of the player).")]
        [SerializeField] Transform hammerVisual;
        [SerializeField, Min(0.3f)] float reach = 1.3f;
        [SerializeField, Min(0.05f)] float radius = 0.3f;
        [SerializeField, Min(0.05f)] float cooldown = 0.45f;
        [SerializeField, Min(0.05f)] float swingSeconds = 0.18f;
        [SerializeField] LayerMask hitMask = (1 << 0) | (1 << 6) | (1 << 10); // Default, Ground, Swallowable

        float nextSwing;
        readonly RaycastHit[] hits = new RaycastHit[8];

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
            // Cast from inside the body so something right against the alien is still hit.
            int n = Physics.SphereCastNonAlloc(transform.position, radius, dir, hits, reach, hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var target = hits[i].collider.GetComponentInParent<IHammerable>();
                if (target == null) continue;
                LastHit = target;
                target.OnHammerHit(GetComponent<PlayerController>());
                break;
            }
            return true;
        }

        IEnumerator SwingAnimation()
        {
            hammerVisual.gameObject.SetActive(true);
            for (float t = 0f; t < swingSeconds; t += Time.deltaTime)
            {
                hammerVisual.localRotation = Quaternion.Euler(Mathf.Lerp(-80f, 70f, t / swingSeconds), 0f, 0f);
                yield return null;
            }
            hammerVisual.gameObject.SetActive(false);
        }
    }
}

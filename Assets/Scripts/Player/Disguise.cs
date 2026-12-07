using UnityEngine;

namespace Area404
{
    /// <summary>
    /// While a guard is in the belly, the alien looks like that guard: guards of the SAME type
    /// don't catch it (GDD: "a swallowed guard protects from that type of guard").
    /// Spitting the guard out ends the disguise.
    /// </summary>
    [RequireComponent(typeof(Swallower))]
    public class Disguise : MonoBehaviour
    {
        [Tooltip("Guard-looking shell shown around the alien while disguised (a child of the player, no colliders).")]
        [SerializeField] GameObject guardLook;
        [Tooltip("Renderers of the guard look that take the swallowed guard's body color.")]
        [SerializeField] Renderer[] tinted = new Renderer[0];
        [Tooltip("Alien parts hidden while disguised (e.g. the head that would poke out of the shell).")]
        [SerializeField] GameObject[] hideWhileDisguised = new GameObject[0];

        Swallower swallower;
        MaterialPropertyBlock block;
        GuardType shown;
        bool visualOn;

        /// <summary>The guard type the alien is disguised as, or null.</summary>
        public GuardType As
        {
            get
            {
                // Counts while a guard is being swallowed too, so there is no gap when swapping guards.
                var s = swallower.Held != null ? swallower.Held : swallower.Swallowing;
                return s != null && s.Kind == SwallowKind.Guard ? s.GuardType : null;
            }
        }

        public bool IsDisguised => As != null;

        /// <summary>True if this guard takes the alien for one of its own.</summary>
        public bool Fools(Guard guard) => guard != null && guard.Type != null && As == guard.Type;

        void Awake()
        {
            swallower = GetComponent<Swallower>();
            block = new MaterialPropertyBlock();
            // The guard look is part of the alien's drawn body, so it grows and shrinks with the meter
            // like the alien does (balloon size, from the feet, with the same bounce).
            var balloon = GetComponent<BalloonSize>();
            if (guardLook != null && balloon != null && balloon.BodyVisual != null && guardLook.transform.parent != balloon.BodyVisual)
                guardLook.transform.SetParent(balloon.BodyVisual, true);
            SetVisual(null);
        }

        void LateUpdate()
        {
            var type = swallower.Held != null && swallower.Held.Kind == SwallowKind.Guard ? swallower.Held.GuardType : null;
            if (type != shown || visualOn != (type != null)) SetVisual(type);
        }

        void SetVisual(GuardType type)
        {
            shown = type;
            visualOn = type != null;
            if (guardLook != null) guardLook.SetActive(visualOn);
            foreach (var go in hideWhileDisguised) if (go != null) go.SetActive(!visualOn);
            if (type == null) return;
            foreach (var r in tinted)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", type.bodyColor);
                r.SetPropertyBlock(block);
            }
        }
    }
}

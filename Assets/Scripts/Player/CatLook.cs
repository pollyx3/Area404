using UnityEngine;

namespace Area404
{
    /// <summary>
    /// With the cat in the belly the alien turns into an alien cat: tabby ears, stripes, whiskers, a pink nose,
    /// paws and a wagging tail (a child of the drawn body, so it grows and shrinks with the alien). The alien's
    /// own leaf ears and mitten hands hide meanwhile.
    /// </summary>
    [RequireComponent(typeof(Swallower))]
    public class CatLook : MonoBehaviour
    {
        [Tooltip("The cat parts (a child of the drawn body, lined up with the alien model).")]
        [SerializeField] GameObject look;
        [Tooltip("The tail (it wags).")]
        [SerializeField] Transform tail;
        [Tooltip("Alien parts hidden while it looks like a cat (the leaf ears, the hands).")]
        [SerializeField] Renderer[] hideWhileCat = new Renderer[0];
        [SerializeField] float wagDegrees = 22f, wagSpeed = 5f;

        Swallower swallower;
        Quaternion tailRest;
        bool on;

        /// <summary>True while the alien looks like a cat.</summary>
        public bool IsCat => on;

        void Awake()
        {
            swallower = GetComponent<Swallower>();
            if (tail != null) tailRest = tail.localRotation;
            Set(false);
        }

        void LateUpdate()
        {
            bool cat = swallower.Held != null && swallower.Held.Power == PowerType.Cat;
            if (cat != on) Set(cat);
            if (on && tail != null)
                tail.localRotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * wagSpeed) * wagDegrees, Vector3.up) * tailRest;
        }

        void Set(bool cat)
        {
            on = cat;
            if (look != null) look.SetActive(cat);
            foreach (var r in hideWhileCat) if (r != null) r.enabled = !cat;
        }
    }
}

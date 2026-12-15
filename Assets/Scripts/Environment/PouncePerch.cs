using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A high place the cat's pounce can land on (the top of this object's box collider): far too high
    /// for a jump at any size. The pounce lands on the point of the top nearest to the alien, a bit in
    /// from the edges.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class PouncePerch : MonoBehaviour
    {
        static readonly List<PouncePerch> all = new List<PouncePerch>();
        public static IReadOnlyList<PouncePerch> All => all;

        [Tooltip("Land this far in from the edges of the top.")]
        [SerializeField, Min(0f)] float inset = 0.4f;

        BoxCollider box;

        void OnEnable() { box = GetComponent<BoxCollider>(); if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        /// <summary>Top surface height.</summary>
        public float TopY => (box != null ? box : GetComponent<BoxCollider>()).bounds.max.y;

        /// <summary>The landing point (feet) on the top nearest to `from`.</summary>
        public Vector3 LandingPoint(Vector3 from)
        {
            if (box == null) box = GetComponent<BoxCollider>();
            // In the box's own space, so a turned box works too.
            Vector3 local = transform.InverseTransformPoint(from) - box.center;
            Vector3 half = box.size * 0.5f;
            Vector3 scale = transform.lossyScale;
            float ix = Mathf.Max(0f, half.x - inset / Mathf.Max(0.01f, Mathf.Abs(scale.x)));
            float iz = Mathf.Max(0f, half.z - inset / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
            local.x = Mathf.Clamp(local.x, -ix, ix);
            local.z = Mathf.Clamp(local.z, -iz, iz);
            local.y = half.y;
            return transform.TransformPoint(local + box.center);
        }
    }
}

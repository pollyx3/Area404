using System.Collections.Generic;
using UnityEngine;

namespace Area404
{
    /// <summary>
    /// A stretch between rooms (a corridor or a duct). While the player is inside its box the camera glides
    /// to frame this zone's center, at the same angle and distance as in every room.
    /// The box is this object's BoxCollider (a trigger nothing else uses).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CameraZone : MonoBehaviour
    {
        static readonly List<CameraZone> all = new List<CameraZone>();
        public static IReadOnlyList<CameraZone> All => all;

        [Tooltip("Where the camera looks while the player is in this zone (local space). Zero = the middle of the box.")]
        [SerializeField] Vector3 focus;

        BoxCollider box;

        public Vector3 Focus => transform.TransformPoint(focus == Vector3.zero && box != null ? box.center : focus);

        void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() => all.Remove(this);

        public bool Contains(Vector3 worldPoint)
        {
            if (box == null) return false;
            Vector3 p = transform.InverseTransformPoint(worldPoint) - box.center;
            Vector3 h = box.size * 0.5f;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }

        /// <summary>The zone the point is in, or null.</summary>
        public static CameraZone At(Vector3 worldPoint)
        {
            foreach (var z in all) if (z != null && z.Contains(worldPoint)) return z;
            return null;
        }

        void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) return;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}

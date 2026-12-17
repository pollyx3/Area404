using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Area404
{
    /// <summary>
    /// On the camera. A tall wall between the camera and the player (a room's back wall, with the player in the
    /// corridor behind it) is hidden while it is in the way; it still casts its shadow and still blocks.
    /// Walls are objects whose name starts with "Wall" and whose top is at least <see cref="minHeight"/> high (the floors are at 0).
    /// Only walls that run across the screen (back walls, and the lintels over their doors) are hidden, and only with
    /// the player on the far side. Side walls never are: walking through a doorway in one, the wall next to the door stays.
    /// </summary>
    public class WallCutaway : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("Only walls whose top is at least this high are hidden (low front walls never hide the player; a lintel over a door does).")]
        [SerializeField, Min(0f)] float minHeight = 2f;
        [Tooltip("Thickness of the line of sight that is kept clear.")]
        [SerializeField, Min(0f)] float radius = 0.3f;
        [Tooltip("Looks at the player's middle plus this much higher.")]
        [SerializeField] float aimHeight = 0.3f;
        [Tooltip("How far past the wall (beyond its thickness) the player must be before it is hidden.")]
        [SerializeField, Min(0f)] float behindBy = 0.3f;

        readonly Dictionary<Renderer, ShadowCastingMode> hidden = new Dictionary<Renderer, ShadowCastingMode>();
        readonly List<Renderer> back = new List<Renderer>();
        readonly HashSet<Renderer> now = new HashSet<Renderer>();
        readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>The walls hidden right now.</summary>
        public IReadOnlyCollection<Renderer> Hidden => hidden.Keys;

        void LateUpdate()
        {
            if (target == null)
            {
                var gm = GameManager.Instance;
                if (gm != null && gm.Player != null) target = gm.Player.transform;
                if (target == null) return;
            }
            now.Clear();
            Vector3 from = transform.position, to = target.position + Vector3.up * aimHeight;
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len > 0.01f)
            {
                int n = Physics.SphereCastNonAlloc(from, radius, d / len, hits, len - 0.5f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = hits[i].collider;
                    if (c == null || !c.name.StartsWith("Wall")) continue;
                    var r = c.GetComponent<Renderer>();
                    if (r == null || r.bounds.max.y < minHeight || !Behind(r.bounds, from, to)) continue;
                    now.Add(r);
                }
            }
            foreach (var r in now)
            {
                if (r == null) continue;
                if (hidden.ContainsKey(r)) continue;
                hidden[r] = r.shadowCastingMode;
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            back.Clear();
            foreach (var kv in hidden) if (kv.Key == null || !now.Contains(kv.Key)) back.Add(kv.Key);
            foreach (var r in back)
            {
                if (r != null) r.shadowCastingMode = hidden[r];
                hidden.Remove(r);
            }
        }

        /// <summary>
        /// True if the wall runs across the screen (thin from front to back) and the player is past it as seen from
        /// the camera, not standing in it (in a doorway).
        /// </summary>
        bool Behind(Bounds wall, Vector3 cam, Vector3 player)
        {
            if (wall.size.x < wall.size.z) return false; // a side wall
            float camSide = cam.z - wall.center.z, playerSide = player.z - wall.center.z;
            return Mathf.Sign(camSide) != Mathf.Sign(playerSide) && Mathf.Abs(playerSide) > wall.size.z * 0.5f + behindBy;
        }
    }
}

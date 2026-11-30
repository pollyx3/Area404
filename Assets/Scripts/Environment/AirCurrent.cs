using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Pushes the player in a direction unless the player is heavy (heavy = immune to wind).
    /// Named AirCurrent to avoid clashing with UnityEngine.WindZone.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AirCurrent : MonoBehaviour
    {
        [Tooltip("World direction of the wind.")]
        [SerializeField] Vector3 direction = Vector3.left;
        [Tooltip("Push speed. Above the player's move speed (5) means you can't walk against it.")]
        [SerializeField, Min(0f)] float strength = 8f;

        public Vector3 Direction => direction.normalized;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerStay(Collider other)
        {
            var player = PlayerController.FromCollider(other);
            if (player == null) return;
            if (player.Meter != null && player.Meter.State == GravityState.Heavy) return;
            player.AddPush(direction.normalized * strength);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.9f);
            Vector3 c = transform.position;
            Gizmos.DrawLine(c, c + direction.normalized * 2f);
        }
    }
}

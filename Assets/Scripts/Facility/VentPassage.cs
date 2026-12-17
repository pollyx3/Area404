using UnityEngine;

namespace Area404
{
    /// <summary>
    /// The end of a vent duct: walking into this trigger squeezes the player through the vent to
    /// <see cref="target"/> on the other side of the wall (then it drops down). One way only.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class VentPassage : MonoBehaviour
    {
        [Tooltip("Where the player comes out (just inside the next room, under its vent).")]
        [SerializeField] Transform target;
        [SerializeField, Min(0.05f)] float seconds = 0.5f;

        bool used;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other) => TryUse(other);
        void OnTriggerStay(Collider other) => TryUse(other);

        void TryUse(Collider other)
        {
            if (used || target == null) return;
            var player = PlayerController.FromCollider(other);
            if (player == null || player.IsSqueezing) return;
            used = true;
            player.SqueezeThrough(target.position, seconds);
        }
    }
}

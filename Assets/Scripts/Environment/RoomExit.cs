using UnityEngine;

namespace Area404
{
    /// <summary>
    /// Trigger that loads another room (scene) and places the player at a spawn point there.
    /// In the facility (<see cref="FacilityDirector"/>) the next room is already there: a doorway exit does
    /// nothing (the player just walks on), and an exit with <see cref="passThrough"/> (a vent) carries the player
    /// through the wall to that point on the other side.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RoomExit : MonoBehaviour
    {
        [SerializeField] string targetScene;
        [SerializeField] string targetSpawnId = SpawnPoint.DefaultId;
        [Tooltip("Optional: the exit only works once this door is open.")]
        [SerializeField] Door requiredDoor;
        [Tooltip("Optional: the player's feet must be at least this high (e.g. a vent reachable only with a light jump).")]
        [SerializeField] float minFeetHeight = -100f;
        [Tooltip("Optional: the exit only works once this fan has been smashed.")]
        [SerializeField] BreakableFan requiredBrokenFan;
        [Tooltip("Optional, in the facility only: squeeze the player through the wall to this point (a vent into the duct behind it).")]
        [SerializeField] Transform passThrough;
        [SerializeField, Min(0.05f)] float passSeconds = 0.5f;

        bool used;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other) => TryUse(other);
        void OnTriggerStay(Collider other) => TryUse(other); // e.g. standing here while the door opens

        void TryUse(Collider other)
        {
            if (used || GameManager.Instance == null) return;
            var player = PlayerController.FromCollider(other);
            if (player == null) return;
            if (requiredDoor != null && !requiredDoor.IsOpen) return;
            // Smash the fan on one jump, go through on the NEXT one (land in between).
            if (requiredBrokenFan != null &&
                (!requiredBrokenFan.IsBroken || player.LastTimeOnGround <= requiredBrokenFan.BrokenAt)) return;
            if (player.Collider.bounds.min.y < minFeetHeight) return;
            var facility = FacilityDirector.Instance;
            if (facility != null && facility.IsActive && facility.IsReady(facility.CurrentIndex + 1)
                && facility.CurrentScene == gameObject.scene)
            {
                // The next room is right there: walk on (or squeeze through the vent).
                if (passThrough == null) return;
                used = true;
                player.SqueezeThrough(passThrough.position, passSeconds);
                return;
            }
            used = true;
            GameManager.Instance.GoToRoom(targetScene, targetSpawnId);
        }
    }
}

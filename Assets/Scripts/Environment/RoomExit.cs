using UnityEngine;

namespace Area404
{
    /// <summary>Trigger that loads another room (scene) and places the player at a spawn point there.</summary>
    [RequireComponent(typeof(Collider))]
    public class RoomExit : MonoBehaviour
    {
        [SerializeField] string targetScene;
        [SerializeField] string targetSpawnId = SpawnPoint.DefaultId;
        [Tooltip("Optional: the exit only works once this door is open.")]
        [SerializeField] Door requiredDoor;

        bool used;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other) => TryUse(other);
        void OnTriggerStay(Collider other) => TryUse(other); // e.g. standing here while the door opens

        void TryUse(Collider other)
        {
            if (used || GameManager.Instance == null || PlayerController.FromCollider(other) == null) return;
            if (requiredDoor != null && !requiredDoor.IsOpen) return;
            used = true;
            GameManager.Instance.GoToRoom(targetScene, targetSpawnId);
        }
    }
}

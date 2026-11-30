using UnityEngine;

namespace Area404
{
    /// <summary>Trigger that loads another room (scene) and places the player at a spawn point there.</summary>
    [RequireComponent(typeof(Collider))]
    public class RoomExit : MonoBehaviour
    {
        [SerializeField] string targetScene;
        [SerializeField] string targetSpawnId = SpawnPoint.DefaultId;

        bool used;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (used || PlayerController.FromCollider(other) == null || GameManager.Instance == null) return;
            used = true;
            GameManager.Instance.GoToRoom(targetScene, targetSpawnId);
        }
    }
}

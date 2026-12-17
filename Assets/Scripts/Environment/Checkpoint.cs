using UnityEngine;
using UnityEngine.SceneManagement;

namespace Area404
{
    /// <summary>
    /// Stepping into this trigger saves the checkpoint (this room + its spawn point).
    /// Being caught or reaching 100% gravity returns the player here.
    /// In the facility, walking into a room already saves it (<see cref="FacilityDirector"/>).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] SpawnPoint spawn;
        [SerializeField] Renderer indicator;
        [SerializeField] Color inactiveColor = new Color(0.45f, 0.5f, 0.55f);
        [SerializeField] Color activeColor = new Color(0.3f, 1f, 0.55f);

        MaterialPropertyBlock block;
        GameManager subscribed;

        public SpawnPoint Spawn => spawn;
        string SpawnId => spawn != null ? spawn.Id : SpawnPoint.DefaultId;

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            block = new MaterialPropertyBlock();
        }

        // The Core object may be created after this room's OnEnable, so subscribe again in Start.
        void OnEnable() { Subscribe(); Refresh(); }
        void Start() { Subscribe(); Refresh(); }

        void OnDisable()
        {
            if (subscribed != null) subscribed.CheckpointChanged -= OnCheckpointChanged;
            subscribed = null;
        }

        void Subscribe()
        {
            if (subscribed != null || GameManager.Instance == null) return;
            subscribed = GameManager.Instance;
            subscribed.CheckpointChanged += OnCheckpointChanged;
        }

        void OnTriggerEnter(Collider other)
        {
            if (PlayerController.FromCollider(other) == null || GameManager.Instance == null) return;
            if (!IsActive()) GameManager.Instance.SetCheckpoint(gameObject.scene.name, SpawnId);
        }

        void OnCheckpointChanged(string scene, string spawnId) => Refresh();

        bool IsActive() => GameManager.Instance != null &&
                           GameManager.Instance.IsCheckpoint(gameObject.scene.name, SpawnId);

        void Refresh()
        {
            if (indicator == null || block == null) return;
            indicator.GetPropertyBlock(block);
            block.SetColor("_BaseColor", IsActive() ? activeColor : inactiveColor);
            indicator.SetPropertyBlock(block);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Area404
{
    /// <summary>
    /// Lives on the persistent "Core" object (player, camera, HUD) that survives room loads.
    /// Every room is its own scene. Handles room changes, spawn points and the checkpoint.
    /// Pressing Play in any room scene works: the Core prefab is created automatically.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] PlayerController player;
        [SerializeField] RoomCamera roomCamera;
        [Tooltip("Puts the rooms together into one facility (optional: without it every room plays on its own).")]
        [SerializeField] FacilityDirector facility;

        string checkpointScene;
        string checkpointSpawn;
        string pendingSpawn;
        bool enteredAnyRoom;

        public PlayerController Player => player;
        public string CheckpointScene => checkpointScene;
        public string CheckpointSpawn => checkpointSpawn;

        /// <summary>Raised when the checkpoint changes (scene name, spawn id).</summary>
        public event Action<string, string> CheckpointChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            // Not on the title screen: the player, camera and HUD come when the game starts (the first room loads).
            SceneManager.sceneLoaded -= CreateCoreInRoom;
            SceneManager.sceneLoaded += CreateCoreInRoom;
            CreateCore();
        }

        static void CreateCoreInRoom(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) CreateCore();
        }

        static void CreateCore()
        {
            if (Instance != null || FindAnyObjectByType<MainMenu>() != null) return;
            var prefab = Resources.Load<GameObject>("Core");
            if (prefab == null) { Debug.LogWarning("Area404: Resources/Core prefab not found."); return; }
            Instantiate(prefab).name = "Core";
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // The first room is entered in Start, after the player's own Awake has run.
        void Start()
        {
            if (!enteredAnyRoom) EnterRoom(SceneManager.GetActiveScene());
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // The title screen is no room (the player, camera and HUD wait hidden while it's up).
            if (mode == LoadSceneMode.Single && FindAnyObjectByType<MainMenu>() == null) EnterRoom(scene);
        }

        void EnterRoom(Scene scene)
        {
            enteredAnyRoom = true;
            var spawn = SpawnPoint.Find(pendingSpawn);
            pendingSpawn = null;
            if (spawn != null && player != null)
                player.Teleport(spawn.transform.position, spawn.transform.rotation);

            var anchor = FindAnyObjectByType<RoomCameraAnchor>();
            if (anchor != null && roomCamera != null)
                roomCamera.SetRoom(anchor.transform.position, anchor.transform.rotation, anchor.RoomCenter);

            // First room of the session becomes the checkpoint until a real one is reached.
            if (checkpointScene == null && spawn != null)
            {
                checkpointScene = scene.name;
                checkpointSpawn = spawn.Id;
            }

            // The intro starts only now, once the player and camera are in place.
            var intro = FindAnyObjectByType<IntroCutscene>();
            if (intro != null) intro.TryPlay();

            // Load the rooms and corridors around this one.
            if (facility == null) facility = GetComponent<FacilityDirector>();
            if (facility != null) facility.OnRoomLoaded(scene);
        }

        /// <summary>Load another room and place the player at the given spawn point.</summary>
        public void GoToRoom(string sceneName, string spawnId)
        {
            pendingSpawn = spawnId;
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }

        public void SetCheckpoint(string spawnId) => SetCheckpoint(SceneManager.GetActiveScene().name, spawnId);

        /// <summary>The checkpoint is this spawn point in this room (several rooms can be loaded at once).</summary>
        public void SetCheckpoint(string sceneName, string spawnId)
        {
            checkpointScene = sceneName;
            checkpointSpawn = spawnId;
            CheckpointChanged?.Invoke(checkpointScene, checkpointSpawn);
        }

        public bool IsCheckpoint(string sceneName, string spawnId) =>
            checkpointScene == sceneName && checkpointSpawn == spawnId;

        /// <summary>Reloads the checkpoint room (resetting it) and puts the player at the checkpoint.</summary>
        public void ReturnToCheckpoint()
        {
            string scene = checkpointScene ?? SceneManager.GetActiveScene().name;
            GoToRoom(scene, checkpointSpawn);
        }

        /// <summary>Forget the checkpoint (used by tests).</summary>
        public void ClearCheckpoint()
        {
            checkpointScene = null;
            checkpointSpawn = null;
        }
    }
}

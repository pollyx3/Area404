using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Area404
{
    /// <summary>
    /// Puts the rooms together into one facility (on the Core object, next to the GameManager).
    ///
    /// The room the game starts in (or comes back to at a checkpoint) stays where its scene puts it, around the
    /// origin. Around it this loads, moved to their places on the <see cref="FacilityMap"/>:
    ///  - the facility shell (corridors, the rooms the player never enters and their guards),
    ///  - the room before (live, but its way into this room is shut),
    ///  - the room after (frozen: everything in it stands still, its entrance open).
    /// The player walks from room to room: once well inside the next room, that room wakes up, its entrance shuts
    /// behind the player (no going back) and becomes the checkpoint, the camera glides over to it, and the room after it is loaded.
    /// In a corridor (a <see cref="CameraZone"/>) the camera frames the corridor.
    /// </summary>
    public class FacilityDirector : MonoBehaviour
    {
        /// <summary>Off = every room plays on its own, as before (the room tests use this).</summary>
        public static bool Enabled = true;
        public static FacilityDirector Instance { get; private set; }

        [SerializeField] GameManager gameManager;
        [SerializeField] RoomCamera roomCamera;
        [Tooltip("How far inside the next room the player must be (from its walls) before it counts as entered.")]
        [SerializeField, Min(0f)] float enterMargin = 0.8f;

        class LoadedRoom
        {
            public Scene scene;
            public bool ready;
            public List<Behaviour> frozen;
        }

        FacilityMap map;
        Vector3 origin;          // where the map's origin is in the world
        int current = -1;
        int generation;          // bumped on every fresh start, so late loads from before are thrown away
        readonly Dictionary<int, LoadedRoom> rooms = new Dictionary<int, LoadedRoom>();
        readonly Dictionary<string, (int index, bool freeze, int gen)> pending = new Dictionary<string, (int, bool, int)>();
        Scene shell;
        Vector3 cameraFocus;

        /// <summary>Raised when the player walks into another room (its index on the map).</summary>
        public event Action<int> RoomEntered;

        public bool IsActive => Enabled && current >= 0 && map != null;
        public int CurrentIndex => current;
        public FacilityMap Map => map;
        public Scene CurrentScene => rooms.TryGetValue(current, out var r) ? r.scene : default;
        public bool ShellLoaded => shell.IsValid() && shell.isLoaded;
        /// <summary>Where on the map a room is, in the world.</summary>
        public Vector3 WorldPosition(int index) => origin + map[index].position;

        public bool IsReady(int index) => rooms.TryGetValue(index, out var r) && r.ready;
        public Scene SceneOf(int index) => rooms.TryGetValue(index, out var r) ? r.scene : default;
        public bool IsFrozen(int index) => rooms.TryGetValue(index, out var r) && r.frozen != null && r.frozen.Count > 0;

        /// <summary>True if this scene is the room the player is in (always true when rooms play on their own).</summary>
        public static bool IsCurrentRoom(Scene scene) =>
            Instance == null || !Instance.IsActive || Instance.CurrentScene == scene;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (gameManager == null) gameManager = GetComponent<GameManager>();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        /// <summary>
        /// A room was loaded on its own (game start, a checkpoint, a test): it becomes the middle of the facility.
        /// Everything loaded around the last one is already gone.
        /// </summary>
        public void OnRoomLoaded(Scene scene)
        {
            generation++;
            rooms.Clear();
            pending.Clear();
            shell = default;
            current = -1;
            if (!Enabled) return;
            map = FacilityMap.Load();
            if (map == null) return;
            int index = map.IndexOf(scene.name);
            if (index < 0) return;

            current = index;
            origin = -map[index].position;
            rooms[index] = new LoadedRoom { scene = scene, ready = true };
            var anchor = RoomScenes.Find<RoomCameraAnchor>(scene);
            cameraFocus = anchor != null ? anchor.RoomCenter : Vector3.zero;

            Load(map.ShellScene, -1, false);
            if (index > 0) Load(map[index - 1].scene, index - 1, false);
            if (index + 1 < map.Count) Load(map[index + 1].scene, index + 1, true);
        }

        void Load(string sceneName, int index, bool freeze)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName)) return;
            if (index >= 0) rooms[index] = new LoadedRoom();
            pending[sceneName] = (index, freeze, generation);
            SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        }

        // Awake has run in the new scene, Start hasn't: move it into place (and freeze it) now.
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Additive || !pending.TryGetValue(scene.name, out var p)) return;
            pending.Remove(scene.name);
            if (p.gen != generation) { SceneManager.UnloadSceneAsync(scene); return; }

            RoomScenes.SetSun(scene, false); // the current room's sun lights everything
            if (p.index < 0)
            {
                shell = scene;
                RoomScenes.Shift(scene, origin);
                return;
            }
            RoomScenes.Shift(scene, origin + map[p.index].position);
            var room = rooms[p.index];
            room.scene = scene;
            if (p.freeze) room.frozen = RoomScenes.Freeze(scene);
            room.ready = true;
            // The room after the current one: its way in is open (the way back into the current one stays shut).
            if (p.index == current + 1)
            {
                var entrance = RoomScenes.Find<RoomEntrance>(scene);
                if (entrance != null) entrance.OpenForArrival();
            }
        }

        void Update()
        {
            if (!IsActive || gameManager == null || gameManager.Player == null) return;
            Vector3 p = gameManager.Player.transform.position;

            if (rooms.TryGetValue(current + 1, out var next) && next.ready)
            {
                var bounds = RoomScenes.BoundsOf(next.scene);
                if (bounds != null && bounds.Contains(p, enterMargin)) EnterRoom(current + 1);
            }
            UpdateCamera(p);
        }

        void EnterRoom(int index)
        {
            int left = current;
            current = index;
            var room = rooms[index];
            RoomScenes.Wake(room.frozen);
            room.frozen = null;
            SceneManager.SetActiveScene(room.scene);
            foreach (var kv in rooms) RoomScenes.SetSun(kv.Value.scene, kv.Key == index);
            var entrance = RoomScenes.Find<RoomEntrance>(room.scene);
            if (entrance != null) entrance.Seal();
            SaveCheckpoint(room.scene);

            // Leaving a room ends its alarm.
            if (rooms.TryGetValue(left, out var old))
            {
                var alert = GuardAlert.For(old.scene);
                if (alert != null) alert.End();
            }
            // Two rooms back is out of sight: let it go.
            if (rooms.TryGetValue(index - 2, out var gone))
            {
                rooms.Remove(index - 2);
                if (gone.scene.IsValid() && gone.scene.isLoaded) SceneManager.UnloadSceneAsync(gone.scene);
            }
            if (index + 1 < map.Count && !rooms.ContainsKey(index + 1)) Load(map[index + 1].scene, index + 1, true);
            Debug.Log($"[Area404] Into {room.scene.name}");
            RoomEntered?.Invoke(index);
        }

        /// <summary>
        /// Every room walked into is the new checkpoint: there is no going back, and the player may walk in beside the
        /// room's checkpoint pad (or the room has none).
        /// </summary>
        void SaveCheckpoint(Scene scene)
        {
            var pad = RoomScenes.Find<Checkpoint>(scene);
            var spawn = pad != null && pad.Spawn != null ? pad.Spawn : RoomScenes.Find<SpawnPoint>(scene);
            if (spawn != null) gameManager.SetCheckpoint(scene.name, spawn.Id);
        }

        void UpdateCamera(Vector3 playerPosition)
        {
            if (roomCamera == null) return;
            var anchor = RoomScenes.Find<RoomCameraAnchor>(CurrentScene);
            if (anchor == null) return;
            var zone = CameraZone.At(playerPosition);
            Vector3 focus = zone != null ? zone.Focus : anchor.RoomCenter;
            focus.y = anchor.RoomCenter.y;
            if ((focus - cameraFocus).sqrMagnitude < 0.0001f) return;
            cameraFocus = focus;
            // Same angle and distance as the room's own camera pose, just over another spot.
            Vector3 offset = anchor.transform.position - anchor.RoomCenter;
            roomCamera.SetRoom(focus + offset, anchor.transform.rotation, focus, snap: false);
        }
    }
}

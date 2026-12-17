using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Area404.Tests
{
    static class RoomTestUtil
    {
        /// <summary>Fresh load of a room with no saved checkpoint; waits until the player is placed.</summary>
        public static IEnumerator LoadRoom(string scene)
        {
            Time.timeScale = 1f;
            IntroCutscene.Skip = true; // tests start straight in gameplay; IntroCutscenePlayTests turns it back on
            FacilityDirector.Enabled = false; // each room on its own; FacilityPlayTests turns the facility on
            GameplayLock.Locked = false; // e.g. left on by an end-screen test
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ClearCheckpoint();
                // Start every room at normal size (a test before may have left the alien big).
                var p = GameManager.Instance.Player;
                if (p != null)
                {
                    p.Meter.ResetToNormal();
                    var balloon = p.GetComponent<BalloonSize>();
                    if (balloon != null) balloon.SnapToTarget();
                }
            }
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return new WaitForSeconds(0.5f);
            Assert.IsNotNull(GameManager.Instance, "Core / GameManager should exist");
        }

        /// <summary>
        /// Runs the game faster for tests that mostly wait for guards to walk or bodies to wake.
        /// Physics keeps its fixed step (it just takes more steps per frame), so the game plays the same.
        /// LoadRoom puts it back to normal speed for the next test.
        /// </summary>
        public static void FastForward(float scale = 3f) => Time.timeScale = scale;

        public static IEnumerator WaitForScene(string scene, float timeout = 3f)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.3f);
        }

        public static PlayerController Player => GameManager.Instance.Player;

        /// <summary>
        /// The open room used to test mechanics that don't belong to one room (swallow/spit, size, jump...):
        /// Room_02 with its own guard and alarm switched off, plus a slow guard "Guard_Slow_Target",
        /// a fast guard "Guard_Fast_Watcher", a crate and a can, all from the real prefabs.
        /// Room_02's only obstacle on the floor is the breakable crate in the bottom-right corner (x 8.8..10.2, z -5.2..-3.8).
        /// </summary>
        public static IEnumerator LoadArena()
        {
            yield return LoadRoom(Arena);
            foreach (var g in Object.FindObjectsByType<Guard>(FindObjectsSortMode.None)) g.gameObject.SetActive(false);
            var alert = GuardAlert.Current;
            if (alert != null) alert.gameObject.SetActive(false); // no alert mode: these tests are about the mechanic itself
            Spawn("Guard_Slow", "Guard_Slow_Target", new Vector3(-2.8f, 0f, 1.4f), 90f);
            Spawn("Guard_Fast", "Guard_Fast_Watcher", new Vector3(-7f, 0f, 5.32f), 90f);
            Spawn("Item_Crate", "Item_Crate", new Vector3(-6.3f, 0.3f, 2.52f), 0f);
            Spawn("Item_Can", "Item_Can", new Vector3(3f, 0.25f, -5.5f), 0f);
            yield return new WaitForSeconds(0.2f);
        }

        public const string Arena = "Room_02";

        /// <summary>
        /// Watches a guard on its patrol for a while and reports its top walking speed (m/s over any 0.5s stretch),
        /// ignoring the moments it stands still to look around or goes to check a noise.
        /// </summary>
        public static IEnumerator TopPatrolSpeed(Guard g, float seconds, System.Action<float> result)
        {
            var samples = new System.Collections.Generic.Queue<(float t, Vector3 p)>();
            float best = 0f;
            for (float end = Time.time + seconds; Time.time < end; )
            {
                if (g.IsLookingBack || g.IsInvestigating) samples.Clear();
                else
                {
                    Vector3 p = g.transform.position; p.y = 0f;
                    samples.Enqueue((Time.time, p));
                    while (samples.Count > 1 && Time.time - samples.Peek().t > 0.5f) samples.Dequeue();
                    var first = samples.Peek();
                    float dt = Time.time - first.t;
                    if (dt > 0.4f) best = Mathf.Max(best, Vector3.Distance(first.p, p) / dt);
                }
                yield return null;
            }
            result(best);
        }

        /// <summary>Puts a copy of a prefab from Assets/Prefabs into the current room.</summary>
        public static GameObject Spawn(string prefab, string name, Vector3 position, float yaw)
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefab}.prefab");
            Assert.IsNotNull(asset, $"prefab {prefab} not found");
            var go = Object.Instantiate(asset, position, Quaternion.Euler(0f, yaw, 0f));
            go.name = name;
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            return go;
#else
            Assert.Ignore("needs the Editor's AssetDatabase");
            return null;
#endif
        }

        /// <summary>Rooms were scaled up by this much in width/depth (heights unchanged).</summary>
        public const float S = 1.4f;

        /// <summary>A point in a room, given in the original (pre-scale) layout coordinates.</summary>
        public static Vector3 P(float x, float y, float z) => new Vector3(x * S, y, z * S);
    }
}

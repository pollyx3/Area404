using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Area404.Tests
{
    static class RoomTestUtil
    {
        /// <summary>Fresh load of a room with no saved checkpoint; waits until the player is placed.</summary>
        public static IEnumerator LoadRoom(string scene)
        {
            Time.timeScale = 1f;
            IntroCutscene.Skip = true; // tests start straight in gameplay; IntroCutscenePlayTests turns it back on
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

        public static IEnumerator WaitForScene(string scene, float timeout = 3f)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.3f);
        }

        public static PlayerController Player => GameManager.Instance.Player;

        /// <summary>Rooms were scaled up by this much in width/depth (heights unchanged).</summary>
        public const float S = 1.4f;

        /// <summary>A point in a room, given in the original (pre-scale) layout coordinates.</summary>
        public static Vector3 P(float x, float y, float z) => new Vector3(x * S, y, z * S);
    }
}

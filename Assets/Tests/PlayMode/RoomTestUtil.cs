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
            if (GameManager.Instance != null) GameManager.Instance.ClearCheckpoint();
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
    }
}

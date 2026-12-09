using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>Opening of the game in Room_01: zoomed in on the tank, the alien lies down, gets up,
    /// the camera pulls back, and only then do controls and guards start.</summary>
    public class IntroCutscenePlayTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            IntroCutscene.Skip = true;
            GameplayLock.Locked = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator IntroPlaysOnceThenGameStarts()
        {
            yield return RoomTestUtil.LoadRoom("Room_02"); // start anywhere but Room_01
            IntroCutscene.Skip = false;
            IntroCutscene.ResetPlayed();
            GameManager.Instance.ClearCheckpoint();
            yield return SceneManager.LoadSceneAsync("Room_01", LoadSceneMode.Single);
            yield return new WaitForSeconds(0.3f);

            var player = RoomTestUtil.Player;
            var cam = Camera.main.GetComponent<RoomCamera>();
            Assert.IsTrue(IntroCutscene.IsPlaying, "intro plays when the game starts in Room_01");
            Assert.IsTrue(GameplayLock.Locked, "game hasn't started yet");
            Assert.IsTrue(player.IsLocked, "no controls during the intro");
            Assert.Less(Vector3.Dot(player.transform.up, Vector3.up), 0.3f, "alien lies down at first");
            float closeDist = Vector3.Distance(cam.transform.position, player.transform.position);
            float restDist = Vector3.Distance(cam.RestingPosition, player.transform.position);
            Assert.Less(closeDist, restDist * 0.75f, "camera starts zoomed in");

            var guard = Object.FindAnyObjectByType<Guard>();
            Vector3 guardStart = guard.transform.position;

            float timeout = Time.time + 15f;
            while (IntroCutscene.IsPlaying && Time.time < timeout) yield return null;
            Assert.IsFalse(IntroCutscene.IsPlaying, "intro ends");
            Assert.AreEqual(guardStart.x, guard.transform.position.x, 0.01f, "guard waits for the intro");
            Assert.AreEqual(guardStart.z, guard.transform.position.z, 0.01f, "guard waits for the intro");
            Assert.IsFalse(GameplayLock.Locked);
            Assert.IsFalse(player.IsLocked, "controls on after the intro");
            Assert.Greater(Vector3.Dot(player.transform.up, Vector3.up), 0.99f, "alien stands up");
            Assert.Less(Vector3.Distance(cam.transform.position, cam.RestingPosition), 0.2f, "camera back at the room view");

            // The guard first waits at its patrol point, then walks.
            float moveBy = Time.time + 5f;
            while (Vector3.Distance(guard.transform.position, guardStart) < 0.1f && Time.time < moveBy) yield return null;
            Assert.Greater(Vector3.Distance(guard.transform.position, guardStart), 0.1f, "guard patrols once the game starts");

            // Back to the checkpoint (caught): no replay.
            GameManager.Instance.ReturnToCheckpoint();
            yield return RoomTestUtil.WaitForScene("Room_01");
            Assert.IsFalse(IntroCutscene.IsPlaying, "intro plays only once per session");
            Assert.IsFalse(GameplayLock.Locked);
        }
    }
}

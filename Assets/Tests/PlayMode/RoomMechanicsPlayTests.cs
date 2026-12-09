using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>Rooms and checkpoints: a catch anywhere goes back to the last checkpoint, and reloading a room resets it.</summary>
    public class RoomMechanicsPlayTests
    {
        static readonly Vector3 Room01Spawn = P(-6.5f, 1.1f, 0f);   // inside the glass tank

        [UnityTest]
        public IEnumerator CaughtInAnotherRoomReturnsToRoom01Checkpoint()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            Assert.AreEqual("Room_01", GameManager.Instance.CheckpointScene);
            GameManager.Instance.GoToRoom("Room_02", null);
            yield return RoomTestUtil.WaitForScene("Room_02");

            var player = RoomTestUtil.Player;
            LossHandler.Instance.Lose("CAUGHT!", "Back to checkpoint");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return RoomTestUtil.WaitForScene("Room_01");

            Assert.AreEqual(50f, player.Meter.Value);
            Assert.AreEqual(Room01Spawn.x, player.transform.position.x, 0.3f);
            Assert.AreEqual(Room01Spawn.z, player.transform.position.z, 0.3f);
        }

        [UnityTest]
        public IEnumerator ReloadingRoomResetsTheBrokenCrate()
        {
            yield return RoomTestUtil.LoadRoom("Room_02");
            Object.FindAnyObjectByType<BreakableCrate>().Break(null, silent: true);
            Assert.IsTrue(Object.FindAnyObjectByType<BreakableCrate>().IsBroken);
            GameManager.Instance.ReturnToCheckpoint();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name);
            Assert.IsFalse(Object.FindAnyObjectByType<BreakableCrate>().IsBroken, "the room comes back as it was");
        }
    }
}

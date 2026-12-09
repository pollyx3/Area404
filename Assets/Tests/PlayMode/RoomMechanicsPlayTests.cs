using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>Stage 2: each environment mechanic reacts to the right gravity state, plus rooms and checkpoints.
    /// These mechanics live in Sandbox_GravityPuzzle (the old Room_02), outside the main path.</summary>
    public class RoomMechanicsPlayTests
    {
        const string Puzzle = "Sandbox_GravityPuzzle"; // the old Room_02, kept outside the main path
        static readonly Vector3 Room01Spawn = P(-6.5f, 1.1f, 0f);   // inside the glass tank
        static readonly Vector3 Room03Spawn = Room03PlayTests.Spawn;

        [UnityTest]
        public IEnumerator ExitPadLoadsNextRoomAtItsSpawn()
        {
            yield return RoomTestUtil.LoadRoom("TestRoom");
            RoomTestUtil.Player.Teleport(P(6.5f, 0.8f, -3.2f), Quaternion.identity);
            yield return RoomTestUtil.WaitForScene("Room_01");
            var p = RoomTestUtil.Player.transform.position;
            Assert.AreEqual(Room01Spawn.x, p.x, 0.3f);
            Assert.AreEqual(Room01Spawn.z, p.z, 0.3f);
        }

        [UnityTest]
        public IEnumerator WindPushesNormalButNotHeavy()
        {
            yield return RoomTestUtil.LoadRoom(Puzzle);
            var player = RoomTestUtil.Player;
            var start = P(-3.25f, 0.8f, 0f);

            player.Meter.SetValue(50f);
            player.Teleport(start, Quaternion.identity);
            yield return new WaitForSeconds(0.6f);
            float normalDx = player.transform.position.x - start.x;

            player.Meter.SetValue(80f);
            player.Teleport(start, Quaternion.identity);
            yield return new WaitForSeconds(0.6f);
            float heavyDx = player.transform.position.x - start.x;

            Debug.Log($"Wind push in 0.6s: normal dx={normalDx:0.00}, heavy dx={heavyDx:0.00}");
            Assert.Less(normalDx, -0.75f, "normal gravity should be blown back");
            Assert.AreEqual(0f, heavyDx, 0.1f, "heavy gravity should ignore the wind");
        }

        [UnityTest]
        public IEnumerator WeakFloorBreaksOnlyOnHeavyLandingAndPlateOpensDoor()
        {
            yield return RoomTestUtil.LoadRoom(Puzzle);
            var player = RoomTestUtil.Player;
            var weak = Object.FindAnyObjectByType<WeakFloor>();
            var plate = Object.FindAnyObjectByType<PressurePlate>();
            var door = Object.FindAnyObjectByType<Door>();
            var above = P(1.5f, 2.5f, -0.5f);

            player.Meter.SetValue(50f);
            player.Teleport(above, Quaternion.identity);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(weak.IsBroken, "normal landing must not break the weak floor");
            Assert.Greater(player.transform.position.y, 0.5f, "player stands on the weak floor");

            player.Meter.SetValue(80f);
            player.Teleport(above, Quaternion.identity);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(weak.IsBroken, "heavy landing breaks the weak floor");
            Assert.Less(player.Collider.bounds.min.y, -0.5f, "player fell into the pit (feet down in it)");
            Assert.IsTrue(plate.IsPressed, "heavy player on the plate presses it");
            Assert.IsTrue(door.IsOpen, "plate opens the door");
        }

        [UnityTest]
        public IEnumerator PlateIgnoresNormalGravity()
        {
            yield return RoomTestUtil.LoadRoom(Puzzle);
            var player = RoomTestUtil.Player;
            Object.FindAnyObjectByType<WeakFloor>().Break();
            player.Meter.SetValue(50f);
            player.Teleport(P(1.5f, 0f, -0.5f), Quaternion.identity);
            yield return new WaitForSeconds(1.0f);
            Assert.IsFalse(Object.FindAnyObjectByType<PressurePlate>().IsPressed);
            Assert.IsFalse(Object.FindAnyObjectByType<Door>().IsOpen);
        }

        [UnityTest]
        public IEnumerator VentLeadsToRoom03()
        {
            yield return RoomTestUtil.LoadRoom(Puzzle);
            RoomTestUtil.Player.Teleport(P(7f, 3.3f, 4.6f), Quaternion.identity);
            yield return RoomTestUtil.WaitForScene("Room_03");
            Assert.AreEqual(Room03Spawn.x, RoomTestUtil.Player.transform.position.x, 0.3f, "arrives at Room_03's spawn");
        }

        [UnityTest]
        public IEnumerator CaughtInAnotherRoomReturnsToRoom01Checkpoint()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            Assert.AreEqual("Room_01", GameManager.Instance.CheckpointScene);
            GameManager.Instance.GoToRoom(Puzzle, null);
            yield return RoomTestUtil.WaitForScene(Puzzle);

            var player = RoomTestUtil.Player;
            LossHandler.Instance.Lose("CAUGHT!", "Back to checkpoint");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return RoomTestUtil.WaitForScene("Room_01");

            Assert.AreEqual(50f, player.Meter.Value);
            Assert.AreEqual(Room01Spawn.x, player.transform.position.x, 0.3f);
            Assert.AreEqual(Room01Spawn.z, player.transform.position.z, 0.3f);
        }

        [UnityTest]
        public IEnumerator ReloadingRoomResetsBrokenFloor()
        {
            yield return RoomTestUtil.LoadRoom(Puzzle);
            Object.FindAnyObjectByType<WeakFloor>().Break();
            GameManager.Instance.ReturnToCheckpoint();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(Puzzle, SceneManager.GetActiveScene().name);
            Assert.IsFalse(Object.FindAnyObjectByType<WeakFloor>().IsBroken);
        }
    }
}

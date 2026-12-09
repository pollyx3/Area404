using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>
    /// Stage 3: guards see only inside their cone, obstacles block it, and a catch is instant.
    /// Runs in Room_03 (it has pillars and a checkpoint): its four slow guards are parked against the
    /// right wall and a fast guard is added from the prefab.
    /// </summary>
    public class GuardPlayTests
    {
        static readonly Vector3 Room03Spawn = Room03PlayTests.Spawn;
        // An open strip along the bottom of Room_03: nothing between x -8 and 7 for z -7..-2.4.
        static readonly Vector3 GuardSpot = new Vector3(0f, 0f, -5f);
        Guard fast, slow;
        Guard[] all;
        PlayerController player;
        bool caught;

        [UnitySetUp]
        public IEnumerator LoadRoom03()
        {
            yield return RoomTestUtil.LoadRoom("Room_03");
            RoomTestUtil.Spawn("Guard_Fast", "Guard_Fast_Test", new Vector3(11.6f, 0f, -6f), 90f);
            yield return null;
            all = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            fast = all.First(g => g.Type.viewRange < 6f);
            slow = all.First(g => g.Type.viewRange >= 6f);
            player = RoomTestUtil.Player;
            // Freeze every patrol and park the guards in a row against the right wall, facing it.
            for (int i = 0; i < all.Length; i++) { all[i].SetPatrol(null); Park(all[i], i); }
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsFalse(LossHandler.Instance.IsRunning, "nobody should be caught during setup");
        }

        [UnityTearDown]
        public IEnumerator WaitForLossToFinish()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
        }

        static void Park(Guard g, int i) => g.PlaceAt(new Vector3(11.6f, 0f, -6.2f + i * 1.1f), Quaternion.Euler(0f, 90f, 0f));

        /// <summary>Place guard and player, then watch in real time whether a catch happens.</summary>
        IEnumerator Place(Guard g, Vector3 guardFeet, float yaw, Vector3 playerCenter, float watch = 0.4f)
        {
            g.PlaceAt(guardFeet, Quaternion.Euler(0f, yaw, 0f));
            player.Teleport(playerCenter, Quaternion.identity);
            caught = false;
            float end = Time.realtimeSinceStartup + watch;
            while (Time.realtimeSinceStartup < end)
            {
                if (LossHandler.Instance.IsRunning && LossHandler.Instance.LastTitle == "CAUGHT!") caught = true;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SlowGuardCatchesPlayerInFront()
        {
            yield return Place(slow, GuardSpot, 90f, GuardSpot + new Vector3(2.5f, 0.8f, 0f));
            Assert.IsTrue(caught, "slow guard should catch at 2.5m");
        }

        [UnityTest]
        public IEnumerator FastGuardCatchesUpClose()
        {
            yield return Place(fast, GuardSpot, 90f, GuardSpot + new Vector3(2.5f, 0.8f, 0f));
            Assert.IsTrue(caught, "fast guard should catch at 2.5m");
        }

        [UnityTest]
        public IEnumerator FastGuardCannotSeeSixMetersAway()
        {
            yield return Place(fast, GuardSpot, 90f, GuardSpot + new Vector3(6f, 0.8f, 0f));
            Assert.IsFalse(caught, "fast guard (4m range) must not see 6m away");
        }

        [UnityTest]
        public IEnumerator SlowGuardSeesSixMetersAway()
        {
            yield return Place(slow, GuardSpot, 90f, GuardSpot + new Vector3(6f, 0.8f, 0f));
            Assert.IsTrue(caught, "slow guard (8m range) sees 6m away");
        }

        [UnityTest]
        public IEnumerator CannotSeeBehind()
        {
            yield return Place(slow, GuardSpot, 90f, GuardSpot + new Vector3(-2.5f, 0.8f, 0f));
            Assert.IsFalse(caught, "behind the guard");
        }

        [UnityTest]
        public IEnumerator CannotSeeToTheSide()
        {
            yield return Place(slow, GuardSpot, 90f, GuardSpot + new Vector3(0f, 0.8f, -2.3f));
            Assert.IsFalse(caught, "directly to the side");
        }

        [UnityTest]
        public IEnumerator PillarBlocksTheView()
        {
            // Pillar_3 (x 7.7..9.3, z -0.8..0.8) stands between the guard and the player, 6m apart.
            yield return Place(slow, new Vector3(8.5f, 0f, -3f), 0f, new Vector3(8.5f, 0.8f, 3f));
            Assert.IsFalse(caught, "pillar blocks the cone");
            Assert.Less(slow.ViewDistance(Vector3.forward), 2.5f, "drawn cone is cut short by the pillar too");
        }

        [UnityTest]
        public IEnumerator ConeStopsAtTheRoomEdge()
        {
            // Facing the low front wall from 0.8m away: the view (and drawn cone) ends at the room edge.
            fast.PlaceAt(P(-1.8f, 0f, -4.2f), Quaternion.Euler(0f, 180f, 0f));
            yield return null;
            Assert.Less(fast.ViewDistance(Vector3.back), 0.8f * S + 0.2f);
            Assert.IsFalse(fast.CanSee(P(-1.8f, 0.8f, -6f)), "nothing outside the room is visible");
        }

        [UnityTest]
        public IEnumerator CatchReturnsToCheckpoint()
        {
            yield return Place(slow, GuardSpot, 90f, GuardSpot + new Vector3(2.5f, 0.8f, 0f));
            Assert.IsTrue(caught);
            while (LossHandler.Instance.IsRunning) yield return null;
            yield return RoomTestUtil.WaitForScene("Room_03");
            Assert.AreEqual(Room03Spawn.x, player.transform.position.x, 0.3f);
            Assert.AreEqual(Room03Spawn.z, player.transform.position.z, 0.3f);
            Assert.AreEqual(50f, player.Meter.Value, "meter resets after a catch");
        }
    }
}

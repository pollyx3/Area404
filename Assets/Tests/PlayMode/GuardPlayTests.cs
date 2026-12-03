using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>Stage 3 (in Sandbox_Guards, the old Room_03): guards see only inside their cone, obstacles block it, and a catch is instant.</summary>
    public class GuardPlayTests
    {
        static readonly Vector3 Room03Spawn = P(-7.5f, 0.8f, -3.5f);
        static readonly Vector3 ParkSpot = P(8.3f, 0f, -4.3f);
        Guard fast, slow;
        PlayerController player;
        bool caught;

        [UnitySetUp]
        public IEnumerator LoadGuardSandbox()
        {
            yield return RoomTestUtil.LoadRoom("Sandbox_Guards");
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            fast = guards.First(g => g.Type.viewRange < 6f);
            slow = guards.First(g => g.Type.viewRange >= 6f);
            player = RoomTestUtil.Player;
            // Freeze both patrols and park them in a corner facing the wall.
            foreach (var g in guards) { g.SetPatrol(null); Park(g); }
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsFalse(LossHandler.Instance.IsRunning, "nobody should be caught during setup");
        }

        [UnityTearDown]
        public IEnumerator WaitForLossToFinish()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
        }

        static void Park(Guard g) => g.PlaceAt(ParkSpot, Quaternion.Euler(0f, 90f, 0f));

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
            yield return Place(slow, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(2.5f, 0.8f, 0f));
            Assert.IsTrue(caught, "slow guard should catch at 2.5m");
        }

        [UnityTest]
        public IEnumerator FastGuardCatchesUpClose()
        {
            yield return Place(fast, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(2.5f, 0.8f, 0f));
            Assert.IsTrue(caught, "fast guard should catch at 2.5m");
        }

        [UnityTest]
        public IEnumerator FastGuardCannotSeeSixMetersAway()
        {
            yield return Place(fast, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(6f, 0.8f, 0f));
            Assert.IsFalse(caught, "fast guard (4m range) must not see 6m away");
        }

        [UnityTest]
        public IEnumerator SlowGuardSeesSixMetersAway()
        {
            yield return Place(slow, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(6f, 0.8f, 0f));
            Assert.IsTrue(caught, "slow guard (8m range) sees 6m away");
        }

        [UnityTest]
        public IEnumerator CannotSeeBehind()
        {
            yield return Place(slow, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(-2.5f, 0.8f, 0f));
            Assert.IsFalse(caught, "behind the guard");
        }

        [UnityTest]
        public IEnumerator CannotSeeToTheSide()
        {
            yield return Place(slow, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(0f, 0.8f, -2.3f));
            Assert.IsFalse(caught, "directly to the side");
        }

        [UnityTest]
        public IEnumerator PillarBlocksTheView()
        {
            // Pillar_C stands between the guard and the player.
            yield return Place(slow, P(3.5f, 0f, -1f), 0f, P(3.5f, 0.8f, 4f));
            Assert.IsFalse(caught, "pillar blocks the cone");
            Assert.Less(slow.ViewDistance(Vector3.forward), 5f * S - 0.1f, "drawn cone is cut short by the pillar too");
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
            yield return Place(slow, P(-2f, 0f, 3.8f), 90f, P(-2f, 0f, 3.8f) + new Vector3(2.5f, 0.8f, 0f));
            Assert.IsTrue(caught);
            while (LossHandler.Instance.IsRunning) yield return null;
            yield return RoomTestUtil.WaitForScene("Sandbox_Guards");
            Assert.AreEqual(Room03Spawn.x, player.transform.position.x, 0.3f);
            Assert.AreEqual(Room03Spawn.z, player.transform.position.z, 0.3f);
            Assert.AreEqual(50f, player.Meter.Value, "meter resets after a catch");
        }

        [UnityTest]
        public IEnumerator GuardsPatrolAndSpawnIsSafe()
        {
            // Fresh room with real patrols: guards move, and standing at the spawn for 12s is never caught.
            yield return RoomTestUtil.LoadRoom("Sandbox_Guards");
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            var start = guards.Select(g => g.transform.position).ToArray();
            var furthest = new float[guards.Length];
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "player was caught standing at the spawn");
                for (int i = 0; i < guards.Length; i++)
                    furthest[i] = Mathf.Max(furthest[i], Vector3.Distance(start[i], guards[i].transform.position));
                yield return null;
            }
            for (int i = 0; i < guards.Length; i++)
                Assert.Greater(furthest[i], 1f, $"{guards[i].name} should patrol");
        }
    }
}

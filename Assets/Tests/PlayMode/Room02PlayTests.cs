using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>
    /// Room_02: arrive mid-left; break the wooden crate with heavy landings to get the hammer;
    /// light-jump to the vent and smash its fan with the hammer (F) mid-air; jump in on the next try.
    /// A guard walks diagonally across the room.
    /// </summary>
    public class Room02PlayTests
    {
        static readonly Vector3 CrateTop = new Vector3(9.5f, 2.2f, -4.5f);
        static readonly Vector3 UnderVent = new Vector3(7f, 0.8f, 5.9f);

        PlayerController player;
        Swallower swallower;
        PowerUser powers;
        BreakableCrate crate;
        BreakableFan fan;
        Guard guard;

        [UnitySetUp]
        public IEnumerator LoadRoom02()
        {
            yield return RoomTestUtil.LoadRoom("Room_02");
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            powers = player.GetComponent<PowerUser>();
            swallower.ClearBelly();
            crate = Object.FindAnyObjectByType<BreakableCrate>();
            fan = Object.FindAnyObjectByType<BreakableFan>();
            guard = Object.FindAnyObjectByType<Guard>();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
            if (swallower != null) swallower.ClearBelly();
        }

        void ParkGuard()
        {
            guard.SetPatrol(null);
            guard.PlaceAt(new Vector3(-11.5f, 0f, -6f), Quaternion.Euler(0f, 180f, 0f)); // corner, facing the front wall
        }

        IEnumerator Hold(Vector3 dir, float seconds, float speed = 4f)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                player.AddPush(dir * speed);
                yield return new WaitForFixedUpdate();
            }
        }

        IEnumerator BreakCrateAndTakeHammer()
        {
            crate.Break();
            yield return new WaitForSeconds(1.2f);
            var hammer = crate.Contents[0].GetComponent<Swallowable>();
            Vector3 h = hammer.transform.position;
            player.Teleport(new Vector3(h.x - 1f, 0.8f, h.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(PowerType.Hammer, swallower.Held.Power);
        }

        /// <summary>Jump at the vent and press F near the top of the jump.</summary>
        IEnumerator JumpAndSwing(float gravity)
        {
            player.Meter.SetValue(gravity);
            player.Teleport(UnderVent, Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            player.RequestJump();
            float peak = 0f;
            bool swung = false;
            for (float t = 0f; t < 2.5f; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.forward * 2f);
                float y = player.transform.position.y;
                peak = Mathf.Max(peak, y);
                if (!swung && y < peak - 0.02f) { powers.Toggle(); swung = true; } // just past the top
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest]
        public IEnumerator ArrivesInTheMiddleOfTheLeftSide()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            GameManager.Instance.GoToRoom("Room_02", null); // what the Room_01 door does
            yield return RoomTestUtil.WaitForScene("Room_02");
            var p = player.transform.position;
            Assert.Less(p.x, -10f, "on the left side");
            Assert.AreEqual(0f, p.z, 0.3f, "in the middle");
            Assert.IsFalse(LossHandler.Instance.IsRunning);
        }

        [UnityTest]
        public IEnumerator CrateIsInTheBottomRightWithAHiddenHammer()
        {
            Assert.Greater(crate.transform.position.x, 5f, "right side");
            Assert.Less(crate.transform.position.z, -2f, "bottom (front) side");
            Assert.AreEqual(1, crate.Contents.Length);
            Assert.IsFalse(crate.Contents[0].activeInHierarchy, "hammer hidden inside");
            Assert.AreEqual(PowerType.Hammer, crate.Contents[0].GetComponent<Swallowable>().Power);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NormalLandingsDoNotBreakTheCrate()
        {
            ParkGuard();
            player.Meter.SetValue(50f);
            player.Teleport(CrateTop, Quaternion.identity);
            yield return new WaitForSeconds(1f);
            player.RequestJump();
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, crate.Hits);
            Assert.Greater(player.transform.position.y, 1.5f, "standing on the crate");
        }

        [UnityTest]
        public IEnumerator SeveralHeavyLandingsBreakTheCrate_AndRevealTheHammer()
        {
            ParkGuard();
            player.Meter.SetValue(80f);
            player.Teleport(CrateTop, Quaternion.identity);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1, crate.Hits, "first heavy landing");
            Assert.IsFalse(crate.IsBroken, "one landing is not enough");
            for (int i = 0; i < crate.HitsToBreak && !crate.IsBroken; i++)
            {
                player.RequestJump();
                yield return new WaitForSeconds(0.8f);
            }
            Assert.IsTrue(crate.IsBroken, $"broken after {crate.HitsToBreak} heavy landings");
            Assert.IsTrue(crate.Contents[0].activeInHierarchy, "the hammer is out");
        }

        [UnityTest]
        public IEnumerator HammerIsUsedWithF()
        {
            ParkGuard();
            yield return BreakCrateAndTakeHammer();
            Assert.AreEqual(PowerType.Hammer, powers.Current.Type);
            StringAssert.Contains("F  Swing hammer", SwallowHUD.Instance.CurrentPrompt);
            Assert.IsTrue(powers.Toggle(), "F swings");
        }

        [UnityTest]
        public IEnumerator NormalJumpCannotReachTheFan()
        {
            ParkGuard();
            yield return BreakCrateAndTakeHammer();
            yield return JumpAndSwing(50f);
            Assert.IsFalse(fan.IsBroken, "a normal jump is too low to hit the fan");
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator FanBlocksTheVentUntilSmashed_ThenTheNextLightJumpGoesThrough()
        {
            ParkGuard();
            yield return BreakCrateAndTakeHammer();

            // Light jump into the vent without hitting the fan: blocked.
            player.Meter.SetValue(5f);
            player.Teleport(UnderVent, Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            player.RequestJump();
            yield return Hold(Vector3.forward, 2.5f);
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name, "the fan blocks the way");

            // Light jump + F mid-air: the fan breaks.
            yield return JumpAndSwing(5f);
            Assert.IsTrue(fan.IsBroken, "hammer smashed the fan in mid-air");
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name, "smashing it doesn't go through yet");

            // Next light jump: through the vent to the next room.
            player.Teleport(UnderVent, Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            player.RequestJump();
            yield return Hold(Vector3.forward, 2.5f);
            yield return RoomTestUtil.WaitForScene("Room_03");
        }

        [UnityTest]
        public IEnumerator NormalJumpCannotGoThroughTheVentEvenWhenOpen()
        {
            ParkGuard();
            fan.Break();
            player.Meter.SetValue(50f);
            player.Teleport(UnderVent, Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            player.RequestJump();
            yield return Hold(Vector3.forward, 2.5f);
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator GuardWalksDiagonally_LeftToRight_AndSpawnIsSafe()
        {
            Vector3 start = guard.transform.position;
            float minX = start.x, maxX = start.x, minZ = start.z, maxZ = start.z;
            float tMinX = 0f, tMaxX = 0f;
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "caught standing at the spawn");
                Vector3 p = guard.transform.position;
                if (p.x < minX) { minX = p.x; tMinX = t; }
                if (p.x > maxX) { maxX = p.x; tMaxX = t; }
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
                yield return null;
            }
            Debug.Log($"Guard covered x {minX:0.0}..{maxX:0.0}, z {minZ:0.0}..{maxZ:0.0}");
            Assert.Greater(maxX - minX, 8f, "crosses the room left-right");
            Assert.Greater(maxZ - minZ, 4f, "and front-back at the same time (diagonal)");
            Assert.Less(start.x, 0f, "starts on the left");
            Assert.Greater(tMaxX, tMinX, "walks from the left to the right first");
        }
    }
}

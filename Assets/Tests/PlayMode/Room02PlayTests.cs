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
            if (player != null) player.GetComponent<Rigidbody>().isKinematic = false; // undo HidePlayer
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
            crate.Break(null, silent: true);
            yield return new WaitForSeconds(1.2f);
            var hammer = crate.Contents[0].GetComponent<Swallowable>();
            Vector3 h = hammer.transform.position;
            player.Teleport(new Vector3(h.x - 1f, 0.8f, h.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.6f);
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

        void HidePlayer()
        {
            player.GetComponent<Rigidbody>().isKinematic = true;
            player.Teleport(new Vector3(0f, 30f, 0f), Quaternion.identity);
        }

        [UnityTest]
        public IEnumerator SmashingTheCrateIsHeard_TheGuardWalksOverToLook()
        {
            HidePlayer();
            yield return new WaitForSeconds(0.2f);
            float startDist = Vector3.Distance(guard.transform.position, crate.transform.position);
            crate.Break(player);
            yield return null;
            Assert.IsTrue(guard.IsInvestigating, "the guard heard the crate break and leaves its patrol");
            Assert.Less(Vector3.Distance(guard.InvestigatePoint, crate.transform.position), 0.5f);
            float closest = startDist;
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                closest = Mathf.Min(closest, Vector3.Distance(guard.transform.position, crate.transform.position));
                yield return null;
            }
            Assert.Less(closest, 3f, "it walked over to the crate");
            Assert.IsFalse(GuardAlert.Current.IsActive, "the hammer is still lying there: nothing missing yet");
            player.GetComponent<Rigidbody>().isKinematic = false;
        }

        [UnityTest]
        public IEnumerator BrokenCrateWithTheHammerGone_SeenByAGuard_RaisesTheAlert()
        {
            var alert = GuardAlert.Current;
            Assert.IsNotNull(alert, "Room_02 has an alert mode");
            HidePlayer();
            guard.SetPatrol(null);
            guard.PlaceAt(crate.transform.position + new Vector3(-3f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f)); // looking at the crate
            crate.Break(null, silent: true);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(alert.IsActive, "broken crate, hammer still there: not yet");
            crate.Contents[0].SetActive(false); // the hammer was swallowed
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(alert.IsActive, "broken crate and the hammer is gone: alert");
            player.GetComponent<Rigidbody>().isKinematic = false;
        }

        [UnityTest]
        public IEnumerator HammerTaken_TheGuardFindsTheBrokenCrateOnItsPatrol_AndGoesOnAlert()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            var alert = GuardAlert.Current;
            HidePlayer();
            yield return null;
            Assert.IsFalse(alert.BannerShowing, "no ALARM banner before the alert");
            Assert.AreEqual(guard.Type.coneColor, guard.GetComponentInChildren<VisionCone>().CurrentColor, "normal (yellow) cone");
            float normal = 0f;
            yield return RoomTestUtil.TopPatrolSpeed(guard, 5f, v => normal = v);

            // Smash the crate (loud): the guard comes to look, but the hammer is still there.
            crate.Break(player);
            yield return null;
            float end = Time.time + 20f;
            while (guard.IsInvestigating && Time.time < end) yield return null;
            Assert.IsFalse(guard.IsInvestigating, "back on its patrol");
            Assert.IsFalse(alert.IsActive, "nothing missing yet");

            // The hammer is swallowed while the guard is away; its own patrol has to bring it back to see that.
            crate.Contents[0].SetActive(false);
            float taken = Time.time;
            end = Time.time + 40f;
            while (!alert.IsActive && Time.time < end) yield return null;
            Debug.Log($"Room_02 guard noticed the hammer gone after {Time.time - taken:0.0}s");
            Assert.IsTrue(alert.IsActive, "the patrolling guard notices the broken crate with the hammer gone");
            yield return null;
            Assert.IsTrue(alert.BannerShowing, "an ALARM banner is on screen");
            Assert.AreEqual(alert.AlertConeColor, guard.GetComponentInChildren<VisionCone>().CurrentColor, "the guard's cone turns red");

            float fast = 0f;
            yield return RoomTestUtil.TopPatrolSpeed(guard, 15f, v => fast = v);
            Debug.Log($"Room_02 guard: {normal:0.00} m/s before, {fast:0.00} m/s on alert, {guard.SideLooks} side looks");
            Assert.AreEqual(1.5f, fast / normal, 0.15f, "walks 50% faster on alert");
            Assert.Greater(guard.SideLooks, 0, "stops halfway along its patrol to look to the side");
            player.GetComponent<Rigidbody>().isKinematic = false;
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
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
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
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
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

        [UnityTest]
        public IEnumerator GuardAlsoWalksUnderTheVent_ButLeavesTimeToUseIt()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            // The floor right under the vent, where the player jumps from.
            Vector3 underVent = new Vector3(UnderVent.x, 0.8f, UnderVent.z);
            float seenFor = 0f, unseen = 0f, longestUnseen = 0f, closest = float.MaxValue;
            for (float t = 0f; t < 25f; t += Time.deltaTime)
            {
                Vector3 d = guard.transform.position - underVent;
                d.y = 0f;
                closest = Mathf.Min(closest, d.magnitude);
                if (guard.CanSee(underVent)) { seenFor += Time.deltaTime; unseen = 0f; }
                else { unseen += Time.deltaTime; longestUnseen = Mathf.Max(longestUnseen, unseen); }
                yield return null;
            }
            Debug.Log($"Under the vent: watched {seenFor:0.0}s of 25s, longest unwatched {longestUnseen:0.0}s, guard came within {closest:0.0}m");
            Assert.Less(closest, 2f, "the guard walks right up to the vent");
            Assert.Greater(seenFor, 1f, "the spot under the vent is watched part of every loop");
            Assert.Greater(longestUnseen, 5f, "there is still time to smash the fan, land and jump in");
        }

        [UnityTest]
        public IEnumerator HammerSwingIsBigAndStaysVisibleALittle()
        {
            ParkGuard();
            yield return BreakCrateAndTakeHammer();
            var hammer = player.GetComponent<HammerPower>();
            var visual = player.transform.Find("HammerSwing");
            Assert.GreaterOrEqual(visual.localScale.x, 2f, "the swinging hammer is drawn large");
            Assert.IsTrue(powers.Toggle());
            yield return null;
            Assert.IsTrue(visual.gameObject.activeSelf, "visible while swinging");
            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(visual.gameObject.activeSelf, "still visible right after the swing");
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(visual.gameObject.activeSelf, "put away afterwards");
            Assert.IsNotNull(hammer);
        }

        [UnityTest]
        public IEnumerator HammerHeadHitsTheFan_WhereTheDrawnHammerReaches()
        {
            // At fan height but facing away to the side: nothing straight ahead, but the sideways
            // sweep of the drawn hammer passes over the fan.
            ParkGuard();
            yield return BreakCrateAndTakeHammer();
            player.Meter.SetValue(5f);
            player.Teleport(new Vector3(UnderVent.x, 3.4f, 6.1f), Quaternion.Euler(0f, 70f, 0f));
            yield return new WaitForFixedUpdate();
            var hammer = player.GetComponent<HammerPower>();
            Assert.IsTrue(powers.Toggle(), "F swings");
            Assert.IsNull(hammer.LastHit, "nothing straight ahead");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(fan.IsBroken, "the hammer's head smashed the fan during the swing");
        }

        [UnityTest]
        public IEnumerator FlamethrowerOnTheCrate_BurnsCrateAndPlayer_BackToCheckpoint()
        {
            // Bring the flamethrower from Room_01 (the belly travels with the player).
            yield return RoomTestUtil.LoadRoom("Room_01");
            var flamethrower = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).First(s => s.Power == PowerType.Flamethrower);
            player.Teleport(RoomTestUtil.P(-1.8f, 3.3f, 4.4f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(flamethrower, swallower.Held);
            GameManager.Instance.GoToRoom("Room_02", null);
            yield return RoomTestUtil.WaitForScene("Room_02");
            guard = Object.FindAnyObjectByType<Guard>();
            crate = Object.FindAnyObjectByType<BreakableCrate>();
            ParkGuard();
            var flammable = crate.GetComponent<Flammable>();
            Assert.IsNotNull(flammable, "the crate can burn");

            // Face the crate from 1.5m and breathe fire.
            Vector3 c = crate.transform.position;
            player.Teleport(new Vector3(c.x - 1.5f, 0.8f, c.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(PowerType.Flamethrower, powers.Current.Type);
            Assert.IsTrue(powers.Toggle(), "F: fire on");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(flammable.IsBurning, "the crate caught fire");
            Assert.IsTrue(player.GetComponentsInChildren<ParticleSystem>().Any(p => p.name.StartsWith("Fx_Burning")), "the fire spread to the player");
            Assert.IsFalse(crate.IsBroken, "burning is not a way to open it");

            float end = Time.realtimeSinceStartup + 3f;
            while (!LossHandler.Instance.IsRunning && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(LossHandler.Instance.IsRunning, "the alien burns: lost");
            Assert.AreEqual("BURNED!", LossHandler.Instance.LastTitle);
            while (LossHandler.Instance.IsRunning) yield return null;
            yield return RoomTestUtil.WaitForScene("Room_01");
            Assert.IsFalse(player.GetComponentsInChildren<ParticleSystem>(true).Any(p => p.name.StartsWith("Fx_Burning")), "the fire is gone after respawning");
        }

        [UnityTest]
        public IEnumerator ComingWithTheFlamethrower_EOnTheHammer_SwapsThem()
        {
            // The belly travels with the player: the flamethrower from Room_01 is still in it.
            yield return RoomTestUtil.LoadRoom("Room_01");
            player.Teleport(RoomTestUtil.P(-1.8f, 3.3f, 4.4f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.6f);
            var flamethrower = swallower.Held;
            Assert.AreEqual(PowerType.Flamethrower, flamethrower.Power);
            GameManager.Instance.GoToRoom("Room_02", null);
            yield return RoomTestUtil.WaitForScene("Room_02");
            guard = Object.FindAnyObjectByType<Guard>();
            crate = Object.FindAnyObjectByType<BreakableCrate>();
            ParkGuard();
            crate.Break(null, silent: true);
            yield return new WaitForSeconds(1.2f);
            var hammer = crate.Contents[0].GetComponent<Swallowable>();
            Vector3 h = hammer.transform.position;
            player.Teleport(new Vector3(h.x - 1f, 0.8f, h.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(hammer, swallower.Target);
            Assert.IsTrue(SwallowHUD.Instance.Keys.Visible.Any(e => e.key == "E"), "an E badge over the hammer, with the flamethrower in the belly");
            Assert.IsTrue(swallower.TrySwallowTarget(), "E: the flamethrower comes out, the hammer goes in");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(hammer, swallower.Held);
            Assert.AreEqual(PowerType.Hammer, powers.Current.Type);
            Assert.IsTrue(flamethrower.gameObject.activeInHierarchy, "the flamethrower lies on the floor");
        }
    }
}

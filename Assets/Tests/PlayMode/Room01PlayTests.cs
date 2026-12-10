using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>
    /// Room_01: break out of the glass tank (heavy), get the flamethrower from the high shelf (light),
    /// melt the door lock with fire bit by bit while the guard patrols, then leave through the door.
    /// </summary>
    public class Room01PlayTests
    {
        static readonly Vector3 MeltSpot = P(8.2f, 0.8f, 0f);
        static readonly Vector3 HideSpot = P(8.4f, 0.8f, -3.6f);

        PlayerController player;
        Swallower swallower;
        PowerUser powers;
        GlassTank tank;
        MeltableLock lockPart;
        Door door;
        Guard guard;
        Swallowable flamethrower;

        [UnitySetUp]
        public IEnumerator LoadRoom01()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            powers = player.GetComponent<PowerUser>();
            swallower.ClearBelly();
            tank = Object.FindAnyObjectByType<GlassTank>();
            lockPart = Object.FindAnyObjectByType<MeltableLock>();
            door = Object.FindAnyObjectByType<Door>();
            guard = Object.FindAnyObjectByType<Guard>();
            flamethrower = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).First(s => s.Power == PowerType.Flamethrower);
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
            guard.PlaceAt(P(-8f, 0f, -4.3f), Quaternion.Euler(0f, 270f, 0f)); // facing the left wall
        }

        IEnumerator Hold(Vector3 dir, float seconds, float speed = 6f)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                player.AddPush(dir * speed);
                yield return new WaitForFixedUpdate();
            }
        }

        IEnumerator GetFlamethrower()
        {
            player.Teleport(P(-1.8f, 3.3f, 4.4f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(flamethrower, swallower.Held);
        }

        [UnityTest]
        public IEnumerator StartsTrappedInTheTankWithAHint()
        {
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(-6.5f * S, player.transform.position.x, 0.3f, "starts in the tank");
            StringAssert.Contains("glass tank", SwallowHUD.Instance.CurrentHint ?? "", "tank hint is shown");
            yield return Hold(Vector3.right, 1.5f);
            Assert.Less(player.transform.position.x, -5.3f * S, "glass walls keep the alien in");
            Assert.IsFalse(tank.IsBroken);
        }

        [UnityTest]
        public IEnumerator SmallerGrowingDoesNotCrackTheGlass()
        {
            ParkGuard();
            yield return new WaitForSeconds(0.3f);
            player.Meter.SetValue(60f);
            player.RequestJump();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(tank.IsCracked, "a bit bigger still fits");
            Assert.IsFalse(tank.IsBroken);
        }

        [UnityTest]
        public IEnumerator GrowingUntilTheAlienFillsTheTankShattersTheGlass()
        {
            ParkGuard();
            yield return new WaitForSeconds(0.3f);
            float crackedAt = -1f, brokenAt = -1f;
            // Press Up step by step, like a player.
            for (float v = 50f; v <= 100f && brokenAt < 0f; v += 5f)
            {
                player.Meter.SetValue(v);
                for (float t = 0f; t < 0.5f; t += Time.deltaTime)
                {
                    if (crackedAt < 0f && tank.IsCracked) crackedAt = player.Meter.Value;
                    if (brokenAt < 0f && tank.IsBroken) brokenAt = player.Meter.Value;
                    yield return null;
                }
            }
            Debug.Log($"Tank cracked at size {crackedAt}% and shattered at {brokenAt}%");
            Assert.Greater(crackedAt, 50f, "cracks as the alien grows");
            Assert.Greater(brokenAt, 0f, "shatters when the alien fills the tank");
            Assert.LessOrEqual(crackedAt, brokenAt, "cracks first, then shatters");
            Assert.That(brokenAt, Is.InRange(85f, 100f), "shatters when the head reaches the lid (about 1.5x the normal size, the top of the meter)");

            player.Meter.SetValue(50f);
            yield return new WaitForSeconds(0.5f);
            yield return Hold(Vector3.right, 1.5f);
            Assert.Greater(player.transform.position.x, -4.5f * S, "the alien walks out");
        }

        /// <summary>Put the player out of every guard's sight (high above the room, frozen).</summary>
        void HidePlayer()
        {
            player.GetComponent<Rigidbody>().isKinematic = true;
            player.Teleport(new Vector3(0f, 30f, 0f), Quaternion.identity);
        }

        [UnityTest]
        public IEnumerator ShatteringIsHeard_TheGuardLeavesItsPatrol_SeesTheTank_AndRaisesTheAlert()
        {
            var alert = GuardAlert.Current;
            Assert.IsNotNull(alert, "Room_01 has an alert mode");
            Assert.IsFalse(alert.IsActive);
            HidePlayer();
            float startDist = Vector3.Distance(guard.transform.position, tank.transform.position);
            tank.Break(player);
            yield return null;
            Assert.IsTrue(guard.IsInvestigating, "the guard heard the glass and leaves its patrol");
            Assert.Less(Vector3.Distance(guard.InvestigatePoint, tank.transform.position), 0.5f, "it goes to the tank");

            float end = Time.time + 12f;
            while (!alert.IsActive && Time.time < end) yield return null;
            float dist = Vector3.Distance(guard.transform.position, tank.transform.position);
            Debug.Log($"Guard walked from {startDist:0.0}m to {dist:0.0}m of the tank; alert={alert.IsActive}");
            Assert.Less(dist, startDist - 3f, "walked toward the tank");
            Assert.IsTrue(alert.IsActive, "seeing the shattered tank starts the alert");

            // After looking around, it goes back to patrolling.
            end = Time.time + 15f;
            while (guard.IsInvestigating && Time.time < end) yield return null;
            Assert.IsFalse(guard.IsInvestigating, "back on patrol after looking around");
            player.GetComponent<Rigidbody>().isKinematic = false;
        }

        [UnityTest]
        public IEnumerator BrokenTankFound_TheGuardPatrolsOnAlert_FasterAndLookingToTheSide()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            var alert = GuardAlert.Current;
            HidePlayer();
            yield return null;
            Assert.IsFalse(alert.BannerShowing, "no ALARM banner before the alert");
            Assert.AreEqual(guard.Type.coneColor, guard.GetComponentInChildren<VisionCone>().CurrentColor, "normal (yellow) cone");
            float normal = 0f;
            yield return RoomTestUtil.TopPatrolSpeed(guard, 5f, v => normal = v);
            Assert.IsFalse(alert.IsActive, "no alert before the tank breaks");
            Assert.AreEqual(0, guard.SideLooks, "no side looks on a normal patrol");

            tank.Break(player); // loud: the guard comes over, sees it shattered
            float end = Time.time + 12f;
            while (!alert.IsActive && Time.time < end) yield return null;
            Assert.IsTrue(alert.IsActive, "the guard found the broken tank: alert");
            yield return null;
            Assert.IsTrue(alert.BannerShowing, "an ALARM banner is on screen");
            Assert.AreEqual(alert.AlertConeColor, guard.GetComponentInChildren<VisionCone>().CurrentColor, "the guard's cone turns red");
            end = Time.time + 15f;
            while (guard.IsInvestigating && Time.time < end) yield return null;
            Assert.IsFalse(guard.IsInvestigating, "back on its patrol");

            float fast = 0f;
            yield return RoomTestUtil.TopPatrolSpeed(guard, 15f, v => fast = v);
            Debug.Log($"Room_01 guard: {normal:0.00} m/s before, {fast:0.00} m/s on alert, {guard.SideLooks} side looks");
            Assert.AreEqual(1.5f, fast / normal, 0.15f, "walks 50% faster on alert");
            Assert.Greater(guard.SideLooks, 0, "stops halfway along its patrol to look to the side");
            Assert.IsTrue(alert.IsActive, "the alert stays on");
            player.GetComponent<Rigidbody>().isKinematic = false;
        }

        [UnityTest]
        public IEnumerator WholeTankIsNotSuspicious()
        {
            HidePlayer();
            guard.SetPatrol(null);
            guard.PlaceAt(tank.transform.position + new Vector3(3f, 0f, 0f), Quaternion.Euler(0f, 270f, 0f)); // looking at the tank
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(GuardAlert.Current.IsActive, "an intact tank is normal");
            tank.Break(null, silent: true);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(GuardAlert.Current.IsActive, "a shattered one raises the alert");
            player.GetComponent<Rigidbody>().isKinematic = false;
        }

        [UnityTest]
        public IEnumerator ShelfIsReachableOnlyWhenLight()
        {
            tank.Break(null, silent: true);
            ParkGuard();
            var start = P(-1f, 0.8f, 3.2f);

            player.Meter.SetValue(50f);
            player.Teleport(start, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            player.RequestJump();
            yield return Hold(Vector3.forward, 2.0f, 3f);
            Assert.Less(player.transform.position.y, 1.2f, "normal jump can't reach the shelf");

            player.Meter.SetValue(5f);
            player.Teleport(start, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            player.RequestJump();
            yield return Hold(Vector3.forward, 2.5f, 3f);
            Assert.Greater(player.Collider.bounds.min.y, 2.4f, "light jump lands on the shelf (feet on top of it)");
        }

        [UnityTest]
        public IEnumerator PromptsShowEThenF_AndFireToggles()
        {
            ParkGuard();
            player.Teleport(P(-1.8f, 3.3f, 4.4f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            StringAssert.Contains("E  Swallow Flamethrower", SwallowHUD.Instance.CurrentPrompt);

            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.6f);
            Assert.IsNotNull(powers.Current, "flamethrower gives a power");
            Assert.AreEqual(PowerType.Flamethrower, powers.Current.Type);
            Assert.IsFalse(powers.Current.IsOn, "starts off");
            StringAssert.Contains("F  Fire ON", SwallowHUD.Instance.CurrentPrompt);

            Assert.IsTrue(powers.Toggle(), "F turns fire on");
            yield return null;
            StringAssert.Contains("F  Fire OFF", SwallowHUD.Instance.CurrentPrompt);
            Assert.IsFalse(powers.Toggle(), "F turns fire off");

            powers.Toggle();
            swallower.Spit();
            yield return null;
            Assert.IsNull(powers.Current, "no power once spat out");
        }

        [UnityTest]
        public IEnumerator FireMeltsLockBitByBitThenDoorOpensAndLeadsOn()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            tank.Break(null, silent: true);
            ParkGuard();
            yield return GetFlamethrower();

            player.Teleport(P(8.4f, 0.8f, 0f), Quaternion.Euler(0f, 90f, 0f)); // standing in the exit
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Room_01", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "exit stays shut while the door is locked");

            player.Teleport(MeltSpot, Quaternion.Euler(0f, 90f, 0f));
            powers.Toggle();
            yield return new WaitForSeconds(2f);
            powers.Toggle();
            float afterBurst = lockPart.Progress;
            Debug.Log($"Lock after 2s of fire: {afterBurst:P0}");
            Assert.That(afterBurst, Is.InRange(0.1f, 0.3f), "2s of fire melts only part of the lock");
            StringAssert.Contains("Lock melted:", SwallowHUD.Instance.CurrentPrompt);

            yield return new WaitForSeconds(1f);
            Assert.AreEqual(afterBurst, lockPart.Progress, 0.001f, "progress is kept between bursts");
            Assert.IsFalse(door.IsOpen);

            // The fire goes out by itself every few seconds; press F again each time (like a player would).
            for (float t = 0f; t < 14f && !lockPart.IsMelted; t += Time.deltaTime)
            {
                if (powers.Current != null && !powers.Current.IsOn) powers.Toggle();
                yield return null;
            }
            Assert.IsTrue(lockPart.IsMelted, "lock fully melted");
            Assert.IsTrue(door.IsOpen, "door opens");
            yield return RoomTestUtil.WaitForScene("Room_02");
        }

        [UnityTest]
        public IEnumerator FireMeltsTheLock_AtAnySize([Values(5f, 50f, 100f)] float meterValue)
        {
            // The meter changes the alien's size, and with it the height of its mouth: the flame must
            // still reach the lock (a small alien is what you are after jumping up to the lighter).
            tank.Break(null, silent: true);
            ParkGuard();
            yield return GetFlamethrower();
            player.GetComponent<GravityMeter>().SetValue(meterValue);
            player.Teleport(MeltSpot + Vector3.left * 0.6f, Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(1f);
            powers.Toggle();
            yield return new WaitForSeconds(1f);
            Debug.Log($"Meter {meterValue}%: lock after 1s of fire {lockPart.Progress:P0}");
            Assert.Greater(lockPart.Progress, 0.05f, $"the flame reaches the lock at {meterValue}%");
            StringAssert.Contains("Lock melted:", SwallowHUD.Instance.CurrentPrompt, "the % shows");
        }

        [UnityTest]
        public IEnumerator FireGoesOutByItself_AndCanBeLitAgain()
        {
            tank.Break(null, silent: true);
            ParkGuard();
            yield return GetFlamethrower();
            var fire = powers.Current;
            Assert.Greater(fire.AutoOffSeconds, 0f);

            powers.Toggle();
            Assert.IsTrue(fire.IsOn);
            yield return new WaitForSeconds(fire.AutoOffSeconds * 0.5f);
            Assert.IsTrue(fire.IsOn, "still burning halfway");
            yield return new WaitForSeconds(fire.AutoOffSeconds * 0.5f + 0.2f);
            Assert.IsFalse(fire.IsOn, "went out by itself");
            StringAssert.Contains("F  Fire ON", SwallowHUD.Instance.CurrentPrompt, "prompt offers to light it again");

            powers.Toggle();
            Assert.IsTrue(fire.IsOn, "F lights it again");
        }

        [UnityTest]
        public IEnumerator CaughtInRoom01_RespawnsBackInTheGlassTank()
        {
            // Arrive the normal way (from another room), break out, then get caught.
            yield return RoomTestUtil.LoadRoom("Room_02");
            GameManager.Instance.GoToRoom("Room_01", null);
            yield return RoomTestUtil.WaitForScene("Room_01");
            tank = Object.FindAnyObjectByType<GlassTank>();
            guard = Object.FindAnyObjectByType<Guard>();
            tank.Break(null, silent: true);
            guard.SetPatrol(null);
            guard.PlaceAt(P(0f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            player.Teleport(P(0f, 0f, 0f) + new Vector3(2.5f, 0.8f, 0f), Quaternion.identity);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(LossHandler.Instance.IsRunning, "caught");
            while (LossHandler.Instance.IsRunning) yield return null;
            yield return RoomTestUtil.WaitForScene("Room_01");

            Assert.AreEqual(-6.5f * S, player.transform.position.x, 0.3f, "back in the tank");
            Assert.AreEqual(0f, player.transform.position.z, 0.3f);
            Assert.IsFalse(Object.FindAnyObjectByType<GlassTank>().IsBroken, "the tank is whole again");
        }

        [UnityTest]
        public IEnumerator GuardDoesNotSeeUpOntoTheShelf()
        {
            tank.Break(null, silent: true);
            guard.SetPatrol(null);
            // Guard 3m in front of the shelf, looking straight at it.
            Vector3 onShelf = P(-1f, 3.3f, 4.45f);
            guard.PlaceAt(new Vector3(onShelf.x, 0f, onShelf.z - 3f), Quaternion.identity);
            player.Teleport(onShelf, Quaternion.identity);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(LossHandler.Instance.IsRunning, "standing on the high shelf is above the guard's view");
            Assert.IsFalse(guard.CanSee(onShelf));
            Assert.IsTrue(guard.CanSee(new Vector3(onShelf.x, 0.8f, onShelf.z - 0.5f)), "the same spot at floor level is seen");
        }

        [UnityTest]
        public IEnumerator HighJumpCloseToGuardIsNotSeen()
        {
            tank.Break(null, silent: true);
            guard.SetPatrol(null);
            Vector3 g = P(0f, 0f, -2f);
            guard.PlaceAt(g, Quaternion.identity);
            // A point 2.5m in front at the top of a light jump (center ~3.8m high) vs. on the floor.
            Assert.IsFalse(guard.CanSee(g + new Vector3(0f, 3.8f, 2.5f)), "top of a light jump is above the eyes' cone");
            Assert.IsTrue(guard.CanSee(g + new Vector3(0f, 0.8f, 2.5f)), "on the floor in front is seen");
            yield return null;
        }

        [UnityTest]
        public IEnumerator GuardPatrolLeavesWindowsToMelt_AndAHidingSpot()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            tank.Break(null, silent: true);
            player.Teleport(HideSpot, Quaternion.identity);
            float seen = 0f, longestUnseen = 0f, currentUnseen = 0f;
            for (float t = 0f; t < 18f; t += Time.deltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "caught at the hiding spot");
                if (guard.CanSee(MeltSpot)) { seen += Time.deltaTime; currentUnseen = 0f; }
                else { currentUnseen += Time.deltaTime; longestUnseen = Mathf.Max(longestUnseen, currentUnseen); }
                yield return null;
            }
            Debug.Log($"Melt spot: watched {seen:0.0}s of 18s, longest safe window {longestUnseen:0.0}s");
            Assert.Greater(seen, 1f, "the guard does watch the door part of the time");
            Assert.Greater(longestUnseen, 2f, "there are safe windows of 2s+ to melt a bit");
            Assert.Less(longestUnseen, lockPart.HeatNeeded, "no single window is long enough to melt the whole lock");
        }
    }
}

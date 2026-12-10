using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>Stage 4: swallow objects and guards (from behind only), one at a time, spit, bodies, discovery.
    /// Runs in the test arena (Room_02 with a slow and a fast guard, a crate and a can added; see RoomTestUtil.LoadArena).</summary>
    public class SwallowPlayTests
    {
        PlayerController player;
        Swallower swallower;
        Guard target, watcher;
        Swallowable crate, can;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            yield return RoomTestUtil.LoadArena();
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            swallower.ClearBelly();
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            target = guards.First(g => g.name.Contains("Target"));
            watcher = guards.First(g => g.name.Contains("Watcher"));
            foreach (var g in guards) g.SetPatrol(null);
            // Park both guards facing the back wall, out of the way.
            target.PlaceAt(P(0f, 0f, 3.5f), Quaternion.Euler(0f, 0f, 0f));
            watcher.PlaceAt(P(-6f, 0f, 4f), Quaternion.Euler(0f, 0f, 0f));
            var items = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).Where(s => s.Kind == SwallowKind.Object).ToArray();
            crate = items.First(s => s.DisplayName == "Crate");
            can = items.First(s => s.DisplayName == "Can");
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
            if (swallower != null) swallower.ClearBelly();
        }

        /// <summary>Stand 1m from a point, facing it.</summary>
        IEnumerator StandFacing(Vector3 point, Vector3 fromDirection)
        {
            fromDirection.y = 0f;
            Vector3 pos = point + fromDirection.normalized * 1.0f;
            pos.y = 0.8f;
            player.Teleport(pos, Quaternion.LookRotation(-fromDirection));
            yield return new WaitForSeconds(0.2f);
        }

        IEnumerator Swallow()
        {
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.6f);
        }

        [UnityTest]
        public IEnumerator SwallowAnObject()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            Assert.AreEqual(crate, swallower.Held);
            Assert.IsFalse(crate.gameObject.activeInHierarchy, "swallowed object disappears");
        }

        [UnityTest]
        public IEnumerator SwallowAnObject_AlongsideOrFacingAway()
        {
            // Beside the crate, facing along it (it is 90° to the side).
            yield return StandFacing(crate.transform.position, Vector3.left);
            Vector3 beside = player.transform.position;
            player.Teleport(beside, Quaternion.LookRotation(Vector3.forward));
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(crate, swallower.Target, "alongside the crate");
            // Back to it.
            player.Teleport(beside, Quaternion.LookRotation(Vector3.left));
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(crate, swallower.Target, "facing away from the crate");
            yield return Swallow();
            Assert.AreEqual(crate, swallower.Held);
        }

        [UnityTest]
        public IEnumerator OnlyOneAtATime_SpitBeforeSwallowingAnother()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            yield return StandFacing(can.transform.position, Vector3.left);
            Assert.AreEqual(can, swallower.Target);
            Assert.AreEqual("Spit out Crate first (Q)", swallower.TargetBlockedReason);
            Assert.IsFalse(swallower.TrySwallowTarget(), "no automatic spit: the belly is full");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(crate, swallower.Held, "the crate stays in the belly");
            Assert.IsFalse(crate.gameObject.activeInHierarchy);

            swallower.Spit();
            Assert.AreEqual(SceneManager.GetActiveScene(), crate.gameObject.scene, "spat object belongs to the room");
            yield return new WaitForSeconds(0.6f);
            yield return StandFacing(can.transform.position, Vector3.left);
            yield return Swallow();
            Assert.AreEqual(can, swallower.Held, "with an empty belly, the can goes in");
        }

        [UnityTest]
        public IEnumerator SpatGuard_WakesAfter10Seconds_WalksBackToItsPost_AndPatrolsFromTheStart()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            // Its post is where it stood when the room started; give it a 2m patrol along x from there.
            Vector3 home = target.HomePosition;
            Vector3 homeForward = target.HomeRotation * Vector3.forward;
            target.SetPatrol(new[] { home + Vector3.right * 2f, home });
            // Swallow it from where it is parked, carry it across the room and spit it out.
            yield return StandFacing(target.transform.position, -target.transform.forward);
            yield return Swallow();
            player.Teleport(P(0f, 0.8f, -2f), Quaternion.Euler(0f, 0f, 0f));
            yield return new WaitForSeconds(0.2f);
            swallower.Spit();
            yield return new WaitForSeconds(0.6f); // it lands (and becomes a body) at the end of the spit animation
            Vector3 lying = target.GetComponent<UnconsciousBody>().Center;
            Assert.Greater(new Vector2(lying.x - home.x, lying.z - home.z).magnitude, 2f, "test setup: spat away from its post");
            player.Teleport(P(-6.5f, 0.8f, -3f), Quaternion.Euler(0f, 180f, 0f)); // 11m away: beyond any guard's view range

            yield return new WaitForSeconds(9f);
            Assert.IsFalse(target.enabled, "still unconscious after 9.6 s");
            float waited = 0f;
            while (!target.enabled && waited < 1.5f) { waited += Time.deltaTime; yield return null; }
            Assert.IsTrue(target.enabled, "awake after 10 s");
            yield return null; // the body component is removed at the end of the frame it woke up in
            Assert.IsNull(target.GetComponent<UnconsciousBody>(), "not a body any more");
            Assert.Greater(target.transform.up.y, 0.95f, "standing up");
            Assert.AreEqual(LayerMask.NameToLayer("Guard"), target.gameObject.layer);
            Vector3 woke = target.transform.position;
            Assert.Less(new Vector2(woke.x - lying.x, woke.z - lying.z).magnitude, 0.6f, "stands up where it lay");
            Assert.IsTrue(target.IsReturning, "and walks back to its post");

            // It walks (no teleport): every frame only a small step closer to the post.
            Vector3 last = woke;
            float walked = 0f;
            while (target.IsReturning && walked < 15f)
            {
                yield return null;
                walked += Time.deltaTime;
                Vector3 p = target.transform.position;
                Assert.Less(Vector3.Distance(p, last), 0.3f, "walks back, doesn't jump");
                last = p;
            }
            Assert.IsFalse(target.IsReturning, "got back to its post");
            Vector3 back = target.transform.position;
            Assert.Less(new Vector2(back.x - home.x, back.z - home.z).magnitude, 0.1f, "at its post");
            Assert.Less(Vector3.Angle(target.transform.forward, homeForward), 3f, "facing the way it faced at the start");

            // Its own patrol again, from the start: along x from its post, not shifted.
            float minX = float.MaxValue, maxX = float.MinValue;
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                Vector3 p = target.transform.position;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                Assert.AreEqual(home.z, p.z, 0.3f, "walks its original line");
                yield return null;
            }
            Assert.Greater(maxX - minX, 1.5f, "patrols again");
            Assert.GreaterOrEqual(minX, home.x - 0.2f, "between its two patrol points");
            Assert.LessOrEqual(maxX, home.x + 2.2f, "between its two patrol points");
        }

        [UnityTest]
        public IEnumerator PatrollingGuard_TurnsAroundAtAWall_InsteadOfWalkingThroughIt()
        {
            // A long patrol toward +x that runs through the right wall.
            Vector3 a = target.transform.position;
            target.SetPatrol(new[] { a + Vector3.right * 30f, a });
            Assert.IsTrue(Physics.Raycast(a + Vector3.up * 0.9f, Vector3.right, out RaycastHit wall, 30f, (1 << 6) | (1 << 2), QueryTriggerInteraction.Ignore),
                "test setup: a wall to the right, closer than the patrol point");

            float maxX = float.MinValue;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                maxX = Mathf.Max(maxX, target.transform.position.x);
                yield return null;
                if (maxX > wall.point.x - 3f && target.transform.position.x < maxX - 1f) break; // turned back
            }
            Debug.Log($"Guard: start x {a.x:0.0}, max x {maxX:0.0}, now x {target.transform.position.x:0.0}, wall at {wall.point.x:0.0}");
            Assert.Less(maxX, wall.point.x - 0.3f, "never walks into the wall");
            Assert.Less(target.transform.position.x, maxX - 1f, "turned around and walked back");
        }

        [UnityTest]
        public IEnumerator BellyMouth_OpensToSwallow_ThingFliesIn_ThenCloses()
        {
            Assert.IsFalse(swallower.MouthOpen, "the mouth is closed (hidden) normally");
            yield return StandFacing(crate.transform.position, Vector3.left);
            Vector3 start = crate.transform.position;
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(swallower.MouthOpen, "the mouth opens to swallow");
            Assert.Less(Vector3.Distance(crate.transform.position, player.transform.position),
                Vector3.Distance(start, player.transform.position), "the crate flies toward the mouth");
            yield return new WaitForSeconds(0.75f);
            Assert.AreEqual(crate, swallower.Held);
            Assert.IsFalse(swallower.MouthOpen, "and closes again after the gulp");
        }

        [UnityTest]
        public IEnumerator BellyMouth_OpensToSpit_ThingFliesOutAndGrowsBack()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            Vector3 fullScale = crate.transform.localScale;
            swallower.Spit();
            Assert.IsNull(swallower.Held, "out of the belly at once");
            yield return new WaitForSeconds(0.08f);
            Assert.IsTrue(swallower.MouthOpen, "the mouth opens to spit");
            Assert.AreEqual(crate, swallower.Spitting, "the crate is flying out");
            Assert.Less(crate.transform.localScale.x, fullScale.x * 0.95f, "still small as it comes out");
            yield return new WaitForSeconds(0.75f);
            Assert.IsNull(swallower.Spitting);
            Assert.IsFalse(swallower.MouthOpen, "the mouth closes");
            Assert.AreEqual(fullScale, crate.transform.localScale, "full size again");
            Assert.Greater(crate.transform.position.y, 0f, "landed on the floor");
        }

        [UnityTest]
        public IEnumerator SpitOnPurpose()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            swallower.Spit();
            yield return new WaitForSeconds(0.7f);
            Assert.IsNull(swallower.Held);
            Assert.IsTrue(crate.gameObject.activeInHierarchy);
            Assert.Greater(crate.transform.position.y, 0f, "spat object rests on the floor");
        }

        [UnityTest]
        public IEnumerator SpatObjectLandsInFrontOfThePlayer_NotTheMiddleOfTheRoom()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            // Walk to a far corner, facing left, and spit.
            player.Teleport(P(5f, 0.8f, -3f), Quaternion.Euler(0f, 270f, 0f));
            yield return new WaitForSeconds(0.3f);
            swallower.Spit();
            yield return new WaitForSeconds(1.5f); // let physics run

            Vector3 toCrate = crate.transform.position - player.transform.position;
            toCrate.y = 0f;
            Debug.Log($"Spat crate {toCrate.magnitude:0.00}m from the player");
            Assert.Less(toCrate.magnitude, 2.3f, "lands next to the player");
            Assert.Greater(Vector3.Dot(toCrate.normalized, Vector3.left), 0.5f, "lands in the direction the player faces");
            Assert.Greater(new Vector2(crate.transform.position.x, crate.transform.position.z).magnitude, 3f, "not in the middle of the room");
        }

        [UnityTest]
        public IEnumerator SpatGuardLandsInFrontOfThePlayer()
        {
            yield return StandFacing(target.transform.position, Vector3.back);
            yield return Swallow();
            player.Teleport(P(-5f, 0.8f, -3.3f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            swallower.Spit();
            yield return new WaitForSeconds(1f);

            Vector3 toBody = target.GetComponent<UnconsciousBody>().Center - player.transform.position;
            toBody.y = 0f;
            Assert.Less(toBody.magnitude, 3f, "body lies next to the player");
            Assert.Greater(Vector3.Dot(toBody.normalized, Vector3.right), 0.5f, "in the direction the player faces");
        }

        [UnityTest]
        public IEnumerator SpatGuard_HasAWakeUpCircleOverItsHead_ThatEmpties()
        {
            yield return StandFacing(target.transform.position, Vector3.back);
            yield return Swallow();
            player.Teleport(P(-5f, 0.8f, -3.3f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            swallower.Spit();
            yield return new WaitForSeconds(0.7f);
            var body = target.GetComponent<UnconsciousBody>();
            var circles = WakeUpIndicators.Instance;
            Assert.IsNotNull(circles);
            Assert.IsTrue(circles.Shown.Contains(body), "a circle over the body");
            float start = circles.FillOf(body);
            Assert.Greater(start, 0.9f, "starts (almost) full");
            yield return new WaitForSeconds(3f);
            float later = circles.FillOf(body);
            Assert.AreEqual(body.SecondsLeft / body.WakeSeconds, later, 0.05f, "shows the time left");
            Assert.Less(later, start - 0.2f, "empties as the time passes");
            Assert.Greater((body.Head - target.transform.position).magnitude, 1.2f, "the head is the far end from the feet");

            body.WakeUp();
            yield return null;
            Assert.IsFalse(circles.Shown.Contains(body), "gone once it wakes up");
        }

        [UnityTest]
        public IEnumerator GuardCannotBeSwallowedFromTheSide()
        {
            // Guard faces +z; player stands to its left (outside the cone, but not behind).
            yield return StandFacing(target.transform.position, Vector3.left);
            Assert.IsFalse(LossHandler.Instance.IsRunning);
            Assert.AreEqual(target.GetComponent<Swallowable>(), swallower.Target);
            Assert.AreEqual("Get behind the guard", swallower.TargetBlockedReason);
            Assert.IsFalse(swallower.TrySwallowTarget());
        }

        [UnityTest]
        public IEnumerator GuardCanBeSwallowedFromBehind()
        {
            yield return StandFacing(target.transform.position, Vector3.back);
            yield return Swallow();
            Assert.AreEqual(target.GetComponent<Swallowable>(), swallower.Held);
            Assert.IsFalse(target.gameObject.activeInHierarchy);
            Assert.IsFalse(LossHandler.Instance.IsRunning, "no catch while swallowing from behind");
        }

        [UnityTest]
        public IEnumerator SpatGuardBecomesBody_AndAnotherGuardFindsIt()
        {
            UnconsciousBody found = null;
            System.Action<UnconsciousBody, Guard> handler = (b, g) => found = b;
            UnconsciousBody.Discovered += handler;
            try
            {
                yield return StandFacing(target.transform.position, Vector3.back);
                yield return Swallow();
                swallower.Spit();
                yield return new WaitForSeconds(0.7f);

                var body = target.GetComponent<UnconsciousBody>();
                Assert.IsNotNull(body, "spat guard is an unconscious body");
                Assert.IsFalse(target.enabled, "body does not patrol or see");
                Assert.Less(Mathf.Abs(target.transform.up.y), 0.2f, "body lies on the floor");
                Assert.IsNull(found, "nobody has seen it yet");

                // Player steps away to the spawn; the watcher looks at the body from 3m away.
                player.Teleport(P(-6.5f, 0.8f, -3f), Quaternion.identity);
                Vector3 bodyCenter = target.GetComponent<Collider>().bounds.center;
                watcher.PlaceAt(new Vector3(bodyCenter.x - 3f, 0f, bodyCenter.z), Quaternion.Euler(0f, 90f, 0f));
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(body, found, "watcher discovered the body");
                Assert.IsTrue(body.IsDiscovered);
            }
            finally { UnconsciousBody.Discovered -= handler; }
        }

        [UnityTest]
        public IEnumerator BodyCanBeSwallowedAgainToHideIt()
        {
            yield return StandFacing(target.transform.position, Vector3.back);
            yield return Swallow();
            swallower.Spit();
            yield return new WaitForSeconds(0.7f);
            Vector3 body = target.transform.position;
            yield return StandFacing(body, Vector3.right);
            yield return Swallow();
            Assert.AreEqual(target.GetComponent<Swallowable>(), swallower.Held, "body swallowed again");
        }

        [UnityTest]
        public IEnumerator BellyTravelsToTheNextRoom()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            GameManager.Instance.GoToRoom("Room_03", null);
            yield return RoomTestUtil.WaitForScene("Room_03");
            Assert.AreEqual(crate, swallower.Held, "still in the belly after changing room");
            swallower.Spit();
            yield return null;
            Assert.AreEqual("Room_03", crate.gameObject.scene.name, "spat out into the new room");
        }

        [UnityTest]
        public IEnumerator LosingEmptiesTheBelly()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            LossHandler.Instance.Lose("CAUGHT!", "Back to checkpoint");
            yield return new WaitForSecondsRealtime(0.2f);
            while (LossHandler.Instance.IsRunning) yield return null;
            Assert.IsNull(swallower.Held);
        }
    }
}

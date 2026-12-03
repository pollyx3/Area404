using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>Stage 4: swallow objects and guards (from behind only), one at a time, spit, bodies, discovery.</summary>
    public class SwallowPlayTests
    {
        PlayerController player;
        Swallower swallower;
        Guard target, watcher;
        Swallowable crate, can;

        [UnitySetUp]
        public IEnumerator LoadRoom04()
        {
            yield return RoomTestUtil.LoadRoom("Room_04");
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
            yield return new WaitForSeconds(0.4f);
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
        public IEnumerator OnlyOneAtATime_NewSwallowSpitsTheOld()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            yield return StandFacing(can.transform.position, Vector3.left);
            yield return Swallow();
            Assert.AreEqual(can, swallower.Held);
            Assert.IsTrue(crate.gameObject.activeInHierarchy, "the crate was spat out");
            Assert.AreEqual(SceneManager.GetActiveScene(), crate.gameObject.scene, "spat object belongs to the room");
            Assert.Less(Vector3.Distance(crate.transform.position, player.transform.position), 2.5f);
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
            yield return new WaitForSeconds(0.5f);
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
            yield return new WaitForSeconds(0.5f);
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
            yield return new WaitForSeconds(0.5f);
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
                yield return new WaitForSeconds(0.3f);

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
            yield return new WaitForSeconds(0.3f);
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
            GameManager.Instance.GoToRoom("TestRoom", null);
            yield return RoomTestUtil.WaitForScene("TestRoom");
            Assert.AreEqual(crate, swallower.Held, "still in the belly after changing room");
            swallower.Spit();
            yield return null;
            Assert.AreEqual("TestRoom", crate.gameObject.scene.name, "spat out into the new room");
        }

        [UnityTest]
        public IEnumerator LosingEmptiesTheBelly()
        {
            yield return StandFacing(crate.transform.position, Vector3.left);
            yield return Swallow();
            player.Meter.SetValue(100f);
            yield return new WaitForSecondsRealtime(0.2f);
            while (LossHandler.Instance.IsRunning) yield return null;
            Assert.IsNull(swallower.Held);
        }

        [UnityTest]
        public IEnumerator SpawnIsSafeAndGuardsPatrol()
        {
            yield return RoomTestUtil.LoadRoom("Room_04");
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            var start = guards.Select(g => g.transform.position).ToArray();
            var furthest = new float[guards.Length];
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "caught standing at the spawn");
                for (int i = 0; i < guards.Length; i++)
                    furthest[i] = Mathf.Max(furthest[i], Vector3.Distance(start[i], guards[i].transform.position));
                yield return null;
            }
            for (int i = 0; i < guards.Length; i++) Assert.Greater(furthest[i], 1f, $"{guards[i].name} should patrol");
        }
    }
}

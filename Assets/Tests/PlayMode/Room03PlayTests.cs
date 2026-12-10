using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>
    /// Room_03 "Guard Room" (room3.md): spawn in a pen whose only exit is a doorway a guard
    /// paces in; swallow it from behind to look like a guard; spit it where nobody sees the body;
    /// swallow the blue-key guard and press F at the door. A found body puts the guards on alert.
    /// </summary>
    public class Room03PlayTests
    {
        public static readonly Vector3 Spawn = new Vector3(-11.4f, 0.8f, 3.7f);
        static readonly Vector3 PenPillar = new Vector3(-9.6f, 0f, 3.7f);

        PlayerController player;
        Swallower swallower;
        Disguise disguise;
        Guard pen, red, green, blue;
        Keyhole keyhole;
        GuardAlert alert;

        [UnitySetUp]
        public IEnumerator LoadRoom03()
        {
            yield return RoomTestUtil.LoadRoom("Room_03");
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            disguise = player.GetComponent<Disguise>();
            swallower.ClearBelly();
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            pen = guards.First(g => g.name == "Guard_Pen");
            red = guards.First(g => g.name == "Guard_RedKey");
            green = guards.First(g => g.name == "Guard_GreenKey");
            blue = guards.First(g => g.name == "Guard_BlueKey");
            keyhole = Object.FindAnyObjectByType<Keyhole>();
            alert = GuardAlert.Current;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
            if (swallower != null) swallower.ClearBelly();
        }

        bool Caught => LossHandler.Instance.IsRunning;

        /// <summary>Stop every guard and stand it against the front wall, looking at it.</summary>
        void ParkAll()
        {
            var guards = new[] { pen, red, green, blue };
            for (int i = 0; i < guards.Length; i++)
            {
                guards[i].SetPatrol(null);
                guards[i].PlaceAt(new Vector3(5f + i * 2f, 0f, -6.3f), Quaternion.Euler(0f, 180f, 0f));
            }
        }

        /// <summary>Stand 1.1m behind a guard, facing its back, and swallow it.</summary>
        IEnumerator SwallowFromBehind(Guard g)
        {
            Vector3 back = -g.transform.forward;
            player.Teleport(g.transform.position + back * 1.1f + Vector3.up * 0.8f, Quaternion.LookRotation(-back));
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow {g.name}: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(g.GetComponent<Swallowable>(), swallower.Held);
        }

        [UnityTest]
        public IEnumerator Room_HasAllThePieces()
        {
            Assert.AreEqual(Spawn.x, player.transform.position.x, 0.3f, "spawns in the pen");
            Assert.AreEqual(Spawn.z, player.transform.position.z, 0.3f);
            Assert.IsNotNull(alert, "the room has an alarm");
            Assert.IsNotNull(keyhole, "the door has a keyhole");
            Assert.AreEqual("blue", keyhole.KeyName);
            Assert.IsFalse(keyhole.Door.IsOpen);
            Assert.IsNull(pen.GetComponent<GuardKey>(), "the pen guard has no key");
            Assert.AreEqual("red", red.GetComponent<GuardKey>().KeyName);
            Assert.AreEqual("green", green.GetComponent<GuardKey>().KeyName);
            Assert.AreEqual("blue", blue.GetComponent<GuardKey>().KeyName);
            Assert.IsTrue(new[] { red, green, blue }.All(g => g.Type == pen.Type), "all guards are one type, so one disguise fools them all");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpawnBehindThePillarIsSafe_AndThePenGuardPaces()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            float minX = float.MaxValue, maxX = float.MinValue;
            for (float t = 0f; t < 15f; t += Time.deltaTime)
            {
                Assert.IsFalse(Caught, "caught while waiting at the spawn");
                minX = Mathf.Min(minX, pen.transform.position.x);
                maxX = Mathf.Max(maxX, pen.transform.position.x);
                Assert.AreEqual(3.7f, pen.transform.position.z, 0.05f, "the pen guard walks straight out of the doorway and back");
                yield return null;
            }
            Assert.Less(minX, -7.3f, "walks into the pen");
            Assert.Greater(maxX, -4.8f, "walks out through the doorway");
            Assert.Less(maxX, -4.3f, "but not far: it still plugs the doorway");
        }

        [UnityTest]
        public IEnumerator PenCannotBeEscaped_EvenLightJumpingOffThePillar()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            ParkAll();
            player.Meter.SetValue(5f); // lightest
            // Toward the pen walls; the doorway (east) has its own test with the guard in it.
            foreach (var dir in new[] { Vector3.back, new Vector3(1f, 0f, -1f).normalized, new Vector3(1f, 0f, 1f).normalized })
            {
                player.Teleport(PenPillar + new Vector3(0f, 3.2f, 0f), Quaternion.identity); // on top of the pillar
                for (float t = 0f; t < 3f; t += Time.fixedDeltaTime)
                {
                    if (player.IsGrounded) player.RequestJump();
                    player.AddPush(dir * 5f);
                    yield return new WaitForFixedUpdate();
                }
                Vector3 p = player.transform.position;
                bool inPen = p.x < -5.0f && p.z > -1.4f;
                Assert.IsTrue(inPen, $"escaped the pen going {dir}: ended at {p}");
                Assert.Less(p.y, 5.5f, "never got on top of the walls");
            }
        }

        [UnityTest]
        public IEnumerator DoorwayIsBlockedByThePenGuard_NoSqueezingOrJumpingPast()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            ParkAll();
            // In the doorway, and at the farthest point of its walk out: it plugs the doorway either way.
            foreach (float guardX in new[] { -5.2f, -4.6f })
            foreach (float gravity in new[] { 50f, 5f })
            {
                pen.PlaceAt(new Vector3(guardX, 0f, 3.7f), Quaternion.Euler(0f, 90f, 0f)); // back to the pen
                player.Meter.SetValue(gravity);
                // From the pen floor, and from the top of the hiding pillar.
                foreach (var start in new[] { new Vector3(-7.6f, 0.8f, 3.7f), PenPillar + new Vector3(0f, 3.2f, 0f) })
                {
                    player.Teleport(start, Quaternion.Euler(0f, 90f, 0f));
                    for (float t = 0f; t < 3f; t += Time.fixedDeltaTime)
                    {
                        if (player.IsGrounded) player.RequestJump();
                        player.AddPush(Vector3.right * 5f);
                        yield return new WaitForFixedUpdate();
                    }
                    Vector3 p = player.transform.position;
                    // The alien's size changes with the meter: a thinner (small) alien stops closer, so allow for its width.
                    float margin = 0.1f + player.Collider.bounds.extents.x;
                    Assert.Less(p.x, pen.transform.position.x - margin, $"got past the guard at x {guardX} (gravity {gravity}, from {start}): {p}");
                }
            }
        }

        [UnityTest]
        public IEnumerator PenGuard_CanBeSwallowedFromBehindWhileItWalksOut()
        {
            // Real patrol: wait until it heads out of the pen, then step in behind it.
            float end = Time.time + 25f;
            while (!(pen.transform.forward.x > 0.95f && pen.transform.position.x > -6.4f && pen.transform.position.x < -5f) && Time.time < end)
                yield return null;
            Assert.Less(Time.time, end, "the pen guard never walked out of the doorway");
            yield return SwallowFromBehind(pen);
            Assert.IsTrue(disguise.IsDisguised);
            Assert.IsFalse(Caught);
        }

        [UnityTest]
        public IEnumerator Disguised_GuardsIgnoreYou_SpitAndTheyCatchYou()
        {
            ParkAll();
            yield return SwallowFromBehind(pen);
            // Stand right in front of the red-key guard.
            red.PlaceAt(new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 0f, 0f));
            player.Teleport(new Vector3(0f, 0.8f, 3f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(red.CanSee(player.transform.position), "test setup: the red guard looks right at the player");
            Assert.IsFalse(Caught, "a disguised alien is not caught");

            swallower.Spit();
            yield return new WaitForSecondsRealtime(0.3f); // a catch freezes game time
            Assert.IsFalse(disguise.IsDisguised);
            Assert.IsTrue(Caught, "after spitting, the alien is seen as the alien again");
        }

        [UnityTest]
        public IEnumerator FoundBody_PutsGuardsOnAlert_FasterAndLookingBack()
        {
            ParkAll();
            // Baseline speed of the green guard on a straight walk.
            float before = 0f;
            yield return MeasureSpeed(green, v => before = v);
            Assert.IsFalse(alert.IsActive);

            // Drop the pen guard's body right in front of the red guard (the player is far away in the pen).
            var body = pen.GetComponent<Swallowable>();
            body.OnSwallowed();
            red.PlaceAt(new Vector3(-2f, 0f, -5f), Quaternion.Euler(0f, 90f, 0f));
            body.OnSpat(new Vector3(1f, 0f, -5f), Vector3.right);
            player.Teleport(Spawn, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(alert.IsActive, "a guard found the body: alert");

            float after = 0f;
            yield return MeasureSpeed(green, v => after = v);
            Assert.AreEqual(1.5f, after / before, 0.1f, $"alert guards walk 50% faster ({before:0.00} -> {after:0.00} m/s)");
        }

        [UnityTest]
        public IEnumerator BodyPartlyInTheCone_IsStillFound()
        {
            ParkAll();
            green.PlaceAt(new Vector3(0f, 0f, -3f), Quaternion.identity); // looking up the room (+z)
            // The body lies across the edge of the (narrow, 45 degree) cone: its middle just outside, its head inside.
            var swallowable = pen.GetComponent<Swallowable>();
            swallowable.OnSwallowed();
            swallowable.OnSpat(new Vector3(2f, 0f, 0.5f), Vector3.right);
            player.Teleport(Spawn, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            var body = pen.GetComponent<UnconsciousBody>();
            Assert.IsFalse(green.CanSee(body.Center), "test setup: the middle of the body is outside the cone");
            Assert.IsTrue(body.IsDiscovered, "the guard sees part of the body: it notices it");
            Assert.IsTrue(alert.IsActive, "and the alarm goes off");
        }

        [UnityTest]
        public IEnumerator BodyOutOfView_IsNotFound()
        {
            ParkAll();
            green.PlaceAt(new Vector3(0f, 0f, -3f), Quaternion.identity);
            // Well to the side of the cone: not even its head is in view.
            var swallowable = pen.GetComponent<Swallowable>();
            swallowable.OnSwallowed();
            swallowable.OnSpat(new Vector3(4.5f, 0f, -1f), Vector3.right);
            player.Teleport(Spawn, Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(pen.GetComponent<UnconsciousBody>().IsDiscovered);
            Assert.IsFalse(alert.IsActive);
        }

        [UnityTest]
        public IEnumerator LookBack_TurnsAroundFor2Seconds_ThenBack()
        {
            ParkAll(); // no alert here, so no side looks interfere
            green.SetPatrol(null);
            green.PlaceAt(new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            green.LookBack(2f);
            yield return new WaitForSeconds(1.8f);
            Assert.Greater(Vector3.Angle(green.transform.forward, Vector3.forward), 170f, "turned around");
            green.SetPatrol(new[] { new Vector3(0f, 0f, 4f) });
            yield return new WaitForSeconds(2f);
            Assert.Less(Vector3.Angle(green.transform.forward, Vector3.forward), 10f, "turned back to its patrol");
        }

        [UnityTest]
        public IEnumerator Alert_GuardsStopHalfwayAndLook90DegreesToTheSide_SameSpotEveryTime()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            ParkAll();
            Vector3 a = new Vector3(-2f, 0f, 1f), b = new Vector3(6f, 0f, 1f);
            green.PlaceAt(a, Quaternion.Euler(0f, 90f, 0f));
            green.SetPatrol(new[] { b, a });
            alert.Raise();
            var stops = new System.Collections.Generic.List<(float x, float turn)>();
            bool wasLooking = false;
            float maxTurn = 0f, stopX = 0f;
            for (float t = 0f; t < 35f && stops.Count < 3; t += Time.deltaTime)
            {
                bool looking = green.IsLookingBack;
                if (looking && !wasLooking) { stopX = green.transform.position.x; maxTurn = 0f; }
                if (looking)
                {
                    // Signed turn away from the walking direction (along x).
                    float walkYaw = stops.Count % 2 == 0 ? 90f : 270f;
                    maxTurn = Mathf.Max(maxTurn, Mathf.Abs(Mathf.DeltaAngle(walkYaw, green.transform.eulerAngles.y)));
                }
                if (!looking && wasLooking) stops.Add((stopX, maxTurn));
                wasLooking = looking;
                yield return null;
            }
            Debug.Log("Side looks: " + string.Join(", ", stops.Select(s => $"x {s.x:0.0} turn {s.turn:0}")));
            Assert.GreaterOrEqual(stops.Count, 3, "a side look on every leg");
            foreach (var stop in stops)
            {
                Assert.AreEqual(2f, stop.x, 0.4f, "stops halfway along the leg, every time");
                Assert.AreEqual(90f, stop.turn, 6f, "turns 90 degrees to the side (not 180)");
            }
            Assert.AreEqual(3, green.SideLooks);
        }

        IEnumerator MeasureSpeed(Guard g, System.Action<float> result)
        {
            g.PlaceAt(new Vector3(-2f, 0f, 1f), Quaternion.Euler(0f, 90f, 0f));
            g.SetPatrol(new[] { new Vector3(6f, 0f, 1f) });
            yield return new WaitForSeconds(0.5f); // already facing the target, so it walks at once
            Vector3 a = g.transform.position;
            yield return new WaitForSeconds(1f);
            result((g.transform.position - a).magnitude / 1f);
            g.SetPatrol(null);
        }

        [UnityTest]
        public IEnumerator Door_OnlyTheBlueKeyOpensIt_ThenOnToRoom04()
        {
            ParkAll();
            yield return SwallowFromBehind(red);
            Vector3 atDoor = new Vector3(8.6f, 0.8f, 6.2f);
            player.Teleport(atDoor, Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(keyhole.InRange(player.transform.position));
            Assert.IsFalse(keyhole.ShowsKeyColor, "the lock is gray: it doesn't give away its key");
            Assert.AreEqual("F  Try the red key", keyhole.Prompt(swallower));
            Assert.IsFalse(keyhole.TryUse(swallower), "the red key doesn't fit");
            Assert.IsFalse(keyhole.Door.IsOpen);
            Assert.IsTrue(keyhole.ShowsKeyColor, "a wrong key: the lock flashes the color it takes");
            yield return new WaitForSeconds(0.7f);
            Assert.IsTrue(keyhole.ShowsKeyColor, "for a second");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(keyhole.ShowsKeyColor, "then back to gray");

            swallower.Spit(); // the belly holds one: out with the red-key guard first
            yield return new WaitForSeconds(0.6f);
            yield return SwallowFromBehind(blue);
            player.Teleport(atDoor, Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual("F  Try the blue key", keyhole.Prompt(swallower));
            Assert.IsTrue(keyhole.TryUse(swallower));
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(keyhole.Door.IsOpen);

            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Room_03", SceneManager.GetActiveScene().name, "standing at the keyhole with the door open: still here");
            // Walk into the open doorway.
            player.Teleport(new Vector3(9f, 0.8f, 5.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            for (float t = 0f; t < 1.5f && SceneManager.GetActiveScene().name == "Room_03"; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.forward * 4f);
                yield return new WaitForFixedUpdate();
            }
            yield return RoomTestUtil.WaitForScene("Room_04");
            Assert.AreEqual("Room_04", SceneManager.GetActiveScene().name, "through the door: on to the archive room");
        }

        [UnityTest]
        public IEnumerator PressF_AtTheDoorWithTheBlueKey_OpensIt()
        {
            var oldSettings = InputSystem.settings;
            var settings = Object.Instantiate(oldSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                ParkAll();
                yield return SwallowFromBehind(blue);
                player.Teleport(new Vector3(8.6f, 0.8f, 6.2f), Quaternion.identity);
                yield return new WaitForSeconds(0.2f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(0.8f);
                Assert.IsTrue(keyhole.Door.IsOpen, "F next to the door opened it");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (oldSettings != null) InputSystem.settings = oldSettings;
            }
        }

        [UnityTest]
        public IEnumerator BodyBehindPillar4_StaysHidden_WithRealPatrols()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            // The intended hiding spot for the pen guard's body: behind the cover pillar by the left wall.
            var body = pen.GetComponent<Swallowable>();
            body.OnSwallowed();
            body.OnSpat(new Vector3(-11.6f, 0f, -4f), Vector3.back);
            player.Teleport(Spawn, Quaternion.Euler(0f, 90f, 0f));
            for (float t = 0f; t < 9.5f; t += Time.deltaTime)
            {
                Assert.IsFalse(alert.IsActive, "a guard found the hidden body");
                yield return null;
            }
            Assert.IsFalse(pen.enabled, "still unconscious");
        }

        [UnityTest]
        public IEnumerator GuardWakingOnAPillar_WalksOffAndFalls_ThenWalksBackToItsPost()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            // Spit the pen guard onto the top of pillar 1 (2.2 m high) and wake it: on its way back
            // to its post it walks off the edge.
            var body = pen.GetComponent<Swallowable>();
            body.OnSwallowed();
            var pillar = GameObject.Find("Pillar_1").GetComponent<Collider>().bounds;
            Vector3 top = new Vector3(pillar.center.x, pillar.max.y, pillar.center.z);
            body.OnSpat(top, Vector3.right);
            pen.GetComponent<UnconsciousBody>().WakeUp();
            player.Teleport(Spawn, Quaternion.Euler(0f, 90f, 0f));
            Assert.AreEqual(top.y, pen.transform.position.y, 0.05f, "stands up on the pillar");
            Assert.IsTrue(pen.IsReturning);

            bool fell = false;
            for (float t = 0f; t < 20f && pen.IsReturning; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                fell |= pen.IsFalling;
                Vector3 p = pen.transform.position;
                if (pen.IsFalling) continue;
                // Whenever it isn't falling, there is ground right under its feet.
                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, 0.4f, 1 << 6, QueryTriggerInteraction.Ignore),
                    $"walking in the air at {p}");
            }
            Assert.IsTrue(fell, "walked off the pillar and fell");
            Debug.Log($"Pen guard ended at {pen.transform.position}, post {pen.HomePosition}");
            Assert.IsFalse(pen.IsReturning, "finished walking back");
            Assert.Less(Vector3.Distance(pen.transform.position, pen.HomePosition), 0.1f, "back at its post, on the floor");
        }

        // Corners and spots next to the furniture where a player may spit a guard (the computer corner first).
        static readonly Vector3[] SpitSpots =
        {
            new Vector3(-11.4f, 0f, -5.4f), new Vector3(-10.6f, 0f, -6.2f), new Vector3(-11.9f, 0f, -3.6f),
            new Vector3(-1.2f, 0f, -6.2f), new Vector3(11.8f, 0f, -6.3f), new Vector3(11.6f, 0f, 5.4f),
        };

        [UnityTest]
        public IEnumerator GuardSpatInACorner_WakesAndWalksBack([ValueSource(nameof(SpitSpotIndexes))] int spot)
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            var body = pen.GetComponent<Swallowable>();
            player.Teleport(Spawn, Quaternion.Euler(0f, 90f, 0f));
            foreach (var dir in new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right })
            {
                // Lie toward the corner, like spitting while facing it.
                body.OnSwallowed();
                body.OnSpat(SpitSpots[spot], dir);
                yield return null;
                pen.GetComponent<UnconsciousBody>().WakeUp();
                Vector3 home = pen.HomePosition;
                for (float t = 0f; t < 25f && pen.IsReturning; t += Time.deltaTime) yield return null;
                Debug.Log($"Spot {SpitSpots[spot]} lying {dir}: ended at {pen.transform.position}, post {home}");
                Assert.IsFalse(pen.IsReturning, $"stuck walking back from {SpitSpots[spot]} (lying {dir})");
                Assert.Less(new Vector2(pen.transform.position.x - home.x, pen.transform.position.z - home.z).magnitude, 0.5f,
                    $"got back to its post from {SpitSpots[spot]} (lying {dir})");
            }
        }

        static System.Collections.Generic.IEnumerable<int> SpitSpotIndexes() => Enumerable.Range(0, SpitSpots.Length);

        [UnityTest]
        public IEnumerator GuardPlacedInTheAir_FallsToTheFloor()
        {
            ParkAll();
            red.PlaceAt(new Vector3(0f, 4f, 0f), Quaternion.identity);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(red.IsFalling);
            Assert.Less(red.transform.position.y, 0.1f, "fell to the floor");
            Assert.Greater(red.transform.position.y, -0.2f, "and stands on it, not in it");
        }

        [UnityTest]
        public IEnumerator SpatGuard_WakesAfter10Seconds_AlarmGoesOff()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            var body = pen.GetComponent<Swallowable>();
            body.OnSwallowed();
            body.OnSpat(new Vector3(-11.6f, 0f, -4f), Vector3.back);
            player.Teleport(Spawn, Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(9.5f);
            Assert.IsFalse(alert.IsActive);
            float waited = 0f;
            while (!pen.enabled && waited < 1.5f) { waited += Time.deltaTime; yield return null; }
            Assert.IsTrue(pen.enabled, "the guard woke up");
            Assert.IsTrue(alert.IsActive, "waking up raised the alarm");
            Vector3 home = pen.HomePosition;
            Assert.IsTrue(pen.IsReturning, "walks back to its post");
            for (float t = 0f; t < 20f && pen.IsReturning; t += Time.deltaTime) yield return null;
            Debug.Log($"Pen guard ended at {pen.transform.position}, post {home}");
            Assert.IsFalse(pen.IsReturning, "got back");
            // At 3x speed a frame is several physics steps: it may already have taken its first patrol step.
            Assert.Less(new Vector2(pen.transform.position.x - home.x, pen.transform.position.z - home.z).magnitude, 0.3f,
                "back at its post, not behind the pillar where it lay");

            // Its own patrol (straight out of the pen doorway along z = 3.7 and back), in alert mode: faster.
            float top = 0f;
            yield return RoomTestUtil.TopPatrolSpeed(pen, 4f, v => top = v);
            Assert.AreEqual(home.z, pen.transform.position.z, 0.05f, "walks its original line");
            Assert.Greater(top, pen.Type.moveSpeed * 1.3f, "patrols in alert mode (faster)");
        }

        [UnityTest]
        public IEnumerator PenGuard_StartsWalkingOutTowardTheDoorway()
        {
            Assert.Greater(pen.transform.forward.x, 0.95f, "faces the doorway, away from the player");
            float x0 = pen.transform.position.x;
            Assert.Less(x0, -6.5f, "starts inside the pen (it has walked ~0.7m during the 0.5s room load)");
            yield return new WaitForSeconds(1f);
            Assert.Greater(pen.transform.position.x, x0 + 0.8f, "walks out right away");
            Assert.IsFalse(Caught);
        }
    }
}

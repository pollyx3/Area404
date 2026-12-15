using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Area404.Tests
{
    /// <summary>
    /// Room_05 "Security Room" (room5.md): security cameras sweep the room and catch the player like guards.
    /// The access key hangs on the wall under camera 2; in the card reader it shuts every camera down, sets
    /// off the alarm and sends two guards in through the exit door. The exit camera keeps the player from
    /// simply walking out.
    /// </summary>
    public class Room05PlayTests
    {
        PlayerController player;
        Swallower swallower;
        SecurityCamera cam1, cam2, cam3, camExit;
        AccessKey key;
        AccessKeyReader reader;
        SecurityLockdown lockdown;
        Guard gDoor, gSpawn;

        const float Speed = 5f;

        [UnitySetUp]
        public IEnumerator LoadRoom05()
        {
            yield return RoomTestUtil.LoadRoom("Room_05");
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            swallower.ClearBelly();
            var cams = Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None);
            cam1 = cams.First(c => c.name == "Camera_1_AreaA");
            cam2 = cams.First(c => c.name == "Camera_2_Key");
            cam3 = cams.First(c => c.name == "Camera_3_AreaC");
            camExit = cams.First(c => c.name == "Camera_Exit");
            key = Object.FindAnyObjectByType<AccessKey>();
            reader = Object.FindAnyObjectByType<AccessKeyReader>();
            lockdown = Object.FindAnyObjectByType<SecurityLockdown>();
            var guards = Object.FindObjectsByType<Guard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            gDoor = guards.First(g => g.name == "Guard_Door");
            gSpawn = guards.First(g => g.name == "Guard_Spawn");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
            GameplayLock.Locked = false;
            if (swallower != null) swallower.ClearBelly();
        }

        static Vector3 At(float x, float z) => new Vector3(x, 0.8f, z);
        static bool Caught => LossHandler.Instance != null && LossHandler.Instance.IsRunning;

        /// <summary>Walk (push at walking speed) through the points, failing if anything catches the player on the way.</summary>
        IEnumerator Walk(string what, params Vector3[] points)
        {
            foreach (var target in points)
            {
                for (float t = 0f; t < 6f; t += Time.fixedDeltaTime)
                {
                    Vector3 to = target - player.transform.position;
                    to.y = 0f;
                    if (to.magnitude < 0.2f) break;
                    Vector3 before = player.transform.position;
                    player.AddPush(to.normalized * Mathf.Min(Speed, to.magnitude / Time.fixedDeltaTime));
                    yield return new WaitForFixedUpdate();
                    // Caught = the loss screen, or (if it was over within the step) sent back to the checkpoint.
                    Assert.IsFalse(Caught || (player.transform.position - before).magnitude > 1f,
                        $"{what}: caught near {before}");
                }
                Vector3 off = target - player.transform.position;
                off.y = 0f;
                Assert.Less(off.magnitude, 0.5f, $"{what}: could not get to {target} (stuck at {player.transform.position})");
            }
        }

        IEnumerator WaitFor(string what, Func<bool> condition, float timeout = 20f)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.deltaTime)
            {
                Assert.IsFalse(Caught, $"caught while waiting for: {what} (at {player.transform.position})");
                yield return null;
            }
            Assert.IsTrue(condition(), "timed out waiting for: " + what);
        }

        /// <summary>Swallow the key (beside it, with camera 2 turned to its left, away from that spot) and stand at the reader.</summary>
        IEnumerator TakeKeyToReader()
        {
            cam2.SetPatternTime(cam2.Period * 0.5f + 0.3f); // stopped, turned all the way to its left (the -x side)
            player.Teleport(At(-0.2f, 6.4f), Quaternion.Euler(0f, 0f, 0f));
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(key.Swallowable, swallower.Target, "the key is in reach");
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual("Access key", swallower.Held.DisplayName);
            player.Teleport(At(11.8f, -5.2f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(Caught);
        }

        [UnityTest]
        public IEnumerator Layout_FourCameras_KeyUnderCamera2_ReaderOutOfTheExitCamerasSight()
        {
            Assert.Less(player.transform.position.x, -10f, "arrives by the left wall");
            Assert.Greater(player.transform.position.z, 4f, "near the back, like Room 4's exit");
            Assert.AreEqual(4, SecurityCamera.All.Count, "three cameras in the room and one above the exit");
            Assert.IsTrue(SecurityCamera.All.All(c => c.IsOn));
            Assert.IsFalse(gDoor.gameObject.activeSelf || gSpawn.gameObject.activeSelf, "no guards until the key is in");
            Assert.IsFalse(reader.Accepted);

            // Arriving is safe: camera 1 never sees the strip along the back of area A.
            for (float t = 0f; t < cam1.Period; t += 0.1f)
            {
                cam1.SetPatternTime(t);
                for (float x = -12f; x <= -5.6f; x += 0.4f)
                    Assert.IsFalse(cam1.CanSee(At(x, 4.6f)), $"camera 1 sees the arrival strip at x={x}");
            }

            // The key is on the wall right under camera 2.
            Vector3 k = key.transform.position;
            Vector3 c2 = cam2.transform.position;
            Assert.Less(new Vector2(k.x - c2.x, k.z - c2.z).magnitude, 0.3f, "the key hangs right under camera 2");
            Assert.Less(k.y, 1.5f, "within reach from the floor");

            // The reader is near the end of the room, and the exit camera never sees it, whichever way it looks.
            Assert.Greater(reader.transform.position.x, 8f, "the reader is at the end of the room");
            for (float t = 0f; t < camExit.Period; t += 0.1f)
            {
                camExit.SetPatternTime(t);
                Assert.IsFalse(camExit.CanSee(At(11.8f, -5.2f)), "the exit camera can't see the reader");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator EachCamera_HasItsOwnPattern()
        {
            var patterns = SecurityCamera.All.Select(c =>
            {
                var samples = Enumerable.Range(0, 40).Select(i => Mathf.Round(c.YawAt(i * 0.37f))).ToArray();
                return string.Join(",", samples);
            }).ToList();
            Assert.AreEqual(patterns.Count, patterns.Distinct().Count(), "no two cameras turn alike");
            Assert.AreEqual(4, SecurityCamera.All.Select(c => Mathf.Round(c.Period * 10f)).Distinct().Count(), "each camera's cycle takes its own time");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Camera_SweepsFromSideToSide()
        {
            float min = 0f, max = 0f;
            for (float t = 0f; t < cam1.Period + 1f; t += Time.deltaTime)
            {
                min = Mathf.Min(min, cam1.Yaw);
                max = Mathf.Max(max, cam1.Yaw);
                yield return null;
            }
            Assert.Less(min, -cam1.SweepAngle + 1f, "turns all the way to one side");
            Assert.Greater(max, cam1.SweepAngle - 1f, "and all the way to the other");
        }

        [UnityTest]
        public IEnumerator Camera_CatchesThePlayerInItsCone_LikeAGuard()
        {
            cam1.SetPatternTime(0f);
            yield return null;
            // Straight in front of camera 1, 3 m out, wherever it looks right now.
            Vector3 spot = cam1.FloorOrigin + cam1.Facing * 3f;
            player.Teleport(new Vector3(spot.x, 0.8f, spot.z), Quaternion.identity);
            yield return WaitForCatch();
            Assert.AreEqual("CAUGHT!", LossHandler.Instance.LastTitle);
        }

        IEnumerator WaitForCatch()
        {
            bool caught = false;
            for (float t = 0f; t < 1f && !caught; t += Time.deltaTime)
            {
                caught = Caught;
                yield return null;
            }
            Assert.IsTrue(caught, "the camera catches the player");
        }

        [UnityTest]
        public IEnumerator Camera_PillarHidesThePlayer_FromCamera2()
        {
            Vector3 behindPillar = At(-1f, 0.7f);
            for (float t = 0f; t < cam2.Period; t += 0.1f)
            {
                cam2.SetPatternTime(t);
                Assert.IsFalse(cam2.CanSee(behindPillar), $"the pillar hides the player at {t:0.0}s in camera 2's pattern");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExitCamera_AlwaysSeesTheWayToTheDoor()
        {
            // Every way to the door passes between the two short walls in front of it.
            for (float t = 0f; t < camExit.Period; t += 0.1f)
            {
                camExit.SetPatternTime(t);
                for (float x = 9.5f; x <= 10.5f; x += 0.25f)
                    Assert.IsTrue(camExit.CanSee(At(x, 5f)), $"the exit camera sees the way in at x={x} ({t:0.0}s into its pattern)");
            }
            // Walking up to the door gets the player caught.
            player.Teleport(At(10f, 1f), Quaternion.identity);
            bool caught = false;
            for (float t = 0f; t < 3f && !caught; t += Time.deltaTime)
            {
                player.AddPush(Vector3.forward * Speed);
                yield return null;
                caught = Caught;
            }
            Assert.IsTrue(caught, "the camera above the door catches the player on the way out");
            Assert.IsFalse(Object.FindAnyObjectByType<GameEnd>().Reached);
        }

        [UnityTest]
        public IEnumerator ExitAndPartitions_CantBeJumpedOver()
        {
            int mask = (1 << 6) | (1 << 2);
            var crossings = new[]
            {
                (At(-6f, 3f), Vector3.right, "partition 1"),
                (At(2f, -3f), Vector3.right, "partition 2"),
                (At(8.2f, 6f), Vector3.right, "the left fin"),
                (At(11.8f, 6f), Vector3.left, "the right fin"),
            };
            foreach (var (from, dir, what) in crossings)
                for (float y = 0.5f; y < 14.5f; y += 0.5f)
                    Assert.IsTrue(Physics.Raycast(new Vector3(from.x, y, from.z), dir, 2f, mask, QueryTriggerInteraction.Ignore),
                        $"nothing stops a jump over {what} at {y} m");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Reader_WithoutTheKey_DoesNothing()
        {
            player.Teleport(At(11.8f, -5.2f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(reader.Use(swallower));
            Assert.IsFalse(reader.Accepted);
            Assert.IsTrue(SecurityCamera.All.All(c => c.IsOn));
        }

        [UnityTest]
        public IEnumerator Key_InTheReader_CamerasOff_AlarmOn_TwoGuardsComeInThroughTheExit()
        {
            yield return TakeKeyToReader();
            RoomTestUtil.FastForward();
            Assert.IsTrue(reader.Use(swallower), "the key goes into the reader");
            Assert.IsNull(swallower.Held);
            Assert.IsTrue(reader.Accepted);
            Assert.IsTrue(SecurityCamera.All.All(c => !c.IsOn), "every camera shuts down");
            Assert.IsTrue(GuardAlert.Current.IsActive, "alert mode");
            Assert.IsTrue(gDoor.gameObject.activeSelf, "the first guard comes in at once");
            Assert.Greater(gDoor.transform.position.z, 6f, "in the exit doorway");
            Assert.IsFalse(gSpawn.gameObject.activeSelf, "the second one follows a moment later");
            yield return new WaitForSeconds(1.8f);
            Assert.IsTrue(gSpawn.gameObject.activeSelf);

            // Both walk to their places and patrol there.
            yield return WaitFor("both guards in place", () => !gDoor.IsWalkingIn && !gSpawn.IsWalkingIn, 30f);
            Assert.Greater(gDoor.transform.position.x, 4.5f, "one guard stays by the exit");
            Assert.Greater(gDoor.transform.position.z, 3f);
            Assert.Less(gSpawn.transform.position.x, -6.5f, "the other patrols where the player came in");
            Assert.Greater(gSpawn.transform.position.z, 4f);
            // Neither saw the player at the reader.
            Assert.IsFalse(Caught);
        }

        [UnityTest]
        public IEnumerator Lockdown_DoorGuardIsOnItsPatrolBeforeThePlayerCanGetFromTheReaderToTheDoor()
        {
            yield return TakeKeyToReader();
            Assert.IsTrue(reader.Use(swallower));
            // Run straight for the door: the guard coming out between the fins catches the player.
            bool caught = false;
            foreach (var target in new[] { At(9.6f, -1f), At(10f, 3f), At(10f, 6.9f) })
            {
                for (float t = 0f; t < 4f && !caught; t += Time.fixedDeltaTime)
                {
                    Vector3 to = target - player.transform.position;
                    to.y = 0f;
                    if (to.magnitude < 0.2f) break;
                    player.AddPush(to.normalized * Speed);
                    yield return new WaitForFixedUpdate();
                    caught = Caught;
                }
            }
            Assert.IsTrue(caught, "can't just run out of the door: the door guard is in the way");
            Assert.IsFalse(Object.FindAnyObjectByType<GameEnd>().Reached);
        }

        /// <summary>
        /// The whole room, walked at walking speed and timed on the cameras' patterns, as a player would:
        /// past camera 1, hide behind the pillar, take the key when camera 2 looks away, past camera 3 to the
        /// reader, then wait for the door guard to pass the exit and slip out behind it.
        /// </summary>
        [UnityTest]
        public IEnumerator Walkthrough_PastEveryCamera_KeyInTheReader_OutBehindTheDoorGuard()
        {
            // Area A: wait by partition 1 (out of camera 1's reach) until it turns to the front, then down
            // and through the gap at the front of partition 1.
            yield return Walk("to partition 1", At(-6f, 4.6f));
            yield return WaitFor("camera 1 turned to the front", () => cam1.Yaw > cam1.SweepAngle - 0.5f);
            yield return Walk("past camera 1", At(-6f, -2.2f), At(-4.2f, -2.2f), At(-1f, -3f));

            // Area B: up behind the pillar, then to the key while camera 2 looks to its left (-x side).
            yield return Walk("behind the pillar", At(-1f, 0.7f));
            yield return WaitFor("camera 2 turned to its left", () => cam2.Yaw > cam2.SweepAngle - 0.5f);
            yield return Walk("to the key", At(0.2f, 1f), At(0.2f, 3.2f), At(-0.2f, 6.4f));
            Assert.AreEqual(key.Swallowable, swallower.Target);
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return WaitFor("swallowed", () => swallower.Held == key.Swallowable, 2f);
            // Along the back wall: camera 2 never looks along its own wall.
            yield return Walk("along the wall", At(1f, 6.4f));
            yield return WaitFor("camera 2 turned to its left again", () => cam2.Yaw > 45f);
            yield return Walk("into area C", At(3.8f, 4.8f), At(4.2f, 0.5f), At(4.2f, -5.2f));

            // Area C: wait for camera 3 to turn to the back, then along the front to the reader.
            yield return WaitFor("camera 3 turned to the back", () => cam3.Yaw > cam3.SweepAngle - 0.5f);
            yield return Walk("to the reader", At(11.8f, -5.2f));
            Assert.IsTrue(reader.Use(swallower), "the key goes in");
            Assert.IsTrue(SecurityCamera.All.All(c => !c.IsOn));

            // Hide behind the rack while the guards come in, then follow the door guard out.
            yield return Walk("behind the rack", At(9.6f, -4f), At(7.2f, -3.7f));
            yield return WaitFor("both guards in place", () => !gDoor.IsWalkingIn && !gSpawn.IsWalkingIn, 30f);
            yield return WaitFor("the door guard walks past the exit, away from it",
                () => gDoor.transform.position.x > 8.9f && gDoor.transform.position.x < 9.4f && gDoor.transform.forward.x > 0.9f && !gDoor.IsLookingBack, 40f);
            var end = Object.FindAnyObjectByType<GameEnd>();
            yield return Walk("to the exit", At(8.9f, -3.7f), At(9.6f, -1f), At(10f, 3.6f), At(10f, 6.5f));
            for (float t = 0f; t < 1f && !end.Reached; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.forward * 4f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(end.Reached, "out of the door: the end of the game");
            StringAssert.Contains("TO BE CONTINUED", end.ScreenText);

            // Play again: back to Room_01 with an empty belly.
            Time.timeScale = 1f;
            IntroCutscene.Skip = true;
            end.PlayAgain();
            yield return RoomTestUtil.WaitForScene("Room_01");
            Assert.IsFalse(GameplayLock.Locked);
        }
    }
}

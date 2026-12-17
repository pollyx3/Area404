using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Area404.Tests
{
    /// <summary>
    /// The rooms put together into one facility (FacilityDirector): the rooms next to the current one are
    /// there, in their places on the map; the player walks from room to room, the camera glides along,
    /// the way back shuts, and a checkpoint puts the facility back together around its room.
    /// Map (Room 1 at the origin): Room_01 (0,0,0), Room_02 (26.32,0,0), Room_03 (56.64,0,5.36),
    /// Room_04 (85.96,0,20.02), Room_05 (112.28,0,20.02), Room_06 (141.6,0,25.08). The room loaded first stays at the origin.
    /// </summary>
    public class FacilityPlayTests
    {
        const int R1 = 0, R2 = 1, R3 = 2, R4 = 3, R5 = 4, R6 = 5;

        static FacilityDirector Director => FacilityDirector.Instance;
        static PlayerController Player => GameManager.Instance.Player;

        [TearDown]
        public void TurnOff() => FacilityDirector.Enabled = false;

        /// <summary>Loads a room with the facility on and waits until the shell and the rooms around it are in.</summary>
        static IEnumerator LoadFacility(string scene)
        {
            yield return RoomTestUtil.LoadRoom("Room_02"); // the usual fresh start (meter, checkpoint, intro off)...
            GameManager.Instance.ClearCheckpoint();
            FacilityDirector.Enabled = true;               // ...then the real thing, with the facility
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            float end = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < end)
            {
                var d = Director;
                if (d != null && d.IsActive && d.ShellLoaded
                    && (d.CurrentIndex == 0 || d.IsReady(d.CurrentIndex - 1))
                    && (d.CurrentIndex == d.Map.Count - 1 || d.IsReady(d.CurrentIndex + 1))) break;
                yield return null;
            }
            Assert.IsTrue(Director.IsActive && Director.ShellLoaded, "facility loaded around " + scene);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>Walk the player (like holding a direction key) until `done` or the time is up.</summary>
        static IEnumerator Walk(Vector3 dir, float seconds, System.Func<bool> done = null, float speed = 4f)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                if (done != null && done()) yield break;
                Player.AddPush(dir.normalized * speed);
                yield return new WaitForFixedUpdate();
            }
        }

        static T InScene<T>(Scene s, string name = null) where T : Component =>
            s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).First(c => name == null || c.name == name);

        /// <summary>These tests are about getting from room to room, not sneaking past the guards.</summary>
        static void NoGuards(Scene s)
        {
            foreach (var g in s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Guard>(true))) g.gameObject.SetActive(false);
        }

        static int Suns() => Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.type == LightType.Directional && l.enabled);

        [UnityTest]
        public IEnumerator RoomsNextDoor_AreInTheirPlaces_TheNextOneFrozen()
        {
            yield return LoadFacility("Room_02");
            Assert.AreEqual(R2, Director.CurrentIndex);
            Assert.AreEqual(Vector3.zero, Director.WorldPosition(R2), "the room loaded first stays at the origin");

            var before = Director.SceneOf(R1);
            var after = Director.SceneOf(R3);
            Assert.AreEqual(new Vector3(-26.32f, 0f, 0f), RoomScenes.BoundsOf(before).WorldCenter);
            Assert.That(Vector3.Distance(new Vector3(30.32f, 0f, 5.36f), RoomScenes.BoundsOf(after).WorldCenter), Is.LessThan(0.01f));

            // Moved with their rooms: guards' rounds and the camera's room center.
            var g1 = InScene<Guard>(before);
            Assert.Less(g1.HomePosition.x, -13f, "Room 1's guard walks its round in Room 1");
            Assert.That(Vector3.Distance(new Vector3(30.32f, 0f, 5.36f), InScene<RoomCameraAnchor>(after).RoomCenter), Is.LessThan(0.01f));

            // The room before is live, the room after stands still until the player gets there.
            Assert.IsTrue(g1.enabled, "the room before is live");
            Assert.IsTrue(Director.IsFrozen(R3));
            foreach (var g in after.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Guard>(true)))
                Assert.IsFalse(g.enabled, $"{g.name} in the next room stands still");
            Assert.AreEqual(1, Suns(), "one sun lights the whole facility");
            Assert.IsTrue(InScene<RoomEntrance>(SceneManager.GetActiveScene()).IsSealed, "no way back into Room 1");
        }

        [UnityTest]
        public IEnumerator OtherRooms_AreDim_WithOneGuardAtMost()
        {
            yield return LoadFacility("Room_01");
            var dim = Object.FindAnyObjectByType<DimRooms>();
            Assert.IsNotNull(dim);
            foreach (Transform room in dim.transform)
                Assert.LessOrEqual(room.GetComponentsInChildren<BackgroundGuard>(true).Length, 1, room.name);
            var block = new MaterialPropertyBlock();
            foreach (var r in dim.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block, 0);
                Assert.AreEqual(r.sharedMaterial.GetColor("_BaseColor").r * dim.Brightness, block.GetColor("_BaseColor").r, 0.01f, r.name);
            }
        }

        [UnityTest]
        public IEnumerator Room1ToRoom2_WalkThroughTheDoor_CameraGlides_NoWayBack()
        {
            yield return LoadFacility("Room_01");
            var room2 = Director.SceneOf(R2);
            Assert.IsFalse(InScene<RoomEntrance>(room2).IsSealed, "Room 2's way in is open while the player comes");
            NoGuards(SceneManager.GetActiveScene());
            var melt = InScene<MeltableLock>(SceneManager.GetActiveScene());
            melt.AddHeat(1000f); // melted with the flamethrower: the door opens, the lock is gone
            Assert.IsTrue(melt.IsMelted);
            yield return new WaitForSeconds(1f);
            Player.Teleport(new Vector3(10.5f, 0.8f, 0f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);

            float camX = Camera.main.transform.position.x;
            var cut = Camera.main.GetComponent<WallCutaway>();
            bool wallHidden = false;
            yield return Walk(Vector3.right, 6f, () => { wallHidden |= cut.Hidden.Count > 0; return Director.CurrentIndex == R2; });
            Assert.AreEqual(R2, Director.CurrentIndex, "walked through the doorway into Room 2");
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name);
            Assert.AreEqual(0f, Player.transform.position.z, 0.5f);
            Assert.IsFalse(Director.IsFrozen(R2), "Room 2 woke up");
            Assert.IsTrue(InScene<Guard>(room2).enabled);

            // The camera glides over (it doesn't jump).
            yield return null;
            float step = Camera.main.transform.position.x - camX;
            Assert.Less(step, 10f, "no jump cut");
            for (float end = Time.time + 3f; Time.time < end;) { wallHidden |= cut.Hidden.Count > 0; yield return null; }
            Assert.IsFalse(wallHidden, "the wall next to the door never disappears");
            Assert.AreEqual(26.32f, Camera.main.transform.position.x, 2f, "camera over Room 2");
            Assert.IsTrue(InScene<RoomEntrance>(room2).IsSealed, "the shutter closed behind the player");

            // No way back.
            yield return Walk(Vector3.left, 3f);
            Assert.Greater(Player.transform.position.x, 13.5f, "the shutter keeps the player in Room 2");
            Assert.AreEqual(R2, Director.CurrentIndex);
        }

        [UnityTest]
        public IEnumerator Room2Vent_SqueezesIntoTheDuct_ThenThroughRoom3sVent()
        {
            yield return LoadFacility("Room_02");
            var fan = Object.FindObjectsByType<BreakableFan>(FindObjectsSortMode.None).First(f => f.gameObject.scene == SceneManager.GetActiveScene());
            NoGuards(SceneManager.GetActiveScene());
            fan.Break(null, silent: true);
            yield return new WaitForSeconds(0.3f); // stood on the floor since: the next jump goes in

            // A light jump into the vent (feet above its minimum height).
            Player.Teleport(new Vector3(7f, 3.35f, 6.75f), Quaternion.identity);
            float end = Time.time + 2f;
            while (!Player.IsSqueezing && Time.time < end) yield return null;
            Assert.IsTrue(Player.IsSqueezing, "the vent takes the player through");
            while (Player.IsSqueezing) yield return null;
            yield return new WaitForSeconds(0.8f);
            Vector3 p = Player.transform.position;
            Assert.That(p.z, Is.InRange(8.16f, 9.96f), "in the duct behind Room 2's back wall");
            Assert.Greater(p.y, 1.75f, "on the raised duct floor");
            Assert.AreEqual(R2, Director.CurrentIndex, "the duct isn't Room 3 yet");

            // The back wall would hide the player: it is cut away.
            var cut = Camera.main.GetComponent<WallCutaway>();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(cut.Hidden.Any(r => r.name == "Wall_Back"), "Room 2's back wall is hidden while the player is behind it");

            // Along the duct to Room 3's vent: squeezed through, dropped into the pen.
            yield return Walk(Vector3.right, 8f, () => Director.CurrentIndex == R3);
            Assert.AreEqual(R3, Director.CurrentIndex, "into Room 3");
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(RoomScenes.BoundsOf(Director.SceneOf(R3)).Contains(Player.transform.position, 0.5f), "in Room 3");
            Assert.Less(Player.transform.position.y, 1.2f, "dropped down from the vent");
            Assert.IsFalse(Director.SceneOf(R1).IsValid() && Director.SceneOf(R1).isLoaded, "Room 1 (two back) is let go");
            Assert.IsTrue(Director.IsFrozen(R4), "Room 4 is there, frozen");
            Assert.AreEqual(1, Suns());
        }

        [UnityTest]
        public IEnumerator Room3ToRoom4_ThroughTheCorridor()
        {
            yield return LoadFacility("Room_03");
            var room3 = SceneManager.GetActiveScene();
            NoGuards(room3);
            InScene<Door>(room3, "Door_Metal").Open();
            yield return new WaitForSeconds(1f);
            Player.Teleport(new Vector3(9f, 0.8f, 5.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);

            // North through the back door, then east along the corridor (the camera frames the corridor).
            yield return Walk(Vector3.forward, 3f, () => Player.transform.position.z > 10f);
            Assert.Greater(Player.transform.position.z, 9.5f, "through Room 3's back door into the corridor");
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(Camera.main.transform.position.z, -22.75f + 5f, "camera moved up over the corridor");
            yield return Walk(Vector3.right, 6f, () => Director.CurrentIndex == R4);
            Assert.AreEqual(R4, Director.CurrentIndex, "into Room 4");
            var room4 = Director.SceneOf(R4);
            Assert.AreEqual(Director.WorldPosition(R4).z - 4.6f, Player.transform.position.z, 1.5f, "came in by Room 4's entrance");
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(InScene<RoomEntrance>(room4).IsSealed, "shut behind the player");
        }

        [UnityTest]
        public IEnumerator Room4ToRoom5_TheCamerasStandStillUntilThePlayerComes()
        {
            yield return LoadFacility("Room_04");
            NoGuards(SceneManager.GetActiveScene());
            var room5 = Director.SceneOf(R5);
            var cam = InScene<SecurityCamera>(room5, "Camera_2_Key");
            float yaw = cam.Yaw;
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(yaw, cam.Yaw, 0.001f, "Room 5 is frozen: its cameras don't turn");
            Assert.Greater(cam.transform.Find("Cone").GetComponent<MeshFilter>().sharedMesh.bounds.size.z, 3f, "its cones show from Room 4");
            Assert.IsFalse(InScene<RoomEntrance>(room5).IsSealed, "Room 5's way in is open while the player comes");

            Player.Teleport(new Vector3(11.5f, 0.8f, 5f), Quaternion.Euler(0f, 90f, 0f));
            yield return Walk(Vector3.right, 4f, () => Director.CurrentIndex == R5);
            Assert.AreEqual(R5, Director.CurrentIndex, "through the opening into Room 5");
            Assert.AreEqual("Room_05", SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(2f);
            Assert.AreNotEqual(yaw, cam.Yaw, "the cameras turn once the player is in");
            Assert.IsFalse(LossHandler.Instance.IsRunning, "arriving is safe");
            Assert.IsTrue(InScene<RoomEntrance>(room5).IsSealed, "shut behind the player");
            Assert.IsTrue(Director.IsFrozen(R6), "Room 6 is there, frozen");
        }

        [UnityTest]
        public IEnumerator Room5_ReachedOnFoot_TheLockdownGuardsWalkInAtTheirPlaces()
        {
            yield return LoadFacility("Room_04"); // so Room 5 is moved to its place next to it
            NoGuards(SceneManager.GetActiveScene());
            Player.Teleport(new Vector3(11.5f, 0.8f, 5f), Quaternion.Euler(0f, 90f, 0f));
            yield return Walk(Vector3.right, 4f, () => Director.CurrentIndex == R5);
            Assert.AreEqual(R5, Director.CurrentIndex);
            var room5 = Director.SceneOf(R5);
            Vector3 at = Director.WorldPosition(R5);
            InScene<SecurityLockdown>(room5).Begin();
            foreach (var c in room5.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SecurityCamera>(true)))
                Assert.IsFalse(c.IsOn, $"{c.name} is off");
            // The arrival corner is where the second guard goes: wait out of both guards' way, in front of the rack.
            Player.Teleport(at + new Vector3(7.5f, 0.8f, -4f), Quaternion.identity);
            var door = InScene<Guard>(room5, "Guard_Door");
            var second = InScene<Guard>(room5, "Guard_Spawn");
            float end = Time.time + 6f;
            while ((!door.gameObject.activeInHierarchy || door.IsWalkingIn || !second.gameObject.activeInHierarchy) && Time.time < end) yield return null;
            Assert.IsFalse(door.IsWalkingIn, "the door guard came in and patrols");
            Vector3 p = door.transform.position - at;
            Assert.That(p.x, Is.InRange(5f, 12.2f), "in front of Room 5's exit");
            Assert.AreEqual(3.8f, p.z, 0.6f);
            Assert.IsTrue(RoomScenes.BoundsOf(room5).Contains(second.transform.position, 0f), "the second guard is in Room 5");
        }

        [UnityTest]
        public IEnumerator Room5ToRoom6_ThroughTheCorridor_TheCatWaitsUntilThePlayerComes()
        {
            yield return LoadFacility("Room_05");
            foreach (var c in Object.FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None)) c.ShutDown();
            var cat = InScene<KitchenCat>(Director.SceneOf(R6));
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(cat.HasBeenOnTheRail, "Room 6 is frozen: its cat hasn't leapt yet");

            // North through the exit, then east along the corridor.
            Player.Teleport(new Vector3(10f, 0.8f, 5.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            yield return Walk(Vector3.forward, 3f, () => Player.transform.position.z > 10f);
            Assert.Greater(Player.transform.position.z, 9.5f, "through Room 5's exit into the corridor");
            Assert.AreEqual(R5, Director.CurrentIndex, "the corridor isn't Room 6 yet");
            yield return Walk(Vector3.right, 6f, () => Director.CurrentIndex == R6);
            Assert.AreEqual(R6, Director.CurrentIndex, "into Room 6");
            Assert.AreEqual(Director.WorldPosition(R6).z + 5f, Player.transform.position.z, 1.2f, "came in by Room 6's entrance");
            yield return new WaitForSeconds(4f);
            Assert.IsTrue(cat.HasBeenOnTheRail, "Room 6 starts when the player gets there");
            Assert.IsTrue(InScene<RoomEntrance>(Director.SceneOf(R6)).IsSealed, "shut behind the player");
        }

        [UnityTest]
        public IEnumerator LeavingARoom_EndsItsAlarm()
        {
            yield return LoadFacility("Room_02");
            var alert = GuardAlert.For(SceneManager.GetActiveScene());
            alert.Raise();
            Assert.IsTrue(alert.BannerShowing);
            Player.Teleport(new Vector3(16.8f, 2.5f, 9.06f), Quaternion.identity); // at the end of the duct
            float end = Time.time + 5f;
            while (Director.CurrentIndex != R3 && Time.time < end) yield return null;
            Assert.AreEqual(R3, Director.CurrentIndex);
            Assert.IsFalse(alert.IsActive, "Room 2's alarm ended when the player left");
            Assert.IsFalse(alert.BannerShowing);
            Assert.AreSame(GuardAlert.For(SceneManager.GetActiveScene()), GuardAlert.Current, "the current room's alarm is the one guards use");
        }

        [UnityTest]
        public IEnumerator CaughtInRoom2_AfterWalkingIn_ComesBackToRoom2_NotTheBeginning()
        {
            yield return LoadFacility("Room_01");
            NoGuards(SceneManager.GetActiveScene());
            NoGuards(Director.SceneOf(R2));
            InScene<MeltableLock>(SceneManager.GetActiveScene()).AddHeat(1000f);
            yield return new WaitForSeconds(1f);
            Player.Teleport(new Vector3(10.5f, 0.8f, 0f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);
            yield return Walk(Vector3.right, 6f, () => Director.CurrentIndex == R2);
            Assert.AreEqual(R2, Director.CurrentIndex);
            yield return new WaitForSeconds(0.5f);

            LossHandler.Instance.Lose("CAUGHT!", "Back to checkpoint");
            float end = Time.realtimeSinceStartup + 10f;
            while (LossHandler.Instance.IsRunning && Time.realtimeSinceStartup < end) yield return null;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Room_02", SceneManager.GetActiveScene().name, "back in the room it was caught in");
            Assert.That(Vector3.Distance(new Vector3(-11.1f, 0.8f, 0f), Player.transform.position), Is.LessThan(0.6f), "by Room 2's door");
        }

        [UnityTest]
        public IEnumerator EnteringRoom4_BesideThePad_StillSavesTheCheckpoint()
        {
            yield return LoadFacility("Room_03");
            NoGuards(SceneManager.GetActiveScene());
            NoGuards(Director.SceneOf(R4));
            Vector3 at = Director.WorldPosition(R4);
            Player.Teleport(at + new Vector3(-14.5f, 0.8f, -3.75f), Quaternion.Euler(0f, 90f, 0f)); // in the corridor, along its north side
            yield return new WaitForSeconds(0.2f);
            yield return Walk(new Vector3(1f, 0f, 0.3f), 4f, () => Director.CurrentIndex == R4);
            Assert.AreEqual(R4, Director.CurrentIndex);
            Assert.AreEqual("Room_04", GameManager.Instance.CheckpointScene);
        }

        [UnityTest]
        public IEnumerator Caught_PutsTheFacilityBackAroundTheCheckpointRoom()
        {
            yield return LoadFacility("Room_03");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Room_03", GameManager.Instance.CheckpointScene);
            LossHandler.Instance.Lose("CAUGHT!", "Back to checkpoint");
            float end = Time.realtimeSinceStartup + 10f;
            while (LossHandler.Instance.IsRunning && Time.realtimeSinceStartup < end) yield return null;
            end = Time.realtimeSinceStartup + 10f;
            while (!(Director.IsActive && Director.IsReady(R2) && Director.IsReady(R4)) && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual("Room_03", SceneManager.GetActiveScene().name);
            Assert.AreEqual(Vector3.zero, Director.WorldPosition(R3), "the checkpoint room is back at the origin");
            Assert.That(Vector3.Distance(new Vector3(-30.32f, 0f, -5.36f), RoomScenes.BoundsOf(Director.SceneOf(R2)).WorldCenter), Is.LessThan(0.01f));
            Assert.IsTrue(Director.ShellLoaded);
            Assert.AreEqual(1, Suns());
        }
    }
}

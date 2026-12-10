using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>
    /// Room_04 "Archive Room" (room4.md): three doors in a row, each opened by its colored
    /// cartridge in the one slot by the spawn. A new cartridge pops the old one out and shuts its door,
    /// unless a knocked-out guard lies in the doorway.
    /// </summary>
    public class Room04PlayTests
    {
        PlayerController player;
        Swallower swallower;
        CartridgeSlot slot;
        Door d1, d2, d3;
        Cartridge c1, c2, c3;
        Guard g2, g3, gExit;
        GuardAlert alert;

        static readonly Vector3 AtSlot = new Vector3(-11.4f, 0.8f, 0f);
        // Areas, in the order the player gets to them.
        static readonly Vector3 SpawnArea = new Vector3(-9f, 0f, -3f), Aisle2 = new Vector3(0f, 0f, -3f),
            Aisle3 = new Vector3(2f, 0f, 5f), ExitArea = new Vector3(11f, 0f, 5f);

        [UnitySetUp]
        public IEnumerator LoadRoom04()
        {
            yield return RoomTestUtil.LoadRoom("Room_04");
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            swallower.ClearBelly();
            slot = Object.FindAnyObjectByType<CartridgeSlot>();
            var doors = Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
            d1 = doors.First(d => d.name == "Door_1_Red");
            d2 = doors.First(d => d.name == "Door_2_Green");
            d3 = doors.First(d => d.name == "Door_3_Blue");
            var carts = Object.FindObjectsByType<Cartridge>(FindObjectsSortMode.None);
            c1 = carts.First(c => c.ColorName == "red");
            c2 = carts.First(c => c.ColorName == "green");
            c3 = carts.First(c => c.ColorName == "blue");
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            g2 = guards.First(g => g.name == "Guard_Aisle2");
            g3 = guards.First(g => g.name == "Guard_Aisle3");
            gExit = guards.First(g => g.name == "Guard_Exit");
            alert = GuardAlert.Current;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
            GameplayLock.Locked = false;
            if (swallower != null) swallower.ClearBelly();
        }

        /// <summary>Stop both guards, facing a wall, where they can't see anything the test does.</summary>
        void ParkGuards()
        {
            g2.SetPatrol(null);
            g2.PlaceAt(new Vector3(-1f, 0f, -5.8f), Quaternion.Euler(0f, 180f, 0f));
            g3.SetPatrol(null);
            g3.PlaceAt(new Vector3(3.5f, 0f, 5.8f), Quaternion.Euler(0f, 0f, 0f));
            gExit.SetPatrol(null);
            gExit.PlaceAt(new Vector3(12f, 0f, -6f), Quaternion.Euler(0f, 90f, 0f));
        }

        static bool Reachable(Vector3 from, Vector3 to) =>
            GuardPath.Find(from, to, (1 << 6) | (1 << 2), 1 << 6, 0.4f, 1.6f, 0.3f) != null;

        // The shelf under each cartridge (see BuildRoom04): 1.1 m high, 1 m deep; the cartridge hangs above
        // its back edge, 0.15 m out from the dividing wall.
        const float ShelfTop = 1.1f;

        /// <summary>Stand on the shelf under the cartridge, facing the wall, and swallow it.</summary>
        IEnumerator GrabCartridge(Cartridge c)
        {
            Vector3 p = c.transform.position;
            player.Teleport(new Vector3(p.x - 0.35f, ShelfTop + 0.85f, p.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(c.Swallowable, swallower.Target, $"standing on the shelf, the {c.ColorName} cartridge is in reach");
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(c.Swallowable, swallower.Held);
        }

        IEnumerator Insert()
        {
            player.Teleport(AtSlot, Quaternion.Euler(0f, 270f, 0f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(slot.Use(swallower), "the cartridge goes into the slot");
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator SwallowFromBehind(Guard g)
        {
            Vector3 back = -g.transform.forward;
            player.Teleport(g.transform.position + back * 1.1f + Vector3.up * 0.8f, Quaternion.LookRotation(-back));
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(swallower.TrySwallowTarget(), $"could not swallow {g.name}: {swallower.TargetBlockedReason ?? "no target"}");
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Stand 1.9 m in front of a door (aisle 2 side), facing it, and spit: the body lies across the doorway.</summary>
        IEnumerator SpitIntoDoorway(Door door)
        {
            float x = door.transform.position.x, z = door.transform.position.z; // the middle of the doorway
            player.Teleport(new Vector3(x, 0.8f, z - 1.9f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            swallower.Spit();
            yield return new WaitForSeconds(0.7f);
            player.Teleport(new Vector3(x, 0.8f, -3f), Quaternion.Euler(0f, 180f, 0f)); // out of the door's way
            yield return new WaitForSeconds(0.1f);
        }

        [UnityTest]
        public IEnumerator Layout_SpawnLowerLeft_EachDoorOpensTheWayToTheNextArea()
        {
            Assert.Less(player.transform.position.x, -10f, "spawns by the left wall");
            Assert.Less(player.transform.position.z, -3f, "in the lower-left corner");
            Assert.Less(Vector3.Distance(player.transform.position, AtSlot), 5f, "the slot is near the spawn");
            Assert.IsTrue(new[] { d1, d2, d3 }.All(d => !d.IsOpen && d.IsFullyClosed), "all doors start shut");
            Assert.IsNull(slot.Inserted, "the slot starts empty");
            Assert.AreEqual(3, Object.FindObjectsByType<Guard>(FindObjectsSortMode.None).Length, "a guard in aisle 2, one in aisle 3, one at the exit");
            Assert.Greater(g2.transform.position.x, -4.75f, "the aisle 2 guard is past divider 1 (not in the spawn area)");
            Assert.Less(g2.transform.position.z, 0.5f, "in front of the doors");
            Assert.Greater(g3.transform.position.z, 0.5f, "the aisle 3 guard is behind the doors");

            Assert.IsFalse(Reachable(SpawnArea, Aisle2), "door 1 shut: aisle 2 is closed off");
            d1.Open();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(Reachable(SpawnArea, Aisle2), "door 1 open: on to aisle 2");
            Assert.IsFalse(Reachable(SpawnArea, Aisle3));
            d2.Open();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(Reachable(SpawnArea, Aisle3), "door 2 open: on to aisle 3");
            Assert.IsFalse(Reachable(SpawnArea, ExitArea));
            d3.Open();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(Reachable(SpawnArea, ExitArea), "door 3 open: on to the exit");
            d1.Close();
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(Reachable(SpawnArea, Aisle2), "door 1 shut again: closed off again");
        }

        [UnityTest]
        public IEnumerator Cartridge_OutOfReachFromTheFloor_JumpOntoTheShelfToTakeIt()
        {
            ParkGuards();
            Vector3 p = c1.transform.position;
            // On the floor in front of the shelf (its front edge is 1 m out from the wall), facing it.
            player.Teleport(new Vector3(p.x + 0.15f - 1.0f - 0.6f, 0.8f, p.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreNotEqual(c1.Swallowable, swallower.Target, "high above the shelf: out of reach from the floor");
            Assert.IsFalse(swallower.TrySwallowTarget());

            // Jump onto the shelf.
            player.RequestJump();
            for (float t = 0f; t < 1.2f; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.right * 2.5f);
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(player.transform.position.y, ShelfTop + 0.6f, "the alien jumps up onto the shelf");
            Assert.AreEqual(c1.Swallowable, swallower.Target, "from the shelf the cartridge is in reach");
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual("Red cartridge", swallower.Held.DisplayName);
        }

        [UnityTest]
        public IEnumerator DividersAndDoors_CantBeJumpedOver_AtAnyHeight()
        {
            // Something solid (a wall, a door, or the invisible wall above them) at every height up to the
            // top of the room bounds, across each divider and each door.
            int mask = (1 << 6) | (1 << 2);
            var crossings = new[]
            {
                (new Vector3(-6f, 0f, -3f), Vector3.right, "divider 1"),
                (new Vector3(-3f, 0f, 3f), Vector3.right, "divider 2"),
                (new Vector3(1.5f, 0f, -3f), Vector3.right, "divider 3"),
                (new Vector3(5f, 0f, 3f), Vector3.right, "divider 4"),
                (new Vector3(-3f, 0f, -1f), Vector3.forward, "door 1"),
                (new Vector3(1f, 0f, -1f), Vector3.forward, "door 2"),
                (new Vector3(5f, 0f, -1f), Vector3.forward, "door 3"),
            };
            foreach (var (from, dir, what) in crossings)
                for (float y = 0.5f; y < 14.5f; y += 0.5f)
                    Assert.IsTrue(Physics.Raycast(from + Vector3.up * y, dir, 3f, mask, QueryTriggerInteraction.Ignore),
                        $"nothing stops a jump over {what} at {y} m");

            // With door 1 open, the doorway itself is clear.
            d1.Open();
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(Physics.Raycast(new Vector3(-3f, 1f, -1f), Vector3.forward, 3f, mask, QueryTriggerInteraction.Ignore),
                "the open doorway lets the alien through");
        }

        [UnityTest]
        public IEnumerator Slot_TheCartridgeOpensItsDoor_PressingFAwayFromTheSlotShowsAReminder()
        {
            ParkGuards();
            yield return GrabCartridge(c1);
            player.Teleport(new Vector3(-9f, 0.8f, -4.6f), Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(slot.InRange(player.transform.position));
            Assert.IsFalse(slot.Use(swallower));
            Assert.AreEqual("Please insert the cartridge into the slot", SwallowHUD.Instance.CurrentToast);
            Assert.AreEqual(c1.Swallowable, swallower.Held, "still in the belly");

            player.Teleport(AtSlot, Quaternion.Euler(0f, 270f, 0f));
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains("F  Insert the red cartridge", SwallowHUD.Instance.CurrentPrompt);
            Assert.IsTrue(slot.Use(swallower));
            Assert.IsNull(swallower.Held, "out of the belly");
            Assert.AreEqual(c1, slot.Inserted);
            Assert.IsTrue(c1.gameObject.activeInHierarchy, "it sits in the slot");
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(d1.IsOpen, "the red door opens");
            Assert.IsFalse(d2.IsOpen);
            Assert.IsFalse(d3.IsOpen);
            Assert.IsTrue(Reachable(SpawnArea, Aisle2));
        }

        [UnityTest]
        public IEnumerator NewCartridge_PopsTheOldOneOut_AndItsDoorCloses()
        {
            ParkGuards();
            yield return GrabCartridge(c1);
            yield return Insert();
            yield return GrabCartridge(c2);
            yield return Insert();
            Assert.AreEqual(c2, slot.Inserted);
            Assert.IsTrue(d2.IsOpen, "the green door opens");
            Assert.IsFalse(d1.IsOpen, "the red door closes");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(d1.IsFullyClosed, "nothing in its way: all the way shut");

            Vector3 popped = c1.transform.position;
            Assert.Less(popped.x, -10f, "the red cartridge popped out in front of the slot");
            Assert.Less(Mathf.Abs(popped.z), 1.5f);
            Assert.Less(popped.y, 0.6f, "onto the floor");
            Assert.IsTrue(c1.GetComponent<Collider>().enabled, "it can be swallowed again");
            player.Teleport(new Vector3(popped.x + 0.9f, 0.8f, popped.z), Quaternion.Euler(0f, 270f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(c1.Swallowable, swallower.Target);
        }

        [UnityTest]
        public IEnumerator Door_DoesNotCloseOnThePlayer_TriesAgainUntilTheWayIsClear()
        {
            ParkGuards();
            d1.Open();
            yield return new WaitForSeconds(1f);
            player.Teleport(new Vector3(-2.9f, 0.8f, 0.5f), Quaternion.identity); // right in the doorway
            yield return new WaitForSeconds(0.2f);
            d1.Close();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(d1.IsBlocked, "it bumps into the player");
            Assert.IsFalse(d1.IsFullyClosed);
            Assert.AreEqual(0.5f, player.transform.position.z, 0.3f, "and doesn't shove the player out");
            player.Teleport(new Vector3(-2.9f, 0.8f, -3f), Quaternion.identity);
            yield return new WaitForSeconds(4f);
            Assert.IsTrue(d1.IsFullyClosed, "once the way is clear it shuts");
            Assert.IsFalse(d1.IsBlocked);
        }

        [UnityTest]
        public IEnumerator BodyInTheDoorway_KeepsTheDoorOpen_AndStaysKnockedOut()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            ParkGuards();
            d1.Open();
            yield return SwallowFromBehind(g2);
            yield return SpitIntoDoorway(d1);
            var body = g2.GetComponent<UnconsciousBody>();
            Assert.IsNotNull(body);
            Assert.AreEqual(15f, body.WakeSeconds, 0.01f, "Room 4 guards stay knocked out for 15 s");
            d1.Close();
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(d1.IsBlocked, "the body is in the way");
            Assert.IsTrue(body.IsPinned, "the door keeps hitting it");
            // Every hit fills its wake-up circle up again.
            float before = -1f;
            bool refilled = false;
            for (float t = 0f; t < 4f && !refilled; t += Time.deltaTime)
            {
                float f = body.WakeFraction;
                if (before >= 0f && f > before + 0.05f) { refilled = f > 0.99f; }
                before = f;
                yield return null;
            }
            Assert.IsTrue(refilled, "a door hit fills the circle up");

            yield return new WaitForSeconds(18f); // well past the 15 s it would normally be out for
            Assert.IsFalse(g2.enabled, "still knocked out");
            Assert.IsNotNull(g2.GetComponent<UnconsciousBody>());
            Assert.IsFalse(d1.IsFullyClosed, "the door still can't shut");

            // Take the body away: the door shuts.
            player.Teleport(new Vector3(-2.9f, 0.8f, -1.3f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(swallower.TrySwallowTarget(), swallower.TargetBlockedReason ?? "no target");
            yield return new WaitForSeconds(0.6f);
            player.Teleport(new Vector3(-2.9f, 0.8f, -3f), Quaternion.identity);
            yield return new WaitForSeconds(5f);
            Assert.IsTrue(d1.IsFullyClosed, "nothing in the way any more");
        }

        /// <summary>Stand next to a crate and swallow it.</summary>
        IEnumerator SwallowCrate(Swallowable crate)
        {
            player.Teleport(new Vector3(crate.transform.position.x - 1.1f, 0.8f, crate.transform.position.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(crate, swallower.Target, $"{crate.name} is in reach");
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(crate, swallower.Held);
        }

        [UnityTest]
        public IEnumerator Crates_TwoSwallowableCrates_JamTheFirstTwoDoorsInsteadOfGuards()
        {
            RoomTestUtil.FastForward();
            ParkGuards();
            var crates = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None)
                .Where(s => s.Kind == SwallowKind.Object && s.GetComponent<Cartridge>() == null).ToArray();
            Assert.AreEqual(2, crates.Length, "two crates in the room");
            var crateSpawn = crates.First(c => c.name == "Crate_Spawn");
            var crateAisle2 = crates.First(c => c.name == "Crate_Aisle2");
            Assert.Greater(crateSpawn.transform.position.z, 0.5f, "one crate in the spawn area");
            Assert.Less(crateSpawn.transform.position.x, -1.3f);
            Assert.Less(crateAisle2.transform.position.z, 0.5f, "one in aisle 2");
            Assert.Greater(crateAisle2.transform.position.x, -4.75f);
            Assert.AreEqual(1f, crateSpawn.transform.lossyScale.x, 0.01f, "a big crate, 1 m");

            // It can't be pushed: walking into it leaves it where it is.
            Vector3 start = crateSpawn.transform.position;
            player.Teleport(new Vector3(start.x - 1.2f, 0.8f, start.z), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);
            for (float t = 0f; t < 1f; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.right * 4f);
                yield return new WaitForFixedUpdate();
            }
            Assert.Less(Vector3.Distance(start, crateSpawn.transform.position), 0.01f, "the crate doesn't budge");
            Assert.Less(player.transform.position.x, start.x - 0.5f, "the alien stops at the crate");

            yield return GrabCartridge(c1);
            yield return Insert();
            Assert.IsTrue(d1.IsOpen);
            yield return SwallowCrate(crateSpawn);
            yield return SpitIntoDoorway(d1);
            Assert.IsTrue(crateSpawn.GetComponent<Rigidbody>().isKinematic, "spat out, it still can't be pushed");
            Assert.AreEqual(0.5f, crateSpawn.transform.position.y, 0.05f, "it stands on the floor");
            yield return GrabCartridge(c2);
            yield return Insert();
            Assert.IsTrue(d2.IsOpen, "door 2 opens");
            Assert.IsFalse(d1.IsOpen, "door 1 wants to close...");
            Assert.IsTrue(d1.IsBlocked, $"...but the crate is in its way (crate at {crateSpawn.transform.position})");

            yield return SwallowCrate(crateAisle2);
            yield return SpitIntoDoorway(d2);
            yield return GrabCartridge(c3);
            yield return Insert();
            Assert.IsTrue(d3.IsOpen, "door 3 opens");
            Assert.IsTrue(d2.IsBlocked, $"door 2 is held by the second crate (crate at {crateAisle2.transform.position})");
            Assert.IsTrue(d1.IsBlocked, "door 1 is still held by the first");
            Assert.IsTrue(Reachable(SpawnArea, ExitArea), "the way to the exit is open");

            yield return new WaitForSeconds(10f);
            Assert.IsTrue(d1.IsBlocked && d2.IsBlocked && !d1.IsFullyClosed && !d2.IsFullyClosed, "crates don't wake up: the doors stay open");
        }

        // Behind the pillar (front of the exit area), as seen from the exit guard's walk.
        static readonly Vector3 BehindPillar = new Vector3(10.4f, 0.8f, -4.6f);

        [UnityTest]
        public IEnumerator ExitGuard_ASlowGuard_WalksFromTheExitDownTowardThePillar()
        {
            Assert.AreEqual("Guard_Slow", gExit.Type.name, "a slow guard: it sees far");
            g2.SetPatrol(null);
            g3.SetPatrol(null);
            player.Teleport(new Vector3(-11f, 0.8f, -4.6f), Quaternion.identity);
            float minZ = float.MaxValue, nearestToExit = float.MaxValue;
            bool lookedAtPillar = false;
            var pillar = GameObject.Find("Pillar_Hide").transform.position;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                Vector3 p = gExit.transform.position;
                minZ = Mathf.Min(minZ, p.z);
                nearestToExit = Mathf.Min(nearestToExit, Vector3.Distance(p, new Vector3(12.6f, 0f, 5f)));
                Vector3 toPillar = pillar - p;
                toPillar.y = 0f;
                lookedAtPillar |= toPillar.magnitude < gExit.ViewRange && Vector3.Angle(gExit.transform.forward, toPillar) < gExit.HalfAngle;
                yield return null;
            }
            Assert.Less(nearestToExit, 1.6f, "walks right past the exit doorway");
            Assert.Less(minZ, 0.3f, "and down toward the pillar");
            Assert.IsTrue(lookedAtPillar, "the pillar is in its view on the way down");
        }

        [UnityTest]
        public IEnumerator ExitGuard_ThePillarHidesYou()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            g2.SetPatrol(null);
            g3.SetPatrol(null);
            player.Teleport(BehindPillar, Quaternion.identity);
            for (float t = 0f; t < 15f; t += Time.deltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "caught behind the pillar");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ExitGuard_WithoutThePillar_SeesYouThere()
        {
            RoomTestUtil.FastForward();
            g2.SetPatrol(null);
            g3.SetPatrol(null);
            GameObject.Find("Pillar_Hide").SetActive(false);
            player.Teleport(BehindPillar, Quaternion.identity);
            bool caught = false;
            for (float t = 0f; t < 15f && !caught; t += Time.deltaTime)
            {
                caught = LossHandler.Instance.IsRunning;
                yield return null;
            }
            Assert.IsTrue(caught, "the pillar is what hides you: without it, the guard sees you on its way down");
        }

        [UnityTest]
        public IEnumerator ExitGuard_GoAroundBehindIt_WhileItLooksAtThePillar()
        {
            g2.SetPatrol(null);
            g3.SetPatrol(null);
            player.Teleport(BehindPillar, Quaternion.identity);
            // Wait until it is at the bottom of its walk, looking down at the pillar.
            for (float t = 0f; t < 15f && !(gExit.transform.position.z < 0.3f); t += Time.deltaTime) yield return null;
            Assert.Less(gExit.transform.position.z, 0.3f);
            var end = Object.FindAnyObjectByType<GameEnd>();
            // Around the left of the pillar, up behind the guard, and out of the door.
            foreach (var target in new[] { new Vector3(8.4f, 0.8f, -4.6f), new Vector3(8.4f, 0.8f, 2.5f), new Vector3(12.4f, 0.8f, 5f) })
            {
                for (float t = 0f; t < 4f && !end.Reached; t += Time.fixedDeltaTime)
                {
                    Vector3 to = target - player.transform.position;
                    to.y = 0f;
                    if (to.magnitude < 0.3f) break;
                    player.AddPush(to.normalized * 5f);
                    yield return new WaitForFixedUpdate();
                    Assert.IsFalse(LossHandler.Instance.IsRunning, $"seen on the way out at {player.transform.position}");
                }
            }
            for (float t = 0f; t < 1f && !end.Reached; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.right * 4f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(end.Reached, "out of the door without being seen");
        }

        [UnityTest]
        public IEnumerator GuardWakingOnAShelf_GetsDownFirst_ThenPatrolsFromWhereItLanded()
        {
            // Spit the aisle 2 guard onto the shelf under the green cartridge and wake it there.
            var shelf = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => c.name.EndsWith("_Shelf"))
                .OrderBy(c => Vector2.Distance(new Vector2(c.bounds.center.x, c.bounds.center.z), new Vector2(c2.transform.position.x, c2.transform.position.z)))
                .First().bounds;
            Vector3 top = new Vector3(shelf.center.x, shelf.max.y, shelf.center.z);
            Vector3 before = g2.transform.position, firstPoint = g2.PatrolPoint(0);
            var body = g2.GetComponent<Swallowable>();
            body.OnSwallowed();
            body.OnSpat(top, Vector3.forward);
            player.Teleport(AtSlot, Quaternion.Euler(0f, 270f, 0f));
            g2.GetComponent<UnconsciousBody>().WakeUp();
            Assert.AreEqual(shelf.max.y, g2.transform.position.y, 0.05f, "stands up on the shelf");
            Assert.IsTrue(g2.IsGettingDown, "gets down before patrolling");
            Vector3 woke = g2.transform.position;

            Vector3 landed = Vector3.zero;
            for (float t = 0f; t < 6f && g2.IsGettingDown; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                Vector3 p = g2.transform.position;
                landed = p;
                if (g2.IsFalling) continue;
                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, 0.4f, 1 << 6, QueryTriggerInteraction.Ignore),
                    $"walking in the air at {p}");
                if (g2.IsGettingDown)
                    Assert.Less(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(woke.x, woke.z)), 1.6f,
                        "goes straight off the nearest edge, not along its patrol on the shelf");
            }
            Assert.IsFalse(g2.IsGettingDown, "got down");
            Assert.Less(g2.transform.position.y, 0.1f, "on the floor");
            Assert.Less(Vector2.Distance(new Vector2(landed.x, landed.z), new Vector2(woke.x, woke.z)), 1.6f, "landed next to the shelf");
            Vector3 onShelf = shelf.ClosestPoint(new Vector3(landed.x, shelf.center.y, landed.z));
            Assert.Greater(Vector2.Distance(new Vector2(onShelf.x, onShelf.z), new Vector2(landed.x, landed.z)), 0.3f,
                "stepped clear of the shelf, not standing half inside it");

            // Its patrol now starts from where it landed: the same walk, shifted there.
            Vector3 shift = g2.PatrolPoint(0) - firstPoint, expected = landed - before;
            Assert.AreEqual(expected.x, shift.x, 0.15f, "patrol shifted to the landing spot (x)");
            Assert.AreEqual(expected.z, shift.z, 0.15f, "patrol shifted to the landing spot (z)");
            // Then walks that shifted patrol (to one of its points).
            bool reached = false;
            for (float t = 0f; t < 8f && !reached; t += Time.deltaTime)
            {
                yield return null;
                Assert.Less(g2.transform.position.y, 0.1f, "stays on the floor");
                for (int i = 0; i < 2; i++)
                {
                    Vector3 d = g2.PatrolPoint(i) - g2.transform.position;
                    reached |= new Vector2(d.x, d.z).magnitude < 0.1f;
                }
            }
            Assert.IsTrue(reached, "walks its patrol");
        }

        [UnityTest]
        public IEnumerator Walkthrough_JamTheFirstTwoDoorsWithGuards_ThenTheEndScreen()
        {
            RoomTestUtil.FastForward(); // long real-time waits: run the game at 3x
            ParkGuards();
            // 1. Cartridge 1 from the shelf by the spawn into the slot: door 1 opens.
            yield return GrabCartridge(c1);
            yield return Insert();
            Assert.IsTrue(d1.IsOpen);

            // 2-3. Cartridge 2 from aisle 2; put it down, swallow the guard and jam door 1 with it.
            yield return GrabCartridge(c2);
            player.Teleport(new Vector3(-2.9f, 0.8f, -2.5f), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForSeconds(0.2f);
            swallower.Spit();
            yield return new WaitForSeconds(0.7f);
            yield return SwallowFromBehind(g2);
            yield return SpitIntoDoorway(d1);

            // 4. Cartridge 2 back up, into the slot: door 1 tries to shut but the body holds it; door 2 opens.
            player.Teleport(new Vector3(-2.9f, 0.8f, -3.2f), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(c2.Swallowable, swallower.Target, "cartridge 2 lies where it was spat");
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.6f);
            yield return Insert();
            Assert.AreEqual(c2, slot.Inserted);
            Assert.IsTrue(d2.IsOpen);
            Assert.IsFalse(d1.IsOpen, "door 1 wants to close...");
            Assert.IsTrue(d1.IsBlocked, "...but the guard lies in its way");

            // 5-7. Same in aisle 3 with cartridge 3 and the second guard: door 2 jammed, door 3 opens.
            yield return GrabCartridge(c3);
            player.Teleport(new Vector3(0.6f, 0.8f, -2.5f), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForSeconds(0.2f);
            swallower.Spit();
            yield return new WaitForSeconds(0.7f);
            yield return SwallowFromBehind(g3);
            yield return SpitIntoDoorway(d2);
            player.Teleport(new Vector3(0.6f, 0.8f, -3.2f), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(c3.Swallowable, swallower.Target);
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.6f);
            yield return Insert();
            Assert.AreEqual(c3, slot.Inserted);
            Assert.IsTrue(d3.IsOpen, "door 3 opens");
            Assert.IsTrue(d2.IsBlocked, "door 2 is held by the second guard");
            Assert.IsTrue(d1.IsBlocked, "door 1 is still held by the first");

            yield return new WaitForSeconds(12f);
            Assert.IsFalse(g2.enabled || g3.enabled, "both guards stay knocked out in the doorways");

            // 8. Out through the doorway in the right wall: the end screen.
            var end = Object.FindAnyObjectByType<GameEnd>();
            player.Teleport(new Vector3(11f, 0.8f, 5f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);
            for (float t = 0f; t < 1.5f && !end.Reached; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.right * 4f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(end.Reached, "through the exit: the end of the game");
            StringAssert.Contains("TO BE CONTINUED", end.ScreenText);
            Assert.IsTrue(GameplayLock.Locked, "controls and guards stop on the end screen");

            // Play again: back to Room_01 with an empty belly.
            Time.timeScale = 1f;
            IntroCutscene.Skip = true;
            end.PlayAgain();
            yield return RoomTestUtil.WaitForScene("Room_01");
            Assert.IsFalse(GameplayLock.Locked);
            Assert.IsNull(swallower.Held, "a new game starts with an empty belly");
            Assert.AreEqual(50f, player.Meter.Value);
        }
    }
}

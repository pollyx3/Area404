using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>
    /// Room_06 "Cafeteria" (room6.md): the guards eat lunch (seated, now and then one gets up for a moment) until
    /// the cat makes a mess, then patrol. The cat leaps onto the rail at the start, then wanders and bolts from the
    /// alien. Catch it and swallow it (the alien turns into an alien cat), pounce up onto the ceiling rail
    /// (only the cat gets up there), honk the lunch horn on the rail (every guard lines up under the hanging
    /// tray rack), grow heavy on the rack's hook (the rack drops on the whole line), walk out.
    /// </summary>
    public class Room06PlayTests
    {
        PlayerController player;
        Swallower swallower;
        PowerUser powers;
        CatPower cat;
        Swallowable catItem;
        KitchenCat kitty;
        LunchBreak lunch;
        LunchHorn horn;
        TrayRack rack;
        Guard gLine, gHall, gExit;
        Guard[] guards;

        // From BuildRoom06.
        const float RailTop = 4.4f, RailZ = -0.4f, RailX0 = -8.8f, RailX1 = -2.2f, RackX = -7f, HornX = -3.4f;
        const float CounterTop = 1.05f;

        [UnitySetUp]
        public IEnumerator LoadRoom06()
        {
            yield return RoomTestUtil.LoadRoom("Room_06");
            player = RoomTestUtil.Player;
            swallower = player.GetComponent<Swallower>();
            swallower.ClearBelly();
            powers = player.GetComponent<PowerUser>();
            cat = player.GetComponent<CatPower>();
            catItem = Object.FindObjectsByType<Swallowable>(FindObjectsSortMode.None).First(s => s.Power == PowerType.Cat);
            kitty = catItem.GetComponent<KitchenCat>();
            lunch = Object.FindAnyObjectByType<LunchBreak>();
            lunch.BreaksPaused = true; // the guards stay seated (tests of the breaks turn them back on)
            horn = Object.FindAnyObjectByType<LunchHorn>();
            rack = Object.FindAnyObjectByType<TrayRack>();
            guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            gLine = guards.First(g => g.name == "Guard_Line");
            gHall = guards.First(g => g.name == "Guard_Hall");
            gExit = guards.First(g => g.name == "Guard_Exit");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            Time.timeScale = 1f;
            GameplayLock.Locked = false;
            if (swallower != null) swallower.ClearBelly();
            if (player != null) { player.Meter.ResetToNormal(); player.GetComponent<BalloonSize>()?.SnapToTarget(); }
        }

        float Feet => player.Collider.bounds.min.y;

        void SetSize(float value)
        {
            player.Meter.SetValue(value);
            player.GetComponent<BalloonSize>()?.SnapToTarget();
        }

        /// <summary>Stop the two hall guards where they can't see the test (the exit guard keeps its post).</summary>
        void ParkGuards()
        {
            gLine.StandUpNow();
            gLine.SetPatrol(null);
            gLine.PlaceAt(new Vector3(-11.6f, 0f, 6.4f), Quaternion.identity);
            gHall.StandUpNow();
            gHall.SetPatrol(null);
            gHall.PlaceAt(new Vector3(9.5f, 0f, -6.2f), Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>The cat sits still in the kitchen (as if cornered); step up next to it and swallow it.</summary>
        IEnumerator GrabCat()
        {
            Vector3 c = new Vector3(-8.2f, 0f, -5.6f);
            kitty.SkipIntro(c);
            kitty.Freeze();
            player.Teleport(c + new Vector3(0.9f, 0.8f, 0f), Quaternion.Euler(0f, -90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(catItem, swallower.Target, "next to the cat, it is in reach");
            Assert.IsTrue(swallower.TrySwallowTarget());
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(catItem, swallower.Held);
            Assert.AreEqual(cat, powers.Current, "the cat gives the cat power");
        }

        IEnumerator WalkTo(Vector3 target, float maxSeconds = 6f, float speed = 5f)
        {
            for (float t = 0f; t < maxSeconds; t += Time.fixedDeltaTime)
            {
                Vector3 to = target - player.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.25f) yield break;
                player.AddPush(to.normalized * speed);
                yield return new WaitForFixedUpdate();
            }
        }

        bool OnRail => player.IsGrounded && Feet > RailTop - 0.2f && player.transform.position.x > RailX0 - 0.3f && player.transform.position.x < RailX1 + 0.3f;

        // ---------- Lunch break: seated until the cat makes a mess ----------

        [UnityTest]
        public IEnumerator Guards_EatLunch_UntilTheFirstCatTrick_ThenPatrol()
        {
            Assert.IsTrue(guards.All(g => g.IsSeated), "everybody starts at lunch");
            var seats = guards.ToDictionary(g => g, g => g.transform.position);
            yield return new WaitForSeconds(3f);
            foreach (var g in guards)
                Assert.Less(Vector3.Distance(seats[g], g.transform.position), 0.05f, $"{g.name} keeps eating (no patrol)");
            yield return GrabCat();
            Assert.IsTrue(guards.All(g => g.IsSeated), "swallowing the cat is quiet");
            player.Teleport(new Vector3(-9.0f, 0.8f, -6.0f), Quaternion.Euler(0f, 90f, 0f)); // in the kitchen
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Hop", cat.PromptLabel);
            powers.Toggle(); // a hop: the first cat trick
            Assert.IsTrue(Object.FindAnyObjectByType<LunchBreak>().IsOver, "the mess ends the lunch break");
            yield return new WaitForSeconds(5f); // a startled look, up, turn around, walk
            Assert.IsTrue(guards.All(g => !g.IsSeated), "they jumped up");
            foreach (var g in new[] { gLine, gHall })
                Assert.Greater(Vector3.Distance(seats[g], g.transform.position), 1f, $"{g.name} walks off to its patrol");
            Assert.Less(Vector3.Distance(gExit.transform.position, gExit.StandSpot), 0.1f, "the exit guard stands up by its stool and stays");
            Assert.IsFalse(LossHandler.Instance.IsRunning);
        }

        [UnityTest]
        public IEnumerator FromTheDoor_IntoTheKitchen_PastTheEatingGuards()
        {
            // (The room starts by the checkpoint, so "caught" here is the loss screen itself.)
            bool Lost() => LossHandler.Instance.IsRunning || Time.timeScale == 0f;
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Lost(), "the start is safe");
            bool caught = false;
            foreach (var p in new[] { new Vector3(-11.6f, 0f, 2.4f), new Vector3(-11.6f, 0f, -1.8f), new Vector3(-2.1f, 0f, -1.8f), new Vector3(-2.1f, 0f, -5.2f), new Vector3(-5.0f, 0f, -5.6f) })
            {
                for (float t = 0f; t < 5f && !caught; t += Time.fixedDeltaTime)
                {
                    caught = Lost();
                    Vector3 to = p - player.transform.position;
                    to.y = 0f;
                    if (to.magnitude < 0.25f) break;
                    player.AddPush(to.normalized * 5f);
                    yield return new WaitForFixedUpdate();
                }
                Assert.IsFalse(caught, $"walking to {p}, the eating guards don't see the alien");
            }
            Assert.Less(player.transform.position.z, -3.6f, "in the kitchen");
        }

        // ---------- The alien cat ----------

        [UnityTest]
        public IEnumerator SwallowedCat_TurnsTheAlienIntoAnAlienCat()
        {
            ParkGuards();
            var look = player.GetComponent<CatLook>();
            Assert.IsNotNull(look, "the player has the cat look");
            var parts = player.GetComponentsInChildren<Transform>(true).First(t => t.name == "CatLook").gameObject;
            Assert.IsFalse(look.IsCat);
            Assert.IsFalse(parts.activeInHierarchy, "no cat ears without the cat");
            yield return GrabCat();
            yield return null;
            Assert.IsTrue(look.IsCat);
            Assert.IsTrue(parts.activeInHierarchy, "ears, whiskers and a tail");
            var tail = parts.GetComponentsInChildren<Transform>(true).First(t => t.name == "CatTail");
            Quaternion a = tail.localRotation;
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(Quaternion.Angle(a, tail.localRotation), 0.5f, "the tail wags");
            swallower.ClearBelly();
            yield return null;
            Assert.IsFalse(look.IsCat);
            Assert.IsFalse(parts.activeInHierarchy, "back to the plain alien");
        }

        // ---------- Step 1: the cat (it leaps onto the rail, then wanders and bolts) ----------

        [UnityTest]
        public IEnumerator Cat_LeapsUpOntoTheRail_ThenJumpsDown_AndWanders()
        {
            Assert.IsFalse(kitty.OnTheRail, "it starts on the floor");
            Assert.Less(catItem.transform.position.y, 0.1f);
            for (float t = 0f; t < 4f && !kitty.OnTheRail; t += Time.deltaTime) yield return null;
            Assert.IsTrue(kitty.OnTheRail, "soon after the alien comes in, the cat leaps up onto the ceiling rail");
            Vector3 up = catItem.transform.position;
            Assert.AreEqual(RailTop, up.y, 0.05f, "on top of the rail");
            Assert.Greater(up.x, RailX0); Assert.Less(up.x, RailX1);
            Assert.AreEqual(RailZ, up.z, 0.3f);
            for (float t = 0f; t < 8f && kitty.OnTheRail; t += Time.deltaTime) yield return null;
            for (float t = 0f; t < 2f && catItem.transform.position.y > 0.05f; t += Time.deltaTime) yield return null;
            Assert.Less(catItem.transform.position.y, 0.05f, "then it jumps back down to the floor");
            Vector3 down = catItem.transform.position;
            float farthest = 0f;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                farthest = Mathf.Max(farthest, Vector3.Distance(down, catItem.transform.position));
                yield return null;
            }
            Assert.Greater(farthest, 2f, "and wanders around the room");
            Assert.IsFalse(LossHandler.Instance.IsRunning);
        }

        [UnityTest]
        public IEnumerator Cat_BoltsWhenTheAlienComesClose_ButChasedItCanBeGrabbed()
        {
            ParkGuards();
            Vector3 c = new Vector3(-6.6f, 0f, -1.5f); // in front of the counter
            kitty.SkipIntro(c);
            player.Teleport(new Vector3(-10.6f, 0.8f, -1.2f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);
            bool inReachBeforeItRan = false, swallowed = false;
            for (float t = 0f; t < 20f && !swallowed; t += Time.fixedDeltaTime)
            {
                if (kitty.Dashes == 0 && swallower.Target == catItem) inReachBeforeItRan = true;
                if (kitty.Dashes > 0 && swallower.Target == catItem) { swallowed = swallower.TrySwallowTarget(); if (swallowed) break; }
                Vector3 to = catItem.transform.position - player.transform.position;
                to.y = 0f;
                if (to.magnitude > 0.6f) player.AddPush(to.normalized * 5f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsFalse(inReachBeforeItRan, "walking straight up to it, it runs off before the alien gets to it");
            Assert.Greater(kitty.Dashes, 0, "it bolted");
            Assert.IsTrue(swallowed, $"run after it: when it stops to catch its breath, grab it (dashes: {kitty.Dashes})");
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(cat, powers.Current, "the cat power");
        }

        [UnityTest]
        public IEnumerator Cat_NeverRunsOutOfTheRoomsLeftSide_OrIntoWalls()
        {
            ParkGuards();
            kitty.SkipIntro(new Vector3(-6.6f, 0f, -1.5f));
            player.Teleport(new Vector3(-9.0f, 0.8f, 2.4f), Quaternion.identity);
            // Chase it around for a while, never quite catching it.
            for (float t = 0f; t < 25f; t += Time.fixedDeltaTime)
            {
                Vector3 p = catItem.transform.position;
                Assert.Less(p.x, -1.0f, "it stays in the kitchen, the lunch line and the left of the hall");
                Assert.Less(p.y, 0.1f, "on the floor");
                foreach (var col in Physics.OverlapSphere(p + Vector3.up * 0.3f, 0.12f, 1 << 6, QueryTriggerInteraction.Ignore))
                    Assert.Fail($"the cat is inside {col.name} at {p}");
                Vector3 to = p - player.transform.position;
                to.y = 0f;
                if (to.magnitude > 2f) player.AddPush(to.normalized * 4f);
                yield return new WaitForFixedUpdate();
            }
            Assert.Greater(kitty.Dashes, 1, "it kept running off");
        }

        // ---------- Lunch: now and then a guard gets up for a moment ----------

        [UnityTest]
        public IEnumerator Lunch_NowAndThenAGuardGetsUp_ForSecondsAtTheCounter_AndSitsBackDown()
        {
            player.Teleport(new Vector3(-11.8f, 0.8f, 6.4f), Quaternion.identity); // in the corner by the door
            var seats = guards.ToDictionary(g => g, g => g.transform.position);
            lunch.BreaksPaused = false;
            RoomTestUtil.FastForward(3f);
            bool atTheCounter = false;
            for (float t = 0f; t < 60f && !gLine.IsOnBreak; t += Time.deltaTime) yield return null;
            Assert.IsTrue(gLine.IsOnBreak, "the line guard gets up first");
            for (float t = 0f; t < 60f && gLine.IsOnBreak; t += Time.deltaTime)
            {
                atTheCounter |= Vector3.Distance(gLine.transform.position, new Vector3(-5.4f, 0f, -1.6f)) < 0.3f;
                Assert.IsFalse(LossHandler.Instance.IsRunning, "nobody sees the alien in its corner");
                yield return null;
            }
            Assert.IsTrue(atTheCounter, "for seconds at the counter (right through the lunch line)");
            Assert.IsTrue(gLine.IsSeated, "then it sits back down");
            Assert.Less(Vector3.Distance(seats[gLine], gLine.transform.position), 0.05f, "on its seat");
            for (float t = 0f; t < 60f && lunch.Breaks < 2; t += Time.deltaTime) yield return null;
            Assert.GreaterOrEqual(lunch.Breaks, 2, "a little later, the next one");
            Assert.IsTrue(gHall.IsOnBreak, "the hall guard's turn");
            for (float t = 0f; t < 60f && gHall.IsOnBreak; t += Time.deltaTime) yield return null;
            Assert.IsTrue(gHall.IsSeated);
            Assert.Less(Vector3.Distance(seats[gHall], gHall.transform.position), 0.05f);
            Assert.IsFalse(LossHandler.Instance.IsRunning);
        }

        [UnityTest]
        public IEnumerator Lunch_ExitGuard_OnlyStretchesByItsStool()
        {
            player.Teleport(new Vector3(-11.8f, 0.8f, 6.4f), Quaternion.identity);
            Vector3 seat = gExit.transform.position;
            gExit.TakeABreak(gExit.StandSpot, -90f, 2f);
            float farthest = 0f;
            for (float t = 0f; t < 15f && gExit.IsOnBreak; t += Time.deltaTime)
            {
                farthest = Mathf.Max(farthest, Vector3.Distance(seat, gExit.transform.position));
                yield return null;
            }
            Assert.IsTrue(gExit.IsSeated, "back on its stool");
            Assert.Less(farthest, 0.6f, "it never leaves the exit");
        }

        [UnityTest]
        public IEnumerator Lunch_TheCatsMess_WhileAGuardIsUp_ItStaysUpAndPatrols()
        {
            Vector3 seat = gLine.transform.position;
            gLine.TakeABreak(new Vector3(-5.4f, 0f, -1.6f), 180f, 3f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(gLine.IsOnBreak);
            yield return GrabCat();
            player.Teleport(new Vector3(-9.0f, 0.8f, -6.0f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
            powers.Toggle(); // a hop: the lunch break is over
            yield return new WaitForSeconds(12f);
            Assert.IsFalse(gLine.IsOnBreak, "no more break");
            Assert.IsFalse(gLine.IsSeated, "it doesn't sit back down");
            Assert.Greater(Vector3.Distance(seat, gLine.transform.position), 1f, "it patrols");
        }

        // ---------- Step 2: the rail (only the cat's pounce) ----------

        [UnityTest]
        public IEnumerator Rail_NoJumpReachesIt([Values(5f, 50f)] float size, [Values(0f, CounterTop)] float from)
        {
            ParkGuards();
            SetSize(size);
            // Under the rail's edge: on the floor in front of it, or up on the serving counter behind it.
            float z = from > 0f ? -2.75f : 1.2f;
            player.Teleport(new Vector3(RackX + 1.8f, from + 0.85f, z), Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            float best = 0f;
            for (int jump = 0; jump < 2; jump++)
            {
                player.RequestJump();
                for (float t = 0f; t < 2.5f; t += Time.fixedDeltaTime)
                {
                    Vector3 to = new Vector3(player.transform.position.x, 0f, RailZ) - new Vector3(player.transform.position.x, 0f, player.transform.position.z);
                    if (to.magnitude > 0.1f) player.AddPush(to.normalized * 5f);
                    yield return new WaitForFixedUpdate();
                    if (player.IsGrounded) best = Mathf.Max(best, Feet);
                }
            }
            Assert.Less(best, RailTop - 0.5f, "a jump never ends up on the rail");
        }

        [UnityTest]
        public IEnumerator Pounce_LandsOnTheRail_AtAnySize([Values(5f, 50f, 100f)] float size, [Values(0, 1)] int start)
        {
            ParkGuards();
            yield return GrabCat();
            SetSize(size);
            // From the kitchen doorway, or from the floor in front of the lunch line.
            Vector3 from = start == 0 ? new Vector3(-2.1f, 0.8f, -4.3f) : new Vector3(-6.0f, 0.8f, 2.6f);
            player.Teleport(from, Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("Pounce", cat.PromptLabel, "the rail is in range: F pounces");
            Assert.IsTrue(powers.Toggle(), "F");
            Assert.AreEqual("pounce", cat.LastAction);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(OnRail, $"landed on the rail (feet {Feet:0.00}, at {player.transform.position})");
        }

        [UnityTest]
        public IEnumerator Pounce_WithoutAPerchInRange_IsJustAHop()
        {
            ParkGuards();
            yield return GrabCat();
            player.Teleport(new Vector3(6f, 0.8f, -1.2f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Hop", cat.PromptLabel);
            Vector3 start = player.transform.position;
            powers.Toggle();
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual("hop", cat.LastAction);
            Assert.Greater(player.transform.position.x - start.x, 2f, "a hop forward");
            Assert.Less(Feet, 0.3f, "back on the floor");
        }

        // ---------- Steps 3-4: the horn (the line) and the hook (the rack) ----------

        IEnumerator OnTheRailAt(float x)
        {
            player.Teleport(new Vector3(x, RailTop + 0.85f, RailZ), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(OnRail);
        }

        IEnumerator HonkTheHorn()
        {
            yield return OnTheRailAt(HornX - 0.6f);
            Assert.AreEqual(horn, cat.HornTarget(), "the horn is within a paw's reach");
            Assert.AreEqual("Honk", cat.PromptLabel);
            yield return null;
            Assert.IsTrue(SwallowHUD.Instance.Keys.Visible.Any(e => e.key == "F"), "an F badge at the horn");
            powers.Toggle();
            Assert.AreEqual("honk", cat.LastAction);
            Assert.AreEqual(1, horn.TimesHonked, "HONK HONK");
            Assert.IsFalse(horn.CanHonk, "one honk at a time");
        }

        [UnityTest]
        public IEnumerator Horn_IsUpOnTheRail_OutOfReachFromTheFloor()
        {
            ParkGuards();
            yield return GrabCat();
            player.Teleport(new Vector3(HornX, 0.8f, RailZ), Quaternion.identity);
            yield return new WaitForSeconds(0.4f);
            Assert.IsNull(cat.HornTarget(), "from the floor the horn is far overhead");
            Assert.AreEqual("Pounce", cat.PromptLabel, "F from here: up onto the rail");
            Assert.AreEqual(0, horn.TimesHonked);
        }

        IEnumerator WaitForTheWholeLine(float timeout = 40f)
        {
            for (float t = 0f; t < timeout && !guards.All(g => g.IsWaitingAtSpot); t += Time.deltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "nobody sees the alien up on the rail");
                yield return null;
            }
            Assert.IsTrue(guards.All(g => g.IsWaitingAtSpot), "all three guards stand in the lunch line: " +
                string.Join(", ", guards.Select(g => $"{g.name} at {g.transform.position}")));
        }

        [UnityTest]
        public IEnumerator HonkTheHorn_EveryGuardMillsAroundUnderTheRack()
        {
            yield return GrabCat();
            RoomTestUtil.FastForward();
            yield return HonkTheHorn();
            yield return WaitForTheWholeLine();
            Time.timeScale = 1f;
            var start = guards.ToDictionary(g => g, g => g.transform.position);
            var moved = guards.ToDictionary(g => g, g => 0f);
            var turned = guards.ToDictionary(g => g, g => 0f);
            Vector3 rackMid = new Vector3(RackX, 0f, RailZ);
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                foreach (var g in guards)
                {
                    Assert.IsTrue(g.IsWaitingAtSpot, $"{g.name} stays for lunch");
                    Vector3 d = g.transform.position - rackMid;
                    Assert.Less(Mathf.Abs(d.x), 2.2f, $"{g.name} stays under the rack");
                    Assert.Less(Mathf.Abs(d.z), 1f, $"{g.name} stays under the rack");
                    moved[g] = Mathf.Max(moved[g], Vector3.Distance(start[g], g.transform.position));
                    turned[g] = Mathf.Max(turned[g], Mathf.Abs(Mathf.DeltaAngle(g.transform.eulerAngles.y, 180f)));
                }
                for (int i = 0; i < guards.Length; i++)
                    for (int j = i + 1; j < guards.Length; j++)
                        Assert.Greater(Vector3.Distance(guards[i].transform.position, guards[j].transform.position), 0.5f, "they don't walk into each other");
                yield return null;
            }
            foreach (var g in guards)
            {
                Assert.Greater(moved[g], 0.2f, $"{g.name} walks around a little, not standing like a soldier");
                Assert.Greater(turned[g], 10f, $"{g.name} looks around");
            }
        }

        [UnityTest]
        public IEnumerator TheLine_BreaksUp_GuardsGoBackToTheirPosts_TheHornCanHonkAgain()
        {
            yield return GrabCat();
            RoomTestUtil.FastForward(4f);
            yield return HonkTheHorn();
            yield return WaitForTheWholeLine();
            // Up from lunch: each one's post is now the end of its patrol (the exit guard: by its stool).
            var homes = guards.ToDictionary(g => g, g => g.HomePosition);
            Assert.IsTrue(guards.All(g => !g.IsSeated), "the horn got everybody up from lunch");
            player.Teleport(new Vector3(-9.0f, 0.8f, -6.2f), Quaternion.identity); // out of the way, in the kitchen
            // Each guard, the moment it is done walking back, stands at its post (then it patrols on).
            var back = new System.Collections.Generic.Dictionary<Guard, float>();
            for (float t = 0f; t < 60f && back.Count < guards.Length; t += Time.deltaTime)
            {
                foreach (var g in guards)
                    if (!back.ContainsKey(g) && !g.IsSummoned && !g.IsReturning) back[g] = Vector3.Distance(g.transform.position, homes[g]);
                yield return null;
            }
            foreach (var g in guards)
            {
                Assert.IsTrue(back.ContainsKey(g), $"{g.name} went back");
                Assert.Less(back[g], 0.5f, $"{g.name} is back at its post");
            }
            for (float t = 0f; t < 3f && !horn.CanHonk; t += Time.deltaTime) yield return null;
            Assert.IsTrue(horn.CanHonk, "the horn can honk again");
        }

        [UnityTest]
        public IEnumerator HookAtNormalSize_HoldsTheRack()
        {
            ParkGuards();
            yield return GrabCat();
            yield return OnTheRailAt(RackX);
            Assert.IsTrue(rack.StandsOnPlate(player));
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(rack.IsHanging, "normal size is not heavy enough to bend the hook");
            Assert.IsTrue(SwallowHUD.Instance.Keys.Visible.Any(e => e.key == "↑"), "an Up-arrow badge at the hook");
        }

        [UnityTest]
        public IEnumerator RackWithNobodyUnderIt_KnocksOutNobody_AndRisesBackUp()
        {
            ParkGuards();
            yield return GrabCat();
            RoomTestUtil.FastForward(4f);
            yield return OnTheRailAt(RackX);
            SetSize(100f);
            for (float t = 0f; t < 3f && !rack.IsDown; t += Time.deltaTime) yield return null;
            Assert.IsTrue(rack.IsDown, "heavy on the hook: the rack drops");
            Assert.AreEqual(0, rack.LastKnockedOut.Count, "nobody was under it");
            SetSize(50f);
            for (float t = 0f; t < 30f && !rack.IsHanging; t += Time.deltaTime) yield return null;
            Assert.IsTrue(rack.IsHanging, "the winch pulls it back up: try again");
        }

        [UnityTest]
        public IEnumerator GrowHeavyOnTheHook_KnocksOutTheWholeLine_ThenOutOfTheExit()
        {
            yield return GrabCat();
            RoomTestUtil.FastForward();
            yield return HonkTheHorn();
            yield return WaitForTheWholeLine();
            Time.timeScale = 1f;
            yield return OnTheRailAt(RackX);
            SetSize(100f);
            for (float t = 0f; t < 3f && !rack.IsDown; t += Time.deltaTime) yield return null;
            Assert.IsTrue(rack.IsDown);
            Assert.AreEqual(3, rack.LastKnockedOut.Count, "all three guards were under it");
            Assert.IsTrue(guards.All(g => !g.enabled && g.GetComponent<UnconsciousBody>() != null), "all three lie knocked out");
            yield return OutOfTheExit();
        }

        IEnumerator OutOfTheExit()
        {
            SetSize(50f);
            var end = Object.FindAnyObjectByType<GameEnd>();
            player.Teleport(new Vector3(9.5f, 0.8f, -4.4f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.2f);
            for (float t = 0f; t < 2f && !end.Reached; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.right * 4f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(end.Reached, "through the exit: the end of the game");
            StringAssert.Contains("TO BE CONTINUED", end.ScreenText);
            Assert.IsTrue(GameplayLock.Locked, "controls and guards stop on the end screen");
            Time.timeScale = 1f;
            IntroCutscene.Skip = true;
            end.PlayAgain();
            yield return RoomTestUtil.WaitForScene("Room_01");
            Assert.IsFalse(GameplayLock.Locked);
            Assert.IsNull(swallower.Held, "a new game starts with an empty belly");
        }

        // ---------- No shortcuts ----------

        [UnityTest]
        public IEnumerator ExitGuard_StandsWithItsBackToTheDoor_NoWayBehindIt()
        {
            ParkGuards();
            player.Teleport(new Vector3(9.0f, 0.8f, -1.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            bool caught = false;
            // Try to get to the door around its side.
            // Hug the alcove's wall and slip in at its corner: the door is only reachable past the guard's front.
            foreach (var target in new[] { new Vector3(9.9f, 0.8f, -2.6f), new Vector3(10.4f, 0.8f, -3.5f), new Vector3(12.3f, 0.8f, -4.4f) })
            {
                for (float t = 0f; t < 3f && !caught; t += Time.fixedDeltaTime)
                {
                    caught = Caught;
                    Vector3 to = target - player.transform.position;
                    to.y = 0f;
                    if (to.magnitude < 0.25f) break;
                    player.AddPush(to.normalized * 5f);
                    yield return new WaitForFixedUpdate();
                }
            }
            for (float t = 0f; t < 1f && !caught; t += Time.deltaTime) { caught = Caught; yield return null; }
            Assert.IsTrue(caught, "walking up to the door, the exit guard sees you");
            Assert.IsFalse(Object.FindAnyObjectByType<GameEnd>().Reached, "no way out past it");
        }

        [UnityTest]
        public IEnumerator ExitGuard_GrabsTheAlienCat_SlippingPastIt()
        {
            ParkGuards();
            yield return GrabCat();
            gExit.StandUpNow();
            player.Teleport(new Vector3(9.0f, 0.8f, -1.5f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            bool caught = false;
            foreach (var target in new[] { new Vector3(9.9f, 0.8f, -2.6f), new Vector3(10.6f, 0.8f, -3.4f), new Vector3(12.3f, 0.8f, -3.4f) })
            {
                for (float t = 0f; t < 3f && !caught; t += Time.fixedDeltaTime)
                {
                    caught = Caught;
                    Vector3 to = target - player.transform.position;
                    to.y = 0f;
                    if (to.magnitude < 0.25f) break;
                    player.AddPush(to.normalized * 5f);
                    yield return new WaitForFixedUpdate();
                }
            }
            for (float t = 0f; t < 1.5f && !caught; t += Time.deltaTime) { caught = Caught; yield return null; }
            Assert.IsTrue(caught, "the exit guard steps out from its post and grabs the cat");
            Assert.IsFalse(Object.FindAnyObjectByType<GameEnd>().Reached, "no way out past it");
        }

        // ---------- The alien cat: they don't know it's the alien ----------

        /// <summary>The hall guard patrolling the open hall, looking at a cat on the floor 3.5 m away.</summary>
        IEnumerator FaceTheHallGuardWithTheCat()
        {
            ParkGuards();
            yield return GrabCat();
            gExit.StandUpNow();
            gHall.SetPatrol(new[] { new Vector3(2f, 0f, -1.6f), new Vector3(7f, 0f, -1.6f) });
            gHall.PlaceAt(new Vector3(2f, 0f, -1.6f), Quaternion.Euler(0f, -90f, 0f));
            player.Teleport(new Vector3(-1.5f, 0.8f, -1.6f), Quaternion.Euler(0f, 90f, 0f));
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest]
        public IEnumerator AlienCat_SeenIsNotCaught_TheGuardChasesIt_ATouchCatches()
        {
            yield return FaceTheHallGuardWithTheCat();
            Assert.IsFalse(Caught, "seen as a cat: nobody knows it's the alien");
            Assert.IsTrue(gHall.IsChasing, "an annoying cat: the guard runs after it");
            bool caught = false;
            for (float t = 0f; t < 5f && !caught; t += Time.deltaTime) { caught = Caught; yield return null; }
            Assert.IsTrue(caught, "standing still, the guard reaches the cat and grabs it");
        }

        [UnityTest]
        public IEnumerator AlienCat_UpOnTheRail_IsOutOfReach_TheGuardGivesUp()
        {
            yield return FaceTheHallGuardWithTheCat();
            Assert.IsTrue(gHall.IsChasing);
            player.Teleport(new Vector3(-4.5f, RailTop + 0.85f, RailZ), Quaternion.identity); // a cat jumps up high
            bool caught = false;
            for (float t = 0f; t < 12f && gHall.IsChasing && !caught; t += Time.deltaTime) { caught = Caught; yield return null; }
            Assert.IsFalse(caught, "nobody reaches the cat on the rail");
            Assert.IsFalse(gHall.IsChasing, "the guard loses the cat and gives up");
            Assert.IsTrue(OnRail);
            for (float t = 0f; t < 5f && !caught; t += Time.deltaTime) { caught = Caught; yield return null; }
            Assert.IsFalse(caught);
            Assert.IsTrue(gHall.IsInvestigating || gHall.IsReturning || !gHall.IsChasing, "it looks around and goes back to its patrol");
        }

        /// <summary>The guard's body overlaps a wall or furniture (it walked into it).</summary>
        static Collider InsideSomething(Guard g)
        {
            Vector3 p = g.transform.position;
            foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.4f, 0.2f, (1 << 6) | (1 << 2), QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<Guard>() != g) return c;
            return null;
        }

        [UnityTest]
        public IEnumerator AlienCat_OnTheCounter_TheGuardDoesNotWalkIntoIt_AndGivesUp()
        {
            ParkGuards();
            yield return GrabCat();
            gExit.StandUpNow();
            gLine.SetPatrol(new[] { new Vector3(-8f, 0f, 1.5f), new Vector3(-4f, 0f, 1.5f) });
            gLine.PlaceAt(new Vector3(-6f, 0f, 1.5f), Quaternion.Euler(0f, 180f, 0f));
            player.Teleport(new Vector3(-6f, CounterTop + 0.85f, -2.75f), Quaternion.identity); // up on the counter
            bool chased = false, gaveUp = false;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                yield return null;
                Assert.IsFalse(Caught, "out of reach on the counter");
                var inside = InsideSomething(gLine);
                Assert.IsNull(inside, $"the guard walked into {(inside != null ? inside.name : "")} at {gLine.transform.position}");
                chased |= gLine.IsChasing;
                gaveUp |= chased && !gLine.IsChasing;
            }
            Assert.IsTrue(chased, "it saw the cat and came after it");
            Assert.IsTrue(gaveUp, "it can't get to the cat: it gives up");
        }

        [UnityTest]
        public IEnumerator AlienCat_NextToTheAlcove_TheExitGuardStaysOutOfTheWalls()
        {
            ParkGuards();
            yield return GrabCat();
            gExit.StandUpNow();
            foreach (var spot in new[] { new Vector3(9.6f, 0.8f, -2.2f), new Vector3(9.4f, 0.8f, -6.4f), new Vector3(9.3f, 0.8f, -4.4f), new Vector3(10.0f, 0.8f, -2.0f) })
            {
                player.Teleport(spot, Quaternion.identity);
                for (float t = 0f; t < 3f; t += Time.deltaTime)
                {
                    yield return null;
                    if (Caught) break;
                    var inside = InsideSomething(gExit);
                    Assert.IsNull(inside, $"the exit guard walked into {(inside != null ? inside.name : "")} at {gExit.transform.position} (cat at {spot})");
                    Assert.Less(Vector3.Distance(gExit.transform.position, gExit.StandSpot), 1.8f, "it stays by its door");
                }
                if (Caught) yield break; // grabbed: fine, as long as it never went into a wall
            }
        }

        [UnityTest]
        public IEnumerator PlainAlien_SeenByAGuard_IsCaught()
        {
            ParkGuards();
            gHall.SetPatrol(new[] { new Vector3(2f, 0f, -1.6f), new Vector3(7f, 0f, -1.6f) });
            gHall.PlaceAt(new Vector3(2f, 0f, -1.6f), Quaternion.Euler(0f, -90f, 0f));
            player.Teleport(new Vector3(-1.5f, 0.8f, -1.6f), Quaternion.Euler(0f, 90f, 0f));
            bool caught = false;
            for (float t = 0f; t < 1f && !caught; t += Time.deltaTime) { caught = Caught; yield return null; }
            Assert.IsTrue(caught, "without the cat, the alien is the alien");
        }

        // Caught: the loss screen runs (the game is frozen meanwhile), then the alien is back at the checkpoint by the door.
        bool Caught => LossHandler.Instance.IsRunning || Time.timeScale == 0f || player.transform.position.x < -9f;

        // ---------- The whole room, played with the guards walking ----------

        [UnityTest]
        public IEnumerator Walkthrough_Cat_Pounce_Horn_Rack_Exit()
        {
            // 1. The cat leaps onto the rail and back down; down the left side, run after it and grab it.
            for (float t = 0f; t < 12f && !(kitty.HasBeenOnTheRail && !kitty.OnTheRail && catItem.transform.position.y < 0.05f); t += Time.deltaTime) yield return null;
            yield return WalkTo(new Vector3(-11.4f, 0f, 2.4f), 3f);
            bool got = false;
            for (float t = 0f; t < 30f && !got; t += Time.fixedDeltaTime)
            {
                Assert.IsFalse(LossHandler.Instance.IsRunning, "the eating guards don't see the alien");
                if (swallower.Target == catItem) { got = swallower.TrySwallowTarget(); if (got) break; }
                Vector3 to = catItem.transform.position - player.transform.position;
                to.y = 0f;
                player.AddPush(to.normalized * 5f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(got, "caught the cat");
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(cat, powers.Current);
            Assert.IsTrue(guards.All(g => g.IsSeated), "still eating lunch");

            // 2. Over to the kitchen doorway and pounce up onto the rail: the first cat trick ends the lunch break.
            if (player.transform.position.z < -3.4f)
            {
                yield return WalkTo(new Vector3(player.transform.position.x, 0f, -5.6f), 2f);
                yield return WalkTo(new Vector3(-2.1f, 0f, -5.6f), 4f);
            }
            else yield return WalkTo(new Vector3(-2.1f, 0f, -1.9f), 4f);
            yield return WalkTo(new Vector3(-2.1f, 0f, -4.3f), 4f);
            Assert.IsFalse(LossHandler.Instance.IsRunning, "nobody sees into the kitchen");
            powers.Toggle();
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(OnRail, "up on the rail");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(gLine.IsSeated || gHall.IsSeated, "the mess got the guards up");

            // 3. Next to the horn on the rail: honk it.
            yield return WalkTo(new Vector3(HornX - 0.6f, 0f, RailZ), 3f, 3f);
            Assert.AreEqual("Honk", cat.PromptLabel);
            powers.Toggle();
            Assert.AreEqual(1, horn.TimesHonked);

            // 4. Over to the hook; when the whole line stands under the rack, grow heavy.
            yield return WalkTo(new Vector3(RackX, 0f, RailZ), 3f, 3f);
            yield return WaitForTheWholeLine();
            for (int i = 0; i < 12 && !rack.IsDown; i++) { player.Meter.Step(+1); yield return new WaitForSeconds(0.1f); }
            for (float t = 0f; t < 2f && !rack.IsDown; t += Time.deltaTime) yield return null;
            Assert.AreEqual(3, rack.LastKnockedOut.Count, "the whole lunch line is knocked out");

            // 5. Back to normal size, off the rail, and out of the exit before they wake up.
            SetSize(50f);
            yield return WalkTo(new Vector3(RackX, 0f, 1.3f), 2f);
            yield return WalkTo(new Vector3(-2.0f, 0f, 1.3f), 3f);
            yield return WalkTo(new Vector3(0.0f, 0f, -1.6f), 2f);
            yield return WalkTo(new Vector3(9.0f, 0f, -1.6f), 4f);
            yield return WalkTo(new Vector3(9.4f, 0f, -4.4f), 2f);
            var end = Object.FindAnyObjectByType<GameEnd>();
            for (float t = 0f; t < 3f && !end.Reached; t += Time.fixedDeltaTime)
            {
                Vector3 to = new Vector3(12.6f, 0f, -4.4f) - player.transform.position;
                to.y = 0f;
                player.AddPush(to.normalized * 5f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(end.Reached, "out before the guards wake up");
            Assert.IsFalse(guards.Any(g => g.enabled), "they're still out cold");
        }
    }
}

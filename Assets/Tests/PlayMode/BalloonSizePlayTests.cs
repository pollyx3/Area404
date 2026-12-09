using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Area404.Tests
{
    /// <summary>
    /// The meter is the alien's size, like a balloon: bigger = heavier, smaller = lighter.
    /// Only the drawn body changes; the collision body stays the same so every room plays as before.
    /// </summary>
    public class BalloonSizePlayTests
    {
        PlayerController player;
        BalloonSize balloon;
        GravityMeter meter;
        Renderer body;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return RoomTestUtil.LoadRoom("TestRoom");
            player = RoomTestUtil.Player;
            balloon = player.GetComponent<BalloonSize>();
            body = balloon.BodyVisual.GetComponent<Renderer>();
            meter = player.Meter;
            meter.ResetToNormal();
            yield return new WaitForSeconds(1f);
        }

        float Feet => body.bounds.min.y;
        float Height => body.bounds.size.y;

        [UnityTest]
        public IEnumerator NormalSizeAtFiftyPercent()
        {
            Assert.AreEqual(1f, balloon.Size, 0.02f);
            Assert.AreEqual(1.6f, Height, 0.05f, "normal alien is 1.6 tall");
            Assert.AreEqual(0f, Feet, 0.05f, "standing on the floor");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShrinksWhenLight_GrowsWhenHeavy()
        {
            meter.SetValue(5f);
            yield return new WaitForSeconds(1.2f);
            float small = balloon.Size, smallHeight = Height;
            meter.SetValue(90f);
            yield return new WaitForSeconds(1.2f);
            float big = balloon.Size, bigHeight = Height;
            Debug.Log($"Balloon size: small {small:0.00} ({smallHeight:0.00}m), big {big:0.00} ({bigHeight:0.00}m)");

            Assert.Less(small, 0.75f, "light = small");
            Assert.Greater(big, 1.2f, "heavy = big");
            Assert.Less(smallHeight, 1.2f);
            Assert.Greater(bigHeight, 1.9f);
            StringAssert.Contains("Size", GameObject.Find("GravityLabel").GetComponent<UnityEngine.UI.Text>().text);
        }

        [UnityTest]
        public IEnumerator CollisionBodyMatchesTheSize()
        {
            meter.SetValue(95f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(1.6f * balloon.Size, player.Collider.bounds.size.y, 0.02f, "big alien has a big collider");
            Assert.AreEqual(Height, player.Collider.bounds.size.y, 0.1f, "what you see is what collides");
            meter.SetValue(5f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(1.6f * balloon.Size, player.Collider.bounds.size.y, 0.02f, "small alien has a small collider");
        }

        [UnityTest]
        public IEnumerator NeverMoreThanTwiceTheNormalSize_EvenWhileBouncing()
        {
            float tallest = 0f, widest = 0f, biggestCollider = 0f;
            for (int i = 0; i < 3; i++)
            {
                meter.SetValue(5f);
                yield return new WaitForSeconds(0.6f);
                meter.SetValue(100f); // a big jump up: the most overshoot and bounce
                for (float t = 0f; t < 1.5f; t += Time.deltaTime)
                {
                    tallest = Mathf.Max(tallest, Height);
                    widest = Mathf.Max(widest, body.bounds.size.x);
                    biggestCollider = Mathf.Max(biggestCollider, player.Collider.bounds.size.y);
                    yield return null;
                }
            }
            Debug.Log($"Biggest seen: height {tallest:0.000}, width {widest:0.000}, collider {biggestCollider:0.000}");
            Assert.LessOrEqual(tallest, 3.2f + 0.01f, "never taller than twice 1.6m");
            Assert.LessOrEqual(widest, 1.6f + 0.01f, "never wider than twice 0.8m");
            Assert.LessOrEqual(biggestCollider, 3.2f + 0.01f);
        }

        [UnityTest]
        public IEnumerator BigAlienBumpsIntoTheShelf_CannotPassThroughIt()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            Object.FindAnyObjectByType<GlassTank>().Break(null, silent: true);
            foreach (var g in Object.FindObjectsByType<Guard>(FindObjectsSortMode.None))
            {
                g.SetPatrol(null);
                g.PlaceAt(new Vector3(-11f, 0f, -6f), Quaternion.Euler(0f, 270f, 0f));
            }
            var shelf = GameObject.Find("Shelf (2.5 high, light only)").GetComponent<Collider>().bounds;
            meter.SetValue(100f);
            player.Teleport(new Vector3(shelf.center.x, 0.8f, shelf.min.z - 2.5f), Quaternion.identity);
            yield return new WaitForSeconds(1.5f);
            for (float t = 0f; t < 2.5f; t += Time.fixedDeltaTime)
            {
                player.AddPush(Vector3.forward * 4f); // walk at the wall under the shelf
                yield return new WaitForFixedUpdate();
            }
            Bounds alien = player.Collider.bounds;
            Debug.Log($"Big alien under the shelf: front at z {alien.max.z:0.00}, shelf front at z {shelf.min.z:0.00}");
            Assert.LessOrEqual(alien.max.z, shelf.min.z + 0.02f, "the shelf stops the big alien (too tall to fit under it)");
            Assert.Greater(alien.max.y, shelf.min.y, "the alien is taller than the gap under the shelf");
        }

        [UnityTest]
        public IEnumerator GrowsAndShrinksFromTheFeet()
        {
            meter.SetValue(95f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0f, Feet, 0.06f, "grows upward, not into the floor");
            meter.SetValue(5f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0f, Feet, 0.06f, "shrinks down to the floor");
        }

        [UnityTest]
        public IEnumerator InflatesLikeABalloon_SmoothWithAnOvershootAndABounce()
        {
            float target = balloon.SizeFor(80f);
            meter.SetValue(80f);
            float max = 0f, maxSquash = 0f, firstFrame = -1f;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                if (firstFrame < 0f) firstFrame = balloon.Size;
                max = Mathf.Max(max, balloon.Size);
                maxSquash = Mathf.Max(maxSquash, Mathf.Abs(balloon.Squash));
                yield return null;
            }
            Debug.Log($"Inflate to {target:0.00}: first frame {firstFrame:0.00}, peak {max:0.00}, bounce {maxSquash:0.00}, end {balloon.Size:0.00}");
            Assert.Less(firstFrame, target - 0.05f, "not instant: it inflates over time");
            Assert.Greater(max, target + 0.005f, "overshoots a little, like a balloon");
            Assert.AreEqual(target, balloon.Size, 0.02f, "settles at the meter's size");
            Assert.Greater(maxSquash, 0.03f, "the body bounces (squash) on the change");
            yield return new WaitForSeconds(1f);
            Assert.Less(Mathf.Abs(balloon.Squash), 0.02f, "and the bounce settles");
        }

        [UnityTest]
        public IEnumerator UpToTwiceTheNormalSize()
        {
            meter.SetValue(100f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(2f, balloon.Size, 0.03f, "100% = twice the normal size");
            Assert.AreEqual(3.2f, Height, 0.1f);
            Assert.IsFalse(LossHandler.Instance.IsRunning, "no black hole");
        }

        [UnityTest]
        public IEnumerator GrowingTooBigInTheTankShattersIt()
        {
            yield return RoomTestUtil.LoadRoom("Room_01");
            var tank = Object.FindAnyObjectByType<GlassTank>();
            meter.SetValue(95f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(tank.IsBroken, "the alien bursts the tank");
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>With a guard in the belly (disguised), the meter still grows and shrinks what you see.</summary>
    public class DisguiseSizePlayTests
    {
        PlayerController player;
        Swallower swallower;

        [UnitySetUp]
        public IEnumerator LoadRoom04()
        {
            yield return RoomTestUtil.LoadRoom("Room_04");
            player = Player;
            swallower = player.GetComponent<Swallower>();
            swallower.ClearBelly();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            while (LossHandler.Instance != null && LossHandler.Instance.IsRunning) yield return null;
            if (swallower != null) swallower.ClearBelly();
            player.Meter.ResetToNormal();
        }

        Bounds LookBounds()
        {
            var look = player.GetComponentsInChildren<Transform>(true).First(t => t.name == "DisguiseLook");
            var rs = look.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            Assert.IsNotEmpty(rs, "the guard look is showing");
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        [UnityTest]
        public IEnumerator WithAGuardSwallowed_TheMeterStillChangesTheSize()
        {
            var guards = Object.FindObjectsByType<Guard>(FindObjectsSortMode.None);
            foreach (var g in guards) g.SetPatrol(null);
            var target = guards.First(g => g.name.Contains("Target"));
            target.PlaceAt(P(0f, 0f, 3.5f), Quaternion.identity);
            var other = guards.First(g => g != target);
            other.PlaceAt(P(-6f, 0f, 4.3f), Quaternion.identity);
            // From behind, swallow it.
            player.Teleport(target.transform.position + new Vector3(0f, 0.8f, -1f), Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(swallower.TrySwallowTarget(), swallower.TargetBlockedReason ?? "no target");
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(player.GetComponent<Disguise>().IsDisguised);

            float normal = LookBounds().size.y;
            player.Meter.SetValue(95f);
            yield return new WaitForSeconds(1.2f);
            Bounds big = LookBounds();
            player.Meter.SetValue(5f);
            yield return new WaitForSeconds(1.2f);
            Bounds small = LookBounds();
            Debug.Log($"Disguised look height: normal {normal:0.00}, big {big.size.y:0.00}, small {small.size.y:0.00}");

            Assert.Greater(big.size.y, normal * 1.3f, "grows with the meter while disguised");
            Assert.Less(small.size.y, normal * 0.8f, "shrinks with the meter while disguised");
            Assert.AreEqual(player.Collider.bounds.min.y, small.min.y, 0.15f, "still standing on its feet");
        }
    }
}

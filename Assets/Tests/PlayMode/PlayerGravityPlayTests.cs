using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using static Area404.Tests.RoomTestUtil;

namespace Area404.Tests
{
    /// <summary>Loads TestRoom and checks that the gravity states really change the jump.</summary>
    public class PlayerGravityPlayTests
    {
        static readonly Vector3 Spawn = P(0f, 0.8f, -2.5f);
        PlayerController player;
        GravityMeter meter;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return RoomTestUtil.LoadRoom("TestRoom");
            player = RoomTestUtil.Player;
            meter = player.Meter;
            meter.ResetToNormal();
        }

        [UnityTest]
        public IEnumerator PlayerStandsOnFloorAtSpawn()
        {
            Assert.IsTrue(player.IsGrounded, "player should be grounded after spawning");
            Assert.AreEqual(Spawn.x, player.transform.position.x, 0.1f);
            Assert.AreEqual(0.8f, player.transform.position.y, 0.05f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LightJumpsHigherAndHeavyLower()
        {
            float normal = 0f, light = 0f, heavy = 0f;
            yield return MeasureJump(50f, h => normal = h);
            yield return MeasureJump(5f, h => light = h);
            yield return MeasureJump(90f, h => heavy = h);

            Debug.Log($"Jump heights  light(5%)={light:0.00}  normal(50%)={normal:0.00}  heavy(90%)={heavy:0.00}");
            Assert.Greater(normal, 1.0f, "normal jump too low");
            Assert.Greater(light, normal * 1.8f, "light jump should be much higher");
            Assert.Less(heavy, normal * 0.6f, "heavy jump should be much lower");
        }

        [UnityTest]
        public IEnumerator HundredPercentReturnsToCheckpointAndResetsMeter()
        {
            player.Teleport(Spawn + new Vector3(2f, 0f, 0f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            meter.SetValue(100f);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(50f, meter.Value, "meter resets to normal after the black hole");
            Assert.AreEqual(1f, Time.timeScale, "time resumes");
            Assert.AreEqual(Spawn.x, player.transform.position.x, 0.1f, "player is back at the checkpoint");
        }

        IEnumerator MeasureJump(float gravityValue, System.Action<float> result)
        {
            player.Teleport(Spawn, Quaternion.identity);
            meter.SetValue(gravityValue);
            yield return new WaitForSeconds(0.4f);
            float startY = player.transform.position.y;
            player.RequestJump();
            float peak = startY;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                peak = Mathf.Max(peak, player.transform.position.y);
                yield return null;
            }
            result(peak - startY);
        }
    }
}

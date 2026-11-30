using NUnit.Framework;
using UnityEngine;

namespace Area404.Tests
{
    public class GravityMeterTests
    {
        GameObject go;
        GravityMeter meter;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("meter");
            meter = go.AddComponent<GravityMeter>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void StartsAtNormal()
        {
            Assert.AreEqual(50f, meter.Value);
            Assert.AreEqual(GravityState.Normal, meter.State);
            Assert.AreEqual(1f, meter.GravityMultiplier, 1e-4f);
        }

        [Test]
        public void StepsAreFivePercent()
        {
            meter.Step(+1);
            Assert.AreEqual(55f, meter.Value);
            meter.Step(-1);
            meter.Step(-1);
            Assert.AreEqual(45f, meter.Value);
        }

        [Test]
        public void NeverGoesBelowFivePercent()
        {
            for (int i = 0; i < 30; i++) meter.Step(-1);
            Assert.AreEqual(5f, meter.Value);
            Assert.AreEqual(GravityState.Light, meter.State);
        }

        [Test]
        public void LighterBelowNormalHeavierAbove()
        {
            meter.SetValue(20f);
            float light = meter.GravityMultiplier;
            meter.SetValue(5f);
            float lightest = meter.GravityMultiplier;
            meter.SetValue(80f);
            float heavy = meter.GravityMultiplier;

            Assert.Less(lightest, light);
            Assert.Less(light, 1f);
            Assert.Greater(heavy, 1f);
            Assert.AreEqual(GravityState.Heavy, meter.State);
        }

        [Test]
        public void HundredPercentTriggersBlackHoleOnce()
        {
            int count = 0;
            meter.onBlackHole.AddListener(() => count++);
            meter.SetValue(95f);
            Assert.AreEqual(0, count);
            meter.Step(+1);
            Assert.AreEqual(100f, meter.Value);
            Assert.AreEqual(1, count);
            meter.Step(+1); // already at max: no second event
            Assert.AreEqual(1, count);
        }

        [Test]
        public void ResetGoesBackToNormal()
        {
            meter.SetValue(100f);
            meter.ResetToNormal();
            Assert.AreEqual(50f, meter.Value);
        }
    }
}

using System;
using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class BodyProfileTests
    {
        [Test]
        public void DefaultIs175WithUsualArm()
        {
            Assert.AreEqual(1.75f, BodyProfile.Default.Height, 0.001f);
            Assert.AreEqual(0.63f, BodyProfile.Default.ArmLength, 0.001f);
        }

        [Test]
        public void MeasureReadsHeightAndArm()
        {
            BodyProfile body = BodyProfile.Measure(1.638f, 1.66f);
            Assert.AreEqual(1.75f, body.Height, 0.005f);
            Assert.AreEqual(0.629f, body.ArmLength, 0.005f);
        }

        [Test]
        public void LimitsAreKept()
        {
            var big = new BodyProfile(3f, 2f);
            var small = new BodyProfile(0f, 0f);
            Assert.AreEqual(2.2f, big.Height, 0.001f);
            Assert.AreEqual(0.9f, big.ArmLength, 0.001f);
            Assert.AreEqual(1.2f, small.Height, 0.001f);
            Assert.AreEqual(0.4f, small.ArmLength, 0.001f);
        }

        [Test]
        public void NotANumberBecomesDefault()
        {
            var body = new BodyProfile(float.NaN, float.PositiveInfinity);
            Assert.AreEqual(1.75f, body.Height, 0.001f);
            Assert.AreEqual(0.63f, body.ArmLength, 0.001f);
        }
    }

    public class RingTests
    {
        static float Gap(float x, float z, float otherX, float otherZ) =>
            (float)Math.Sqrt((x - otherX) * (x - otherX) + (z - otherZ) * (z - otherZ));

        [Test]
        public void StopsAtRopes()
        {
            (float x, float z) = RingBounds.Keep(5f, 0f, 0f, 0f);
            Assert.AreEqual(RingBounds.Edge, x, 0.001f);
            Assert.AreEqual(0f, z, 0.001f);
        }

        [Test]
        public void CornerStopsBothWays()
        {
            (float x, float z) = RingBounds.Keep(-9f, 9f, 0f, 0f);
            Assert.AreEqual(-RingBounds.Edge, x, 0.001f);
            Assert.AreEqual(RingBounds.Edge, z, 0.001f);
        }

        [Test]
        public void BoxersCannotOverlap()
        {
            (float x, float z) = RingBounds.Keep(0.2f, 0f, 0f, 0f);
            Assert.AreEqual(RingBounds.Closest, x, 0.001f);
            Assert.AreEqual(0f, z, 0.001f);
        }

        [Test]
        public void SamePlaceStillSeparates()
        {
            (float x, float z) = RingBounds.Keep(1f, 1f, 1f, 1f);
            Assert.AreEqual(RingBounds.Closest, Gap(x, z, 1f, 1f), 0.001f);
        }

        [Test]
        public void CorneredPlayerStaysInside()
        {
            (float x, float z) = RingBounds.Keep(2.6f, 2.6f, 2.5f, 2.5f);
            Assert.LessOrEqual(Math.Abs(x), RingBounds.Edge + 0.001f);
            Assert.LessOrEqual(Math.Abs(z), RingBounds.Edge + 0.001f);
            Assert.AreEqual(RingBounds.Closest, Gap(x, z, 2.5f, 2.5f), 0.01f);
        }
    }
}

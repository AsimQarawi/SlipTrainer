using System;
using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class EaseTests
    {
        const float Frame = 1f / 60f;

        [Test]
        public void StartsGentlyAndNeverOvershoots()
        {
            var ease = new Ease(0f);
            float before = 0f, firstStep = ease.To(1f, 0.1f, Frame), largestStep = 0f;
            before = firstStep;
            for (int i = 0; i < 120; i++)
            {
                float now = ease.To(1f, 0.1f, Frame);
                Assert.That(now, Is.InRange(before, 1.0001f));
                largestStep = Math.Max(largestStep, now - before);
                before = now;
            }
            Assert.That(firstStep, Is.LessThan(largestStep));
            Assert.That(before, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void IsMostlyThereAfterTwiceTheTime()
        {
            var ease = new Ease(0f);
            for (int i = 0; i < 12; i++) ease.To(1f, 0.1f, Frame);
            Assert.That(ease.Value, Is.InRange(0.88f, 0.95f));
        }

        [Test]
        public void TheFrameRateDoesNotMatter()
        {
            var slow = new Ease(0f);
            var fast = new Ease(0f);
            for (int i = 0; i < 6; i++) slow.To(1f, 0.15f, 1f / 30f);
            for (int i = 0; i < 24; i++) fast.To(1f, 0.15f, 1f / 120f);
            Assert.That(slow.Value, Is.EqualTo(fast.Value).Within(0.0005f));
        }

        [Test]
        public void AStoppedClockChangesNothing()
        {
            var ease = new Ease(0.4f);
            Assert.That(ease.To(1f, 0.1f, 0f), Is.EqualTo(0.4f));
            Assert.That(ease.Speed, Is.EqualTo(0f));
        }
    }
}

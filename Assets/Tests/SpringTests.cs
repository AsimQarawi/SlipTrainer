using System;
using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class SpringTests
    {
        const float Frame = 1f / 60f;

        [Test]
        public void SwingsPastALittleThenSettles()
        {
            var spring = new Spring(0f);
            float highest = 0f;
            for (int i = 0; i < 180; i++) highest = Math.Max(highest, spring.To(1f, 0f, 2f, 0.5f, Frame));
            Assert.That(highest, Is.InRange(1.05f, 1.3f));
            Assert.That(spring.Value, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void KeepsUpWithASteadyWalk()
        {
            var spring = new Spring(0f);
            float goal = 0f;
            for (int i = 0; i < 180; i++) spring.To(goal += Frame, 1f, 2f, 0.5f, Frame);
            Assert.That(spring.Value, Is.EqualTo(goal).Within(0.01f));
        }

        [Test]
        public void StaysCalmOnASlowComputer()
        {
            var spring = new Spring(0f);
            for (int i = 0; i < 60; i++) Assert.That(Math.Abs(spring.To(1f, 0f, 3f, 0.5f, 0.05f)), Is.LessThan(1.5f));
        }

        [Test]
        public void AKnockDiesOut()
        {
            var spring = new Spring(0f);
            spring.Push(1f);
            Assert.That(spring.To(0f, 0f, 2f, 0.5f, Frame), Is.GreaterThan(0f));
            for (int i = 0; i < 180; i++) spring.To(0f, 0f, 2f, 0.5f, Frame);
            Assert.That(spring.Value, Is.EqualTo(0f).Within(0.01f));
        }
    }
}

using NUnit.Framework;
using UnityEngine;

namespace SlipTrainer.Tests
{
    public class HitTestTests
    {
        static BodyPoints Standing(float headX = 0f) => new BodyPoints
        {
            Head = new Vector3(headX, 1.6f, 1f), Chest = new Vector3(0f, 1.3f, 1f), Hips = new Vector3(0f, 0.95f, 1f),
            Left = new Vector3(0.5f, 1f, 1f), Right = new Vector3(-0.5f, 1f, 1f)
        };

        static HitZone? Punch(Vector3 from, Vector3 to, BodyPoints before, BodyPoints now) => HitTest.First(from, to, before, now, true);

        [Test]
        public void FastGloveCannotSkipHead() =>
            Assert.AreEqual(HitZone.Head, Punch(new Vector3(0f, 1.6f, 0.5f), new Vector3(0f, 1.6f, 1.5f), Standing(), Standing()));

        [Test]
        public void BodyShotsCount() =>
            Assert.AreEqual(HitZone.Body, Punch(new Vector3(0f, 1.15f, 0.4f), new Vector3(0f, 1.15f, 1f), Standing(), Standing()));

        [Test]
        public void NearMissMisses() =>
            Assert.IsNull(Punch(new Vector3(0.24f, 1.65f, 0f), new Vector3(0.24f, 1.65f, 2f), Standing(), Standing()));

        [Test]
        public void GloveInFrontBlocks()
        {
            BodyPoints guard = Standing();
            guard.Left = new Vector3(0.02f, 1.6f, 0.7f);
            Assert.AreEqual(HitZone.Glove, Punch(new Vector3(0f, 1.6f, 0f), new Vector3(0f, 1.6f, 1f), guard, guard));
        }

        [Test]
        public void HangingGlovesDoNotBlock()
        {
            BodyPoints guard = Standing();
            guard.Left = new Vector3(0.02f, 1.6f, 0.7f);
            Assert.AreEqual(HitZone.Head, HitTest.First(new Vector3(0f, 1.6f, 0f), new Vector3(0f, 1.6f, 1f), guard, guard, false));
        }

        [TestCase(-0.03f, 0.3f, true)]
        [TestCase(-0.24f, 0.34f, false)] // a relaxed guard, below the chin
        [TestCase(0f, 0.7f, false)] // arms stretched out
        public void OnlyHandsAtTheFaceCover(float up, float ahead, bool covers)
        {
            Vector3 face = new Vector3(0f, 1.6f, 0f);
            Assert.AreEqual(covers, HitTest.Covers(face + new Vector3(-0.08f, up, ahead), face + new Vector3(0.08f, up, ahead), face));
            Assert.IsFalse(HitTest.Covers(face + new Vector3(-0.08f, up, ahead), face + Vector3.down, face));
        }

        [Test]
        public void TargetMovingAwayIsMissed() =>
            Assert.IsNull(Punch(new Vector3(0f, 1.6f, 0.6f), new Vector3(0f, 1.6f, 1f), Standing(), Standing(0.6f)));

        [Test]
        public void AimedPunchOnlyCountsWhereItWasAimed()
        {
            Vector3 low = new Vector3(0f, 1.1f, 0.4f), high = new Vector3(0f, 1.1f, 1f);
            Assert.IsFalse(HitTest.Aimed(true, low, high, Standing(), Standing()));
            Assert.IsTrue(HitTest.Aimed(false, low, high, Standing(), Standing()));
        }

        [Test]
        public void NobodyMovingInsideRangeTouches()
        {
            Assert.IsTrue(HitTest.Sweep(Vector3.zero, Vector3.zero, Vector3.right * 0.1f, Vector3.right * 0.1f, 0.2f, out float when));
            Assert.AreEqual(0f, when);
        }
    }
}

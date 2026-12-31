using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class FighterTests
    {
        static Fighter Exhausted()
        {
            var fighter = new Fighter();
            for (int i = 0; i < 20; i++) fighter.Throw(1f);
            return fighter;
        }

        [Test]
        public void FreshPunchKeepsAllPower()
        {
            var fighter = new Fighter();
            Assert.AreEqual(1f, fighter.Throw(1f), 0.001f);
            Assert.AreEqual(90f, fighter.Stamina, 0.001f);
        }

        [Test]
        public void EmptyStaminaKeeps40Percent()
        {
            Fighter fighter = Exhausted();
            Assert.AreEqual(0f, fighter.Stamina, 0.001f);
            Assert.AreEqual(0.4f, fighter.Throw(1f), 0.001f);
        }

        [Test]
        public void HeadBodyAndGloveDamage()
        {
            var fighter = new Fighter();
            Assert.AreEqual(10f, fighter.Take(HitZone.Head, 10f), 0.001f);
            Assert.AreEqual(7f, fighter.Take(HitZone.Body, 10f), 0.001f);
            Assert.AreEqual(2f, fighter.Take(HitZone.Glove, 10f), 0.001f);
            Assert.AreEqual(81f, fighter.Health, 0.001f);
            Assert.AreEqual(92f, fighter.Stamina, 0.001f);
        }

        [Test]
        public void HealthStopsAtZero()
        {
            var fighter = new Fighter();
            Assert.AreEqual(100f, fighter.Take(HitZone.Head, 500f), 0.001f);
            Assert.AreEqual(0f, fighter.Health);
            Assert.IsTrue(fighter.Down);
        }

        [Test]
        public void NothingHurtsABoxerWhoIsDown()
        {
            var fighter = new Fighter();
            fighter.Take(HitZone.Head, 100f);
            Assert.AreEqual(0f, fighter.Take(HitZone.Body, 10f));
            Assert.AreEqual(100f, fighter.Stamina);
        }

        [Test]
        public void NoRecoveryRightAfterPunch()
        {
            var fighter = new Fighter();
            fighter.Throw(1f);
            fighter.Tick(0.5f);
            Assert.AreEqual(90f, fighter.Stamina, 0.001f);
            fighter.Tick(0.6f);
            Assert.AreEqual(94.5f, fighter.Stamina, 0.01f);
        }

        [Test]
        public void GuardingSlowsRecovery()
        {
            var fighter = new Fighter();
            fighter.Throw(1f);
            fighter.Tick(3f, 0f);
            Assert.AreEqual(90f, fighter.Stamina, 0.001f);
            fighter.Tick(1f, 0.5f);
            Assert.AreEqual(94.5f, fighter.Stamina, 0.001f);
        }

        [Test]
        public void MovingCostsStamina()
        {
            var fighter = new Fighter();
            fighter.Moved(2f);
            Assert.AreEqual(94f, fighter.Stamina, 0.001f);
        }

        [Test]
        public void GetUpGives40()
        {
            var fighter = new Fighter();
            fighter.Take(HitZone.Head, 100f);
            fighter.GetUp();
            Assert.AreEqual(40f, fighter.Health);
            Assert.IsFalse(fighter.Down);
        }

        [Test]
        public void RestGivesFullStaminaAnd15HealthUpTo100()
        {
            Fighter fighter = Exhausted();
            fighter.Take(HitZone.Head, 50f);
            fighter.Rest();
            Assert.AreEqual(65f, fighter.Health, 0.001f);
            Assert.AreEqual(100f, fighter.Stamina, 0.001f);
            for (int i = 0; i < 5; i++) fighter.Rest();
            Assert.AreEqual(100f, fighter.Health, 0.001f);
        }
    }

    public class PunchReaderTests
    {
        const float Frame = 1f / 72f;

        static int Starts(ref PunchReader reader, float speed, float away, int frames)
        {
            int starts = 0;
            for (int i = 0; i < frames; i++) if (reader.Update(speed, away, Frame)) starts++;
            return starts;
        }

        [Test]
        public void SlowTouchIsNoPunch()
        {
            var reader = new PunchReader();
            Assert.AreEqual(0, Starts(ref reader, 1.2f, 1.2f, 60));
            Assert.IsFalse(reader.Live);
        }

        [Test]
        public void FastPunchStartsOnce()
        {
            var reader = new PunchReader();
            Assert.AreEqual(1, Starts(ref reader, 5f, 4f, 15));
            Assert.IsTrue(reader.Live);
        }

        [Test]
        public void PullingBackIsNoPunch()
        {
            var reader = new PunchReader();
            Assert.AreEqual(0, Starts(ref reader, 5f, -4f, 15));
        }

        [Test]
        public void LandsOnlyOnce()
        {
            var reader = new PunchReader();
            Starts(ref reader, 5f, 4f, 5);
            reader.Landed();
            Assert.IsFalse(reader.Live);
            Assert.AreEqual(0, Starts(ref reader, 5f, 4f, 40));
            Starts(ref reader, 0.3f, 0f, 2);
            Assert.AreEqual(1, Starts(ref reader, 5f, 4f, 5));
        }

        [Test]
        public void EndsWhenTheHandStops()
        {
            var reader = new PunchReader();
            Starts(ref reader, 5f, 4f, 5);
            reader.Update(0.2f, 0f, Frame);
            Assert.IsFalse(reader.Live);
            Assert.IsTrue(reader.JustMissed);
            reader.Update(0.2f, 0f, Frame);
            Assert.IsFalse(reader.JustMissed);
        }

        [TestCase(6f, 1f)]
        [TestCase(3.75f, 0.5f)]
        [TestCase(12f, 1f)]
        public void PowerFollowsPeak(float speed, float power)
        {
            var reader = new PunchReader();
            reader.Update(speed, speed, Frame);
            reader.Update(2f, 2f, Frame);
            Assert.AreEqual(power, reader.Power, 0.001f);
        }

        [Test]
        public void TrackingJumpIgnored()
        {
            var reader = new PunchReader();
            Assert.IsFalse(reader.Update(40f, 40f, Frame));
            reader.Update(3.75f, 3f, Frame);
            reader.Update(40f, 40f, Frame);
            Assert.AreEqual(0.5f, reader.Power, 0.001f);
        }

        [Test]
        public void LongFrameDoesNotCrash()
        {
            var reader = new PunchReader();
            reader.Update(5f, 5f, 2f);
            reader.Update(5f, 5f, 2f);
            Assert.IsFalse(reader.Live);
            Assert.IsFalse(reader.Update(5f, 5f, 0f));
        }
    }
}

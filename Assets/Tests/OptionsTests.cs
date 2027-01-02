using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class OptionsTests
    {
        [Test]
        public void ValuesOutOfRangeAreCorrected()
        {
            var options = new Options { RoundMinutes = 99, Quality = -4, HitFlash = 7, Master = 250, Crowd = -10 };
            Assert.AreEqual(3, options.RoundMinutes);
            Assert.AreEqual(0, options.Quality);
            Assert.AreEqual(2, options.HitFlash);
            Assert.AreEqual(100, options.Master);
            Assert.AreEqual(0, options.Crowd);
        }

        [Test]
        public void OnlyARealChangeIsReported()
        {
            var options = new Options();
            int changes = 0;
            options.Changed += () => changes++;
            options.Master = options.Master;
            options.KeyHints = options.KeyHints;
            Assert.AreEqual(0, changes);
            options.Master -= 10;
            options.KeyHints = false;
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void ChoicesGoRound()
        {
            Assert.AreEqual(1, Options.Step(3, 1, 1, 3));
            Assert.AreEqual(3, Options.Step(1, -1, 1, 3));
            Assert.AreEqual(2, Options.Step(1, 1, 1, 3));
        }

        [Test]
        public void FlashCanBeSwitchedOff()
        {
            Assert.AreEqual(0f, new Options { HitFlash = 0 }.FlashStrength);
            Assert.AreEqual(1f, new Options().FlashStrength);
        }
    }
}

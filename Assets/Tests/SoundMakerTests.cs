using System;
using System.Linq;
using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class SoundMakerTests
    {
        [Test]
        public void EverySoundIsHeardAndNeverTooLoud()
        {
            foreach (float[] sound in new[] { SoundMaker.Tick(), SoundMaker.Select(), SoundMaker.Bell(1), SoundMaker.Bell(3), SoundMaker.Punch(1), SoundMaker.Block(1), SoundMaker.Crowd(2f, 1) })
            {
                float loudest = sound.Max(Math.Abs);
                Assert.Greater(loudest, 0.1f);
                Assert.LessOrEqual(loudest, 1f);
            }
        }

        [Test]
        public void ShortSoundsStartAndEndInSilence()
        {
            foreach (float[] sound in new[] { SoundMaker.Tick(), SoundMaker.Select(), SoundMaker.Bell(3), SoundMaker.Punch(1), SoundMaker.Block(1) })
            {
                Assert.AreEqual(0f, sound[0], 0.001f);
                Assert.AreEqual(0f, sound[sound.Length - 1], 0.001f);
            }
        }

        [Test]
        public void TheCrowdLoopsWithoutAClick()
        {
            float[] crowd = SoundMaker.Crowd(2f, 1);
            float biggestStep = 0f;
            for (int i = 1; i < crowd.Length; i++) biggestStep = Math.Max(biggestStep, Math.Abs(crowd[i] - crowd[i - 1]));
            Assert.LessOrEqual(Math.Abs(crowd[0] - crowd[crowd.Length - 1]), biggestStep);
        }
    }
}

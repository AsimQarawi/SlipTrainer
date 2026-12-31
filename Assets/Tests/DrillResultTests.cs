using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class DrillResultTests
    {
        static List<Attempt> Attempts(int clean, int missed) =>
            Enumerable.Repeat(new Attempt(PunchType.Jab, Dodge.SlipRight, 0.5f), clean)
                .Concat(Enumerable.Repeat(new Attempt(PunchType.Cross, Dodge.None, 0f), missed)).ToList();

        [Test]
        public void StreaksCountCleanDodgesInARow()
        {
            List<Attempt> attempts = Attempts(3, 1);
            attempts.AddRange(Attempts(2, 0));
            Assert.AreEqual(3, new DrillResult(attempts).BestStreak);
            Assert.AreEqual(2, DrillResult.CurrentStreak(attempts));
            Assert.AreEqual(0, DrillResult.CurrentStreak(Attempts(3, 1)));
            Assert.AreEqual(0, DrillResult.CurrentStreak(new List<Attempt>()));
        }

        [Test]
        public void ScoreIsBrokenDownByPunch()
        {
            IReadOnlyList<PunchScore> scores = new DrillResult(Attempts(17, 3)).ByPunch;
            Assert.AreEqual(5, scores.Count);
            Assert.AreEqual((17, 17), (scores[0].Clean, scores[0].Total));
            Assert.AreEqual((0, 3), (scores[1].Clean, scores[1].Total));
            Assert.AreEqual((0, 0), (scores[2].Clean, scores[2].Total));
        }
    }
}

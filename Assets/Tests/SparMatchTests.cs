using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class SparMatchTests
    {
        static SparMatch Started()
        {
            var match = new SparMatch(7);
            Run(match, SparMatch.ReadySeconds + 0.1f);
            Assert.AreEqual(SparPhase.Fighting, match.Phase);
            return match;
        }

        static void Run(SparMatch match, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f) match.Tick(0.1f);
        }

        static void FinishRound(SparMatch match)
        {
            while (match.Phase == SparPhase.Fighting) match.Tick(0.1f);
            while (match.Phase == SparPhase.Rest) match.Tick(0.1f);
        }

        [Test]
        public void ThreeRoundsThenPoints()
        {
            SparMatch match = Started();
            for (int round = 1; round <= 3; round++)
            {
                Assert.AreEqual(round, match.Round);
                match.Hit(true, 5f);
                FinishRound(match);
            }
            Assert.AreEqual(SparPhase.Over, match.Phase);
            Assert.AreEqual(SparEnding.Points, match.Ending);
            Assert.AreEqual(SparWinner.Player, match.Winner);
            Assert.AreEqual(3, match.Cards.Count);
        }

        [Test]
        public void MoreDamageWins10To9()
        {
            SparMatch match = Started();
            match.Hit(true, 5f);
            match.Hit(false, 6f);
            FinishRound(match);
            Assert.AreEqual(new ScoreCard(9, 10), match.Cards[0]);
        }

        [Test]
        public void EqualDamageIs10All()
        {
            SparMatch match = Started();
            FinishRound(match);
            Assert.AreEqual(new ScoreCard(10, 10), match.Cards[0]);
            FinishRound(match);
            FinishRound(match);
            Assert.AreEqual(SparWinner.Draw, match.Winner);
        }

        [Test]
        public void KnockdownCostsAPoint()
        {
            SparMatch match = Started();
            match.Hit(true, 100f);
            match.KnockDown(false);
            Run(match, 8f);
            FinishRound(match);
            Assert.AreEqual(new ScoreCard(10, 8), match.Cards[0]);
        }

        [Test]
        public void ClockStopsInCount()
        {
            SparMatch match = Started();
            match.KnockDown(false);
            float clock = match.Clock;
            Run(match, 5f);
            Assert.AreEqual(SparPhase.Count, match.Phase);
            Assert.AreEqual(clock, match.Clock);
            Assert.AreEqual(5, match.Count);
        }

        [Test]
        public void OpponentGetsUpAtTheirCount()
        {
            SparMatch match = Started();
            match.KnockDown(false);
            Run(match, 6.5f);
            Assert.AreEqual(SparPhase.Count, match.Phase);
            Run(match, 1f);
            Assert.AreEqual(SparPhase.Fighting, match.Phase);
        }

        [Test]
        public void RiseAfter10Then15Presses()
        {
            SparMatch match = Started();
            foreach (int presses in new[] { 10, 15 })
            {
                match.KnockDown(true);
                for (int i = 0; i < presses - 1; i++) match.PressToRise();
                Assert.AreEqual(1, match.PressesLeft);
                Assert.AreEqual(SparPhase.Count, match.Phase);
                match.PressToRise();
                Assert.AreEqual(SparPhase.Fighting, match.Phase);
            }
        }

        [Test]
        public void CountOf10Ends()
        {
            SparMatch match = Started();
            match.KnockDown(true);
            Run(match, 10.2f);
            Assert.AreEqual(SparPhase.Over, match.Phase);
            Assert.AreEqual(SparWinner.Opponent, match.Winner);
            Assert.AreEqual(SparEnding.Knockout, match.Ending);
        }

        [Test]
        public void ThirdKnockdownEnds()
        {
            SparMatch match = Started();
            for (int i = 0; i < 2; i++)
            {
                match.KnockDown(false);
                Run(match, 8f);
            }
            Assert.AreEqual(SparPhase.Fighting, match.Phase);
            match.KnockDown(false);
            Assert.AreEqual(SparPhase.Over, match.Phase);
            Assert.AreEqual(SparWinner.Player, match.Winner);
        }

        [Test]
        public void HitsOutsideFightingIgnored()
        {
            var match = new SparMatch(7);
            match.Hit(false, 50f);
            match.KnockDown(true);
            Assert.AreEqual(SparPhase.Ready, match.Phase);
            match.PressToRise();
            Run(match, SparMatch.ReadySeconds + 0.1f);
            FinishRound(match);
            Assert.AreEqual(new ScoreCard(10, 10), match.Cards[0]);
        }

        [Test]
        public void OnlyTheFirstToFallIsCounted()
        {
            SparMatch match = Started();
            match.KnockDown(true);
            match.KnockDown(false);
            Assert.IsTrue(match.PlayerDown);
            Assert.AreEqual(10, match.PressesLeft);
        }

        [Test]
        public void LongFrameDoesNotSkipARound()
        {
            SparMatch match = Started();
            match.Tick(500f);
            Assert.AreEqual(SparPhase.Rest, match.Phase);
            match.Tick(500f);
            Assert.AreEqual(SparPhase.Fighting, match.Phase);
            Assert.AreEqual(2, match.Round);
        }
    
        [Test]
        public void AShorterRoundEndsSooner()
        {
            var match = new SparMatch(7, 60f);
            Run(match, SparMatch.ReadySeconds + 0.1f);
            Run(match, 55f);
            Assert.AreEqual(SparPhase.Fighting, match.Phase);
            Run(match, 6f);
            Assert.AreEqual(SparPhase.Rest, match.Phase);
        }
    }
}

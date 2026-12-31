using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SlipTrainer.Tests
{
    public class DrillTests
    {
        const float Frame = 1f / 60f;

        static readonly Combo[] OneOfEach = PunchBook.All.Select(p => new Combo(p)).ToArray();

        static Drill Practice(int level = 0) => Drill.Practice(Levels.All[level], OneOfEach, new Random(7));

        static void TickUntil(Drill drill, DrillPhase phase)
        {
            for (int i = 0; i < 2000 && drill.Phase != phase; i++) drill.Tick(Frame);
            Assert.AreEqual(phase, drill.Phase);
        }

        static Dodge WrongFor(PunchType p) =>
            PunchBook.AnswerTo(p) == Dodge.SlipLeft ? Dodge.SlipRight : Dodge.SlipLeft;

        static List<Attempt> Attempts(int clean, int missed) =>
            Enumerable.Repeat(new Attempt(PunchType.Jab, Dodge.SlipRight, 0.5f), clean)
                .Concat(Enumerable.Repeat(new Attempt(PunchType.Cross, Dodge.None, 0f), missed)).ToList();

        [TestCase(PunchType.Jab, Dodge.SlipRight)]
        [TestCase(PunchType.Cross, Dodge.SlipLeft)]
        [TestCase(PunchType.LeftHook, Dodge.RollUnder)]
        [TestCase(PunchType.RightHook, Dodge.RollUnder)]
        [TestCase(PunchType.Uppercut, Dodge.LeanBack)]
        public void EachPunchHasItsEscape(PunchType punch, Dodge escape) =>
            Assert.AreEqual(escape, PunchBook.AnswerTo(punch));

        [Test]
        public void SpeedsMatchTheDesign() => CollectionAssert.AreEqual(
            new[] { 1.5f, 1.0f, 0.7f, 0.45f }, Levels.All.Select(l => l.ReactionWindow));

        [Test]
        public void PracticeFollowsTheBoxersFavourites()
        {
            var hooks = new[] { new Combo(PunchType.LeftHook, PunchType.RightHook), new Combo(PunchType.LeftHook) };
            var counts = Deck(Drill.Practice(Levels.All[0], hooks, new Random(7)));
            Assert.AreEqual(2, counts[PunchType.Jab]);
            Assert.AreEqual(2, counts[PunchType.Uppercut]);
            Assert.AreEqual(9, counts[PunchType.LeftHook]);
            Assert.AreEqual(5, counts[PunchType.RightHook]);
        }

        [Test]
        public void ALongListOfCombosStillGivesTwentyPunches()
        {
            var many = Enumerable.Repeat(new Combo(PunchType.Jab, PunchType.Cross, PunchType.Uppercut), 40).ToList();
            var counts = Deck(Drill.Practice(Levels.All[0], many, new Random(7)));
            Assert.AreEqual(Levels.PunchesPerRound, counts.Values.Sum());
            Assert.GreaterOrEqual(counts.Values.Min(), 2);
        }

        static Dictionary<PunchType, int> Deck(Drill drill)
        {
            while (drill.Phase != DrillPhase.Finished) drill.Tick(0.1f);
            return drill.Attempts.GroupBy(a => a.Punch).ToDictionary(g => g.Key, g => g.Count());
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void PunchLandsAfterTheLevelsWindow(int level)
        {
            var drill = Practice(level);
            TickUntil(drill, DrillPhase.Punching);
            float t = 0;
            while (drill.Phase == DrillPhase.Punching) { drill.Tick(0.001f); t += 0.001f; }
            Assert.AreEqual(Levels.All[level].ReactionWindow, t, 0.005f);
            Assert.AreEqual(Outcome.TooLate, drill.Attempts.Single().Outcome);
        }

        [Test]
        public void PracticeThrowsTwentyPunchesFourOfEach()
        {
            var drill = Practice();
            while (drill.Phase != DrillPhase.Finished)
            {
                if (drill.Phase == DrillPhase.Punching) drill.Press(PunchBook.AnswerTo(drill.Current));
                drill.Tick(Frame);
            }
            Assert.AreEqual(20, drill.Attempts.Count);
            Assert.IsTrue(drill.Attempts.All(a => a.Outcome == Outcome.Clean));
            foreach (var p in PunchBook.All) Assert.AreEqual(4, drill.Attempts.Count(a => a.Punch == p));
        }

        [Test]
        public void ReactionTimeIsMeasuredFromThePunchStart()
        {
            var drill = Practice();
            TickUntil(drill, DrillPhase.Punching);
            for (int i = 0; i < 30; i++) drill.Tick(0.01f);
            drill.Press(PunchBook.AnswerTo(drill.Current));
            TickUntil(drill, DrillPhase.Recovering);
            Assert.AreEqual(0.3f, drill.Attempts[0].ReactionSeconds, 0.001f);
        }

        [Test]
        public void KeyBeforeThePunchIsIgnored()
        {
            var drill = Practice();
            Assert.IsFalse(drill.Press(PunchBook.AnswerTo(drill.Current)));
            TickUntil(drill, DrillPhase.Punching);
            Assert.AreEqual(Dodge.None, drill.Answer);
        }

        [Test]
        public void OnlyTheFirstKeyCounts()
        {
            var drill = Practice();
            TickUntil(drill, DrillPhase.Punching);
            Assert.IsTrue(drill.Press(WrongFor(drill.Current)));
            Assert.IsFalse(drill.Press(PunchBook.AnswerTo(drill.Current)));
            TickUntil(drill, DrillPhase.Recovering);
            Assert.AreEqual(Outcome.WrongWay, drill.Attempts[0].Outcome);
        }

        [Test]
        public void KeyAfterImpactIsTooLateAndDoesNotCarryOver()
        {
            var drill = Practice();
            TickUntil(drill, DrillPhase.Recovering);
            Assert.IsFalse(drill.Press(PunchBook.AnswerTo(drill.Current)));
            TickUntil(drill, DrillPhase.Punching);
            Assert.AreEqual(Dodge.None, drill.Answer);
            Assert.AreEqual(Outcome.TooLate, drill.Attempts.Single().Outcome);
        }

        [Test]
        public void OneLongFrameNeverSkipsAPunch()
        {
            var drill = Practice();
            drill.Tick(30f);
            Assert.AreEqual(DrillPhase.Punching, drill.Phase);
            Assert.AreEqual(0f, drill.Progress);
        }

        [Test]
        public void LearnWaitsAndLetsYouRetry()
        {
            var drill = Drill.Learn(new Random(7));
            Assert.AreEqual(10, drill.Count);
            TickUntil(drill, DrillPhase.Punching);
            for (int i = 0; i < 1000; i++) drill.Tick(Frame);
            Assert.AreEqual(DrillPhase.Punching, drill.Phase);
            Assert.AreEqual(Drill.LearnHoldPoint, drill.Progress, 0.001f);

            Assert.IsFalse(drill.Press(Dodge.SlipLeft));
            Assert.AreEqual(Dodge.SlipLeft, drill.LearnMistake);
            Assert.IsTrue(drill.Press(Dodge.SlipRight));
            TickUntil(drill, DrillPhase.Recovering);
            Assert.AreEqual(Outcome.Clean, drill.Attempts[0].Outcome);
        }

        [TestCase(15, false)] [TestCase(16, true)]
        public void SixteenOfTwentyPasses(int clean, bool passed) =>
            Assert.AreEqual(passed, new DrillResult(Attempts(clean, 20 - clean)).Passed);

        [Test]
        public void ResultReportsReactionAndMostMissed()
        {
            var result = new DrillResult(Attempts(17, 3));
            Assert.AreEqual(0.5f, result.AverageReaction.Value, 0.001f);
            Assert.AreEqual(PunchType.Cross, result.MostMissed);
            Assert.IsNull(new DrillResult(Attempts(20, 0)).MostMissed);
            Assert.IsNull(new DrillResult(Attempts(0, 20)).AverageReaction);
        }

        [TestCase(0, 0, true, 1)]
        [TestCase(0, 0, false, 0)]
        [TestCase(3, 0, true, 3)]
        [TestCase(3, 3, true, 3)]
        public void UnlockingNeverGoesBackwards(int highest, int played, bool passed, int expected) =>
            Assert.AreEqual(expected, Levels.HighestUnlockedAfter(highest, played, passed));
    }
}

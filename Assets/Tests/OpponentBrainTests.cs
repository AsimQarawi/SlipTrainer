using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Random = System.Random;

namespace SlipTrainer.Tests
{
    public class OpponentBrainTests
    {
        const float Frame = 1f / 30f;
        const int Runs = 200;
        /// <summary>Every boxer file in the project, so a new boxer is tested too.</summary>
        static string[] Everyone => AssetDatabase.FindAssets("t:BoxerCard").Select(AssetDatabase.GUIDToAssetPath).ToArray();

        static SparStyle StyleOf(string file) => AssetDatabase.LoadAssetAtPath<BoxerCard>(file).Style;

        static readonly SparStyle Fast = new SparStyle
        {
            PunchSeconds = 0.5f, RestMin = 0.7f, RestMax = 1.8f, Defence = 1f, CounterShare = 1f,
            Combos = new[] { new Combo(PunchType.Jab, PunchType.Cross), new Combo(PunchType.LeftHook, PunchType.Uppercut, PunchType.LeftHook) },
            Counters = new[] { new Counter(Hand.Left, PunchType.RightHook, PunchType.LeftHook), new Counter(Hand.Right, PunchType.Uppercut) }
        };

        static BrainView View(float distance) => new BrainView
        {
            Distance = distance, OwnReach = 1.1f, PlayerReach = 0.93f, OwnStamina = 100f, RopeDistance = 2f
        };

        /// <summary>Plays a brain against a player who stands still, and lists the time of every punch.</summary>
        static List<float> Play(OpponentBrain brain, SparStyle style, float seconds, float stamina = 100f)
        {
            var punches = new List<float>();
            float distance = 2f, busy = 0f;
            for (float t = 0f; t < seconds; t += Frame)
            {
                BrainView view = View(distance);
                view.OwnStamina = stamina;
                view.OwnPunching = busy > 0f;
                BrainOrder order = brain.Tick(view, Frame);
                busy -= Frame;
                if (order.Action == BrainAction.Punch)
                {
                    Assert.LessOrEqual(distance, view.OwnReach, "punched out of reach");
                    Assert.IsFalse(view.OwnPunching, "punched during a punch");
                    punches.Add(t);
                    busy = style.PunchSeconds + 0.35f;
                }
                distance = Math.Max(0.55f, distance - order.Forward * Frame);
            }
            return punches;
        }

        [Test]
        public void ClosesWhenFar([ValueSource(nameof(Everyone))] string boxer)
        {
            for (int seed = 0; seed < Runs; seed++)
                Assert.Greater(new OpponentBrain(StyleOf(boxer), new Random(seed)).Tick(View(2.5f), Frame).Forward, 0f);
        }

        [Test]
        public void BacksOffWhenTooClose([ValueSource(nameof(Everyone))] string boxer)
        {
            for (int seed = 0; seed < Runs; seed++)
                Assert.Less(new OpponentBrain(StyleOf(boxer), new Random(seed)).Tick(View(0.6f), Frame).Forward, 0f);
        }

        [Test]
        public void AttacksButOnlyWithinReach([ValueSource(nameof(Everyone))] string boxer)
        {
            SparStyle style = StyleOf(boxer);
            for (int seed = 0; seed < Runs; seed++)
                Assert.Greater(Play(new OpponentBrain(style, new Random(seed)), style, 20f).Count, 2);
        }

        [Test]
        public void CombinationLengthsStayInStyle([ValueSource(nameof(Everyone))] string boxer)
        {
            SparStyle style = StyleOf(boxer);
            int longest = 1;
            for (int seed = 0; seed < Runs; seed++)
            {
                List<float> punches = Play(new OpponentBrain(style, new Random(seed)), style, 20f);
                int run = 1;
                for (int i = 1; i < punches.Count; i++)
                {
                    run = punches[i] - punches[i - 1] < style.PunchSeconds + 0.35f + style.RestMin * 0.9f ? run + 1 : 1;
                    longest = Math.Max(longest, run);
                }
            }
            Assert.AreEqual(style.Combos.Max(c => c.Punches.Length), longest);
        }

        [Test]
        public void TiredOpponentRests()
        {
            SparStyle style = Fast;
            var brain = new OpponentBrain(style, new Random(1));
            Assert.AreEqual(0, Play(brain, style, 10f, 20f).Count);
            Assert.AreEqual(0, Play(brain, style, 10f, 40f).Count, "should wait for 45");
            Assert.Greater(Play(brain, style, 10f, 50f).Count, 0);
        }

        [Test]
        public void ReactsOncePerPunch([ValueSource(nameof(Everyone))] string boxer)
        {
            SparStyle style = StyleOf(boxer);
            int reacted = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                var brain = new OpponentBrain(style, new Random(seed));
                BrainView view = View(1.1f);
                brain.Tick(view, Frame);
                view.PlayerPunching = true;
                bool any = false;
                for (int i = 0; i < 8; i++)
                {
                    BrainAction action = brain.Tick(view, Frame).Action;
                    any |= action == BrainAction.Block || action == BrainAction.Slip;
                }
                if (any) reacted++;
            }
            Assert.AreEqual(style.Defence, reacted / 1000f, 0.08f);
        }

        [Test]
        public void CountersFollowTheStyle([ValueSource(nameof(Everyone))] string boxer)
        {
            SparStyle style = StyleOf(boxer);
            int defended = 0, countered = 0;
            for (int seed = 0; seed < 2000; seed++)
            {
                var brain = new OpponentBrain(style, new Random(seed));
                BrainView view = View(1.1f);
                view.PlayerPunching = true;
                BrainAction first = brain.Tick(view, Frame).Action;
                if (first != BrainAction.Block && first != BrainAction.Slip) continue;
                defended++;
                view.PlayerPunching = false;
                for (float t = 0f; t < 0.65f; t += Frame)
                    if (brain.Tick(view, Frame).Action == BrainAction.Punch) { countered++; break; }
            }
            Assert.AreEqual(style.CounterShare, (float)countered / defended, 0.08f);
        }

        [Test]
        public void LeavesTheRopes([ValueSource(nameof(Everyone))] string boxer)
        {
            for (int seed = 0; seed < Runs; seed++)
                foreach (float side in new[] { -1f, 1f })
                {
                    BrainView view = View(1.1f);
                    view.RopeDistance = 0.2f;
                    view.CentreSide = side;
                    Assert.Greater(new OpponentBrain(StyleOf(boxer), new Random(seed)).Tick(view, Frame).Side * side, 0f);
                }
        }

        /// <summary>The punches a brain throws against a player who does nothing.</summary>
        static List<PunchType> Thrown(OpponentBrain brain, int count)
        {
            var punches = new List<PunchType>();
            for (int i = 0; i < 20000 && punches.Count < count; i++)
            {
                BrainOrder order = brain.Tick(View(1f), Frame);
                if (order.Action == BrainAction.Punch) punches.Add(order.Punch);
            }
            return punches;
        }

        [Test]
        public void CombosAreThrownInOrder()
        {
            for (int seed = 0; seed < Runs; seed++)
            {
                var brain = new OpponentBrain(Fast, new Random(seed));
                PunchType first = Thrown(brain, 1)[0];
                PunchType[] combo = Fast.Combos.First(c => c.Punches[0] == first).Punches;
                CollectionAssert.AreEqual(combo.Skip(1), Thrown(brain, combo.Length - 1));
            }
        }

        [TestCase(Hand.Left, PunchType.RightHook, PunchType.LeftHook)]
        [TestCase(Hand.Right, PunchType.Uppercut)]
        public void TheCounterFitsThePlayersHand(Hand hand, params PunchType[] expected)
        {
            for (int seed = 0; seed < Runs; seed++)
            {
                var brain = new OpponentBrain(Fast, new Random(seed));
                BrainView view = View(1f);
                view.PlayerPunching = true;
                view.PlayerHand = hand;
                brain.Tick(view, Frame);
                CollectionAssert.AreEqual(expected, Thrown(brain, expected.Length));
            }
        }

        [Test]
        public void WithoutCountersOnePunchComesBack()
        {
            var plain = new SparStyle { Defence = 1f, CounterShare = 1f, RestMin = 50f, RestMax = 60f, Combos = new[] { new Combo(PunchType.Cross, PunchType.Jab) } };
            var brain = new OpponentBrain(plain, new Random(1));
            BrainView view = View(1f);
            view.PlayerPunching = true;
            brain.Tick(view, Frame);
            int punches = 0;
            for (float t = 0f; t < 10f; t += Frame)
                if (brain.Tick(View(1f), Frame).Action == BrainAction.Punch) punches++;
            Assert.AreEqual(1, punches);
        }

        [Test]
        public void APressureFighterStandsCloser()
        {
            float Settle(float gap)
            {
                var brain = new OpponentBrain(new SparStyle { Gap = gap, RestMin = 90f, RestMax = 99f }, new Random(1));
                float distance = 2f;
                for (float t = 0f; t < 10f; t += Frame) distance -= brain.Tick(View(distance), Frame).Forward * Frame;
                return distance;
            }
            Assert.AreEqual(1.08f, Settle(0.15f), 0.08f);
            Assert.AreEqual(0.73f, Settle(-0.2f), 0.08f);
            Assert.AreEqual(0.7f, Settle(-2f), 0.08f, "never nose to nose");
        }

        [Test]
        public void EmptyCombosAreLeftOut()
        {
            var style = new SparStyle { Combos = new[] { new Combo(), new Combo(new PunchType[0]), null }, Counters = new[] { null, new Counter(Hand.Left) } };
            Assert.AreEqual(1, style.Combos.Count);
            Assert.AreEqual(0, style.Counters.Count);
            Assert.AreEqual(1, new SparStyle { Combos = null }.Combos.Count);
        }
    }
}

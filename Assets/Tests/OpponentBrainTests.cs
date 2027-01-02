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

        /// <summary>One bout as the game plays it: the ring is round the middle, and the player walks around, near and far.</summary>
        static IEnumerable<(BrainView view, BrainOrder order, float x, float z)> Bout(string boxer, int seed, float seconds, bool corner = false)
        {
            SparStyle style = StyleOf(boxer);
            var random = new Random(seed);
            var brain = new OpponentBrain(style, new Random(seed + 5000));
            float x = corner ? RingBounds.Edge : 0f, z = corner ? RingBounds.Edge : 0.8f, playerX = 0f, playerZ = -0.8f, busy = 0f, drift = 0.5f, likes = 1.2f;
            for (float t = 0f; t < seconds; t += Frame)
            {
                float toX = playerX - x, toZ = playerZ - z, distance = Math.Max(0.01f, (float)Math.Sqrt(toX * toX + toZ * toZ));
                float aheadX = toX / distance, aheadZ = toZ / distance, sideX = aheadZ, sideZ = -aheadX;
                if (random.NextDouble() < 0.02) { drift = (float)random.NextDouble() * 1.6f - 0.8f; likes = 0.9f + 0.6f * (float)random.NextDouble(); }
                BrainView view = View(distance);
                view.RopeDistance = RingBounds.Edge - Math.Max(Math.Abs(x), Math.Abs(z));
                view.CentreSide = -x * sideX - z * sideZ;
                view.PlayerPunching = random.NextDouble() < 0.1;
                view.PlayerSide = drift;
                view.OwnPunching = busy > 0f;
                BrainOrder order = brain.Tick(view, Frame);
                busy -= Frame;
                if (order.Action == BrainAction.Punch) busy = style.PunchSeconds + 0.35f;
                (x, z) = RingBounds.Keep(x + (aheadX * order.Forward + sideX * order.Side) * Frame, z + (aheadZ * order.Forward + sideZ * order.Side) * Frame, playerX, playerZ);
                float chase = distance > likes ? 0.5f : -0.3f;
                playerX = Math.Max(-RingBounds.Edge, Math.Min(RingBounds.Edge, playerX + (sideX * drift - aheadX * chase) * Frame));
                playerZ = Math.Max(-RingBounds.Edge, Math.Min(RingBounds.Edge, playerZ + (sideZ * drift - aheadZ * chase) * Frame));
                yield return (view, order, x, z);
            }
        }

        static HashSet<Footwork> StepsOf(string boxer) =>
            new HashSet<Footwork>(Enumerable.Range(0, 30).SelectMany(seed => Bout(boxer, seed, 30f)).Select(moment => moment.order.Feet));

        [Test]
        public void OnlySkilledBoxersKnowTheCleverSteps([ValueSource(nameof(Everyone))] string boxer)
        {
            HashSet<Footwork> steps = StepsOf(boxer);
            SparStyle style = StyleOf(boxer);
            foreach (Footwork clever in new[] { Footwork.QuickStep, Footwork.Pivot })
                Assert.AreEqual(style.Skill >= 0.6f, steps.Contains(clever), clever.ToString());
            // Someone who only throws single punches has no combo to step away after.
            bool combos = style.Combos.Any(c => c.Punches.Length > 1) || style.Counters.Any(c => c.Punches.Length > 1);
            Assert.AreEqual(style.Skill >= 0.6f && combos, steps.Contains(Footwork.AngleStep), "AngleStep");
        }

        [Test]
        public void OnlyTheHammerCutsOffTheRing([ValueSource(nameof(Everyone))] string boxer) =>
            Assert.AreEqual(boxer.EndsWith("/Hammer.asset"), StepsOf(boxer).Contains(Footwork.CutOff));

        [Test]
        public void CuttingOffGoesTheWayThePlayerGoes([Values(-1f, 1f)] float way)
        {
            var brain = new OpponentBrain(new SparStyle { Skill = 1f, Gap = -0.2f, RestMin = 90f, RestMax = 99f }, new Random(1));
            BrainView view = View(1f);
            view.PlayerSide = way * 0.5f;
            BrainOrder order = brain.Tick(view, Frame);
            Assert.AreEqual(Footwork.CutOff, order.Feet);
            Assert.Greater(order.Side * way, 0f);
        }

        [Test]
        public void OnlyBeginnersStumbleAndThenTheyAreOpen([ValueSource(nameof(Everyone))] string boxer)
        {
            int stumbles = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                float length = 0f, since = 99f;
                foreach ((BrainView _, BrainOrder order, float _, float _) in Bout(boxer, seed, 30f))
                {
                    if (order.Feet == Footwork.Stumble)
                    {
                        if (length == 0f) { stumbles++; Assert.Greater(since, 5.9f, "stumbled again too soon"); }
                        length += Frame;
                        since = 0f;
                        Assert.AreEqual(BrainAction.Move, order.Action);
                        continue;
                    }
                    if (length > 0f) Assert.AreEqual(0.5f, length, 0.05f);
                    length = 0f;
                    since += Frame;
                }
            }
            Assert.AreEqual(StyleOf(boxer).Skill < 0.3f, stumbles > 0, stumbles + " stumbles");
        }

        [Test]
        public void SkilledBoxersCircleAwayFromTheRightHand()
        {
            float Away(float skill)
            {
                int away = 0;
                for (int seed = 0; seed < 2000; seed++)
                    if (new OpponentBrain(new SparStyle { Skill = skill, RestMin = 90f, RestMax = 99f }, new Random(seed)).Tick(View(1.1f), Frame).Side > 0f) away++;
                return away / 2000f;
            }
            Assert.AreEqual(0.5f, Away(0f), 0.05f);
            Assert.AreEqual(0.65f, Away(0.59f), 0.05f);
        }

        [Test]
        public void APivotIsShort([ValueSource(nameof(Everyone))] string boxer)
        {
            for (int seed = 0; seed < 30; seed++)
            {
                float moved = 0f;
                foreach ((BrainView _, BrainOrder order, float _, float _) in Bout(boxer, seed, 30f))
                {
                    moved = order.Feet == Footwork.Pivot ? moved + Math.Abs(order.Side) * Frame : 0f;
                    Assert.LessOrEqual(moved, 0.31f);
                }
            }
        }

        [Test]
        public void NobodyRunsOrLeavesTheRing([ValueSource(nameof(Everyone))] string boxer)
        {
            float fastest = StyleOf(boxer).Speed * 1.5f + 0.001f;
            for (int seed = 0; seed < Runs; seed++)
                foreach ((BrainView _, BrainOrder order, float x, float z) in Bout(boxer, seed, 30f, seed % 2 == 0))
                {
                    if (order.Forward * order.Forward + order.Side * order.Side > fastest * fastest) Assert.Fail(order.Feet + " is too fast");
                    if (!(Math.Abs(x) <= RingBounds.Edge && Math.Abs(z) <= RingBounds.Edge)) Assert.Fail("left the ring in " + order.Feet);
                }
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

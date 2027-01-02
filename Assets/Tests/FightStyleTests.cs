using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SlipTrainer.Tests
{
    public class FightStyleTests
    {
        const float Frame = 1f / 60f;

        static BoxerCard Card(string name) => AssetDatabase.LoadAssetAtPath<BoxerCard>("Assets/Boxers/" + name + ".asset");

        [Test]
        public void SettingsOutsideTheRangeAreLimited()
        {
            var style = new FightStyle(5f, -2f, GuardStyle.Basic);
            Assert.AreEqual(1f, style.Skill);
            Assert.AreEqual(0f, style.Energy);
            Assert.AreEqual(0f, new FightStyle(float.NaN, 0f, GuardStyle.Basic).Skill);
        }

        [Test]
        public void ANewBoxerIsInTheMiddle()
        {
            var card = UnityEngine.ScriptableObject.CreateInstance<BoxerCard>();
            Assert.AreEqual(0.5f, card.skill);
            Assert.AreEqual(0.5f, card.energy);
            Assert.AreEqual(GuardStyle.Basic, card.guard);
            UnityEngine.Object.DestroyImmediate(card);
        }

        [TestCase("Coach", 0.6f, 0.1f, GuardStyle.Basic)]
        [TestCase("Amateur", 0.03f, 0.9f, GuardStyle.Basic)]
        [TestCase("Brawler", 0.35f, 0.4f, GuardStyle.High)]
        [TestCase("Outboxer", 0.75f, 0.7f, GuardStyle.Long)]
        [TestCase("Pro", 1f, 0.5f, GuardStyle.Philly)]
        [TestCase("Hammer", 0.9f, 0.6f, GuardStyle.PeekABoo)]
        public void EachBoxerHasTheirStyle(string name, float skill, float energy, GuardStyle guard)
        {
            BoxerCard card = Card(name);
            Assert.AreEqual(skill, card.skill, 0.0001f);
            Assert.AreEqual(energy, card.energy, 0.0001f);
            Assert.AreEqual(guard, card.guard);
            Assert.AreEqual(guard, card.Look.Guard);
            Assert.AreEqual(skill, card.Style.Skill, 0.0001f);
        }

        [Test]
        public void SkillChangesTheStance()
        {
            FightStyle low = new FightStyle(0f, 0.5f, GuardStyle.Basic), high = new FightStyle(1f, 0.5f, GuardStyle.Basic);
            Assert.AreEqual(36f, high.Turn, 0.01f);
            Assert.AreEqual(50f, new FightStyle(1f, 0.5f, GuardStyle.Philly).Turn, 0.01f);
            Assert.Less(low.Turn, 5f);
            Assert.AreEqual(0.12f, high.Knee, 0.01f);
            Assert.AreEqual(0.13f, high.LeftHand.Y - low.LeftHand.Y, 0.001f);
            Assert.Greater(high.FrontFoot.X - high.BackFoot.X, 2f * (low.FrontFoot.X - low.BackFoot.X));
            Assert.Greater(high.BackFoot.Z - high.FrontFoot.Z, 2f * (low.BackFoot.Z - low.FrontFoot.Z));
        }

        [Test]
        public void TiredHandsSink()
        {
            FightStyle low = new FightStyle(0f, 0.5f, GuardStyle.Basic), high = new FightStyle(1f, 0.5f, GuardStyle.Basic);
            Assert.AreEqual(0f, low.Sink(50f));
            Assert.AreEqual(0f, low.Sink(100f));
            Assert.AreEqual(0.12f, low.Sink(0f), 0.0001f);
            Assert.AreEqual(0.03f, high.Sink(0f), 0.0001f);
        }

        static float Furthest(float skill)
        {
            var motion = new IdleMotion(new FightStyle(skill, 0.5f, GuardStyle.Basic), 4);
            float furthest = 0f;
            for (float t = 0f; t < 60f; t += Frame)
            {
                motion.Tick(Frame);
                foreach (Spot at in new[] { motion.LeftDrift, motion.RightDrift }) furthest = Math.Max(furthest, (float)Math.Sqrt(at.X * at.X + at.Y * at.Y + at.Z * at.Z));
            }
            return furthest;
        }

        [Test]
        public void HigherSkillGivesASteadierGuard()
        {
            float[] far = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }.Select(Furthest).ToArray();
            Assert.That(far[0], NUnit.Framework.Is.InRange(0.04f, 0.0701f));
            Assert.Less(far[4], 0.01f);
            for (int i = 1; i < far.Length; i++) Assert.Less(far[i], far[i - 1]);
        }

        [Test]
        public void ABeginnerBouncesEvenlyAndAProDoesNot()
        {
            // The time between two bounces, over a minute.
            float Uneven(float skill)
            {
                var motion = new IdleMotion(new FightStyle(skill, 0.8f, GuardStyle.Basic), 2);
                var gaps = new List<float>();
                float before = 0f, older = 0f, last = -1f;
                for (float t = 0f; t < 60f; t += Frame)
                {
                    motion.Tick(Frame);
                    if (before > older && before >= motion.Hop) { if (last >= 0f) gaps.Add(t - last); last = t; }
                    older = before;
                    before = motion.Hop;
                }
                return gaps.Max() - gaps.Min();
            }
            Assert.Less(Uneven(0f), 0.05f);
            Assert.Greater(Uneven(1f), 0.2f);
        }

        [Test]
        public void IdleMovesSmoothly([Values] GuardStyle guard, [Values(0f, 0.5f, 1f)] float skill)
        {
            var motion = new IdleMotion(new FightStyle(skill, 1f, guard), 9);
            float sway = motion.Sway, hop = motion.Hop;
            for (float t = 0f; t < 60f; t += Frame)
            {
                motion.Tick(Frame, t < 30f ? 100f : 20f);
                Assert.Less(Math.Abs(motion.Sway - sway), 1.5f);
                Assert.Less(Math.Abs(motion.Hop - hop), 0.01f);
                sway = motion.Sway;
                hop = motion.Hop;
            }
        }

        [Test]
        public void IdleAllocatesNothing()
        {
            var motion = new IdleMotion(new FightStyle(0.5f, 0.5f, GuardStyle.Basic), 1);
            Assert.That(() => { motion.Tick(Frame, 40f); }, Is.Not.AllocatingGCMemory());
        }
    }
}

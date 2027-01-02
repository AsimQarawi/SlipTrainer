using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SlipTrainer.Tests
{
    /// <summary>Watches every boxer move in the real scene, 120 pictures a second.</summary>
    public class StyleViewTests
    {
        const float Frame = 1f / 120f;
        static readonly Vector3 Feet = new Vector3(0f, 0f, 2.5f), Face = new Vector3(0f, 1.6f, 1.2f);
        static readonly PunchType[] Punches = (PunchType[])Enum.GetValues(typeof(PunchType));

        static void Each(Action<OpponentView, BoxerBody, List<string>> check)
        {
            OpponentView view = LandingTests.Stage();
            var wrong = new List<string>();
            foreach (BoxerCard boxer in view.Boxers)
            {
                view.Leave();
                view.Show(boxer);
                check(view, view.GetComponentsInChildren<BoxerBody>().Single(), wrong);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        static void Spar(OpponentView view)
        {
            view.Enter(Feet, 0f);
            view.AimAt(Face);
            for (int i = 0; i < 60; i++) Wait(view, Feet);
        }

        static void Wait(OpponentView view, Vector3 feet, float block = 0f, float slip = 0f, float fall = 0f)
        {
            view.Walk(feet, 0f, Frame);
            view.Defend(block, slip, fall, Frame);
            view.ShowGuard(Frame);
        }

        /// <summary>Finds the biggest move of a hand, and of the head, chest or hips, in one picture.</summary>
        sealed class Watch
        {
            BodyPoints before;
            bool started;
            public float Hands, Body;

            public void See(BodyPoints now)
            {
                if (started)
                {
                    Hands = Mathf.Max(Hands, Vector3.Distance(before.Left, now.Left), Vector3.Distance(before.Right, now.Right));
                    Body = Mathf.Max(Body, Mathf.Max(Vector3.Distance(before.Head, now.Head), Vector3.Distance(before.Chest, now.Chest), Vector3.Distance(before.Hips, now.Hips)));
                }
                before = now;
                started = true;
            }

            public void Judge(string what, List<string> wrong, float hands = 0.08f, float body = 0.05f)
            {
                if (Hands > hands || Body > body) wrong.Add(what + ": hands " + (Hands * 100f).ToString("0.0") + " cm, body " + (Body * 100f).ToString("0.0") + " cm in one picture");
            }
        }

        [Test]
        public void EachGuardIsWhereItShouldBe() => Each((view, body, wrong) =>
        {
            Vector3 left = Vector3.zero, right = Vector3.zero;
            for (int i = 0; i < 600; i++)
            {
                view.ShowGuard(Frame);
                left += (view.Points.Left - view.Points.Head) / 600f;
                right += (view.Points.Right - view.Points.Head) / 600f;
            }
            string seen = view.Shown.name + " left " + left.ToString("0.00") + " right " + right.ToString("0.00");
            bool good = view.Shown.guard switch
            {
                GuardStyle.Philly => left.y < -0.35f && right.y > -0.2f,
                GuardStyle.Long => left.z < -0.35f && right.z > -0.33f,
                GuardStyle.PeekABoo => left.z > -0.33f && right.z > -0.33f && Mathf.Min(left.y, right.y) > -0.2f,
                GuardStyle.High => Mathf.Min(left.y, right.y) > -0.15f,
                _ => view.Shown.skill < 0.3f ? left.y < -0.15f : left.y > -0.2f && right.y > -0.2f
            };
            if (!good) wrong.Add(seen);
        });

        [Test]
        public void GuardToPunchAndBackIsSmooth() => Each((view, body, wrong) =>
        {
            foreach (bool sparring in new[] { false, true })
                foreach (PunchType punch in Punches)
                    foreach (float stop in new[] { 0.5f, 0.9f, 1f })
                    {
                        view.Leave();
                        if (sparring) Spar(view);
                        var watch = new Watch();
                        for (int i = 0; i < 30; i++) { view.ShowGuard(Frame); watch.See(view.Points); }
                        for (float done = 0f; done < stop; done += Frame / 0.45f) { view.ShowPunch(punch, done, Frame); watch.See(view.Points); }
                        view.StopPunch(stop);
                        for (int i = 0; i < 60; i++) { view.ShowGuard(Frame); watch.See(view.Points); }
                        watch.Judge(view.Shown.name + " " + punch + " stopped at " + stop + (sparring ? " sparring" : ""), wrong);
                    }
        });

        [Test]
        public void FallingAndGettingUpIsSmooth() => Each((view, body, wrong) =>
        {
            Spar(view);
            var watch = new Watch();
            for (int i = 0; i < 360; i++)
            {
                Wait(view, Feet, fall: i < 180 ? 1f : 0f);
                watch.See(view.Points);
            }
            watch.Judge(view.Shown.name, wrong, 0.08f, 0.075f);
        });

        [Test]
        public void StumblingIsSmooth() => Each((view, body, wrong) =>
        {
            Spar(view);
            var watch = new Watch();
            for (int i = 0; i < 180; i++)
            {
                if (i == 20) view.Stumble();
                Wait(view, Feet);
                watch.See(view.Points);
            }
            watch.Judge(view.Shown.name, wrong, 0.08f, 0.075f);
        });

        [Test]
        public void BlockingCoversTheFace() => Each((view, body, wrong) =>
        {
            Spar(view);
            for (int i = 0; i < 90; i++) Wait(view, Feet, block: 1f);
            BodyPoints at = view.Points;
            float left = Vector3.Distance(at.Left, at.Head), right = Vector3.Distance(at.Right, at.Head);
            if (left > 0.32f || right > 0.32f || at.Left.y < at.Head.y - 0.16f || at.Right.y < at.Head.y - 0.16f) wrong.Add(view.Shown.name + " left " + (at.Left - at.Head).ToString("0.00") + " right " + (at.Right - at.Head).ToString("0.00"));
        });

        [Test]
        public void GuardKeepsOutOfThePlayersFace() => Each((view, body, wrong) =>
        {
            Vector3 face = Feet + new Vector3(0f, 1.6f, -RingBounds.Closest);
            view.Enter(Feet, 0f);
            view.AimAt(face);
            float nearest = 9f;
            for (int i = 0; i < 600; i++)
            {
                Wait(view, Feet, block: i < 400 ? 0f : 1f);
                if (i > 30) nearest = Mathf.Min(nearest, Vector3.Distance(view.Points.Left, face), Vector3.Distance(view.Points.Right, face));
            }
            if (nearest < 0.15f) wrong.Add(view.Shown.name + " " + nearest.ToString("0.00"));
        });

        [Test]
        public void FeetStayPutInLessons() => Each((view, body, wrong) =>
        {
            Transform[] parts = body.GetComponentsInChildren<Transform>();
            Transform left = parts.First(p => p.name == "LeftToes"), right = parts.First(p => p.name == "RightToes");
            view.ShowGuard(Frame);
            Vector3 leftAt = left.position, rightAt = right.position;
            for (int i = 0; i < 1200; i++)
            {
                view.ShowGuard(Frame);
                foreach ((Vector3 was, Vector3 now) in new[] { (leftAt, left.position), (rightAt, right.position) })
                    if (Vector3.ProjectOnPlane(now - was, Vector3.up).magnitude > 0.03f || now.y - was.y > 0.05f) { wrong.Add(view.Shown.name + " " + (now - was).ToString("0.000")); return; }
            }
        });

        [Test]
        public void ArmsStayOutOfTheBodyWhileFighting() => Each((view, body, wrong) =>
        {
            Spar(view);
            var worst = new Dictionary<string, float>();
            void Look(string what)
            {
                float left = body.ArmCheck(true).depth, depth = Mathf.Max(left, body.ArmCheck(false).depth);
                if (depth <= 0.015f) return;
                string key = (depth == left ? "left " : "right ") + what;
                worst[key] = Mathf.Max(depth, worst.TryGetValue(key, out float was) ? was : 0f);
            }
            // As in a bout: always turned to the player, and defending or easing out of it in every picture.
            int time = 0;
            void Live(float slip, float block = 0f)
            {
                Vector3 feet = Feet + new Vector3(0.4f * Mathf.Sin(time++ * 0.01f), 0f, 0f);
                view.Walk(feet, OpponentView.HeadingTo(feet, Face), Frame);
                view.Defend(block, slip, 0f, Frame);
            }
            for (int i = 0; i < 1200; i++)
            {
                view.Stamina = i < 600 ? 100f : 10f;
                Live(i % 300 < 40 ? 1f : i % 300 > 260 ? -1f : 0f);
                view.ShowGuard(Frame);
                Look("guard");
            }
            // A counter starts while the slip or block is still ending.
            foreach ((string after, float slip, float block) in new[] { ("", 0f, 0f), (" after slip -1", -1f, 0f), (" after slip 1", 1f, 0f), (" after block", 0f, 1f) })
                foreach (PunchType punch in Punches)
                {
                    for (int i = 0; i < 54; i++) { Live(slip, block); view.ShowGuard(Frame); Look("guard" + after); }
                    for (float done = 0f; done < 1f; done += Frame / 0.45f) { Live(0f); view.ShowPunch(punch, done, Frame); Look(punch + after); }
                    view.StopPunch(1f);
                    for (int i = 0; i < 60; i++) { Live(0f); view.ShowGuard(Frame); Look("back from " + punch + after); }
                }
            if (worst.Count > 0) wrong.Add(view.Shown.name + ": " + string.Join(", ", worst.Select(w => w.Key + " " + (w.Value * 100f).ToString("0.0") + " cm")));
        });

        [Test]
        public void TheFrontFootStaysInAPivot() => Each((view, body, wrong) =>
        {
            Spar(view);
            Transform toes = body.GetComponentsInChildren<Transform>().First(p => p.name == "LeftToes");
            var watch = new Watch();
            Vector3 before = toes.position;
            float furthest = 0f;
            for (int i = 1; i <= 108; i++)
            {
                Vector3 feet = Feet + Vector3.left * (0.28f * Mathf.Min(1f, i / 48f));
                view.Walk(feet, OpponentView.HeadingTo(feet, Face), Frame, pivot: i <= 48);
                view.Defend(0f, 0f, 0f, Frame);
                view.ShowGuard(Frame);
                watch.See(view.Points);
                if (i <= 48) furthest = Mathf.Max(furthest, Vector3.ProjectOnPlane(toes.position - before, Vector3.up).magnitude);
            }
            if (furthest > 0.06f) wrong.Add(view.Shown.name + " front foot moved " + (furthest * 100f).ToString("0.0") + " cm");
            watch.Judge(view.Shown.name, wrong);
        });

        [Test]
        public void ToesStayOnTheFloorInPunches() => Each((view, body, wrong) =>
        {
            Transform[] parts = body.GetComponentsInChildren<Transform>();
            foreach (string foot in new[] { "LeftToes", "RightToes" })
            {
                Transform toes = parts.First(p => p.name == foot);
                view.ShowGuard(Frame);
                float rest = toes.position.y, highest = 0f;
                string when = "";
                foreach (PunchType punch in Punches)
                    for (float done = 0f; done <= 1f; done += 0.05f)
                    {
                        view.ShowPunch(punch, done, Frame);
                        if (toes.position.y - rest > highest) { highest = toes.position.y - rest; when = punch + " " + done.ToString("0.00"); }
                    }
                // The front foot is lifted a little as it steps in.
                if (highest > 0.055f) wrong.Add(view.Shown.name + " " + foot + " " + (highest * 100f).ToString("0.0") + " cm up in " + when);
            }
        });

        [Test]
        public void MovingAllocatesNothing()
        {
            OpponentView view = LandingTests.Stage();
            Spar(view);
            view.ShowPunch(PunchType.Jab, 0.5f, Frame);
            Assert.That(() => { view.Walk(Feet, 1f, Frame); view.Defend(1f, 0f, 0f, Frame); view.ShowGuard(Frame); view.ShowPunch(PunchType.LeftHook, 0.5f, Frame); }, Is.Not.AllocatingGCMemory());
        }
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlipTrainer.Tests
{
    /// <summary>The player learns to dodge punches that land at one place, so a new stance must not move that place.</summary>
    public class LandingTests
    {
        const string Recorded = "Assets/Tests/landings.txt";
        static readonly PunchType[] Punches = { PunchType.Jab, PunchType.Cross, PunchType.LeftHook, PunchType.RightHook, PunchType.Uppercut };

        /// <summary>Opens the real scene, with the opponent ready as in a lesson.</summary>
        public static OpponentView Stage()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SlipTrainer.unity", OpenSceneMode.Single);
            OpponentView view = Object.FindObjectsByType<OpponentView>(FindObjectsInactive.Include)[0];
            view.gameObject.SetActive(true);
            typeof(OpponentView).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, null);
            return view;
        }

        [Test]
        public void PunchesLandWhereTheyDid()
        {
            OpponentView view = Stage();
            var now = new Dictionary<string, Vector3>();
            foreach (BoxerCard boxer in view.Boxers)
                foreach (bool sparring in new[] { false, true })
                    foreach (PunchType punch in Punches)
                    {
                        view.Leave();
                        view.Show(boxer);
                        if (sparring)
                        {
                            view.Enter(new Vector3(0f, 0f, 2.5f), 0f);
                            view.AimAt(new Vector3(0f, 1.6f, 1.2f));
                        }
                        view.ShowGuard(1f / 60f);
                        view.ShowPunch(punch, 1f, 1f / 60f);
                        bool left = punch == PunchType.Jab || punch == PunchType.LeftHook;
                        now[boxer.name + " " + (sparring ? "sparring " : "lesson ") + punch] = left ? view.Points.Left : view.Points.Right;
                    }

            if (!File.Exists(Recorded))
            {
                File.WriteAllLines(Recorded, now.Select(n => string.Format(CultureInfo.InvariantCulture, "{0};{1:0.00000};{2:0.00000};{3:0.00000}", n.Key, n.Value.x, n.Value.y, n.Value.z)));
                Assert.Inconclusive("The landings were recorded. Run the test again.");
            }
            var wrong = new List<string>();
            foreach (string line in File.ReadAllLines(Recorded))
            {
                string[] part = line.Split(';');
                var before = new Vector3(Number(part[1]), Number(part[2]), Number(part[3]));
                float off = Vector3.Distance(before, now[part[0]]);
                if (off > 0.001f) wrong.Add(part[0] + " is " + (off * 1000f).ToString("0.0") + " mm away");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }
}

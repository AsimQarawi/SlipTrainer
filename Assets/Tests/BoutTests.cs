using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace SlipTrainer.Tests
{
    /// <summary>Plays the real game: a short bout with every boxer. Any error in the log fails the test.</summary>
    public class BoutTests
    {
        const int Seconds = 15, Rate = 60;

        [UnityTest]
        public IEnumerator EveryBoxerFightsARealBout()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SlipTrainer.unity", OpenSceneMode.Single);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = 1f / Rate;
            yield return null;

            var game = Object.FindAnyObjectByType<TrainerGame>(FindObjectsInactive.Include);
            var spar = Object.FindAnyObjectByType<SparGame>(FindObjectsInactive.Include);
            var view = Object.FindAnyObjectByType<OpponentView>(FindObjectsInactive.Include);
            var wrong = "";
            foreach (BoxerCard boxer in view.Boxers)
            {
                game.ChooseOpponent(boxer);
                game.SkipVersus();
                yield return null;
                if (!spar.Running) { wrong += boxer.name + " did not start\n"; continue; }

                Vector3 before = view.Points.Head;
                float jump = 0f;
                for (int i = 0; i < Seconds * Rate && spar.Running; i++)
                {
                    yield return null;
                    Vector3 head = view.Points.Head, feet = spar.OpponentFeet;
                    jump = Mathf.Max(jump, Vector3.Distance(before, head));
                    before = head;
                    if (!(Mathf.Abs(feet.x) <= RingBounds.Edge + 0.001f && Mathf.Abs(feet.z - SparGame.CentreZ) <= RingBounds.Edge + 0.001f)) { wrong += boxer.name + " left the ring\n"; break; }
                }
                if (spar.TheirThrown == 0) wrong += boxer.name + " threw nothing\n";
                // A picture here is twice as long as in the other tests.
                if (jump > 0.15f) wrong += boxer.name + " head moved " + (jump * 100f).ToString("0.0") + " cm in one picture\n";
            }
            Time.captureDeltaTime = 0f;
            yield return new ExitPlayMode();
            Assert.IsEmpty(wrong, wrong);
        }
    }
}

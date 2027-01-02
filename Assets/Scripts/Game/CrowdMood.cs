using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Makes the crowd jump and raise their arms when something happens in the ring.</summary>
    public class CrowdMood : MonoBehaviour
    {
        const float CalmDown = 0.4f;
        static readonly int Cheer = Shader.PropertyToID("_Cheer");

        [SerializeField] TrainerGame game;

        /// <summary>How excited the crowd looks and sounds, from 0 to 1.</summary>
        public float Level => shown;

        float mood, shown;
        bool down;

        void OnEnable()
        {
            game.PunchJudged += OnPunchJudged;
            game.Spar.HitLanded += OnHitLanded;
        }

        void OnDisable()
        {
            game.PunchJudged -= OnPunchJudged;
            game.Spar.HitLanded -= OnHitLanded;
            Shader.SetGlobalFloat(Cheer, 0f);
        }

        void OnPunchJudged(Attempt attempt)
        {
            if (attempt.Outcome == Outcome.Clean) Excite(0.3f);
        }

        void OnHitLanded(bool byPlayer, HitZone zone, float lost)
        {
            if (zone != HitZone.Glove) Excite(0.2f + lost * 0.03f);
        }

        void Excite(float amount) => mood = Mathf.Max(mood, Mathf.Min(1f, amount));

        void Update()
        {
            SparMatch match = game.Spar.Match;
            bool nowDown = game.Screen == TrainerScreen.Sparring && match != null && (match.Phase == SparPhase.Count || match.Phase == SparPhase.Over);
            if (nowDown && !down) Excite(1f);
            down = nowDown;
            if (game.Paused) return;
            mood = Mathf.MoveTowards(mood, 0f, CalmDown * Time.deltaTime);
            shown = Mathf.MoveTowards(shown, mood, 4f * Time.deltaTime);
            Shader.SetGlobalFloat(Cheer, shown);
        }
    }
}

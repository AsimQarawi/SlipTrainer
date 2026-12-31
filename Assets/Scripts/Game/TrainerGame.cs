using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlipTrainer
{
    public enum TrainerScreen { Menu, Countdown, Drill, Results }

    /// <summary>Reads the keys, runs the drill and keeps the views in step with it.</summary>
    public class TrainerGame : MonoBehaviour
    {
        const string UnlockKey = "SlipTrainer.HighestLevel";
        const string BestKey = "SlipTrainer.Best.";
        const string LearnedKey = "SlipTrainer.LessonDone";
        const float CountdownSeconds = 3f;

        [SerializeField] OpponentView opponent;
        [SerializeField] PlayerView player;

        public TrainerScreen Screen { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>Seconds left before the first punch can come.</summary>
        public float Countdown { get; private set; }
        public Drill Drill { get; private set; }
        public DrillResult Result { get; private set; }
        public int LevelIndex { get; private set; }
        public int HighestUnlocked { get; private set; }
        public bool JustUnlocked { get; private set; }
        public bool NewBest { get; private set; }
        public bool LessonDone { get; private set; }

        /// <summary>A dodge key went down during a drill, whether or not it counted.</summary>
        public event Action<Dodge> DodgePressed;
        public event Action<Attempt> PunchJudged;
        public event Action DrillStarted;

        void Awake()
        {
            HighestUnlocked = Levels.ClampIndex(PlayerPrefs.GetInt(UnlockKey, 0));
            LessonDone = PlayerPrefs.GetInt(LearnedKey, 0) == 1;
        }

        public int BestScore(int level) => PlayerPrefs.GetInt(BestKey + level, 0);

        public void StartLearn() => Begin(Drill.Learn(new System.Random()));

        public void StartPractice(int level)
        {
            if (level < 0 || level > HighestUnlocked) return;
            LevelIndex = level;
            Begin(Drill.Practice(Levels.All[level], new System.Random()));
        }

        public void Restart()
        {
            if (Drill.IsLearn) StartLearn();
            else StartPractice(LevelIndex);
        }

        public void OpenMenu()
        {
            Drill = null;
            Paused = false;
            player.Dodge = Dodge.None;
            Screen = TrainerScreen.Menu;
        }

        public void SetPaused(bool paused) =>
            Paused = paused && (Screen == TrainerScreen.Drill || Screen == TrainerScreen.Countdown);

        public void Press(Dodge dodge)
        {
            if (Screen != TrainerScreen.Drill || Paused) return;
            if (Drill.Press(dodge)) player.Dodge = dodge;
            DodgePressed?.Invoke(dodge);
        }

        void Begin(Drill drill)
        {
            Drill = drill;
            Result = null;
            JustUnlocked = false;
            NewBest = false;
            Paused = false;
            Countdown = CountdownSeconds;
            player.Dodge = Dodge.None;
            Screen = TrainerScreen.Countdown;
            DrillStarted?.Invoke();
        }

        void Update()
        {
            ReadKeys();
            if (Paused) return;

            if (Screen == TrainerScreen.Countdown)
            {
                Countdown -= Time.deltaTime;
                if (Countdown <= 0f) Screen = TrainerScreen.Drill;
            }
            if (Screen != TrainerScreen.Drill)
            {
                opponent.ShowGuard(Time.deltaTime);
                return;
            }

            DrillPhase before = Drill.Phase;
            Drill.Tick(Time.deltaTime);

            if (Drill.Phase == DrillPhase.Punching) opponent.ShowPunch(Drill.Current, Drill.Progress);
            else opponent.ShowGuard(Time.deltaTime);

            if (Drill.Phase == before) return;
            if (Drill.Phase == DrillPhase.Recovering) Judge(Drill.Attempts[Drill.Attempts.Count - 1]);
            else if (Drill.Phase == DrillPhase.Waiting) player.Dodge = Dodge.None;
            else if (Drill.Phase == DrillPhase.Finished) Finish();
        }

        void ReadKeys()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (Screen == TrainerScreen.Results) OpenMenu();
                else SetPaused(!Paused);
            }
            if (keys.leftArrowKey.wasPressedThisFrame) Press(Dodge.SlipLeft);
            if (keys.rightArrowKey.wasPressedThisFrame) Press(Dodge.SlipRight);
            if (keys.downArrowKey.wasPressedThisFrame) Press(Dodge.RollUnder);
            if (keys.upArrowKey.wasPressedThisFrame) Press(Dodge.LeanBack);
        }

        void Judge(Attempt attempt)
        {
            if (attempt.Outcome != Outcome.Clean) player.TakeHit();
            PunchJudged?.Invoke(attempt);
        }

        void Finish()
        {
            player.Dodge = Dodge.None;
            Result = new DrillResult(Drill.Attempts);
            if (Drill.IsLearn)
            {
                LessonDone = true;
                PlayerPrefs.SetInt(LearnedKey, 1);
            }
            else
            {
                NewBest = Result.Clean > BestScore(LevelIndex);
                if (NewBest) PlayerPrefs.SetInt(BestKey + LevelIndex, Result.Clean);
                int unlocked = Levels.HighestUnlockedAfter(HighestUnlocked, LevelIndex, Result.Passed);
                JustUnlocked = unlocked > HighestUnlocked;
                HighestUnlocked = unlocked;
                PlayerPrefs.SetInt(UnlockKey, unlocked);
            }
            PlayerPrefs.Save();
            Screen = TrainerScreen.Results;
        }
    }
}

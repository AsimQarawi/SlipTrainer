using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlipTrainer
{
    public enum TrainerScreen { Title, Menu, Training, Countdown, Drill, Results, Body, Opponents, Warning, Versus, Sparring, Decision }

    /// <summary>Reads the keys, runs the drill and keeps the views in step with it.</summary>
    public class TrainerGame : MonoBehaviour
    {
        const string UnlockKey = "SlipTrainer.HighestLevel";
        const string BestKey = "SlipTrainer.Best.";
        const string LearnedKey = "SlipTrainer.LessonDone";
        const string PartnerKey = "SlipTrainer.Partner";
        const float CountdownSeconds = 3f, VersusSeconds = 3f;

        [SerializeField] OpponentView opponent;
        [SerializeField] PlayerView player;
        [SerializeField] SparGame spar;

        bool warned;
        bool keyOnTitle;
        float versusLeft;

        public TrainerScreen Screen { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>Settings lies over the main menu or the pause menu.</summary>
        public bool SettingsOpen { get; private set; }
        /// <summary>Who the player picked, or is looking at, for a bout.</summary>
        public BoxerCard Chosen { get; private set; }
        /// <summary>The player is picking something, not boxing.</summary>
        public bool Choosing => Paused || (Screen != TrainerScreen.Countdown && Screen != TrainerScreen.Drill && Screen != TrainerScreen.Sparring);
        public SparGame Spar => spar;
        public IReadOnlyList<BoxerCard> Boxers => opponent.Boxers;
        /// <summary>Who throws the punches in the lesson and in practice.</summary>
        public BoxerCard Partner { get; private set; }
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
            string partner = PlayerPrefs.GetString(PartnerKey, "");
            Partner = Boxers.FirstOrDefault(b => b.name == partner) ?? Boxers[0];
            Chosen = Boxers[0];
        }

        public void ChoosePartner(BoxerCard boxer)
        {
            Partner = boxer;
            PlayerPrefs.SetString(PartnerKey, boxer.name);
            PlayerPrefs.Save();
            opponent.Show(boxer);
        }

        /// <summary>Forgets the scores and levels. Body size and settings stay.</summary>
        public void ResetProgress()
        {
            for (int i = 0; i < Levels.All.Length; i++) PlayerPrefs.DeleteKey(BestKey + i);
            PlayerPrefs.DeleteKey(UnlockKey);
            PlayerPrefs.DeleteKey(LearnedKey);
            PlayerPrefs.Save();
            HighestUnlocked = 0;
            LessonDone = false;
        }

        public int BestScore(int level) => PlayerPrefs.GetInt(BestKey + level, 0);

        public void StartLearn() => Begin(Drill.Learn(new System.Random()));

        public void StartPractice(int level)
        {
            if (level < 0 || level > HighestUnlocked) return;
            LevelIndex = level;
            Begin(Drill.Practice(Levels.All[level], Partner.Style.Combos, new System.Random()));
        }

        public void Restart()
        {
            if (Screen == TrainerScreen.Sparring || Screen == TrainerScreen.Decision) ShowVersus();
            else if (Drill.IsLearn) StartLearn();
            else StartPractice(LevelIndex);
        }

        public void OpenTitle() => Open(TrainerScreen.Title);

        public void OpenMenu() => Open(TrainerScreen.Menu);

        public void OpenBody() => Open(TrainerScreen.Body);

        public void OpenTraining()
        {
            Open(TrainerScreen.Training);
            opponent.Show(Partner);
        }

        public void OpenOpponents()
        {
            Open(TrainerScreen.Opponents);
            opponent.Show(Chosen);
        }

        public void OpenSettings() => SettingsOpen = true;

        /// <summary>Ends whatever was going on and shows a menu.</summary>
        void Open(TrainerScreen screen)
        {
            spar.FinishMeasuring(false);
            spar.Leave();
            Drill = null;
            Paused = false;
            SettingsOpen = false;
            keyOnTitle = false;
            player.Dodge = Dodge.None;
            Screen = screen;
        }

        /// <summary>One screen back. While boxing it pauses.</summary>
        public void Back()
        {
            if (SettingsOpen) SettingsOpen = false;
            else if (Paused) SetPaused(false);
            else if (!Choosing) SetPaused(true);
            else if (spar.Measuring) spar.FinishMeasuring(false);
            else if (Screen == TrainerScreen.Menu) OpenTitle();
            else if (Screen == TrainerScreen.Versus || Screen == TrainerScreen.Warning) OpenOpponents();
            else if (Screen == TrainerScreen.Results) OpenTraining();
            else if (Screen != TrainerScreen.Title) OpenMenu();
        }

        /// <summary>Puts a boxer in the ring while the player is still choosing.</summary>
        public void LookAt(BoxerCard boxer)
        {
            Chosen = boxer;
            opponent.Show(boxer);
        }

        /// <summary>Starts a bout. In VR, the first one of the session shows the safety message.</summary>
        public void ChooseOpponent(BoxerCard boxer)
        {
            LookAt(boxer);
            if (VrRig.Active && !warned) Screen = TrainerScreen.Warning;
            else ShowVersus();
        }

        public void AcceptWarning()
        {
            warned = true;
            ShowVersus();
        }

        void ShowVersus()
        {
            Open(TrainerScreen.Versus);
            opponent.Show(Chosen);
            versusLeft = VersusSeconds;
        }

        public void SkipVersus()
        {
            if (Screen == TrainerScreen.Versus) StartSparring(Chosen);
        }

        void StartSparring(BoxerCard boxer)
        {
            spar.Leave();
            Drill = null;
            Paused = false;
            Screen = TrainerScreen.Sparring;
            spar.Begin(boxer);
        }

        /// <summary>The bout is over: shows who won.</summary>
        public void FinishSparring()
        {
            spar.Leave();
            Screen = TrainerScreen.Decision;
        }

        public void SetPaused(bool paused)
        {
            SettingsOpen = false;
            Paused = paused && (Screen == TrainerScreen.Drill || Screen == TrainerScreen.Countdown || Screen == TrainerScreen.Sparring);
        }

        public void Press(Dodge dodge)
        {
            if (Screen != TrainerScreen.Drill || Paused) return;
            if (Drill.Press(dodge)) player.Dodge = dodge;
            DodgePressed?.Invoke(dodge);
        }

        void Begin(Drill drill)
        {
            opponent.Show(Partner);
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
            if (Paused || Screen == TrainerScreen.Sparring) return; // SparGame runs the bout

            if (Screen == TrainerScreen.Versus)
            {
                versusLeft -= Time.deltaTime;
                if (versusLeft <= 0f)
                {
                    SkipVersus();
                    return;
                }
            }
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

            if (Drill.Phase == DrillPhase.Punching) opponent.ShowPunch(Drill.Current, Drill.Progress, Time.deltaTime);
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
            if (Screen == TrainerScreen.Title)
            {
                // Waits until the key is let go, or the same press would also choose the first line of the menu.
                if (keys.anyKey.wasPressedThisFrame) keyOnTitle = true;
                else if (keyOnTitle && !keys.anyKey.isPressed) OpenMenu();
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame) Back();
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

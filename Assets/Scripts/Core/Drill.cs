using System;
using System.Collections.Generic;
using System.Linq;

namespace SlipTrainer
{
    public enum DrillPhase { Waiting, Punching, Recovering, Finished }

    public enum Outcome { Clean, WrongWay, TooLate }

    public readonly struct Attempt
    {
        public readonly PunchType Punch;
        public readonly Dodge Answer;
        public readonly Outcome Outcome;
        public readonly float ReactionSeconds;

        public Attempt(PunchType punch, Dodge answer, float reactionSeconds)
        {
            Punch = punch;
            Answer = answer;
            ReactionSeconds = reactionSeconds;
            Outcome = answer == Dodge.None ? Outcome.TooLate
                : answer == PunchBook.AnswerTo(punch) ? Outcome.Clean
                : Outcome.WrongWay;
        }
    }

    /// <summary>
    /// One run of punches: owns the timing and judges each dodge. Has no Unity
    /// dependencies; call Press when a key goes down and Tick once per frame.
    /// </summary>
    public sealed class Drill
    {
        /// <summary>How far a Learn punch travels before it waits for the answer.</summary>
        public const float LearnHoldPoint = 0.72f;
        const float LearnWindow = 2.4f;
        const float CleanRecovery = 1.1f;
        const float MissRecovery = 2.4f;

        readonly IReadOnlyList<PunchType> punches;
        readonly float window;
        readonly Random random;
        readonly List<Attempt> attempts = new List<Attempt>();
        float elapsed;
        float reaction;
        float phaseLeft;

        public bool IsLearn { get; }
        public DrillPhase Phase { get; private set; }
        public int Index { get; private set; }
        public int Count => punches.Count;
        public PunchType Current => punches[Math.Min(Index, punches.Count - 1)];
        public Dodge Answer { get; private set; }
        /// <summary>Learn only: the last wrong key for this punch, or None.</summary>
        public Dodge LearnMistake { get; private set; }
        public IReadOnlyList<Attempt> Attempts => attempts;
        /// <summary>0 when the punch starts, 1 when it lands.</summary>
        public float Progress => Phase == DrillPhase.Punching ? Math.Min(1f, elapsed / window)
            : Phase == DrillPhase.Recovering ? 1f : 0f;

        Drill(IReadOnlyList<PunchType> punches, float window, bool isLearn, Random random)
        {
            this.punches = punches;
            this.window = window;
            this.random = random;
            IsLearn = isLearn;
            StartWaiting();
        }

        public static Drill Learn(Random random)
        {
            var order = new List<PunchType>(PunchBook.All);
            order.AddRange(PunchBook.All);
            return new Drill(order, LearnWindow, true, random);
        }

        /// <summary>Every punch comes at least twice. The other half follows what this boxer likes to throw.</summary>
        public static Drill Practice(Level level, IReadOnlyList<Combo> combos, Random random)
        {
            var deck = new List<PunchType>(PunchBook.All);
            deck.AddRange(PunchBook.All);
            // Long lists must not lose their end, so the favourites are picked evenly from the whole list.
            PunchType[] favourites = combos.SelectMany(c => c.Punches).ToArray();
            int half = Levels.PunchesPerRound - deck.Count;
            for (int i = 0; i < half; i++)
                deck.Add(favourites[favourites.Length <= half ? i % favourites.Length : i * favourites.Length / half]);
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            return new Drill(deck, level.ReactionWindow, false, random);
        }

        /// <summary>Returns true when the dodge was accepted as the answer to this punch.</summary>
        public bool Press(Dodge dodge)
        {
            if (dodge == Dodge.None || Phase != DrillPhase.Punching || Answer != Dodge.None)
                return false;

            if (IsLearn && dodge != PunchBook.AnswerTo(Current))
            {
                LearnMistake = dodge;
                return false;
            }

            Answer = dodge;
            reaction = elapsed;
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            switch (Phase)
            {
                case DrillPhase.Waiting:
                    phaseLeft -= deltaSeconds;
                    if (phaseLeft <= 0f)
                    {
                        elapsed = 0f;
                        Phase = DrillPhase.Punching;
                    }
                    break;

                case DrillPhase.Punching:
                    elapsed += deltaSeconds;
                    if (IsLearn && Answer == Dodge.None)
                        elapsed = Math.Min(elapsed, window * LearnHoldPoint);
                    if (elapsed >= window)
                    {
                        var attempt = new Attempt(Current, Answer, reaction);
                        attempts.Add(attempt);
                        phaseLeft = attempt.Outcome == Outcome.Clean ? CleanRecovery : MissRecovery;
                        Phase = DrillPhase.Recovering;
                    }
                    break;

                case DrillPhase.Recovering:
                    phaseLeft -= deltaSeconds;
                    if (phaseLeft > 0f) break;
                    Index++;
                    if (Index >= punches.Count) Phase = DrillPhase.Finished;
                    else StartWaiting();
                    break;
            }
        }

        void StartWaiting()
        {
            Answer = Dodge.None;
            LearnMistake = Dodge.None;
            reaction = 0f;
            // The gap varies so the rhythm cannot be memorised.
            phaseLeft = 0.6f + 0.9f * (float)random.NextDouble();
            Phase = DrillPhase.Waiting;
        }
    }
}

using System.Collections.Generic;
using System.Linq;

namespace SlipTrainer
{
    public readonly struct PunchScore
    {
        public readonly PunchType Punch;
        public readonly int Clean;
        public readonly int Total;

        public PunchScore(PunchType punch, int clean, int total)
        {
            Punch = punch;
            Clean = clean;
            Total = total;
        }
    }

    public sealed class DrillResult
    {
        public readonly int Clean;
        public readonly int Total;
        public readonly int BestStreak;
        /// <summary>Average over clean dodges; null when there were none.</summary>
        public readonly float? AverageReaction;
        /// <summary>Null when nothing was missed.</summary>
        public readonly PunchType? MostMissed;
        /// <summary>One entry per punch type, in PunchBook order.</summary>
        public readonly IReadOnlyList<PunchScore> ByPunch;
        public bool Passed => Clean >= Levels.CleanDodgesToPass;

        public DrillResult(IReadOnlyList<Attempt> attempts)
        {
            Total = attempts.Count;
            var clean = attempts.Where(a => a.Outcome == Outcome.Clean).ToList();
            Clean = clean.Count;
            if (clean.Count > 0) AverageReaction = clean.Average(a => a.ReactionSeconds);

            ByPunch = PunchBook.All.Select(p => new PunchScore(p,
                clean.Count(a => a.Punch == p), attempts.Count(a => a.Punch == p))).ToList();
            PunchScore worst = ByPunch.OrderByDescending(s => s.Total - s.Clean).First();
            if (worst.Total > worst.Clean) MostMissed = worst.Punch;

            int run = 0;
            foreach (Attempt attempt in attempts)
            {
                run = attempt.Outcome == Outcome.Clean ? run + 1 : 0;
                if (run > BestStreak) BestStreak = run;
            }
        }

        /// <summary>Clean dodges in a row, counting back from the latest punch.</summary>
        public static int CurrentStreak(IReadOnlyList<Attempt> attempts)
        {
            int run = 0;
            for (int i = attempts.Count - 1; i >= 0 && attempts[i].Outcome == Outcome.Clean; i--) run++;
            return run;
        }
    }
}

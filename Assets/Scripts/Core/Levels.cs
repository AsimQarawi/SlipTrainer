using System;

namespace SlipTrainer
{
    public sealed class Level
    {
        public readonly string Name;
        /// <summary>Seconds from the punch's first movement until it lands.</summary>
        public readonly float ReactionWindow;

        public Level(string name, float reactionWindow)
        {
            Name = name;
            ReactionWindow = reactionWindow;
        }
    }

    public static class Levels
    {
        public const int PunchesPerRound = 20;
        public const int CleanDodgesToPass = 16;

        // Change the speeds here. Each one works with every boxer.
        public static readonly Level[] All =
        {
            new Level("Beginner", 1.5f),
            new Level("Amateur", 1.0f),
            new Level("Pro", 0.7f),
            new Level("Champion", 0.45f),
        };

        public static int ClampIndex(int index) => Math.Max(0, Math.Min(All.Length - 1, index));

        /// <summary>The highest unlocked level after a round. It never goes down.</summary>
        public static int HighestUnlockedAfter(int highestUnlocked, int playedLevel, bool passed) =>
            ClampIndex(passed ? Math.Max(highestUnlocked, playedLevel + 1) : highestUnlocked);
    }
}

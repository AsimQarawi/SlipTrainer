using System;

namespace SlipTrainer
{
    /// <summary>Everything the player can change in Settings. Values out of range are corrected.</summary>
    public sealed class Options
    {
        public const int ShortestRound = 1, LongestRound = 3, Qualities = 3, Flashes = 3, Loudest = 100;

        int roundMinutes = 2, quality = Qualities - 1, hitFlash = Flashes - 1, master = 80, crowd = 60, effects = 90;
        bool keyHints = true;

        public event Action Changed;

        /// <summary>Minutes in a round, from the next fight on.</summary>
        public int RoundMinutes { get => roundMinutes; set => Set(ref roundMinutes, value, ShortestRound, LongestRound); }
        /// <summary>0 is low, 2 is high.</summary>
        public int Quality { get => quality; set => Set(ref quality, value, 0, Qualities - 1); }
        /// <summary>0 is off, 2 is full.</summary>
        public int HitFlash { get => hitFlash; set => Set(ref hitFlash, value, 0, Flashes - 1); }
        public int Master { get => master; set => Set(ref master, value, 0, Loudest); }
        public int Crowd { get => crowd; set => Set(ref crowd, value, 0, Loudest); }
        public int Effects { get => effects; set => Set(ref effects, value, 0, Loudest); }

        public bool KeyHints
        {
            get => keyHints;
            set
            {
                if (keyHints == value) return;
                keyHints = value;
                Changed?.Invoke();
            }
        }

        /// <summary>How strongly the screen turns red, from 0 to 1.</summary>
        public float FlashStrength => hitFlash == 0 ? 0f : hitFlash == 1 ? 0.4f : 1f;

        void Set(ref int field, int value, int lowest, int highest)
        {
            value = Math.Max(lowest, Math.Min(highest, value));
            if (field == value) return;
            field = value;
            Changed?.Invoke();
        }

        /// <summary>The next choice in a list that starts again after the last one.</summary>
        public static int Step(int value, int change, int lowest, int highest)
        {
            int count = highest - lowest + 1;
            return lowest + ((value - lowest + change) % count + count) % count;
        }
    }
}

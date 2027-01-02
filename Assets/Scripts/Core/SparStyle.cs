using System;
using System.Collections.Generic;
using System.Linq;

namespace SlipTrainer
{
    /// <summary>How an opponent fights. Each boxer's own numbers are in their file in Assets/Boxers.</summary>
    public sealed class SparStyle
    {
        IReadOnlyList<Combo> combos = new[] { new Combo(PunchType.Jab) };
        IReadOnlyList<Counter> counters = Array.Empty<Counter>();

        /// <summary>Seconds from a punch's first movement until it lands.</summary>
        public float PunchSeconds { get; set; } = 1f;
        /// <summary>Seconds between attacks.</summary>
        public float RestMin { get; set; } = 1f;
        public float RestMax { get; set; } = 2f;
        public float Damage { get; set; } = 5f;
        /// <summary>The share of the player's punches they try to block or slip.</summary>
        public float Defence { get; set; }
        /// <summary>The share of those that they slip. They block the others.</summary>
        public float SlipShare { get; set; } = 0.5f;
        /// <summary>The share of the punches they stopped that they answer.</summary>
        public float CounterShare { get; set; }
        /// <summary>Metres per second.</summary>
        public float Speed { get; set; } = 1f;
        /// <summary>Metres they stay outside the player's reach. Below zero, they come inside it.</summary>
        public float Gap { get; set; } = 0.15f;
        /// <summary>From how far away, head to head, they punch.</summary>
        public float Reach { get; set; } = 1.3f;
        /// <summary>The count at which they get up.</summary>
        public int RiseAt { get; set; } = 8;

        /// <summary>0 is a beginner, 1 is a pro. Sets which footwork they know.</summary>
        public float Skill { get; set; } = 0.5f;

        /// <summary>Empty ones are left out. There is always at least one.</summary>
        public IReadOnlyList<Combo> Combos
        {
            get => combos;
            set
            {
                var real = (value ?? Array.Empty<Combo>()).Where(c => c?.Punches != null && c.Punches.Length > 0).ToArray();
                combos = real.Length > 0 ? real : new[] { new Combo(PunchType.Jab) };
            }
        }

        public IReadOnlyList<Counter> Counters
        {
            get => counters;
            set => counters = (value ?? Array.Empty<Counter>()).Where(c => c?.Punches != null && c.Punches.Length > 0).ToArray();
        }
    }
}

using System;

namespace SlipTrainer
{
    public enum Hand { Either, Left, Right }

    /// <summary>Punches a boxer throws one after the other.</summary>
    [Serializable]
    public sealed class Combo
    {
        public PunchType[] Punches = { PunchType.Jab };

        public Combo() { }

        public Combo(params PunchType[] punches) => Punches = punches;
    }

    /// <summary>What a boxer throws back after stopping one of the player's punches.</summary>
    [Serializable]
    public sealed class Counter
    {
        /// <summary>The player's hand that this answers.</summary>
        public Hand Against;
        public PunchType[] Punches = { PunchType.Cross };

        public Counter() { }

        public Counter(Hand against, params PunchType[] punches)
        {
            Against = against;
            Punches = punches;
        }
    }
}

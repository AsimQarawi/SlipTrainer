using System;

namespace SlipTrainer
{
    /// <summary>A number that glides to where it should be: it starts gently, and slows down before it arrives.</summary>
    public struct Ease
    {
        public float Value { get; private set; }
        public float Speed { get; private set; }

        /// <summary>Starts at a value, standing still.</summary>
        public Ease(float value)
        {
            Value = value;
            Speed = 0f;
        }

        /// <summary>Moves towards the goal. About nine tenths of the way is done after twice "smoothSeconds", at any frame rate.</summary>
        public float To(float goal, float smoothSeconds, float seconds)
        {
            if (seconds <= 0f) return Value;
            float pull = 2f / Math.Max(0.0001f, smoothSeconds);
            float away = Value - goal;
            float push = Speed + pull * away;
            float fade = (float)Math.Exp(-pull * seconds);
            Value = goal + (away + push * seconds) * fade;
            Speed = (Speed - pull * push * seconds) * fade;
            return Value;
        }
    }
}

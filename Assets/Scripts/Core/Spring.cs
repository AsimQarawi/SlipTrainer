using System;

namespace SlipTrainer
{
    /// <summary>A number with weight: it follows its goal late, swings a little past it, and settles.</summary>
    public struct Spring
    {
        const float LongestStep = 1f / 120f;

        public float Value { get; private set; }
        public float Speed { get; private set; }

        public Spring(float value)
        {
            Value = value;
            Speed = 0f;
        }

        /// <summary>A knock: adds speed at once.</summary>
        public void Push(float speed) => Speed += speed;

        /// <summary>
        /// Follows a goal that moves at goalSpeed. "swings" is how many times it would swing in a second,
        /// and "damping" how soon that dies out: 1 never swings past, 0.5 swings past a little.
        /// </summary>
        public float To(float goal, float goalSpeed, float swings, float damping, float seconds)
        {
            float pull = swings * 2f * (float)Math.PI;
            int steps = Math.Max(0, (int)Math.Ceiling(seconds / LongestStep));
            for (int i = 0; i < steps; i++)
            {
                float step = seconds / steps;
                float left = goal - goalSpeed * (seconds - step * (i + 1)) - Value;
                Speed += (pull * pull * left + 2f * damping * pull * (goalSpeed - Speed)) * step;
                Value += Speed * step;
            }
            return Value;
        }
    }
}

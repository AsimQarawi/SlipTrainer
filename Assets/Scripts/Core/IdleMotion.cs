using System;

namespace SlipTrainer
{
    /// <summary>The small movements of a boxer who waits: bouncing, swaying, breathing and hands that wander.</summary>
    public sealed class IdleMotion
    {
        readonly FightStyle style;
        readonly int seed;
        double clock, beat;

        public IdleMotion(FightStyle style, int seed)
        {
            this.style = style;
            this.seed = seed;
            Tick(0f);
        }

        /// <summary>Metres off a flat stance, straight up.</summary>
        public float Hop { get; private set; }
        /// <summary>The weight going from foot to foot, and the shoulders that follow a moment later: about -1 to 1.</summary>
        public float Rock { get; private set; }
        public float Roll { get; private set; }
        /// <summary>Degrees the upper body moves sideways, and forward and back.</summary>
        public float Sway { get; private set; }
        public float Nod { get; private set; }
        public float Breath { get; private set; }
        /// <summary>A quick move of the front shoulder that means nothing: 0 to 1.</summary>
        public float Twitch { get; private set; }
        /// <summary>Degrees the head drops to look at the feet, and turns away.</summary>
        public float LookDown { get; private set; }
        public float LookAside { get; private set; }
        /// <summary>Metres the back hand is forgotten and hangs lower.</summary>
        public float Forget { get; private set; }
        public Spot LeftDrift { get; private set; }
        public Spot RightDrift { get; private set; }

        public void Tick(float seconds, float stamina = 100f)
        {
            float good = style.Good, loose = 1f - good, tired = FightStyle.Tired(stamina);
            clock += seconds;
            // A beginner bounces like a clock. A pro speeds up, slows down and stops.
            float pace = FightStyle.Mix(2.6f, FightStyle.Mix(5.6f, 4.2f, good), style.Energy);
            beat += seconds * pace * (1f + 0.55f * good * Noise(0.5f, 1)) * (1f - 0.25f * tired);
            float alive = FightStyle.Mix(1f, FightStyle.Limit(0.75f + Noise(0.35f, 2)), good) * (1f - 0.6f * tired * good);

            float up = Wave(1f, 0f);
            Hop = up * up * style.Energy * alive * FightStyle.Mix(0.06f, 0.024f, good);
            float swing = alive * FightStyle.Mix(0.3f, 1f, good) * (0.4f + 0.6f * style.Energy);
            Rock = Wave(0.5f, 0f) * swing;
            Roll = Wave(0.5f, -0.9f) * swing;
            Twitch = good * Cube(Math.Max(0f, Noise(1.1f, 3)));

            if (style.Guard == GuardStyle.PeekABoo)
            {
                Sway = good * Wave(0.55f, 0f) * 11f * (0.7f + 0.3f * Noise(0.4f, 6));
                Nod = good * Wave(1.1f, 1.57f) * 3.5f;
            }
            else
            {
                Sway = good * (0.7f * Noise(0.75f, 4) + 0.3f * Wave(0.5f, 1f)) * 8f;
                Nod = good * Noise(0.65f, 5) * 4.5f;
            }
            Breath = (float)Math.Sin(clock * FightStyle.Mix(3.4f, 2.2f, good)) * FightStyle.Mix(2.4f, 0.5f, good) * (1f + 1.2f * tired);
            LookDown = 20f * loose * Math.Max(0f, Noise(0.35f, 14) - 0.25f);
            LookAside = 9f * loose * Noise(0.45f, 15);
            Forget = 0.16f * loose * Math.Max(0f, Noise(0.3f, 13) - 0.2f);
            LeftDrift = Wander(7);
            RightDrift = Wander(10);
        }

        float Wave(float part, float later) => (float)Math.Sin(beat * part + later);

        static float Cube(float value) => value * value * value;

        Spot Wander(int lane)
        {
            float x = Noise(0.5f, lane), y = Noise(0.6f, lane + 1), z = Noise(0.5f, lane + 2);
            float far = (float)Math.Sqrt(x * x + y * y + z * z), size = style.Drift / Math.Max(1f, far);
            return new Spot(x * size, y * size, z * size);
        }

        /// <summary>A number from -1 to 1 that moves smoothly and never repeats. "pace" is how many times a second it picks a new goal.</summary>
        float Noise(float pace, int lane)
        {
            double at = clock * pace + lane * 0.37;
            int whole = (int)Math.Floor(at);
            float part = (float)(at - whole);
            part = part * part * part * (part * (part * 6f - 15f) + 10f);
            return FightStyle.Mix(Random(whole, lane), Random(whole + 1, lane), part);
        }

        float Random(int step, int lane)
        {
            unchecked
            {
                uint mixed = (uint)(step * 374761393 + lane * 668265263 + seed * 1274126177);
                mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
                mixed = (mixed ^ (mixed >> 16)) * 2246822519u;
                mixed ^= mixed >> 13;
                return mixed / (float)uint.MaxValue * 2f - 1f;
            }
        }
    }
}

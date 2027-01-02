using System;

namespace SlipTrainer
{
    /// <summary>Makes every sound of the game from sums, so there are no sound files. Values run from -1 to 1.</summary>
    public static class SoundMaker
    {
        public const int Rate = 44100;

        public static float[] Tick() => Make(0.045f, t => Wave(1500, t) * Fade(t, 90) * 0.35);

        public static float[] Select() => Make(0.16f, t => (Wave(t < 0.05 ? 520 : 780, t) + 0.3 * Wave(1560, t)) * Fade(t, 22) * 0.4);

        /// <summary>A ring bell: tones that do not fit together, as in real metal.</summary>
        public static float[] Bell(int strikes)
        {
            const double Gap = 0.32;
            double[] tones = { 620, 1240, 1557, 2093, 2790, 3720 }, loud = { 0.5, 1, 0.7, 0.55, 0.35, 0.2 }, fade = { 1.6, 2.2, 2.8, 3.6, 5, 8 };
            return Make((float)(Gap * (strikes - 1) + 2.2), t =>
            {
                double sum = 0;
                for (int strike = 0; strike < strikes; strike++)
                {
                    double since = t - strike * Gap;
                    if (since < 0) break;
                    for (int i = 0; i < tones.Length; i++) sum += loud[i] * Wave(tones[i], since) * Fade(since, fade[i] * (strike < strikes - 1 ? 2 : 1));
                }
                return sum;
            }, 0.7f);
        }

        /// <summary>A glove on a body or head: a low thump under a short slap.</summary>
        public static float[] Punch(int seed)
        {
            var random = new Random(seed);
            double deep = 72 + random.NextDouble() * 18, soft = 0;
            return Make(0.24f, t =>
            {
                soft += (Noise(random) - soft) * 0.28;
                double thump = Math.Sin(2 * Math.PI * (deep * t + 2.6 * (1 - Math.Exp(-t * 34))));
                return thump * Fade(t, 17) + soft * 1.5 * Fade(t, 55);
            }, 0.9f);
        }

        /// <summary>Glove on glove: duller and shorter.</summary>
        public static float[] Block(int seed)
        {
            var random = new Random(seed);
            double soft = 0;
            return Make(0.13f, t =>
            {
                soft += (Noise(random) - soft) * 0.1;
                return Wave(150, t) * Fade(t, 42) * 0.5 + soft * 2.2 * Fade(t, 48);
            }, 0.6f);
        }

        /// <summary>A hall full of people. The end runs into the start, so it can play for ever.</summary>
        public static float[] Crowd(float seconds, int seed)
        {
            var random = new Random(seed);
            int length = (int)(seconds * Rate), join = Rate / 2;
            var raw = new double[length + join];
            // Many voices together: noise around the pitch of speech, each group swelling in its own time.
            const int Groups = 7;
            for (int g = 0; g < Groups; g++)
            {
                double pitch = 230 + 190 * g, pull = 2 * Math.Sin(Math.PI * pitch / Rate), low = 0, band = 0;
                double pace = 0.25 + random.NextDouble() * 0.9, start = random.NextDouble() * 6.3, loud = 1.0 / (1 + 0.55 * g);
                for (int i = 0; i < raw.Length; i++)
                {
                    low += pull * band;
                    double high = Noise(random) - low - 0.55 * band;
                    band += pull * high;
                    raw[i] += band * loud * (0.72 + 0.28 * Math.Sin(2 * Math.PI * pace * i / Rate + start));
                }
            }
            var sound = new float[length];
            for (int i = 0; i < length; i++)
            {
                double value = raw[i];
                if (i < join)
                {
                    double share = (double)i / join;
                    value = raw[i] * Math.Sqrt(share) + raw[length + i] * Math.Sqrt(1 - share);
                }
                sound[i] = (float)value;
            }
            return Level(sound, 0.8f);
        }

        static double Wave(double pitch, double t) => Math.Sin(2 * Math.PI * pitch * t);
        static double Fade(double t, double speed) => Math.Exp(-t * speed);
        static double Noise(Random random) => random.NextDouble() * 2 - 1;

        /// <summary>Works out each moment of a sound. A last touch makes it start and end in silence, without a click.</summary>
        static float[] Make(float seconds, Func<double, double> at, float peak = 0f)
        {
            var sound = new float[(int)(seconds * Rate)];
            const int Edge = 64;
            for (int i = 0; i < sound.Length; i++)
                sound[i] = (float)(at((double)i / Rate) * Math.Min(1.0, Math.Min(i, sound.Length - 1 - i) / (double)Edge));
            return peak > 0f ? Level(sound, peak) : sound;
        }

        static float[] Level(float[] sound, float peak)
        {
            float loudest = 0.0001f;
            foreach (float value in sound) loudest = Math.Max(loudest, Math.Abs(value));
            for (int i = 0; i < sound.Length; i++) sound[i] *= peak / loudest;
            return sound;
        }
    }
}

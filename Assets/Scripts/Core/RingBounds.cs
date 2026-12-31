using System;

namespace SlipTrainer
{
    /// <summary>Where boxers may stand, measured from the middle of the ring.</summary>
    public static class RingBounds
    {
        public const float Edge = 2.6f;
        /// <summary>The smallest gap between two boxers.</summary>
        public const float Closest = 0.55f;

        /// <summary>The nearest allowed place for a boxer who wants to stand at x, z.</summary>
        public static (float x, float z) Keep(float x, float z, float otherX, float otherZ)
        {
            x = Inside(x);
            z = Inside(z);
            double awayX = x - otherX, awayZ = z - otherZ;
            double gap = Math.Sqrt(awayX * awayX + awayZ * awayZ);
            if (gap >= Closest) return (x, z);

            // Straight back if there is room, otherwise around the other boxer.
            double away = gap < 0.001 ? 0.0 : Math.Atan2(awayZ, awayX);
            for (int step = 0; step <= 12; step++)
                for (int side = -1; side <= 1; side += 2)
                {
                    double angle = away + side * step * Math.PI / 12.0;
                    float tryX = otherX + Closest * (float)Math.Cos(angle), tryZ = otherZ + Closest * (float)Math.Sin(angle);
                    if (Math.Abs(tryX) <= Edge && Math.Abs(tryZ) <= Edge) return (tryX, tryZ);
                }
            return (x, z);
        }

        static float Inside(float value) => Math.Max(-Edge, Math.Min(Edge, value));
    }
}

using System;

namespace SlipTrainer
{
    /// <summary>Turns real head movement in VR into a dodge.</summary>
    public static class HeadDodge
    {
        // Metres the head must move. Lower a number to make that dodge easier to trigger.
        public const float SlipDistance = 0.15f;
        public const float RollDistance = 0.10f; // small enough to do sitting down
        public const float LeanDistance = 0.13f;

        /// <summary>
        /// Reads the head's offset from its guard position: right, up and forward
        /// are positive. The clearest movement wins.
        /// </summary>
        public static Dodge Read(float right, float up, float forward)
        {
            float down = -up, back = -forward;
            float slip = Math.Abs(right) / SlipDistance;
            float lean = back / LeanDistance;
            // Slipping and leaning back both dip the head a little, so a roll has to go mostly down.
            float roll = down > Math.Abs(right) && down > back ? down / RollDistance : 0f;
            float most = Math.Max(slip, Math.Max(roll, lean));
            if (most < 1f) return Dodge.None;
            if (most == roll) return Dodge.RollUnder;
            if (most == lean) return Dodge.LeanBack;
            return right > 0f ? Dodge.SlipRight : Dodge.SlipLeft;
        }
    }
}

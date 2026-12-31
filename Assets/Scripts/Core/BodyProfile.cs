using System;

namespace SlipTrainer
{
    /// <summary>The player's own measurements, in metres. Arm length is from the shoulder to the fist.</summary>
    public readonly struct BodyProfile
    {
        public const float Shortest = 1.2f, Tallest = 2.2f;
        public const float ShortestArm = 0.4f, LongestArm = 0.9f;
        const float UsualHeight = 1.75f;
        const float EyeShare = 0.936f;
        const float ArmShare = 0.36f;
        const float HalfShoulderShare = 0.115f;

        public readonly float Height;
        public readonly float ArmLength;

        public float EyeHeight => Height * EyeShare;
        public static BodyProfile Default => new BodyProfile(UsualHeight, UsualArm(UsualHeight));

        public BodyProfile(float height, float armLength)
        {
            Height = IsNumber(height) ? Math.Max(Shortest, Math.Min(Tallest, height)) : UsualHeight;
            ArmLength = Math.Max(ShortestArm, Math.Min(LongestArm, IsNumber(armLength) ? armLength : UsualArm(Height)));
        }

        public static float UsualArm(float height) => height * ArmShare;

        /// <summary>For someone standing straight with both arms out to the sides. The span is from hand to hand.</summary>
        public static BodyProfile Measure(float eyeHeight, float handSpan)
        {
            float height = eyeHeight / EyeShare;
            return new BodyProfile(height, handSpan / 2f - HalfShoulderShare * height);
        }

        static bool IsNumber(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

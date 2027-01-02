using System;

namespace SlipTrainer
{
    /// <summary>Where a boxer's hands rest. To block, everyone lifts both gloves to the face.</summary>
    public enum GuardStyle { Basic, High, PeekABoo, Philly, Long }

    /// <summary>A place in metres. A boxer faces -Z, and their front side is +X.</summary>
    public readonly struct Spot
    {
        public readonly float X, Y, Z;

        public Spot(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Spot Mix(Spot from, Spot to, float share) =>
            new Spot(FightStyle.Mix(from.X, to.X, share), FightStyle.Mix(from.Y, to.Y, share), FightStyle.Mix(from.Z, to.Z, share));
    }

    /// <summary>How a boxer stands and holds their hands, worked out from how good they are and the guard they use.</summary>
    public sealed class FightStyle
    {
        /// <summary>A guard as a perfect boxer does it. Angles are in degrees: pitch below 0 leans forward, chin below 0 is tucked.</summary>
        sealed class Form
        {
            public float Turn = 36f, Knee = 0.12f, Pitch = -7f, Chin = -12f, ShrugLeft, ShrugRight, FrontToe = -2f, BackToe = -38f;
            /// <summary>How much lower they get, and lean in, when they are close.</summary>
            public float CloseKnee, ClosePitch;
            public Spot FrontFoot = new Spot(0.13f, 0f, -0.3f), BackFoot = new Spot(-0.17f, 0f, 0.31f);
            public Spot LeftHand = new Spot(0.11f, -0.11f, -0.33f), RightHand = new Spot(-0.1f, -0.11f, -0.2f);
        }

        static readonly Form[] Forms =
        {
            new Form(),
            new Form
            {
                Turn = 20f, ShrugLeft = 6f, ShrugRight = 6f, BackToe = -28f,
                FrontFoot = new Spot(0.16f, 0f, -0.22f), BackFoot = new Spot(-0.18f, 0f, 0.25f),
                LeftHand = new Spot(0.115f, 0f, -0.19f), RightHand = new Spot(-0.115f, -0.01f, -0.17f)
            },
            new Form
            {
                Turn = 14f, Knee = 0.1f, Pitch = -11f, CloseKnee = 0.06f, ClosePitch = -7f, Chin = -11f, ShrugLeft = 7f, ShrugRight = 7f, FrontToe = 2f,
                FrontFoot = new Spot(0.17f, 0f, -0.21f), BackFoot = new Spot(-0.19f, 0f, 0.22f),
                LeftHand = new Spot(0.075f, -0.08f, -0.21f), RightHand = new Spot(-0.075f, -0.08f, -0.2f)
            },
            new Form
            {
                Turn = 50f, Knee = 0.11f, Pitch = 3f, ShrugLeft = 25f, ShrugRight = 4f, BackToe = -52f,
                FrontFoot = new Spot(0.1f, 0f, -0.33f), BackFoot = new Spot(-0.15f, 0f, 0.31f),
                LeftHand = new Spot(-0.03f, -0.54f, -0.27f), RightHand = new Spot(-0.07f, -0.1f, -0.19f)
            },
            new Form
            {
                Knee = 0.06f, Pitch = 6f,
                LeftHand = new Spot(0.09f, -0.1f, -0.5f), RightHand = new Spot(-0.09f, -0.11f, -0.2f)
            }
        };

        /// <summary>The mistakes of a beginner are the same in every guard.</summary>
        static readonly Form Beginner = new Form
        {
            Turn = 1f, Knee = 0.005f, Pitch = 5f, Chin = 11f, ShrugLeft = 17f, ShrugRight = 17f, FrontToe = 2f, BackToe = -8f,
            FrontFoot = new Spot(0.06f, 0f, -0.13f), BackFoot = new Spot(-0.07f, 0f, 0.11f)
        };

        /// <summary>0 is a beginner, 1 is a pro.</summary>
        public float Skill { get; }
        /// <summary>0 is calm and flat-footed, 1 is always bouncing.</summary>
        public float Energy { get; }
        public GuardStyle Guard { get; }
        /// <summary>The share of good form. It rises faster than skill, so a middle boxer looks solid, not half clumsy.</summary>
        public float Good { get; }

        /// <summary>How far the chest is turned side-on.</summary>
        public float Turn { get; }
        public float Pitch { get; }
        public float ClosePitch { get; }
        public float Chin { get; }
        public float ShrugLeft { get; }
        public float ShrugRight { get; }
        public float FrontToe { get; }
        public float BackToe { get; }
        public float BackHeel { get; }
        /// <summary>Metres the hips are lower than standing straight, and how much more when close.</summary>
        public float Knee { get; }
        public float CloseKnee { get; }
        /// <summary>How far the elbows stick out: 0 hang down, 1 are at shoulder height.</summary>
        public float Flare { get; }
        /// <summary>The furthest the hands wander, in metres.</summary>
        public float Drift { get; }
        public Spot FrontFoot { get; }
        public Spot BackFoot { get; }
        /// <summary>The gloves, measured from the middle of the head.</summary>
        public Spot LeftHand { get; }
        public Spot RightHand { get; }

        public FightStyle(float skill, float energy, GuardStyle guard)
        {
            Skill = Limit(skill);
            Energy = Limit(energy);
            Guard = guard;
            float good = Good = 1f - (float)Math.Pow(1f - Skill, 1.5);
            Form best = Forms[(int)guard];
            Turn = Mix(Beginner.Turn, best.Turn, good);
            Knee = Mix(Beginner.Knee, best.Knee, good);
            CloseKnee = best.CloseKnee * good;
            Pitch = Mix(Beginner.Pitch, best.Pitch, good);
            ClosePitch = best.ClosePitch * good;
            Chin = Mix(Beginner.Chin, best.Chin, good);
            ShrugLeft = Mix(Beginner.ShrugLeft, best.ShrugLeft, good);
            ShrugRight = Mix(Beginner.ShrugRight, best.ShrugRight, good);
            FrontToe = Mix(Beginner.FrontToe, best.FrontToe, good);
            BackToe = Mix(Beginner.BackToe, best.BackToe, good);
            BackHeel = Mix(1f, 14f, good);
            Flare = Mix(0.35f, 0f, good);
            Drift = Mix(0.07f, 0.008f, good);
            FrontFoot = Spot.Mix(Beginner.FrontFoot, best.FrontFoot, good);
            BackFoot = Spot.Mix(Beginner.BackFoot, best.BackFoot, good);
            LeftHand = Spot.Mix(new Spot(best.LeftHand.X + 0.085f, best.LeftHand.Y - 0.13f, best.LeftHand.Z), best.LeftHand, good);
            RightHand = Spot.Mix(new Spot(best.RightHand.X - 0.085f, best.RightHand.Y - 0.13f, best.RightHand.Z), best.RightHand, good);
        }

        /// <summary>How tired they look, from 0 to 1. It starts below half the stamina.</summary>
        public static float Tired(float stamina) => Limit((50f - stamina) / 50f);

        /// <summary>Metres the hands sink when stamina is low.</summary>
        public float Sink(float stamina) => Tired(stamina) * Mix(0.12f, 0.03f, Skill);

        internal static float Limit(float value) => float.IsNaN(value) ? 0f : Math.Max(0f, Math.Min(1f, value));
        internal static float Mix(float from, float to, float share) => from + (to - from) * share;
    }
}

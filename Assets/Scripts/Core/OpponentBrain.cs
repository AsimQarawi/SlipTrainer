using System;
using System.Linq;

namespace SlipTrainer
{
    public enum BrainAction { Move, Punch, Block, Slip }

    /// <summary>What the opponent can see. Distances are in metres, from head to head.</summary>
    public struct BrainView
    {
        public float Distance, OwnReach, PlayerReach;
        public float OwnStamina;
        /// <summary>How far away the nearest rope is, and which side the middle of the ring is on (positive or negative).</summary>
        public float RopeDistance, CentreSide;
        public bool OwnPunching, PlayerPunching;
        /// <summary>The hand the player is punching with.</summary>
        public Hand PlayerHand;
    }

    public struct BrainOrder
    {
        public BrainAction Action;
        public PunchType Punch;
        /// <summary>Metres per second towards the player, and to the side.</summary>
        public float Forward, Side;
        /// <summary>Which way to slip: -1 or 1.</summary>
        public float SlipSide;
    }

    /// <summary>Decides what the opponent does: keep out of range, step in, attack, defend and rest.</summary>
    public sealed class OpponentBrain
    {
        /// <summary>Nobody wants to stand nearer than this, however hard they press.</summary>
        const float Nearest = 0.7f;
        const float TiredAt = 25f, FreshAt = 45f;
        const float DefenceSeconds = 0.45f;
        const float NearRopes = 0.4f;
        static readonly PunchType[] Nothing = Array.Empty<PunchType>();

        readonly SparStyle style;
        readonly Random random;
        float restLeft, defendLeft, circleLeft;
        float circle = 1f;
        PunchType[] attack = Nothing;
        int thrown;
        PunchType[] answer;
        bool tired, sawPunch;
        BrainOrder defence;

        public OpponentBrain(SparStyle style, Random random)
        {
            this.style = style;
            this.random = random;
            restLeft = Between(style.RestMin, style.RestMax);
        }

        bool Attacking => thrown < attack.Length;

        public BrainOrder Tick(in BrainView view, float seconds)
        {
            bool newPunch = view.PlayerPunching && !sawPunch;
            sawPunch = view.PlayerPunching;
            tired = view.OwnStamina < (tired ? FreshAt : TiredAt);
            if (view.OwnPunching) return default;

            if (newPunch && defendLeft <= 0f && random.NextDouble() < style.Defence)
            {
                defendLeft = DefenceSeconds;
                answer = random.NextDouble() < style.CounterShare ? AnswerTo(view.PlayerHand) : null;
                defence = new BrainOrder
                {
                    Action = random.NextDouble() < style.SlipShare ? BrainAction.Slip : BrainAction.Block,
                    SlipSide = random.Next(2) == 0 ? -1f : 1f
                };
            }
            if (defendLeft > 0f)
            {
                defendLeft -= seconds;
                if (defendLeft > 0f) return defence;
                if (answer != null && !tired) Attack(answer);
            }

            if (!Attacking)
            {
                restLeft -= seconds;
                if (restLeft <= 0f && !tired) Attack(style.Combos[random.Next(style.Combos.Count)].Punches);
            }
            else if (tired) StopAttack();

            if (Attacking && view.Distance <= view.OwnReach)
            {
                PunchType punch = attack[thrown++];
                if (!Attacking) StopAttack();
                return new BrainOrder { Action = BrainAction.Punch, Punch = punch };
            }
            return Walk(view, seconds);
        }

        BrainOrder Walk(in BrainView view, float seconds)
        {
            circleLeft -= seconds;
            if (circleLeft <= 0f)
            {
                circleLeft = Between(2f, 4f);
                circle = random.Next(2) == 0 ? -1f : 1f;
            }
            if (view.RopeDistance < NearRopes && view.CentreSide != 0f) circle = Math.Sign(view.CentreSide);

            float wanted = Math.Max(Nearest, view.PlayerReach + style.Gap) + (tired ? 0.3f : 0f);
            if (Attacking) wanted = Math.Min(wanted, view.OwnReach - 0.1f);
            float error = view.Distance - wanted;
            float forward = Math.Abs(error) < 0.06f ? 0f : Math.Max(-1f, Math.Min(1f, error * 3f));
            return new BrainOrder { Forward = forward * style.Speed, Side = circle * style.Speed * 0.45f };
        }

        void Attack(PunchType[] punches)
        {
            attack = punches;
            thrown = 0;
        }

        /// <summary>One of the counters made for this hand, or a single punch if there is none.</summary>
        PunchType[] AnswerTo(Hand hand)
        {
            Counter[] fitting = style.Counters.Where(c => c.Against == Hand.Either || c.Against == hand).ToArray();
            return fitting.Length > 0 ? fitting[random.Next(fitting.Length)].Punches
                : new[] { style.Combos[random.Next(style.Combos.Count)].Punches[0] };
        }

        void StopAttack()
        {
            Attack(Nothing);
            restLeft = Between(style.RestMin, style.RestMax);
        }

        float Between(float low, float high) => low + (high - low) * (float)random.NextDouble();
    }
}

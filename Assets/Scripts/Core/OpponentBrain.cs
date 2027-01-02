using System;
using System.Linq;

namespace SlipTrainer
{
    public enum BrainAction { Move, Punch, Block, Slip }

    public enum Footwork { Walk, QuickStep, Pivot, AngleStep, CutOff, Stumble }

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
        /// <summary>How fast the player moves, in metres per second to the same side as BrainOrder.Side.</summary>
        public float PlayerSide;
    }

    public struct BrainOrder
    {
        public BrainAction Action;
        public PunchType Punch;
        /// <summary>Metres per second towards the player, and to the side. A positive side is away from the right hand of a player who faces them.</summary>
        public float Forward, Side;
        /// <summary>Which way to slip: -1 or 1.</summary>
        public float SlipSide;
        public Footwork Feet;
    }

    /// <summary>Decides what the opponent does: keep out of range, step in, attack, defend and rest.</summary>
    public sealed class OpponentBrain
    {
        /// <summary>Nobody wants to stand nearer than this, however hard they press.</summary>
        const float Nearest = 0.7f;
        const float TiredAt = 25f, FreshAt = 45f;
        const float DefenceSeconds = 0.45f;
        /// <summary>From this skill up they know the clever steps. Below the other one they lose their balance.</summary>
        const float Clever = 0.6f, Clumsy = 0.3f;
        /// <summary>The quickest footwork, compared with their normal speed.</summary>
        const float Hurry = 1.5f;
        const float QuickIn = 0.22f, QuickOut = 0.26f, PivotSeconds = 0.4f, PivotMetres = 0.28f, AngleSeconds = 0.3f;
        const float StumbleSeconds = 0.5f, SteadySeconds = 6f, StumbleChance = 0.25f;
        /// <summary>Metres per second. A player who goes sideways faster than this is cut off.</summary>
        const float PlayerRuns = 0.3f;
        /// <summary>This near to the distance they like they stand still, and quick steps and pivots start a little further out.</summary>
        const float Near = 0.06f, AtRange = 0.25f;
        static readonly PunchType[] Nothing = Array.Empty<PunchType>();

        readonly SparStyle style;
        readonly Random random;
        float restLeft, defendLeft, circleLeft;
        /// <summary>0 before the first step.</summary>
        float circle;
        Footwork feet;
        float feetLeft, steadyLeft, cleverLeft;
        bool leaving;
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
            cleverLeft = Between(1f, 3f);
        }

        bool Attacking => thrown < attack.Length;

        public BrainOrder Tick(in BrainView view, float seconds)
        {
            bool newPunch = view.PlayerPunching && !sawPunch;
            sawPunch = view.PlayerPunching;
            tired = view.OwnStamina < (tired ? FreshAt : TiredAt);
            steadyLeft -= seconds;
            cleverLeft -= seconds;
            feetLeft -= seconds;
            if (feetLeft <= 0f) feet = Footwork.Walk;
            if (view.OwnPunching) return default;
            if (feet == Footwork.Stumble) return new BrainOrder { Feet = feet };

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
                if (!Attacking)
                {
                    leaving = style.Skill >= Clever && attack.Length > 1;
                    StopAttack();
                }
                return new BrainOrder { Action = BrainAction.Punch, Punch = punch };
            }
            return Walk(view, seconds);
        }

        BrainOrder Walk(in BrainView view, float seconds)
        {
            bool clever = style.Skill >= Clever;
            float before = circle;
            circleLeft -= seconds;
            if (circleLeft <= 0f)
            {
                circleLeft = Between(2f, 4f);
                // Away from the player's right hand, if they know that.
                circle = random.NextDouble() < 0.5 + 0.25 * style.Skill ? 1f : -1f;
            }
            // The better they are, the sooner they turn out of the ropes.
            bool ropes = view.RopeDistance < 0.21f + 0.6f * style.Skill && view.CentreSide != 0f;
            if (ropes) circle = Math.Sign(view.CentreSide);

            if (before != 0f && circle != before && style.Skill < Clumsy && steadyLeft <= 0f && random.NextDouble() < StumbleChance)
            {
                steadyLeft = StumbleSeconds + SteadySeconds;
                Start(Footwork.Stumble, StumbleSeconds);
                return new BrainOrder { Feet = feet };
            }

            float wanted = Math.Max(Nearest, view.PlayerReach + style.Gap) + (tired ? 0.3f : 0f);
            if (Attacking) wanted = Math.Min(wanted, view.OwnReach - 0.1f);
            float error = view.Distance - wanted;
            if (Attacking || ropes) feet = Footwork.Walk;
            else if (leaving) Start(Footwork.AngleStep, AngleSeconds);
            else if (clever && cleverLeft <= 0f && feet == Footwork.Walk && error > -Near && error < AtRange)
            {
                cleverLeft = Between(1.5f, 4f);
                if (random.NextDouble() < 0.6) Start(Footwork.QuickStep, QuickIn + QuickOut);
                else Start(Footwork.Pivot, PivotSeconds);
            }
            leaving = false;

            float fast = style.Speed * Hurry;
            switch (feet)
            {
                case Footwork.QuickStep:
                    bool inwards = feetLeft > QuickOut;
                    return new BrainOrder { Feet = feet, Forward = !inwards ? -fast : view.Distance > Nearest ? fast : 0f };
                case Footwork.Pivot:
                    return new BrainOrder { Feet = feet, Side = circle * Math.Min(fast, PivotMetres / PivotSeconds) };
                case Footwork.AngleStep:
                    return new BrainOrder { Feet = feet, Side = circle * fast * 0.9f, Forward = -fast * 0.4f };
            }

            float forward = Math.Abs(error) < Near ? 0f : Math.Max(-1f, Math.Min(1f, error * 3f));
            // Someone who presses does not follow a player who runs: they step into the way.
            if (clever && style.Gap < 0f && !ropes && Math.Abs(view.PlayerSide) > PlayerRuns)
                return new BrainOrder { Feet = Footwork.CutOff, Forward = forward * style.Speed, Side = Math.Sign(view.PlayerSide) * style.Speed * 0.9f };
            return new BrainOrder { Forward = forward * style.Speed, Side = circle * style.Speed * 0.45f };
        }

        void Start(Footwork step, float seconds)
        {
            feet = step;
            feetLeft = seconds;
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

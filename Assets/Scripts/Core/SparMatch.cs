using System;
using System.Collections.Generic;

namespace SlipTrainer
{
    public enum SparPhase { Ready, Fighting, Count, Rest, Over }
    public enum SparWinner { None, Player, Opponent, Draw }
    public enum SparEnding { None, Knockout, Points }

    public readonly struct ScoreCard
    {
        public readonly int Player, Opponent;

        public ScoreCard(int player, int opponent)
        {
            Player = player;
            Opponent = opponent;
        }

        public override string ToString() => Player + "-" + Opponent;
    }

    /// <summary>The rules of a bout: rounds, ten counts and points.</summary>
    public sealed class SparMatch
    {
        public const int Rounds = 3;
        public const float RoundSeconds = 120f, RestSeconds = 20f, ReadySeconds = 3f;
        const int CountOut = 10, KnockdownsToLose = 3;

        readonly int opponentRisesAt;
        readonly List<ScoreCard> cards = new List<ScoreCard>();
        float playerDamage, opponentDamage;
        int playerFellInRound, opponentFellInRound;
        float counted;

        public SparMatch(int opponentRisesAt, float roundSeconds = RoundSeconds)
        {
            RoundLength = roundSeconds;
            this.opponentRisesAt = opponentRisesAt;
            Clock = ReadySeconds;
        }

        /// <summary>Seconds in each round of this bout.</summary>
        public float RoundLength { get; }
        public SparPhase Phase { get; private set; } = SparPhase.Ready;
        public int Round { get; private set; } = 1;
        /// <summary>Seconds left of the phase. It stands still during a count.</summary>
        public float Clock { get; private set; }
        public int Count => (int)counted;
        public bool PlayerDown { get; private set; }
        public int PressesLeft { get; private set; }
        public int PlayerKnockdowns { get; private set; }
        public int OpponentKnockdowns { get; private set; }
        public SparWinner Winner { get; private set; }
        public SparEnding Ending { get; private set; }
        public IReadOnlyList<ScoreCard> Cards => cards;

        /// <summary>The opponent starts to rise just before they are back on their feet.</summary>
        public bool OpponentRising => Phase == SparPhase.Count && !PlayerDown && counted > opponentRisesAt - 1;

        public void Tick(float seconds)
        {
            if (Phase == SparPhase.Over) return;
            if (Phase == SparPhase.Count)
            {
                counted += seconds;
                if (!PlayerDown && counted >= opponentRisesAt) Phase = SparPhase.Fighting;
                else if (counted >= CountOut) Finish(PlayerDown ? SparWinner.Opponent : SparWinner.Player, SparEnding.Knockout);
                return;
            }

            // A long frame ends this phase, but never the next one too.
            Clock = Math.Max(0f, Clock - seconds);
            if (Clock > 0f) return;
            if (Phase == SparPhase.Fighting) EndRound();
            else
            {
                if (Phase == SparPhase.Rest) Round++;
                Phase = SparPhase.Fighting;
                Clock = RoundLength;
            }
        }

        public void Hit(bool byPlayer, float damage)
        {
            if (Phase != SparPhase.Fighting) return;
            if (byPlayer) playerDamage += damage;
            else opponentDamage += damage;
        }

        public void KnockDown(bool player)
        {
            if (Phase != SparPhase.Fighting) return;
            PlayerDown = player;
            counted = 0f;
            int falls;
            if (player)
            {
                playerFellInRound++;
                falls = ++PlayerKnockdowns;
                PressesLeft = 5 + 5 * falls;
            }
            else
            {
                opponentFellInRound++;
                falls = ++OpponentKnockdowns;
            }
            if (falls >= KnockdownsToLose) Finish(player ? SparWinner.Opponent : SparWinner.Player, SparEnding.Knockout);
            else Phase = SparPhase.Count;
        }

        public void PressToRise()
        {
            if (Phase == SparPhase.Count && PlayerDown && --PressesLeft <= 0) Phase = SparPhase.Fighting;
        }

        void EndRound()
        {
            cards.Add(new ScoreCard(
                (playerDamage >= opponentDamage ? 10 : 9) - playerFellInRound,
                (opponentDamage >= playerDamage ? 10 : 9) - opponentFellInRound));
            playerDamage = opponentDamage = 0f;
            playerFellInRound = opponentFellInRound = 0;
            if (Round < Rounds)
            {
                Phase = SparPhase.Rest;
                Clock = RestSeconds;
                return;
            }

            int lead = 0;
            foreach (ScoreCard card in cards) lead += card.Player - card.Opponent;
            Finish(lead > 0 ? SparWinner.Player : lead < 0 ? SparWinner.Opponent : SparWinner.Draw, SparEnding.Points);
        }

        void Finish(SparWinner winner, SparEnding ending)
        {
            Phase = SparPhase.Over;
            Winner = winner;
            Ending = ending;
        }
    }
}

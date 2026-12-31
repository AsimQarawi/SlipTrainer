using System;

namespace SlipTrainer
{
    /// <summary>Turns the speed of a real hand into separate punches. Use one for each hand, and start it with "new".</summary>
    public struct PunchReader
    {
        // Metres per second. Lower them if real punches are missed or feel too weak.
        public const float StartSpeed = 1.5f;
        public const float FullPowerSpeed = 6f;
        const float EndSpeed = 0.7f;
        const float LongestPunch = 0.6f;
        const float ImpossibleSpeed = 15f;

        float lasted;
        bool mustSlowDown;

        public bool Live { get; private set; }
        /// <summary>True for the one update in which a punch ended without landing.</summary>
        public bool JustMissed { get; private set; }
        /// <summary>The fastest moment of the punch, in metres per second.</summary>
        public float Peak { get; private set; }
        /// <summary>From 0 to 1.</summary>
        public float Power => Math.Max(0f, Math.Min(1f, (Peak - StartSpeed) / (FullPowerSpeed - StartSpeed)));

        /// <summary>Call once a frame. awaySpeed is how fast the hand leaves the head. Returns true when a punch starts.</summary>
        public bool Update(float speed, float awaySpeed, float seconds)
        {
            JustMissed = false;
            if (speed > ImpossibleSpeed) return false; // the headset lost the hand for a moment
            if (Live)
            {
                Peak = Math.Max(Peak, speed);
                lasted += seconds;
                if (speed >= EndSpeed && lasted <= LongestPunch) return false;
                Live = false;
                JustMissed = true;
                mustSlowDown = speed >= EndSpeed;
                return false;
            }

            if (speed < EndSpeed) mustSlowDown = false;
            if (mustSlowDown || speed <= StartSpeed || awaySpeed <= speed * 0.3f) return false;
            Live = true;
            Peak = speed;
            lasted = 0f;
            return true;
        }

        /// <summary>The punch hit something. The hand must slow down before it can punch again.</summary>
        public void Landed()
        {
            Live = false;
            mustSlowDown = true;
        }
    }
}

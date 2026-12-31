using System;

namespace SlipTrainer
{
    public enum PunchType { Jab, Cross, LeftHook, RightHook, Uppercut }

    public enum Dodge { None, SlipLeft, SlipRight, RollUnder, LeanBack }

    /// <summary>The lesson itself: which escape answers which punch, and why.</summary>
    public static class PunchBook
    {
        public static readonly PunchType[] All =
            { PunchType.Jab, PunchType.Cross, PunchType.LeftHook, PunchType.RightHook, PunchType.Uppercut };

        public static Dodge AnswerTo(PunchType punch)
        {
            switch (punch)
            {
                case PunchType.Jab: return Dodge.SlipRight;
                case PunchType.Cross: return Dodge.SlipLeft;
                case PunchType.LeftHook:
                case PunchType.RightHook: return Dodge.RollUnder;
                case PunchType.Uppercut: return Dodge.LeanBack;
                default: throw new ArgumentOutOfRangeException(nameof(punch));
            }
        }

        public static string NameOf(PunchType punch)
        {
            switch (punch)
            {
                case PunchType.LeftHook: return "left hook";
                case PunchType.RightHook: return "right hook";
                default: return punch.ToString().ToLowerInvariant();
            }
        }

        public static string NameOf(Dodge dodge)
        {
            switch (dodge)
            {
                case Dodge.SlipLeft: return "slip left";
                case Dodge.SlipRight: return "slip right";
                case Dodge.RollUnder: return "roll under";
                case Dodge.LeanBack: return "lean back";
                default: return "no dodge";
            }
        }

        public static string KeyFor(Dodge dodge)
        {
            switch (dodge)
            {
                case Dodge.SlipLeft: return "LEFT ARROW";
                case Dodge.SlipRight: return "RIGHT ARROW";
                case Dodge.RollUnder: return "DOWN ARROW";
                case Dodge.LeanBack: return "UP ARROW";
                default: return "";
            }
        }

        /// <summary>How to recognise the punch.</summary>
        public static string CueFor(PunchType punch)
        {
            switch (punch)
            {
                case PunchType.Jab: return "Their front (left) hand comes straight at you, from your right.";
                case PunchType.Cross: return "Their back (right) hand comes straight at you, from your left.";
                case PunchType.LeftHook: return "Their left hand swings wide, from your right.";
                case PunchType.RightHook: return "Their right hand swings wide, from your left.";
                default: return "Their hand drops low, then rises to your chin.";
            }
        }

        public static string ReasonFor(PunchType punch)
        {
            switch (punch)
            {
                case PunchType.Jab: return "slip right, outside the arm.";
                case PunchType.Cross: return "slip left, outside the arm.";
                case PunchType.LeftHook:
                case PunchType.RightHook: return "roll under it. Slipping sideways leaves your head in its path.";
                default: return "lean back, so it rises in front of you.";
            }
        }
    }
}

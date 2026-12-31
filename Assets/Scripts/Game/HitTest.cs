using UnityEngine;

namespace SlipTrainer
{
    /// <summary>The places on a boxer that a punch can touch.</summary>
    public struct BodyPoints
    {
        public Vector3 Head, Chest, Hips, Left, Right;
    }

    /// <summary>Finds what a moving glove touches first, however fast it moves.</summary>
    public static class HitTest
    {
        // How close the middle of a glove comes to the middle of what it hits, in metres.
        public const float HeadRadius = 0.21f;
        public const float BodyRadius = 0.26f;
        public const float GuardRadius = 0.19f;
        // Hands below the chin, or far from the face, protect nothing.
        const float ChinBelowFace = 0.16f, GuardDistance = 0.45f;

        /// <summary>Whether one glove is held high enough to stop a punch it meets.</summary>
        public static bool Raised(Vector3 glove, Vector3 face) => glove.y > face.y - ChinBelowFace;

        /// <summary>Whether both gloves cover the face. That stops every punch to the head.</summary>
        public static bool Covers(Vector3 left, Vector3 right, Vector3 face) =>
            Raised(left, face) && Raised(right, face) && Vector3.Distance(left, face) < GuardDistance && Vector3.Distance(right, face) < GuardDistance;

        /// <summary>Whether two moving points come within the radius during a frame, and when (0 = start, 1 = end).</summary>
        public static bool Sweep(Vector3 gloveFrom, Vector3 gloveTo, Vector3 targetFrom, Vector3 targetTo, float radius, out float when)
        {
            when = 0f;
            Vector3 start = gloveFrom - targetFrom;
            float c = start.sqrMagnitude - radius * radius;
            if (c <= 0f) return true;
            Vector3 move = gloveTo - targetTo - start;
            float a = move.sqrMagnitude, b = Vector3.Dot(start, move);
            float inside = b * b - a * c;
            if (b >= 0f || a < 1e-9f || inside < 0f) return false;
            when = (-b - Mathf.Sqrt(inside)) / a;
            return when <= 1f;
        }

        /// <summary>For a punch that was aimed with a key: it only counts where it was aimed.</summary>
        public static bool Aimed(bool atHead, Vector3 gloveFrom, Vector3 gloveTo, in BodyPoints before, in BodyPoints now) =>
            atHead ? Sweep(gloveFrom, gloveTo, before.Head, now.Head, HeadRadius, out _)
                : Sweep(gloveFrom, gloveTo, (before.Chest + before.Hips) * 0.5f, (now.Chest + now.Hips) * 0.5f, BodyRadius, out _);

        /// <summary>What the punch meets first. Gloves only count when they are up to block.</summary>
        public static HitZone? First(Vector3 gloveFrom, Vector3 gloveTo, in BodyPoints before, in BodyPoints now, bool blocking)
        {
            HitZone? first = null;
            float earliest = float.MaxValue;
            // Gloves come first in the list, so they win a tie.
            if (blocking)
            {
                Try(before.Left, now.Left, GuardRadius, HitZone.Glove);
                Try(before.Right, now.Right, GuardRadius, HitZone.Glove);
            }
            Try(before.Head, now.Head, HeadRadius, HitZone.Head);
            Try(before.Chest, now.Chest, BodyRadius, HitZone.Body);
            Try((before.Chest + before.Hips) * 0.5f, (now.Chest + now.Hips) * 0.5f, BodyRadius, HitZone.Body);
            Try(before.Hips, now.Hips, BodyRadius, HitZone.Body);
            return first;

            void Try(Vector3 from, Vector3 to, float radius, HitZone zone)
            {
                if (!Sweep(gloveFrom, gloveTo, from, to, radius, out float when) || when >= earliest) return;
                earliest = when;
                first = zone;
            }
        }
    }
}

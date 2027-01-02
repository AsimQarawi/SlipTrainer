using UnityEngine;

namespace SlipTrainer
{
    /// <summary>A foot that stays where it is until the body has moved on, then takes a step.</summary>
    class Foot
    {
        Vector3 from, to, at;
        float done = 1f, high;

        public bool Moving => done < 1f;
        /// <summary>Where it is, flat on the canvas.</summary>
        public Vector3 Place => at;
        /// <summary>0 on the canvas, 1 at the top of a step.</summary>
        public float Lift => Mathf.Pow(Mathf.Sin(done * Mathf.PI), 2f);
        public Vector3 Position => at + Vector3.up * (Lift * high);

        public void Plant(Vector3 place)
        {
            from = to = at = place;
            done = 1f;
        }

        /// <summary>A beginner (good is 0) waits too long and then takes a long, high step. A pro (1) takes short, low ones.</summary>
        public void Follow(Vector3 wanted, Vector3 speed, bool mayStep, float good, float deltaSeconds)
        {
            float pace = speed.magnitude;
            if (!Moving)
            {
                float gap = Vector3.Distance(at, wanted);
                float when = Mathf.Lerp(Mathf.Lerp(0.09f, 0.035f, good), Mathf.Lerp(0.24f, 0.08f, good), pace * 3f);
                if (gap < when || (!mayStep && gap < 0.34f)) return;
                from = at;
                done = 0f;
                high = Mathf.Lerp(0.1f, 0.025f, good);
            }
            to = wanted + Vector3.ClampMagnitude(speed * Mathf.Lerp(0.22f, 0.1f, good), 0.2f);
            // Quick feet when they hurry, a calm step when they do not.
            done = Mathf.Min(1f, done + deltaSeconds / Mathf.Lerp(Mathf.Lerp(0.34f, 0.2f, good), Mathf.Lerp(0.28f, 0.14f, good), pace));
            at = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, done));
        }
    }

    /// <summary>Where the body's weight is. The feet carry the hips, and the chest swings after the hips.</summary>
    class Weight
    {
        const float Furthest = 0.1f, LongestTrail = 0.08f;
        Ease hipsX, hipsZ;
        Spring chestX, chestZ, swing;

        /// <summary>How far the hips are from the middle of the boxer's place in the ring.</summary>
        public Vector3 Hips => new Vector3(hipsX.Value, 0f, hipsZ.Value);
        /// <summary>How far the chest is behind the hips, or has swung past them.</summary>
        public Vector3 Chest { get; private set; }
        /// <summary>The shoulders' answer to a step, a moment later: positive for the front foot, negative for the back one.</summary>
        public float Swing => swing.Value;

        public void Stand(Vector3 place)
        {
            hipsX = hipsZ = new Ease(0f);
            chestX = new Spring(place.x);
            chestZ = new Spring(place.z);
            swing = new Spring(0f);
            Chest = Vector3.zero;
        }

        public void Knock(Vector3 speed)
        {
            chestX.Push(speed.x);
            chestZ.Push(speed.z);
        }

        /// <summary>"usual" is the middle between the feet when they stand where they should.</summary>
        public void Move(Vector3 place, Vector3 usual, Vector3 speed, Foot front, Foot back, float seconds)
        {
            if (seconds <= 0f) return;
            // Between the feet, and over the one that stays down while the other steps.
            Vector3 middle = (front.Place + back.Place) * 0.5f;
            Vector3 over = (back.Place - front.Place) * (0.07f * (front.Lift - back.Lift));
            Vector3 goal = Vector3.ClampMagnitude((middle - usual) * 0.35f + over, Furthest);
            hipsX.To(goal.x, 0.12f, seconds);
            hipsZ.To(goal.z, 0.12f, seconds);

            swing.To(front.Lift - back.Lift, 0f, 1.6f, 0.45f, seconds);
            Vector3 hips = place + Hips;
            chestX.To(hips.x, speed.x, 1.9f, 0.45f, seconds);
            chestZ.To(hips.z, speed.z, 1.9f, 0.45f, seconds);
            Chest = Vector3.ClampMagnitude(new Vector3(chestX.Value - hips.x, 0f, chestZ.Value - hips.z), LongestTrail);
        }
    }
}

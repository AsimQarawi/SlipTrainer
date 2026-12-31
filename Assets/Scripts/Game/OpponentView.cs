using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>
    /// Poses the opponent for a punch at a given progress (0 = start, 1 = lands).
    /// The opponent faces -Z in a right-handed stance, so their left (front) hand
    /// is on the player's right (+X).
    /// </summary>
    public class OpponentView : MonoBehaviour
    {
        const float WindupShare = 0.35f;
        const float LungeDistance = 0.42f;
        const float RetractSeconds = 0.35f;
        const float StanceTurn = 22f;
        const float KneeBend = 0.075f;
        static readonly Vector3 Target = new Vector3(0f, 1.55f, 0.24f);
        /// <summary>In sparring a punch really touches the face.</summary>
        static readonly Vector3 HitTarget = new Vector3(0f, 1.57f, 0.02f);
        static readonly Vector3 LessonFace = new Vector3(0f, 1.6f, 0f);
        static readonly Vector3 FrontFoot = new Vector3(0.17f, 0f, -0.2f);
        static readonly Vector3 BackFoot = new Vector3(-0.19f, 0f, 0.26f);

        [Tooltip("Filled in by Slip Trainer > Rebuild Scene, from Assets/Boxers")]
        [SerializeField] BoxerCard[] boxers;
        [Tooltip("One for each boxer, in the same order")]
        [SerializeField] BoxerBody[] bodies;

        BoxerBody body;
        Vector3 home;
        Vector3 aim;
        Vector3 aimGoal;
        Vector3 aimVelocity;
        float retract = 1f;
        PunchType lastPunch;

        // Sparring only: where the opponent stands in the ring, and what they are doing.
        bool sparring;
        Vector3 place;
        Quaternion heading = Quaternion.identity;
        readonly Foot front = new Foot(), back = new Foot();
        float reached = 1f;
        float block, slip, fall, flinch;
        Vector3 flinchTurn;

        void Awake()
        {
            home = transform.position;
            Show(boxers[0]);
        }

        /// <summary>Everyone the player can train and spar with, easiest first.</summary>
        public IReadOnlyList<BoxerCard> Boxers => boxers;

        /// <summary>Changes who the player is training with.</summary>
        public void Show(BoxerCard boxer)
        {
            body = bodies[Array.IndexOf(boxers, boxer)];
            foreach (BoxerBody other in bodies) other.gameObject.SetActive(other == body);
        }

        /// <summary>Where a punch could touch the opponent, as last drawn.</summary>
        public BodyPoints Points => body.Points;

        /// <summary>The turn that makes a boxer standing at "from" face "to".</summary>
        public static float HeadingTo(Vector3 from, Vector3 to) => Mathf.Atan2(from.x - to.x, from.z - to.z) * Mathf.Rad2Deg;

        /// <summary>Starts sparring at a place in the ring.</summary>
        public void Enter(Vector3 feet, float turn)
        {
            sparring = true;
            place = feet;
            heading = Quaternion.Euler(0f, turn, 0f);
            front.Plant(feet + heading * FrontFoot);
            back.Plant(feet + heading * BackFoot);
            retract = reached = 1f;
            block = slip = fall = flinch = 0f;
        }

        /// <summary>Back to the lesson, in the usual place.</summary>
        public void Leave()
        {
            sparring = false;
            aim = aimGoal = aimVelocity = Vector3.zero;
            retract = reached = 1f;
            block = slip = fall = flinch = 0f;
            transform.SetPositionAndRotation(home, Quaternion.identity);
        }

        /// <summary>Moves the opponent, with real steps. Call before drawing the punch or guard.</summary>
        public void Walk(Vector3 feet, float turn, float deltaSeconds)
        {
            Vector3 speed = deltaSeconds > 0f ? (feet - place) / deltaSeconds : Vector3.zero;
            place = feet;
            heading = Quaternion.Euler(0f, turn, 0f);
            Vector3 ahead = Vector3.ClampMagnitude(speed * 0.12f, 0.12f);
            front.Follow(place + heading * FrontFoot, ahead, !back.Moving, deltaSeconds);
            back.Follow(place + heading * BackFoot, ahead, !front.Moving, deltaSeconds);
            flinch = Mathf.MoveTowards(flinch, 0f, deltaSeconds * 4f);
        }

        /// <summary>Where the opponent aims: the middle of the player's face.</summary>
        public void AimAt(Vector3 face) => aim = ToLesson(face) - LessonFace;

        /// <summary>Blocking and falling run from 0 to 1, slipping from -1 to 1.</summary>
        public void Defend(float blockGoal, float slipGoal, float fallGoal, float deltaSeconds)
        {
            block = Mathf.MoveTowards(block, blockGoal, deltaSeconds * 9f);
            slip = Mathf.MoveTowards(slip, slipGoal, deltaSeconds * 6f);
            fall = Mathf.MoveTowards(fall, fallGoal, deltaSeconds * (fallGoal > fall ? 1.4f : 1.1f));
        }

        /// <summary>Knocks the head or body back.</summary>
        public void Flinch(HitZone zone, float power)
        {
            flinch = 1f;
            float amount = 0.4f + 0.6f * power;
            flinchTurn = zone == HitZone.Head ? new Vector3(24f, 0f, 0f) * amount : zone == HitZone.Body ? new Vector3(-20f, 0f, 0f) * amount : new Vector3(5f, 0f, 0f) * amount;
        }

        /// <summary>Stops a punch where it is; ShowGuard then pulls it back.</summary>
        public void StopPunch(float progress) => reached = progress;

        /// <summary>Turns a place in the ring into the lesson's space, where the opponent stands at home facing -Z.</summary>
        Vector3 ToLesson(Vector3 point) => home + Quaternion.Inverse(heading) * (point - place);

        /// <summary>How far the player's head is from its usual place. The opponent moves to match between punches.</summary>
        public void Follow(Vector3 headOffset) => aimGoal = Vector3.ClampMagnitude(headOffset, 0.6f);

        public void ShowPunch(PunchType punch, float progress)
        {
            lastPunch = punch;
            retract = 0f;
            reached = 1f;
            Pose(punch, progress, 1f);
        }

        /// <summary>Call every frame between punches: pulls the hand back, then idles.</summary>
        public void ShowGuard(float deltaSeconds)
        {
            if (deltaSeconds > 0f && !sparring) aim = Vector3.SmoothDamp(aim, aimGoal, ref aimVelocity, 0.18f, Mathf.Infinity, deltaSeconds);
            retract = Mathf.Min(1f, retract + deltaSeconds / RetractSeconds);
            Pose(lastPunch, reached, 1f - Mathf.SmoothStep(0f, 1f, retract));
        }

        void Pose(PunchType punch, float progress, float weight)
        {
            float windup = Mathf.SmoothStep(0f, 1f, progress / WindupShare);
            float strike = Mathf.Clamp01((progress - WindupShare) / (1f - WindupShare));
            strike = Mathf.Pow(strike, 1.3f);

            bool leftHand = punch == PunchType.Jab || punch == PunchType.LeftHook;
            bool hook = punch == PunchType.LeftHook || punch == PunchType.RightHook;
            bool straight = punch == PunchType.Jab || punch == PunchType.Cross;
            float side = leftHand ? 1f : -1f;
            float idle = 1f - weight;

            Vector3 stand = sparring ? home : home + new Vector3(aim.x, 0f, aim.z);
            // In a lesson the player is always the same distance away; in sparring the step has to fit.
            float distance = stand.z - aim.z;
            float stepIn = sparring ? Mathf.Clamp(distance - 0.88f, 0f, 0.6f) : LungeDistance;

            // Body: bounce on the toes between punches, then step in behind the punch.
            float bounce = Mathf.Abs(Mathf.Sin(Time.time * 3.4f)) * 0.022f * idle;
            float sway = Mathf.Sin(Time.time * 1.7f) * 0.018f * idle;
            float lunge = strike * weight;
            Vector3 position = stand + new Vector3(sway + 0.16f * slip, -0.05f * Mathf.Abs(slip), -stepIn * lunge);

            // The punching shoulder loads back, then drives forward.
            float turn = punch == PunchType.Jab ? 16f : leftHand ? 40f : 58f;
            float twist = StanceTurn + side * turn * (strike - 0.3f * windup * (1f - strike)) * weight;
            float crouch = punch == PunchType.Uppercut ? windup * (1f - strike) * weight : 0f;

            Vector3 breath = new Vector3(0f, Mathf.Sin(Time.time * 2.6f) * 0.006f, 0f);
            Vector3 leftGuard = position + new Vector3(0.13f, 1.46f + bounce, -0.36f) + breath;
            Vector3 rightGuard = position + new Vector3(-0.12f, 1.47f + bounce, -0.24f) - breath;
            if (sparring)
            {
                leftGuard = Vector3.Lerp(leftGuard, position + new Vector3(0.075f, 1.6f, -0.3f), block);
                rightGuard = Vector3.Lerp(rightGuard, position + new Vector3(-0.075f, 1.6f, -0.29f), block);
                leftGuard = Vector3.Lerp(leftGuard, position + new Vector3(0.5f, 1.05f, -0.1f), fall);
                rightGuard = Vector3.Lerp(rightGuard, position + new Vector3(-0.5f, 1.05f, -0.1f), fall);
            }
            Vector3 guard = leftHand ? leftGuard : rightGuard;

            // Elbows hang down in guard and lift to shoulder height for a hook. Straight punches turn the fist over.
            var punching = new GlovePose
            {
                Position = Vector3.Lerp(guard, aim + GlovePath(punch, side, guard - aim, windup, strike, sparring ? distance / home.z : 1f, sparring ? HitTarget : Target), weight),
                ElbowSide = ElbowSide(side, hook ? windup * weight : 0f),
                Turn = straight ? 70f * strike * weight : 0f,
                MustReach = true
            };
            var guarding = new GlovePose { Position = leftHand ? rightGuard : leftGuard, ElbowSide = ElbowSide(-side, 0f) };

            // Feet stay planted: the front one steps in, the back one pushes and drags.
            float step = Mathf.Sin(Mathf.Clamp01(lunge) * Mathf.PI) * 0.04f;
            Vector3 frontFoot = sparring ? Vector3.Lerp(ToLesson(front.Position), stand + new Vector3(0.2f, 0f, -0.04f), fall) : stand + FrontFoot;
            Vector3 backFoot = sparring ? Vector3.Lerp(ToLesson(back.Position), stand + new Vector3(-0.2f, 0f, -0.04f), fall) : stand + BackFoot;
            Quaternion hit = Quaternion.Euler(flinchTurn * (flinch * flinch));
            transform.SetPositionAndRotation(home, Quaternion.identity);
            body.Apply(new BoxerPose
            {
                Position = position,
                HipDrop = KneeBend * (1f - fall) - bounce * (1f - fall) + 0.03f * lunge + 0.07f * crouch,
                Chest = Quaternion.Slerp(Quaternion.identity, hit, 0.4f) * Quaternion.Euler(0f, 0f, -18f * slip) * Quaternion.Euler(-4f - 5f * lunge - 8f * crouch, twist, -side * (6f * crouch + 3f * windup * weight)),
                Head = hit * Quaternion.Euler(-4f - 6f * crouch, 0f, -side * 5f * windup * weight),
                Left = leftHand ? punching : guarding,
                Right = leftHand ? guarding : punching,
                Front = new FootPose { Position = frontFoot + new Vector3(0f, step, -stepIn * lunge), ToeOut = 8f },
                Back = new FootPose { Position = backFoot + new Vector3(0f, 0f, -0.32f / LungeDistance * stepIn * lunge), HeelLift = 14f * (1f - fall) + 26f * lunge, ToeOut = -28f }
            });
            if (sparring) PutInRing();
        }

        /// <summary>Moves the finished pose from the lesson's space to the opponent's place, lying down if they fell.</summary>
        void PutInRing()
        {
            float down = Mathf.SmoothStep(0f, 1f, fall);
            Vector3 feet = place + Vector3.up * (0.13f * down);
            // Someone who falls near the ropes lands inside them.
            Vector3 head = place + heading * Vector3.forward * 1.8f;
            float edge = RingBounds.Edge + 0.25f;
            Vector3 inside = new Vector3(Mathf.Clamp(head.x, -edge, edge), head.y, Mathf.Clamp(head.z, SparGame.CentreZ - edge, SparGame.CentreZ + edge));
            feet += (inside - head) * down;
            transform.SetPositionAndRotation(feet, heading * Quaternion.Euler(88f * down, 0f, 0f));
        }

        static Vector3 ElbowSide(float side, float flare) =>
            Vector3.Slerp(new Vector3(side * 0.35f, -1f, 0f), new Vector3(side, 0.1f, 0f), flare);

        static Vector3 GlovePath(PunchType punch, float side, Vector3 guard, float windup, float strike, float stretch, Vector3 target)
        {
            Vector3 loaded;
            Vector3 bend;
            switch (punch)
            {
                case PunchType.Jab:
                    loaded = guard + new Vector3(0f, 0.02f, 0.05f);
                    bend = Vector3.Lerp(loaded, target, 0.5f);
                    break;
                case PunchType.Cross:
                    loaded = guard + new Vector3(-0.05f, 0.02f, 0.11f);
                    bend = Vector3.Lerp(loaded, target, 0.5f);
                    break;
                case PunchType.Uppercut:
                    loaded = new Vector3(side * 0.2f, 1.2f, 0.9f);
                    bend = new Vector3(side * 0.1f, 1.4f, 0.65f);
                    break;
                default:
                    loaded = new Vector3(side * 0.52f, 1.5f, 1.0f);
                    bend = new Vector3(side * 0.62f, 1.56f, 0.4f);
                    break;
            }
            if (punch != PunchType.Jab && punch != PunchType.Cross)
            {
                loaded.z *= stretch;
                bend.z *= stretch;
            }
            Vector3 start = Vector3.Lerp(guard, loaded, windup);
            return Vector3.Lerp(Vector3.Lerp(start, bend, strike), Vector3.Lerp(bend, target, strike), strike);
        }
    
        /// <summary>A foot that stays where it is until the body has moved on, then takes a step.</summary>
        class Foot
        {
            const float StepSeconds = 0.17f, StepWhen = 0.13f;
            Vector3 from, to, at;
            float done = 1f;

            public bool Moving => done < 1f;
            public Vector3 Position => at + Vector3.up * (Mathf.Sin(done * Mathf.PI) * 0.045f);

            public void Plant(Vector3 place)
            {
                from = to = at = place;
                done = 1f;
            }

            public void Follow(Vector3 wanted, Vector3 ahead, bool mayStep, float deltaSeconds)
            {
                if (!Moving)
                {
                    float gap = Vector3.Distance(at, wanted);
                    if (gap < StepWhen || (!mayStep && gap < StepWhen * 2.5f)) return;
                    from = at;
                    done = 0f;
                }
                to = wanted + ahead;
                done = Mathf.Min(1f, done + deltaSeconds / StepSeconds);
                at = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, done));
            }
        }
    }
}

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
        Ease block, slip, fall;
        float flinch;
        Vector3 flinchTurn, hitTurn, hitSpeed;
        Vector3 target, speed;
        readonly Weight weightOnFeet = new Weight();
        /// <summary>How much they bounce on their toes: 1 between punches, 0 during one.</summary>
        Ease loose = new Ease(1f);

        void Awake()
        {
            home = transform.position;
            Show(boxers[0]);
        }

        /// <summary>Everyone the player can train and spar with, easiest first.</summary>
        public IReadOnlyList<BoxerCard> Boxers => boxers;

        /// <summary>Where the opponent stands between bouts.</summary>
        public Vector3 Home => home;
        public BoxerCard Shown { get; private set; }

        /// <summary>Changes who the player is training with.</summary>
        public void Show(BoxerCard boxer)
        {
            Shown = boxer;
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
            target = feet + heading * (LessonFace - home);
            aim = aimVelocity = Vector3.zero;
            StandEasy();
        }

        void StandEasy()
        {
            block = slip = fall = new Ease(0f);
            flinch = 0f;
            hitTurn = hitSpeed = speed = Vector3.zero;
            weightOnFeet.Stand(place);
        }

        /// <summary>Back to the lesson, in the usual place.</summary>
        public void Leave()
        {
            sparring = false;
            aim = aimGoal = aimVelocity = Vector3.zero;
            retract = reached = 1f;
            StandEasy();
            transform.SetPositionAndRotation(home, Quaternion.identity);
        }

        /// <summary>Moves the opponent, with real steps. Call before drawing the punch or guard.</summary>
        public void Walk(Vector3 feet, float turn, float deltaSeconds)
        {
            speed = deltaSeconds > 0f ? (feet - place) / deltaSeconds : Vector3.zero;
            place = feet;
            heading = Quaternion.Euler(0f, turn, 0f);
            // A push step: the foot on the side they are going to leads, and the other one follows.
            bool frontLeads = Vector3.Dot(speed, heading * (FrontFoot - BackFoot)) >= 0f;
            (Foot lead, Foot trail) = frontLeads ? (front, back) : (back, front);
            lead.Follow(place + heading * (frontLeads ? FrontFoot : BackFoot), speed, !trail.Moving, deltaSeconds);
            trail.Follow(place + heading * (frontLeads ? BackFoot : FrontFoot), speed, !lead.Moving, deltaSeconds);
            weightOnFeet.Move(place, heading, speed, front, back, deltaSeconds);
            flinch = Mathf.MoveTowards(flinch, 0f, deltaSeconds * 4f);
            hitTurn = Vector3.SmoothDamp(hitTurn, flinchTurn * (flinch * flinch), ref hitSpeed, 0.035f, Mathf.Infinity, deltaSeconds);
        }

        /// <summary>Where the opponent aims: the middle of the player's face.</summary>
        public void AimAt(Vector3 face) => target = face;

        /// <summary>Blocking and falling run from 0 to 1, slipping from -1 to 1.</summary>
        public void Defend(float blockGoal, float slipGoal, float fallGoal, float deltaSeconds)
        {
            block.To(blockGoal, 0.05f, deltaSeconds);
            slip.To(slipGoal, 0.07f, deltaSeconds);
            fall.To(fallGoal, fallGoal > fall.Value ? 0.3f : 0.4f, deltaSeconds);
        }

        /// <summary>Knocks the head or body back.</summary>
        public void Flinch(HitZone zone, float power)
        {
            flinch = 1f;
            float amount = 0.4f + 0.6f * power;
            if (sparring) weightOnFeet.Knock(heading * Vector3.forward * (zone == HitZone.Glove ? 0.25f : 0.7f) * amount);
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
            // Their own feet may still be moving, so the aim is worked out again every frame.
            if (sparring) aim = ToLesson(target) - LessonFace;
            Pose(punch, progress, 1f);
        }

        /// <summary>Call every frame between punches: pulls the hand back, then idles.</summary>
        public void ShowGuard(float deltaSeconds)
        {
            if (deltaSeconds > 0f) aim = Vector3.SmoothDamp(aim, sparring ? ToLesson(target) - LessonFace : aimGoal, ref aimVelocity, sparring ? 0.1f : 0.18f, Mathf.Infinity, deltaSeconds);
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
            float idle = loose.To(1f - weight, 0.08f, Time.deltaTime);
            float slip = this.slip.Value, block = this.block.Value, fall = Mathf.Clamp01(this.fall.Value);

            Vector3 stand = sparring ? home : home + new Vector3(aim.x, 0f, aim.z);
            // In a lesson the player is always the same distance away; in sparring the step has to fit.
            float distance = stand.z - aim.z;
            float stepIn = sparring ? Mathf.Clamp(distance - 0.88f, 0f, 0.6f) : LungeDistance;

            // Body: bounce on the toes between punches, then step in behind the punch.
            float rhythm = Time.time * 3.4f;
            float toes = Mathf.Sin(rhythm);
            float bounce = toes * toes * 0.014f * idle;
            // Between punches the weight rocks from foot to foot, never twice quite the same.
            float calm = idle * (1f - fall) * (1f - 0.35f * Mathf.Clamp01(speed.magnitude));
            float rock = Mathf.Sin(rhythm * 0.5f) * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 0.4f, 3f)) * calm;
            float roll = Mathf.Sin(rhythm * 0.5f - 0.9f) * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 0.4f, 8f)) * calm;
            // In the ring the feet carry the body along. Here that is turned into the lesson's space.
            float standing = 1f - fall;
            Vector3 carried = sparring ? Quaternion.Inverse(heading) * weightOnFeet.Hips * standing : Vector3.zero;
            Vector3 trailing = sparring ? Quaternion.Inverse(heading) * weightOnFeet.Chest * standing : Vector3.zero;
            float swing = sparring ? weightOnFeet.Swing * standing : 0f;
            float frontUp = sparring ? front.Lift * standing : 0f, backUp = sparring ? back.Lift * standing : 0f;
            float lunge = strike * weight;
            Vector3 position = stand + carried + new Vector3(0.01f * rock + 0.16f * slip, -0.05f * Mathf.Abs(slip), -0.012f * rock - stepIn * lunge);

            // The punching shoulder loads back, then drives forward.
            float turn = punch == PunchType.Jab ? 16f : leftHand ? 40f : 58f;
            float twist = StanceTurn + side * turn * (strike - 0.3f * windup * (1f - strike)) * weight;
            float crouch = punch == PunchType.Uppercut ? windup * (1f - strike) * weight : 0f;

            Vector3 breath = new Vector3(0f, Mathf.Sin(Time.time * 2.6f) * 0.006f, 0f);
            // The chest leans into the walk, arrives after the hips, and rolls with the rhythm.
            Vector3 walk = sparring ? Quaternion.Inverse(heading) * speed * standing : Vector3.zero;
            Quaternion lean = Quaternion.Euler(Mathf.Clamp(walk.z * 1.5f + trailing.z * 60f, -4.5f, 4.5f) - 0.9f * roll, 2.6f * roll + 3f * swing, Mathf.Clamp(walk.x * -1.2f - trailing.x * 60f, -3.5f, 3.5f) - 1.8f * roll + 1.8f * swing);

            Vector3 leftGuard = position + new Vector3(0.13f, 1.46f + bounce, -0.36f) + breath;
            Vector3 rightGuard = position + new Vector3(-0.12f, 1.47f + bounce, -0.24f) - breath;
            // The hands go where the chest goes, and keep moving a little on their own.
            Vector3 waist = position + Vector3.up;
            leftGuard = waist + lean * (leftGuard - waist) + new Vector3(0f, 0.5f, -1f) * (0.008f * Mathf.Sin(rhythm + 0.6f) * calm);
            rightGuard = waist + lean * (rightGuard - waist) + new Vector3(0f, 0.5f, -1f) * (0.007f * Mathf.Sin(rhythm + 2.4f) * calm);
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
            Quaternion hit = Quaternion.Euler(hitTurn);
            // The hips turn with the feet and dip on the side of the lifted one. In a punch they go first.
            float feetTurn = Mathf.Clamp(Vector3.SignedAngle(FrontFoot - BackFoot, Vector3.ProjectOnPlane(frontFoot - backFoot, Vector3.up), Vector3.up) * 0.5f, -14f, 14f) * standing;
            float hipsFirst = side * turn * 0.25f * Mathf.Sin(strike * Mathf.PI) * weight;
            Quaternion hips = Quaternion.Euler(0f, feetTurn + hipsFirst - 1.2f * roll - 1.5f * swing, 2.5f * (backUp - frontUp) + 0.8f * rock);
            // Wide feet bring the body down, and it rises as it passes over them.
            float spread = Mathf.Clamp(Vector3.ProjectOnPlane(frontFoot - backFoot, Vector3.up).magnitude - (FrontFoot - BackFoot).magnitude, 0f, 0.3f) * standing;
            transform.SetPositionAndRotation(home, Quaternion.identity);
            body.Apply(new BoxerPose
            {
                Position = position,
                HipDrop = KneeBend * (1f - fall) - bounce * (1f - fall) + 0.03f * lunge + 0.07f * crouch + 0.15f * spread - 0.008f * (frontUp + backUp) + 0.008f * Mathf.Abs(rock),
                Hips = hips,
                Chest = Quaternion.Slerp(Quaternion.identity, hit, 0.4f) * lean * Quaternion.Euler(0f, 0f, -18f * slip) * Quaternion.Euler(-4f - 5f * lunge - 8f * crouch, twist, -side * (6f * crouch + 3f * windup * weight)),
                Head = hit * Quaternion.Slerp(Quaternion.identity, lean, 0.35f) * Quaternion.Euler(-4f - 6f * crouch, 0f, -side * 5f * windup * weight),
                Left = leftHand ? punching : guarding,
                Right = leftHand ? guarding : punching,
                Front = new FootPose { Position = frontFoot + new Vector3(0f, step, -stepIn * lunge), HeelLift = 20f * frontUp + 5f * Mathf.Max(0f, -rock), ToeOut = 8f },
                Back = new FootPose { Position = backFoot + new Vector3(0f, 0f, -0.32f / LungeDistance * stepIn * lunge), HeelLift = 14f * (1f - fall) + 26f * lunge + 12f * backUp + 6f * Mathf.Max(0f, rock), ToeOut = -28f }
            });
            if (sparring) PutInRing();
        }

        /// <summary>Moves the finished pose from the lesson's space to the opponent's place, lying down if they fell.</summary>
        void PutInRing()
        {
            float down = Mathf.SmoothStep(0f, 1f, fall.Value);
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
            const float StepWhen = 0.15f, SettleWhen = 0.08f;
            Vector3 from, to, at;
            float done = 1f;

            public bool Moving => done < 1f;
            /// <summary>Where it is, flat on the canvas.</summary>
            public Vector3 Place => at;
            /// <summary>0 on the canvas, 1 at the top of a step.</summary>
            public float Lift => Mathf.Pow(Mathf.Sin(done * Mathf.PI), 2f);
            public Vector3 Position => at + Vector3.up * (Lift * 0.045f);

            public void Plant(Vector3 place)
            {
                from = to = at = place;
                done = 1f;
            }

            public void Follow(Vector3 wanted, Vector3 speed, bool mayStep, float deltaSeconds)
            {
                float pace = speed.magnitude;
                if (!Moving)
                {
                    float gap = Vector3.Distance(at, wanted);
                    float when = Mathf.Lerp(SettleWhen, StepWhen, pace * 3f);
                    if (gap < when || (!mayStep && gap < StepWhen * 2.5f)) return;
                    from = at;
                    done = 0f;
                }
                // Quick feet when they hurry, a calm step when they do not.
                to = wanted + Vector3.ClampMagnitude(speed * 0.15f, 0.18f);
                done = Mathf.Min(1f, done + deltaSeconds / Mathf.Lerp(0.24f, 0.16f, pace));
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

            public void Move(Vector3 place, Quaternion heading, Vector3 speed, Foot front, Foot back, float seconds)
            {
                if (seconds <= 0f) return;
                // Between the feet, and over the one that stays down while the other steps.
                Vector3 middle = (front.Place + back.Place) * 0.5f, usual = place + heading * (FrontFoot + BackFoot) * 0.5f;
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
}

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
        /// <summary>The stance that punches are thrown from, and how far each boxer leaves their own for it.</summary>
        const float PunchTurn = 22f, PunchPitch = -4f, PunchKnee = 0.075f, ShareOfPunchStance = 0.7f;
        /// <summary>Seconds a stumble shows, and metres that resting gloves keep from the middle of the face they look at.</summary>
        const float StumbleSeconds = 0.6f, FaceRoom = 0.22f;
        static readonly Vector3 Target = new Vector3(0f, 1.55f, 0.24f);
        /// <summary>In sparring a punch really touches the face.</summary>
        static readonly Vector3 HitTarget = new Vector3(0f, 1.57f, 0.02f);
        static readonly Vector3 LessonFace = new Vector3(0f, 1.6f, 0f);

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

        // How the boxer on show stands and idles.
        FightStyle[] styles;
        IdleMotion[] motions;
        FightStyle style;
        IdleMotion motion;
        Vector3 frontSpot, backSpot;
        /// <summary>0 at a distance, 1 when close enough to trade punches.</summary>
        Ease close;
        float stumbled = StumbleSeconds;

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
            styles = Array.ConvertAll(boxers, boxer => boxer.Look);
            motions = new IdleMotion[boxers.Length];
            for (int i = 0; i < boxers.Length; i++) motions[i] = new IdleMotion(styles[i], i);
            Show(boxers[0]);
        }

        /// <summary>Everyone the player can train and spar with, easiest first.</summary>
        public IReadOnlyList<BoxerCard> Boxers => boxers;

        /// <summary>Where the opponent stands between bouts.</summary>
        public Vector3 Home => home;
        public BoxerCard Shown { get; private set; }
        /// <summary>0 to 100. Tired boxers let their hands sink.</summary>
        public float Stamina { get; set; } = 100f;

        /// <summary>Changes who the player is training with.</summary>
        public void Show(BoxerCard boxer)
        {
            Shown = boxer;
            int index = Array.IndexOf(boxers, boxer);
            body = bodies[index];
            style = styles[index];
            motion = motions[index];
            frontSpot = At(style.FrontFoot);
            backSpot = At(style.BackFoot);
            foreach (BoxerBody other in bodies) other.gameObject.SetActive(other == body);
        }

        static Vector3 At(Spot spot) => new Vector3(spot.X, spot.Y, spot.Z);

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
            front.Plant(feet + heading * frontSpot);
            back.Plant(feet + heading * backSpot);
            retract = reached = 1f;
            target = feet + heading * (LessonFace - home);
            aim = aimVelocity = Vector3.zero;
            StandEasy();
        }

        void StandEasy()
        {
            block = slip = fall = new Ease(0f);
            flinch = 0f;
            stumbled = StumbleSeconds;
            Stamina = 100f;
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

        /// <summary>Moves the opponent, with real steps. Call before drawing the punch or guard. In a pivot the front foot stays down.</summary>
        public void Walk(Vector3 feet, float turn, float deltaSeconds, bool pivot = false)
        {
            speed = deltaSeconds > 0f ? (feet - place) / deltaSeconds : Vector3.zero;
            place = feet;
            heading = Quaternion.Euler(0f, turn, 0f);
            // A push step: the foot on the side they are going to leads, and the other one follows.
            Vector3 apart = frontSpot - backSpot, way = Quaternion.Inverse(heading) * speed;
            bool frontLeads = Vector3.Dot(way, apart) >= 0f;
            // A beginner going sideways starts with the wrong foot, so the feet cross.
            if (style.Skill < 0.3f && Mathf.Abs(way.x) > 0.1f && Mathf.Abs(way.x) > Mathf.Abs(way.z)) frontLeads = !frontLeads;
            (Foot lead, Foot trail) = frontLeads ? (front, back) : (back, front);
            Step(lead, !trail.Moving, pivot, deltaSeconds);
            Step(trail, !lead.Moving, pivot, deltaSeconds);
            weightOnFeet.Move(place, place + heading * (frontSpot + backSpot) * 0.5f, speed, front, back, deltaSeconds);
            flinch = Mathf.MoveTowards(flinch, 0f, deltaSeconds * 4f);
            hitTurn = Vector3.SmoothDamp(hitTurn, flinchTurn * (flinch * flinch), ref hitSpeed, 0.035f, Mathf.Infinity, deltaSeconds);
            stumbled = Mathf.Min(StumbleSeconds, stumbled + deltaSeconds);
        }

        void Step(Foot foot, bool mayStep, bool pivot, float deltaSeconds)
        {
            if (pivot && foot == front && !foot.Moving) return;
            foot.Follow(place + heading * (foot == front ? frontSpot : backSpot), speed, mayStep, style.Good, deltaSeconds);
        }

        /// <summary>They lose their balance for a moment.</summary>
        public void Stumble() => stumbled = 0f;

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

        public void ShowPunch(PunchType punch, float progress, float deltaSeconds)
        {
            lastPunch = punch;
            retract = 0f;
            reached = 1f;
            // Their own feet may still be moving, so the aim is worked out again every frame.
            if (sparring) aim = ToLesson(target) - LessonFace;
            Pose(punch, progress, 1f, deltaSeconds);
        }

        /// <summary>Call every frame between punches: pulls the hand back, then idles.</summary>
        public void ShowGuard(float deltaSeconds)
        {
            if (deltaSeconds > 0f) aim = Vector3.SmoothDamp(aim, sparring ? ToLesson(target) - LessonFace : aimGoal, ref aimVelocity, sparring ? 0.1f : 0.18f, Mathf.Infinity, deltaSeconds);
            retract = Mathf.Min(1f, retract + deltaSeconds / RetractSeconds);
            Pose(lastPunch, reached, 1f - Mathf.SmoothStep(0f, 1f, retract), deltaSeconds);
        }

        void Pose(PunchType punch, float progress, float weight, float deltaSeconds)
        {
            float windup = Mathf.SmoothStep(0f, 1f, progress / WindupShare);
            float strike = Mathf.Clamp01((progress - WindupShare) / (1f - WindupShare));
            strike = Mathf.Pow(strike, 1.3f);

            bool leftHand = punch == PunchType.Jab || punch == PunchType.LeftHook;
            bool hook = punch == PunchType.LeftHook || punch == PunchType.RightHook;
            bool straight = punch == PunchType.Jab || punch == PunchType.Cross;
            float side = leftHand ? 1f : -1f;
            float slip = this.slip.Value, block = this.block.Value, fall = Mathf.Clamp01(this.fall.Value);
            float standing = 1f - fall, good = style.Good;
            motion.Tick(deltaSeconds, Stamina);
            float calm = loose.To(1f - weight, 0.08f, deltaSeconds) * standing;
            // Every punch is thrown from nearly the same stance, whatever the guard.
            float throwing = windup * weight, squared = Mathf.Max(ShareOfPunchStance * throwing, fall);

            Vector3 stand = sparring ? home : home + new Vector3(aim.x, 0f, aim.z);
            // In a lesson the player is always the same distance away; in sparring the step has to fit.
            float distance = stand.z - aim.z;
            float stepIn = sparring ? Mathf.Clamp(distance - 0.88f, 0f, 0.6f) : LungeDistance;
            float near = close.To(Mathf.InverseLerp(1.5f, 0.85f, distance), 0.15f, deltaSeconds);

            // Between punches they bounce, and the weight rocks from foot to foot.
            float hop = motion.Hop * calm, rock = motion.Rock * calm, roll = motion.Roll * calm;
            // In the ring the feet carry the body along. Here that is turned into the lesson's space.
            Quaternion toLesson = Quaternion.Inverse(heading);
            Vector3 carried = sparring ? toLesson * weightOnFeet.Hips * standing : Vector3.zero;
            Vector3 trailing = sparring ? toLesson * weightOnFeet.Chest * standing : Vector3.zero;
            Vector3 walk = sparring ? toLesson * speed * standing : Vector3.zero;
            float swing = sparring ? weightOnFeet.Swing * standing : 0f;
            float frontUp = sparring ? front.Lift * standing : 0f, backUp = sparring ? back.Lift * standing : 0f;
            float lunge = strike * weight;
            Vector3 position = stand + carried + new Vector3(0.03f * rock + 0.16f * slip, -0.05f * Mathf.Abs(slip), -stepIn * lunge);

            // Losing balance: tips one way, swings back, arms out.
            float fallen = Mathf.Pow(Mathf.Sin(stumbled / StumbleSeconds * Mathf.PI), 2f) * standing;
            float tip = fallen * Mathf.Cos(stumbled * 7f);

            // The punching shoulder loads back, then drives forward.
            float turn = punch == PunchType.Jab ? 16f : leftHand ? 40f : 58f;
            float twist = Mathf.Lerp(style.Turn, PunchTurn, squared) + side * turn * (strike - 0.3f * windup * (1f - strike)) * weight;
            float crouch = punch == PunchType.Uppercut ? windup * (1f - strike) * weight : 0f;

            // The chest leans into the walk, arrives after the hips, and rolls with the rhythm. A beginner leans too much.
            float most = Mathf.Lerp(9f, 4.5f, good);
            Quaternion lean = Quaternion.Euler(
                Mathf.Clamp(walk.z * Mathf.Lerp(8f, 1.5f, good) + trailing.z * 60f, -most, most) - 0.9f * roll,
                2.6f * roll + 3f * swing,
                Mathf.Clamp(walk.x * Mathf.Lerp(-6f, -1.2f, good) - trailing.x * 60f, -most, most) - 1.8f * roll + 1.8f * swing);
            float pitch = Mathf.Lerp(style.Pitch + style.ClosePitch * near, PunchPitch, squared);
            float sway = motion.Sway * calm * Mathf.Lerp(0.7f, 1.2f, near);
            Quaternion upright = Quaternion.Euler(pitch + (motion.Nod + motion.Breath) * calm + 6f * tip, 0f, sway + 13f * tip);
            Quaternion hit = Quaternion.Euler(hitTurn);
            // The eyes stay on the player: the head hardly follows the body.
            float chin = Mathf.Lerp(style.Chin + 0.35f * Mathf.Min(0f, pitch + 10f), PunchPitch, squared) - motion.LookDown * calm - 6f * crouch;

            // Feet stay planted: the front one steps in, the back one pushes and drags.
            float step = Mathf.Sin(Mathf.Clamp01(lunge) * Mathf.PI) * 0.04f, offFloor = Mathf.Max(0f, hop - 0.022f) * 0.7f;
            Vector3 frontFoot = sparring ? Vector3.Lerp(ToLesson(front.Position), stand + new Vector3(0.2f, 0f, -0.04f), fall) : stand + frontSpot;
            Vector3 backFoot = sparring ? Vector3.Lerp(ToLesson(back.Position), stand + new Vector3(-0.2f, 0f, -0.04f), fall) : stand + backSpot;
            Vector3 usual = frontSpot - backSpot, apart = Vector3.ProjectOnPlane(frontFoot - backFoot, Vector3.up);
            // The hips turn with the feet and dip on the side of the lifted one. In a punch they go first.
            float feetTurn = Mathf.Clamp(Vector3.SignedAngle(usual, apart, Vector3.up) * 0.5f, -14f, 14f) * standing;
            float hipsFirst = side * turn * 0.25f * Mathf.Sin(strike * Mathf.PI) * weight;
            // Wide feet bring the body down, and it rises as it passes over them.
            float spread = Mathf.Clamp(apart.magnitude - usual.magnitude, 0f, 0.3f) * standing;
            float knee = Mathf.Lerp(style.Knee + style.CloseKnee * near, PunchKnee, ShareOfPunchStance * throwing) * standing;

            var pose = new BoxerPose
            {
                Position = position,
                HipDrop = knee - hop + 0.03f * lunge + 0.07f * crouch + 0.15f * spread - 0.008f * (frontUp + backUp) + 0.008f * Mathf.Abs(rock) + 0.04f * fallen,
                Hips = Quaternion.Euler(0f, feetTurn + hipsFirst - 1.2f * roll - 1.5f * swing, 2.5f * (backUp - frontUp) + 0.8f * rock),
                Chest = Quaternion.Slerp(Quaternion.identity, hit, 0.4f) * lean * Quaternion.Euler(0f, 0f, -18f * slip) * upright
                    * Quaternion.Euler(-5f * lunge - 8f * crouch, twist + (9f * motion.Twitch + 3f * motion.Rock) * calm, -side * (6f * crouch + 3f * windup * weight)),
                Head = hit * Quaternion.Slerp(Quaternion.identity, lean, 0.35f) * Quaternion.Euler(chin, motion.LookAside * calm, 0.4f * sway + 6f * tip - side * 5f * windup * weight),
                Front = new FootPose { Position = frontFoot + new Vector3(0f, step + offFloor, -stepIn * lunge), HeelLift = 20f * frontUp + 300f * hop + 4f * Mathf.Max(0f, -rock), ToeOut = style.FrontToe },
                Back = new FootPose { Position = backFoot + new Vector3(0f, offFloor, -0.32f / LungeDistance * stepIn * lunge), HeelLift = style.BackHeel * standing + 26f * lunge + 12f * backUp + 300f * hop + 5f * Mathf.Max(0f, rock), ToeOut = style.BackToe }
            };
            transform.SetPositionAndRotation(home, Quaternion.identity);

            // The hands rest beside the head, and go with it and with the turning shoulders. The punching hand leaves from there.
            Vector3 middle = body.HandsFrom(pose);
            float size = body.RestHead.y / 1.7f, sink = style.Sink(Stamina) + 0.13f * (1f - good) * throwing;
            Quaternion with = Quaternion.Euler(0f, 0.95f * (twist - Mathf.Lerp(style.Turn, PunchTurn, squared)), 0f);
            Vector3 leftGuard = middle + with * At(style.LeftHand) * size + At(motion.LeftDrift) * calm + Vector3.down * sink;
            Vector3 rightGuard = middle + with * At(style.RightHand) * size + At(motion.RightDrift) * calm + Vector3.down * (sink + motion.Forget * calm);
            leftGuard += new Vector3(0.2f, -0.12f, 0.05f) * fallen + new Vector3(0f, 0.01f, -0.04f) * (motion.Twitch * calm);
            rightGuard += new Vector3(-0.28f, -0.2f, 0.05f) * fallen;
            // The better they are, the closer the other hand protects the chin during a punch.
            float cover = 0.8f * good * throwing;
            if (!leftHand) leftGuard = Vector3.Lerp(leftGuard, middle + with * (style.Guard == GuardStyle.Philly ? new Vector3(0.14f, -0.42f, -0.3f) : new Vector3(0.12f, -0.07f, -0.22f)) * size, cover);
            if (leftHand) rightGuard = Vector3.Lerp(rightGuard, middle + with * new Vector3(-0.085f, -0.07f, -0.2f) * size, cover);
            if (sparring)
            {
                leftGuard = Vector3.Lerp(leftGuard, middle + new Vector3(0.075f, -0.07f, -0.25f) * size, block);
                rightGuard = Vector3.Lerp(rightGuard, middle + new Vector3(-0.075f, -0.07f, -0.24f) * size, block);
                // Close up, the gloves must not go through the player's face.
                leftGuard.z = Mathf.Max(leftGuard.z, aim.z + FaceRoom);
                rightGuard.z = Mathf.Max(rightGuard.z, aim.z + FaceRoom);
                leftGuard = Vector3.Lerp(leftGuard, position + new Vector3(0.5f, 1.05f, -0.1f), fall);
                rightGuard = Vector3.Lerp(rightGuard, position + new Vector3(-0.5f, 1.05f, -0.1f), fall);
            }
            Vector3 guard = leftHand ? leftGuard : rightGuard;

            // Elbows hang down in guard and lift to shoulder height for a hook. Straight punches turn the fist over.
            Vector3 leftElbow = ElbowSide(1f, style.Flare), rightElbow = ElbowSide(-1f, style.Flare);
            if (style.Guard == GuardStyle.Philly) leftElbow = Vector3.Slerp(leftElbow, new Vector3(0.8f, -0.5f, 0.35f), good * (1f - block));
            leftElbow = with * leftElbow;
            rightElbow = with * rightElbow;
            float shrug = 5f * motion.Twitch * calm;
            var punching = new GlovePose
            {
                Position = Vector3.Lerp(guard, aim + GlovePath(punch, side, guard - aim, windup, strike, sparring ? distance / home.z : 1f, sparring ? HitTarget : Target), weight),
                ElbowSide = Vector3.Slerp(leftHand ? leftElbow : rightElbow, ElbowSide(side, hook ? 1f : straight ? 0f : 0.4f), throwing),
                Shrug = Mathf.Lerp(leftHand ? style.ShrugLeft : style.ShrugRight, 0f, squared),
                Turn = straight ? 70f * strike * weight : 0f,
                MustReach = true
            };
            var guarding = new GlovePose { Position = leftHand ? rightGuard : leftGuard, ElbowSide = leftHand ? rightElbow : leftElbow, Shrug = (leftHand ? style.ShrugRight : style.ShrugLeft) * standing };
            pose.Left = leftHand ? punching : guarding;
            pose.Right = leftHand ? guarding : punching;
            pose.Left.Shrug += shrug;
            body.Apply(pose);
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
                    loaded = new Vector3(side * 0.32f, 1.16f, 0.94f);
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
    }
}

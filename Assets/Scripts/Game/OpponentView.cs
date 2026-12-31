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
        const float ArmSegment = 0.36f;
        const float LegSegment = 0.46f;
        const float LungeDistance = 0.35f;
        const float RetractSeconds = 0.35f;
        const float StanceTurn = 22f;
        static readonly Vector3 Target = new Vector3(0f, 1.55f, 0.24f);
        static readonly Vector3 FrontFoot = new Vector3(0.17f, 0.09f, -0.2f);
        static readonly Vector3 BackFoot = new Vector3(-0.19f, 0.09f, 0.26f);

        [SerializeField] Transform torso;
        [SerializeField] Transform head;
        [SerializeField] Arm left;
        [SerializeField] Arm right;
        [SerializeField] Leg frontLeg;
        [SerializeField] Leg backLeg;

        [System.Serializable]
        public class Arm
        {
            public Transform shoulder;
            public Transform glove;
            public Transform upperArm;
            public Transform elbow;
            public Transform forearm;
        }

        [System.Serializable]
        public class Leg
        {
            public Transform hip;
            public Transform thigh;
            public Transform knee;
            public Transform shin;
            public Transform foot;
        }

        Vector3 home;
        Vector3 headHome;
        Vector3 aim;
        Vector3 aimGoal;
        Vector3 aimVelocity;
        float retract = 1f;
        PunchType lastPunch;

        void Awake()
        {
            home = transform.position;
            headHome = head.localPosition;
        }

        /// <summary>How far the player's head is from its usual place. The opponent moves to match between punches.</summary>
        public void Follow(Vector3 headOffset) => aimGoal = Vector3.ClampMagnitude(headOffset, 0.6f);

        public void ShowPunch(PunchType punch, float progress)
        {
            lastPunch = punch;
            retract = 0f;
            Pose(punch, progress, 1f);
        }

        /// <summary>Call every frame between punches: pulls the hand back, then idles.</summary>
        public void ShowGuard(float deltaSeconds)
        {
            if (deltaSeconds > 0f) aim = Vector3.SmoothDamp(aim, aimGoal, ref aimVelocity, 0.18f, Mathf.Infinity, deltaSeconds);
            retract = Mathf.Min(1f, retract + deltaSeconds / RetractSeconds);
            Pose(lastPunch, 1f, 1f - Mathf.SmoothStep(0f, 1f, retract));
        }

        void Pose(PunchType punch, float progress, float weight)
        {
            float windup = Mathf.SmoothStep(0f, 1f, progress / WindupShare);
            float strike = Mathf.Clamp01((progress - WindupShare) / (1f - WindupShare));
            strike = Mathf.Pow(strike, 1.3f);

            bool leftHand = punch == PunchType.Jab || punch == PunchType.LeftHook;
            bool hook = punch == PunchType.LeftHook || punch == PunchType.RightHook;
            float side = leftHand ? 1f : -1f;
            float idle = 1f - weight;

            Vector3 stand = home + new Vector3(aim.x, 0f, aim.z);

            // Body: bounce on the toes between punches, then step in behind the punch.
            float bounce = Mathf.Abs(Mathf.Sin(Time.time * 3.4f)) * 0.022f * idle;
            float sway = Mathf.Sin(Time.time * 1.7f) * 0.018f * idle;
            float lunge = strike * weight;
            transform.position = stand + new Vector3(sway, bounce - 0.03f * lunge, -LungeDistance * lunge);

            // The punching shoulder loads back, then drives forward.
            float turn = punch == PunchType.Jab ? 16f : leftHand ? 40f : 58f;
            float twist = StanceTurn + side * turn * (strike - 0.3f * windup * (1f - strike)) * weight;
            float crouch = punch == PunchType.Uppercut ? windup * (1f - strike) * weight : 0f;
            torso.localRotation = Quaternion.Euler(-4f - 5f * lunge - 8f * crouch, twist, -side * 6f * crouch);
            head.localPosition = headHome + new Vector3(-side * 0.04f * windup * weight, -0.07f * crouch - 0.02f * lunge, -0.05f * lunge);
            head.localRotation = Quaternion.Euler(-4f - 6f * crouch, 0f, -side * 5f * windup * weight);

            Vector3 breath = new Vector3(0f, Mathf.Sin(Time.time * 2.6f) * 0.006f, 0f);
            Vector3 leftGuard = transform.position + new Vector3(0.13f, 1.46f, -0.36f) + breath;
            Vector3 rightGuard = transform.position + new Vector3(-0.12f, 1.47f, -0.24f) - breath;
            Vector3 guard = leftHand ? leftGuard : rightGuard;
            Vector3 punching = Vector3.Lerp(guard, aim + GlovePath(punch, side, guard - aim, windup, strike), weight);

            float flare = hook ? windup * weight : 0f;
            PoseArm(left, leftHand ? punching : leftGuard, 1f, leftHand ? flare : 0f);
            PoseArm(right, leftHand ? rightGuard : punching, -1f, leftHand ? 0f : flare);

            // Feet stay planted: the front one steps in, the back one pushes and drags.
            float step = Mathf.Sin(Mathf.Clamp01(lunge) * Mathf.PI) * 0.04f;
            PoseLeg(frontLeg, stand + FrontFoot + new Vector3(0f, step, -LungeDistance * lunge), 0f, 8f);
            PoseLeg(backLeg, stand + BackFoot + new Vector3(0f, 0.03f + 0.03f * lunge, -0.2f * lunge), 22f + 14f * lunge, -28f);
        }

        static Vector3 GlovePath(PunchType punch, float side, Vector3 guard, float windup, float strike)
        {
            Vector3 loaded;
            Vector3 bend;
            switch (punch)
            {
                case PunchType.Jab:
                    loaded = guard + new Vector3(0f, 0.02f, 0.05f);
                    bend = Vector3.Lerp(loaded, Target, 0.5f);
                    break;
                case PunchType.Cross:
                    loaded = guard + new Vector3(-0.05f, 0.02f, 0.11f);
                    bend = Vector3.Lerp(loaded, Target, 0.5f);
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
            Vector3 start = Vector3.Lerp(guard, loaded, windup);
            return Vector3.Lerp(Vector3.Lerp(start, bend, strike), Vector3.Lerp(bend, Target, strike), strike);
        }

        static void PoseArm(Arm arm, Vector3 glove, float side, float flare)
        {
            // Elbows hang down in guard and lift to shoulder height for a hook.
            Vector3 elbowSide = Vector3.Slerp(new Vector3(side * 0.35f, -1f, 0f), new Vector3(side, 0.1f, 0f), flare);
            Vector3 elbow = Joint(arm.shoulder.position, glove, ArmSegment, elbowSide);
            arm.elbow.position = elbow;
            arm.glove.position = glove;
            arm.glove.rotation = Quaternion.LookRotation(glove - elbow);
            Stretch(arm.upperArm, arm.shoulder.position, elbow);
            Stretch(arm.forearm, elbow, glove);
        }

        static void PoseLeg(Leg leg, Vector3 ankle, float heelLift, float toeOut)
        {
            float outward = ankle.x > leg.hip.position.x ? 0.2f : -0.2f;
            Vector3 knee = Joint(leg.hip.position, ankle, LegSegment, new Vector3(outward, 0f, -1f));
            leg.knee.position = knee;
            leg.foot.position = ankle;
            leg.foot.rotation = Quaternion.Euler(0f, 180f - toeOut, 0f) * Quaternion.Euler(heelLift, 0f, 0f);
            Stretch(leg.thigh, leg.hip.position, knee);
            Stretch(leg.shin, knee, ankle);
        }

        /// <summary>Where an elbow or knee goes for two equal segments bending towards bendSide.</summary>
        static Vector3 Joint(Vector3 from, Vector3 to, float segment, Vector3 bendSide)
        {
            Vector3 reach = to - from;
            float half = reach.magnitude * 0.5f;
            float bend = Mathf.Sqrt(Mathf.Max(0f, segment * segment - half * half));
            return from + reach * 0.5f + Vector3.ProjectOnPlane(bendSide, reach.normalized).normalized * bend;
        }

        static void Stretch(Transform limb, Vector3 from, Vector3 to)
        {
            limb.position = (from + to) * 0.5f;
            limb.up = to - from;
            limb.localScale = new Vector3(1f, Vector3.Distance(from, to) * 0.5f, 1f);
        }
    }
}

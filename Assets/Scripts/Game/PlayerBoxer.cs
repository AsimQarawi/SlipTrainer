using UnityEngine;
using UnityEngine.InputSystem;

namespace SlipTrainer
{
    /// <summary>The player in sparring without a headset: walks, guards, dodges and punches with the keyboard.</summary>
    public class PlayerBoxer : MonoBehaviour
    {
        const float WalkSpeed = 1.6f;
        const float ReturnSeconds = 0.25f;
        /// <summary>How far the shoulder pushes forward behind a punch.</summary>
        const float ShoulderDrive = 0.1f;
        const float EyeHeightWhenDown = 0.45f;

        class Shot
        {
            public PunchType Punch;
            public float Seconds, Power;
        }

        static readonly Key[] PunchKeys = { Key.J, Key.K, Key.U, Key.I, Key.O };
        static readonly Shot[] Shots =
        {
            new Shot { Punch = PunchType.Jab, Seconds = 0.18f, Power = 0.35f },
            new Shot { Punch = PunchType.Cross, Seconds = 0.24f, Power = 0.7f },
            new Shot { Punch = PunchType.LeftHook, Seconds = 0.28f, Power = 0.75f },
            new Shot { Punch = PunchType.RightHook, Seconds = 0.28f, Power = 0.75f },
            new Shot { Punch = PunchType.Uppercut, Seconds = 0.3f, Power = 0.8f }
        };

        [SerializeField] PlayerView view;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform rightHand;

        BodyProfile body;
        Vector3 feet;
        float eyeHeight;
        float turn, tip;
        Shot shot;
        Vector3 aim;
        float outward, homeward = 1f;
        Vector3 stoppedAt;
        float guard;

        /// <summary>0 for the left hand, 1 for the right, -1 when no punch is on its way.</summary>
        public int Striking { get; private set; } = -1;
        public float Power => shot.Power;
        public bool AimsAtHead { get; private set; }
        public bool JustStarted { get; private set; }
        /// <summary>The punch reached its end this frame. If nothing was hit, it missed.</summary>
        public bool JustEnded { get; private set; }
        public bool Guarding { get; private set; }
        public Vector3 Feet => feet;

        public void Enter(Vector3 place, float facing, BodyProfile profile)
        {
            body = profile;
            feet = place;
            turn = facing;
            tip = 0f;
            eyeHeight = body.EyeHeight;
            Striking = -1;
            shot = null;
            homeward = 1f;
            guard = 0f;
            Guarding = false;
            leftHand.gameObject.SetActive(true);
            rightHand.gameObject.SetActive(true);
            view.Dodge = Dodge.None;
            view.Place(feet + Vector3.up * eyeHeight, turn);
        }

        public void Leave()
        {
            leftHand.gameObject.SetActive(false);
            rightHand.gameObject.SetActive(false);
            view.Dodge = Dodge.None;
            view.ReturnHome();
        }

        /// <summary>Reads the keys and moves everything. Returns the metres walked.</summary>
        public float Tick(Vector3 opponentFeet, in BodyPoints opponent, bool mayFight, bool down, bool opponentDown, float deltaSeconds)
        {
            Keyboard keys = Keyboard.current;
            float walked = 0f;
            JustStarted = JustEnded = false;
            Guarding = keys != null && mayFight && keys.spaceKey.isPressed;
            if (keys != null && !down)
            {
                var wish = new Vector3(Pressed(keys.dKey) - Pressed(keys.aKey), 0f, Pressed(keys.wKey) - Pressed(keys.sKey));
                walked = Walk(Quaternion.Euler(0f, turn, 0f) * Vector3.ClampMagnitude(wish, 1f) * (WalkSpeed * deltaSeconds), opponentFeet);
                view.Dodge = keys.leftArrowKey.isPressed ? Dodge.SlipLeft : keys.rightArrowKey.isPressed ? Dodge.SlipRight
                    : keys.downArrowKey.isPressed ? Dodge.RollUnder : keys.upArrowKey.isPressed ? Dodge.LeanBack : Dodge.None;
            }
            else view.Dodge = Dodge.None;

            turn = Mathf.LerpAngle(turn, OpponentView.HeadingTo(opponentFeet, feet), 1f - Mathf.Exp(-14f * deltaSeconds));
            eyeHeight = Mathf.MoveTowards(eyeHeight, down ? EyeHeightWhenDown : body.EyeHeight, deltaSeconds * 2f);
            // Watch the opponent, also when one of the two is on the canvas.
            tip = Mathf.MoveTowards(tip, down ? -16f : opponentDown ? 20f : 0f, deltaSeconds * 60f);
            view.Place(feet + Vector3.up * eyeHeight, turn, tip);

            if (down || !mayFight) StopPunch();
            if (keys != null && mayFight && !Guarding && Striking < 0 && homeward >= 1f)
                for (int i = 0; i < Shots.Length; i++)
                    if (keys[PunchKeys[i]].wasPressedThisFrame)
                    {
                        Begin(Shots[i], !keys.shiftKey.isPressed, opponent);
                        break;
                    }
            MoveGloves(deltaSeconds);
            return walked;
        }

        /// <summary>The punch hit something, so the hand comes back.</summary>
        public void Landed() => StopPunch();

        float Walk(Vector3 step, Vector3 opponentFeet)
        {
            Vector3 before = feet;
            (float x, float z) = RingBounds.Keep(feet.x + step.x, feet.z + step.z - SparGame.CentreZ, opponentFeet.x, opponentFeet.z - SparGame.CentreZ);
            feet = new Vector3(x, 0f, z + SparGame.CentreZ);
            return step == Vector3.zero ? 0f : Vector3.Distance(before, feet);
        }

        void Begin(Shot next, bool atHead, in BodyPoints opponent)
        {
            shot = next;
            AimsAtHead = atHead;
            aim = atHead ? opponent.Head : (opponent.Chest + opponent.Hips) * 0.5f;
            outward = 0f;
            Striking = shot.Punch == PunchType.Jab || shot.Punch == PunchType.LeftHook ? 0 : 1;
            JustStarted = true;
        }

        void StopPunch()
        {
            if (Striking < 0) return;
            stoppedAt = (Striking == 0 ? leftHand : rightHand).position;
            Striking = -1;
            homeward = 0f;
        }

        void MoveGloves(float deltaSeconds)
        {
            guard = Mathf.MoveTowards(guard, Guarding ? 1f : 0f, deltaSeconds * 8f);
            homeward = Mathf.Min(1f, homeward + deltaSeconds / ReturnSeconds);
            Pose(leftHand, 0, -1f, deltaSeconds);
            Pose(rightHand, 1, 1f, deltaSeconds);
        }

        void Pose(Transform hand, int index, float side, float deltaSeconds)
        {
            Vector3 eye = view.transform.position;
            Quaternion facing = Quaternion.Euler(0f, turn, 0f);
            Vector3 rest = Vector3.Lerp(new Vector3(side * 0.17f, -0.25f, side < 0f ? 0.44f : 0.38f), new Vector3(side * 0.1f, -0.1f, 0.34f), guard);
            Vector3 home = eye + facing * rest;
            Quaternion raised = facing * Quaternion.Euler(-55f, side * -12f, 0f);
            bool mine = shot != null && (shot.Punch == PunchType.Jab || shot.Punch == PunchType.LeftHook) == (index == 0);

            if (Striking == index)
            {
                outward = Mathf.Min(1f, outward + deltaSeconds / shot.Seconds);
                Vector3 shoulder = eye + facing * new Vector3(side * 0.18f, -0.26f, 0f);
                Vector3 reach = aim - shoulder;
                Vector3 end = shoulder + Vector3.ClampMagnitude(reach + reach.normalized * 0.04f, body.ArmLength + ShoulderDrive);
                Vector3 bend = Vector3.Lerp(home, end, 0.5f);
                if (shot.Punch == PunchType.LeftHook || shot.Punch == PunchType.RightHook) bend += facing * new Vector3(side * 0.42f, 0.06f, 0f);
                if (shot.Punch == PunchType.Uppercut) bend += new Vector3(0f, -0.4f, 0f);
                float along = Mathf.Pow(outward, 1.4f);
                Vector3 at = Vector3.Lerp(Vector3.Lerp(home, bend, along), Vector3.Lerp(bend, end, along), along);
                Vector3 direction = Vector3.Lerp(bend - home, end - bend, along);
                hand.SetPositionAndRotation(at, Quaternion.Slerp(raised, Quaternion.LookRotation(direction, Vector3.up), Mathf.Clamp01(along * 3f)));
                if (outward >= 1f) JustEnded = true;
                return;
            }
            float back = mine ? Mathf.SmoothStep(0f, 1f, homeward) : 1f;
            hand.SetPositionAndRotation(Vector3.Lerp(stoppedAt, home, back), Quaternion.Slerp(hand.rotation, raised, mine ? back : 1f));
        }

        static float Pressed(UnityEngine.InputSystem.Controls.KeyControl key) => key.isPressed ? 1f : 0f;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Where the parts of a boxer should be, in world space. The boxer faces -Z.</summary>
    public struct BoxerPose
    {
        public Vector3 Position;
        public float HipDrop;
        /// <summary>How the chest and head are turned from standing straight.</summary>
        public Quaternion Chest, Head;
        /// <summary>How much further the hips are turned than the chest would turn them.</summary>
        public Quaternion Hips;
        public GlovePose Left, Right;
        public FootPose Front, Back;
    }

    public struct GlovePose
    {
        /// <summary>The middle of the glove.</summary>
        public Vector3 Position;
        public Vector3 ElbowSide;
        /// <summary>Degrees the fist is turned over, thumb inwards.</summary>
        public float Turn;
        /// <summary>Whether the body leans in when the arm is too short to get there.</summary>
        public bool MustReach;
    }

    public struct FootPose
    {
        /// <summary>Where the foot is on the floor.</summary>
        public Vector3 Position;
        public float HeelLift, ToeOut;
    }

    /// <summary>Bends the skeleton of a 3D boxer into a pose, whatever the length of its arms and legs.</summary>
    public class BoxerBody : MonoBehaviour
    {
        static readonly Quaternion Facing = Quaternion.Euler(0f, 180f, 0f);

        [Tooltip("From the wrist to the middle of the glove")]
        [SerializeField] float fist = 0.09f;

        /// <summary>A bone and how it stood when the model was made, turned to face -Z.</summary>
        class Bone
        {
            public Transform Transform;
            public Vector3 Position;
            public Quaternion Rotation;

            public void Turn(Quaternion change) => Transform.rotation = change * Rotation;
        }

        class Limb
        {
            public Bone Root, Upper, Lower, End, Tip;
            public float UpperLength, LowerLength;
        }

        Bone hips, spine, chest, upperChest, neck, head;
        Limb leftArm, rightArm, frontLeg, backLeg;
        Transform leftGlove, rightGlove;
        Vector3 middleOfHead;

        void Prepare()
        {
            if (hips != null) return;
            var bones = new Dictionary<string, Transform>();
            foreach (Transform part in GetComponentsInChildren<Transform>(true)) bones[part.name] = part;

            Bone Find(string name)
            {
                Transform bone = bones[name];
                return new Bone
                {
                    Transform = bone,
                    Position = Facing * transform.InverseTransformPoint(bone.position) * transform.lossyScale.x,
                    Rotation = Facing * Quaternion.Inverse(transform.rotation) * bone.rotation
                };
            }
            Limb FindLimb(string root, string upper, string lower, string end, string tip)
            {
                var limb = new Limb { Root = Find(root), Upper = Find(upper), Lower = Find(lower), End = Find(end), Tip = Find(tip) };
                limb.UpperLength = Vector3.Distance(limb.Upper.Position, limb.Lower.Position);
                limb.LowerLength = Vector3.Distance(limb.Lower.Position, limb.End.Position);
                return limb;
            }

            spine = Find("Spine");
            chest = Find("Chest");
            upperChest = Find("UpperChest");
            neck = Find("Neck");
            head = Find("Head");
            leftArm = FindLimb("LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftMiddleDistalEnd");
            rightArm = FindLimb("RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand", "RightMiddleDistalEnd");
            frontLeg = FindLimb("Hips", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes");
            backLeg = FindLimb("Hips", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes");
            leftGlove = bones["Left glove"];
            rightGlove = bones["Right glove"];
            middleOfHead = head.Transform.InverseTransformPoint(head.Transform.position + Vector3.up * 0.1f);
            hips = Find("Hips");
        }

        /// <summary>Where a punch could touch this boxer now.</summary>
        public BodyPoints Points
        {
            get
            {
                Prepare();
                return new BodyPoints
                {
                    Head = head.Transform.TransformPoint(middleOfHead),
                    Chest = upperChest.Transform.position,
                    Hips = hips.Transform.position,
                    Left = leftGlove.position,
                    Right = rightGlove.position
                };
            }
        }

        public void Apply(in BoxerPose pose)
        {
            Prepare();
            hips.Transform.position = pose.Position + hips.Position + Vector3.down * pose.HipDrop;

            // The turn builds up from the hips to the shoulders, like a real punch.
            hips.Turn(pose.Hips * Quaternion.Slerp(Quaternion.identity, pose.Chest, 0.4f));
            spine.Turn(Quaternion.Slerp(Quaternion.identity, pose.Hips, 0.5f) * Quaternion.Slerp(Quaternion.identity, pose.Chest, 0.6f));
            chest.Turn(Quaternion.Slerp(Quaternion.identity, pose.Chest, 0.8f));
            upperChest.Turn(pose.Chest);
            neck.Turn(Quaternion.Slerp(pose.Chest, pose.Head, 0.5f));
            head.Turn(pose.Head);

            TurnShoulder(leftArm, pose.Left, pose.Chest);
            TurnShoulder(rightArm, pose.Right, pose.Chest);
            hips.Transform.position += Missing(leftArm, pose.Left) + Missing(rightArm, pose.Right);

            BendArm(leftArm, pose.Left, 1f);
            BendArm(rightArm, pose.Right, -1f);
            BendLeg(frontLeg, pose.Front, 1f);
            BendLeg(backLeg, pose.Back, -1f);
        }

        float Reach(Limb arm) => (arm.UpperLength + arm.LowerLength + fist) * 0.985f;

        /// <summary>Pushes the shoulder out behind a long punch.</summary>
        void TurnShoulder(Limb arm, GlovePose glove, Quaternion chestTurn)
        {
            arm.Root.Turn(chestTurn);
            Vector3 toGlove = glove.Position - arm.Root.Transform.position;
            float stretch = Mathf.InverseLerp(0.7f, 1.1f, toGlove.magnitude / Reach(arm));
            Quaternion towards = Quaternion.FromToRotation(arm.Upper.Transform.position - arm.Root.Transform.position, toGlove);
            arm.Root.Turn(Quaternion.Slerp(Quaternion.identity, towards, 0.35f * stretch) * chestTurn);
        }

        Vector3 Missing(Limb arm, GlovePose glove)
        {
            if (!glove.MustReach) return Vector3.zero;
            Vector3 toGlove = glove.Position - arm.Upper.Transform.position;
            return toGlove.normalized * Mathf.Max(0f, toGlove.magnitude - Reach(arm));
        }

        void BendArm(Limb arm, GlovePose glove, float side)
        {
            Vector3 shoulder = arm.Upper.Transform.position;
            Vector3 elbow = Joint(shoulder, glove.Position, arm.UpperLength, arm.LowerLength + fist, glove.ElbowSide);
            // Standing straight, the elbows point backwards.
            Vector3 back = Vector3.forward;
            Vector3 along = glove.Position - elbow;
            float turn = -side * glove.Turn;
            arm.Upper.Turn(Swing(arm.Lower.Position - arm.Upper.Position, back, elbow - shoulder, glove.ElbowSide));
            arm.Lower.Turn(Quaternion.AngleAxis(turn * 0.5f, along) * Swing(arm.End.Position - arm.Lower.Position, back, along, glove.ElbowSide));
            arm.End.Turn(Quaternion.AngleAxis(turn, along) * Swing(arm.Tip.Position - arm.End.Position, back, along, glove.ElbowSide));
        }

        void BendLeg(Limb leg, FootPose foot, float side)
        {
            Vector3 hip = leg.Upper.Transform.position;
            // Lifting the heel raises the ankle by just enough to keep the toes on the canvas.
            Vector3 toToes = Quaternion.Euler(foot.HeelLift, 0f, 0f) * Quaternion.Inverse(Facing) * (leg.Tip.Position - leg.End.Position);
            Vector3 ankle = foot.Position + Vector3.up * (leg.Tip.Position.y - toToes.y);
            float longest = (leg.UpperLength + leg.LowerLength) * 0.995f;
            ankle = hip + Vector3.ClampMagnitude(ankle - hip, longest);

            Vector3 kneeSide = new Vector3(side * 0.2f, 0f, -1f);
            Vector3 knee = Joint(hip, ankle, leg.UpperLength, leg.LowerLength, kneeSide);
            leg.Upper.Turn(Swing(leg.Lower.Position - leg.Upper.Position, Vector3.back, knee - hip, kneeSide));
            leg.Lower.Turn(Swing(leg.End.Position - leg.Lower.Position, Vector3.back, ankle - knee, kneeSide));
            leg.End.Turn(Quaternion.Euler(0f, 180f - foot.ToeOut, 0f) * Quaternion.Euler(foot.HeelLift, 0f, 0f) * Quaternion.Inverse(Facing));
        }

        /// <summary>The turn that takes a bone from one direction to another while keeping its joint bending to the right side.</summary>
        static Quaternion Swing(Vector3 from, Vector3 fromSide, Vector3 to, Vector3 toSide) =>
            Quaternion.LookRotation(to, toSide) * Quaternion.Inverse(Quaternion.LookRotation(from, fromSide));

        /// <summary>Where an elbow or knee goes when it bends towards bendSide.</summary>
        static Vector3 Joint(Vector3 from, Vector3 to, float upper, float lower, Vector3 bendSide)
        {
            Vector3 reach = to - from;
            float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower);
            Vector3 along = reach.normalized;
            float before = (distance * distance + upper * upper - lower * lower) / (2f * distance);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - before * before));
            return from + along * before + Vector3.ProjectOnPlane(bendSide, along).normalized * bend;
        }
    }
}

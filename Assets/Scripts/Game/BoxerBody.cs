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
            /// <summary>Degrees the shoulder is lifted towards the ear.</summary>
        public float Shrug;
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
        /// <summary>Half the width of the body, and how far it goes forwards and back, from the hips up to the neck.</summary>
        [SerializeField, HideInInspector] float[] wide = new float[0], front = new float[0], back = new float[0];

        /// <summary>A bone and how it stood when the model was made, turned to face -Z.</summary>
        class Bone
        {
            public Transform Transform;
            public Vector3 Position;
            public Quaternion Rotation;

            public void Turn(Quaternion change) => Transform.rotation = change * Rotation;
            /// <summary>How far it is turned from how the model was made.</summary>
            public Quaternion Change => Transform.rotation * Quaternion.Inverse(Rotation);
        }

        class Limb
        {
            public Bone Root, Upper, Lower, End, Tip;
            public float UpperLength, LowerLength;
            /// <summary>Helpers that share a bend, so the skin does not fold. Older bodies do not have them.</summary>
            public Bone ShoulderHalf, ElbowHalf, Twist;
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
            void Helpers(Limb limb, string side)
            {
                if (!bones.ContainsKey(side + "ShoulderHalf")) return;
                limb.ShoulderHalf = Find(side + "ShoulderHalf");
                limb.ElbowHalf = Find(side + "ElbowHalf");
                limb.Twist = Find(side + "ForearmTwist");
            }
            Helpers(leftArm, "Left");
            Helpers(rightArm, "Right");
            frontLeg = FindLimb("Hips", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes");
            backLeg = FindLimb("Hips", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes");
            leftGlove = bones["Left glove"];
            rightGlove = bones["Right glove"];
            middleOfHead = head.Transform.InverseTransformPoint(head.Transform.position + Vector3.up * 0.1f);
            hips = Find("Hips");
            trunk = new[] { hips, spine, chest, upperChest, neck };
        }

        const int Levels = 12;
        /// <summary>The radius of an arm and of a glove, for keeping them out of the body.</summary>
        const float ArmRadius = 0.035f, GloveRadius = 0.065f;
        /// <summary>An arm cannot fold flat. Below this angle the cuff would be inside the upper arm.</summary>
        const float TightestElbow = 48f;
        /// <summary>The bones of the back, from the hips up.</summary>
        Bone[] trunk;
        bool Measured => wide.Length == Levels;

        /// <summary>Measures the chest and belly from the skin. Done when the scene is built: a headset cannot read the skin while playing.</summary>
        public void Measure()
        {
            Prepare();
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            Mesh mesh = skin.sharedMesh;
            Vector3[] points = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            var mine = new HashSet<int>();
            for (int i = 0; i < skin.bones.Length; i++) foreach (Bone bone in new[] { hips, spine, chest, upperChest }) if (skin.bones[i] == bone.Transform) mine.Add(i);
            Matrix4x4[] binds = mesh.bindposes;
            var sides = new List<float>[Levels]; var fronts = new List<float>[Levels]; var backs = new List<float>[Levels];
            for (int k = 0; k < Levels; k++) { sides[k] = new List<float>(); fronts[k] = new List<float>(); backs[k] = new List<float>(); }
            for (int i = 0; i < points.Length; i++)
            {
                BoneWeight w = weights[i];
                if (!mine.Contains(w.boneIndex0) || w.weight0 < 0.4f) continue;
                Vector3 at = Facing * transform.InverseTransformPoint(skin.bones[w.boneIndex0].localToWorldMatrix.MultiplyPoint3x4(binds[w.boneIndex0].MultiplyPoint3x4(points[i]))) * transform.lossyScale.x;
                float height = Mathf.InverseLerp(hips.Position.y - 0.05f, neck.Position.y, at.y) * (Levels - 1);
                if (height <= 0f || height >= Levels - 1) continue;
                Vector3 off = at - AxisAt(at.y);
                foreach (int k in new[] { (int)height, (int)height + 1 })
                {
                    if (Mathf.Abs(off.z) < 0.05f) sides[k].Add(Mathf.Abs(off.x));
                    if (Mathf.Abs(off.x) < 0.09f) (off.z < 0f ? fronts : backs)[k].Add(Mathf.Abs(off.z));
                }
            }
            // The middle value, so the edge of an armpit or a belt does not make the whole body wider.
            float[] Middle(List<float>[] all, float otherwise)
            {
                var result = new float[Levels];
                for (int k = 0; k < Levels; k++)
                {
                    all[k].Sort();
                    result[k] = all[k].Count > 0 ? all[k][all[k].Count / 2] : k > 0 ? result[k - 1] : otherwise;
                }
                return result;
            }
            wide = Middle(sides, 0.15f);
            front = Middle(fronts, 0.1f);
            back = Middle(backs, 0.1f);
        }

        Vector3 AxisAt(float y)
        {
            for (int i = 0; i < trunk.Length - 1; i++)
                if (y <= trunk[i + 1].Position.y || i == trunk.Length - 2) return Vector3.Lerp(trunk[i].Position, trunk[i + 1].Position, Mathf.InverseLerp(trunk[i].Position.y, trunk[i + 1].Position.y, y));
            return trunk[0].Position;
        }

        /// <summary>How far a ball has to move to be outside the chest, belly and hips.</summary>
        Vector3 Outwards(Vector3 ball, float radius)
        {
            int nearest = 0; float along = 0f, best = float.MaxValue;
            for (int i = 0; i < trunk.Length - 1; i++)
            {
                Vector3 a = trunk[i].Transform.position, b = trunk[i + 1].Transform.position;
                float t = Mathf.Clamp01(Vector3.Dot(ball - a, b - a) / (b - a).sqrMagnitude), far = (ball - Vector3.Lerp(a, b, t)).sqrMagnitude;
                if (far < best) { best = far; nearest = i; along = t; }
            }
            Bone low = trunk[nearest], high = trunk[nearest + 1];
            Vector3 middle = Vector3.Lerp(low.Transform.position, high.Transform.position, along);
            Quaternion turn = Quaternion.Slerp(low.Change, high.Change, along);
            Vector3 off = Quaternion.Inverse(turn) * (ball - middle);
            float level = Mathf.Clamp01(Mathf.InverseLerp(hips.Position.y - 0.05f, neck.Position.y, Mathf.Lerp(low.Position.y, high.Position.y, along))) * (Levels - 1);
            int k = Mathf.Min((int)level, Levels - 2); float part = level - k;
            float x = Mathf.Lerp(wide[k], wide[k + 1], part) + radius, z = Mathf.Lerp(off.z < 0f ? front[k] : back[k], off.z < 0f ? front[k + 1] : back[k + 1], part) + radius;
            float inside = Mathf.Sqrt(off.x * off.x / (x * x) + off.z * off.z / (z * z));
            if (inside >= 1f) return Vector3.zero;
            // Near the collar bones the body has no side to be pushed to.
            float fade = Mathf.Clamp01((Levels - 1 - level) / 1.5f) * Mathf.Clamp01(1f - Mathf.Abs(off.y) / 0.12f);
            return turn * (new Vector3(off.x, 0f, off.z) * ((1f / Mathf.Max(inside, 0.35f) - 1f) * fade));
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

        /// <summary>Places everything but the arms and legs.</summary>
        void Stand(in BoxerPose pose)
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
        }

        /// <summary>Where the hands are measured from: the middle of the head, which they follow most of the way when it leans.</summary>
        public Vector3 HandsFrom(in BoxerPose pose)
        {
            Prepare();
            Stand(pose);
            Vector3 above = upperChest.Transform.position + RestHead - RestChest;
            return Vector3.Lerp(above, head.Transform.TransformPoint(middleOfHead), 0.7f);
        }

        public void Apply(in BoxerPose pose)
        {
            Stand(pose);
            TurnShoulder(leftArm, pose.Left, pose.Chest);
            TurnShoulder(rightArm, pose.Right, pose.Chest);
            hips.Transform.position += Missing(leftArm, pose.Left) + Missing(rightArm, pose.Right);

            BendArm(leftArm, pose.Left, 1f);
            BendArm(rightArm, pose.Right, -1f);
            BendLeg(frontLeg, pose.Front, 1f);
            BendLeg(backLeg, pose.Back, -1f);
        }

        /// <summary>The middle of the head and the top of the chest when standing straight.</summary>
        public Vector3 RestHead { get { Prepare(); return head.Position + Vector3.up * 0.1f; } }
        public Vector3 RestChest { get { Prepare(); return upperChest.Position; } }

        /// <summary>How deep the forearm, elbow or glove is inside the body, and the angle of the elbow.</summary>
        public (float depth, float angle) ArmCheck(bool left)
        {
            Limb arm = left ? leftArm : rightArm;
            Vector3 elbow = arm.Lower.Transform.position, wrist = arm.End.Transform.position, glove = wrist + (wrist - elbow).normalized * fist;
            float depth = Mathf.Max(Outwards(elbow, ArmRadius).magnitude, Outwards(Vector3.Lerp(elbow, glove, 0.4f), ArmRadius).magnitude, Outwards(glove, GloveRadius).magnitude);
            return (depth, Vector3.Angle(arm.Upper.Transform.position - elbow, wrist - elbow));
        }

        float Reach(Limb arm) => (arm.UpperLength + arm.LowerLength + fist) * 0.985f;

        /// <summary>Pushes the shoulder out behind a long punch.</summary>
        void TurnShoulder(Limb arm, GlovePose glove, Quaternion chestTurn)
        {
            chestTurn = chestTurn * Quaternion.Euler(0f, 0f, arm == leftArm ? glove.Shrug : -glove.Shrug);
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

        /// <summary>Moves the glove and elbow so that no part of the arm is inside the body or folded too far.</summary>
        void KeepClear(Limb arm, ref GlovePose glove)
        {
            Vector3 shoulder = arm.Upper.Transform.position;
            float lower = arm.LowerLength + fist, upper = arm.UpperLength;
            float closest = Mathf.Sqrt(upper * upper + lower * lower - 2f * upper * lower * Mathf.Cos(TightestElbow * Mathf.Deg2Rad));
            Vector3 forwards = upperChest.Change * Vector3.back;
            // Each rule can undo a little of the other, so they take turns.
            for (int round = 0; round < 3; round++)
            {
                glove.Position += Outwards(glove.Position, GloveRadius);
                Vector3 away = glove.Position - shoulder;
                float gap = closest - away.magnitude;
                if (gap <= 0f) break;
                // Forwards more and more as it comes nearer, so a glove that passes the shoulder does not jump to the other side.
                glove.Position = shoulder + (away + forwards * gap).normalized * closest;
            }

            // The elbow moves round until the whole arm is beside the body.
            for (int round = 0; round < 4; round++)
            {
                Vector3 bent = Joint(shoulder, glove.Position, upper, lower, glove.ElbowSide);
                Vector3 push = Outwards(bent, ArmRadius) + Outwards(Vector3.Lerp(bent, glove.Position, 0.4f), ArmRadius);
                if (push.sqrMagnitude < 1e-6f) break;
                Vector3 reach = glove.Position - shoulder;
                glove.ElbowSide = (Vector3.ProjectOnPlane(bent - shoulder, reach) + Vector3.ProjectOnPlane(push, reach)).normalized;
            }
        }

        void BendArm(Limb arm, GlovePose glove, float side)
        {
            Vector3 shoulder = arm.Upper.Transform.position;
            bool helped = arm.Twist != null;
            if (Measured) KeepClear(arm, ref glove);
            Vector3 elbow = Joint(shoulder, glove.Position, arm.UpperLength, arm.LowerLength + fist, glove.ElbowSide);
            // Standing straight, the elbows point backwards.
            Vector3 back = Vector3.forward;
            Vector3 along = glove.Position - elbow;
            float turn = -side * glove.Turn;
            arm.Upper.Turn(Swing(arm.Lower.Position - arm.Upper.Position, back, elbow - shoulder, glove.ElbowSide));
            arm.Lower.Turn(Quaternion.AngleAxis(helped ? 0f : turn * 0.5f, along) * Swing(arm.End.Position - arm.Lower.Position, back, along, glove.ElbowSide));
            if (helped)
            {
                arm.ShoulderHalf.Transform.position = shoulder;
                arm.ShoulderHalf.Turn(Quaternion.Slerp(arm.Root.Change, arm.Upper.Change, 0.5f));
                arm.ElbowHalf.Turn(Quaternion.Slerp(arm.Upper.Change, arm.Lower.Change, 0.5f));
                arm.Twist.Turn(Quaternion.AngleAxis(turn * 0.85f, along) * arm.Lower.Change);
            }
            arm.End.Turn(Quaternion.AngleAxis(turn, along) * Swing(arm.Tip.Position - arm.End.Position, back, along, glove.ElbowSide));
        }

        void BendLeg(Limb leg, FootPose foot, float side)
        {
            Vector3 hip = leg.Upper.Transform.position;
            // Lifting the heel moves the ankle by just enough to keep the toes where they are.
            Vector3 flat = Quaternion.Inverse(Facing) * (leg.Tip.Position - leg.End.Position), toToes = Quaternion.Euler(foot.HeelLift, 0f, 0f) * flat;
            Vector3 ankle = foot.Position + Vector3.up * (leg.Tip.Position.y - toToes.y) + Quaternion.Euler(0f, 180f - foot.ToeOut, 0f) * Vector3.forward * (flat.z - toToes.z);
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

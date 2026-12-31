using UnityEditor;
using UnityEngine;
using Ring = SlipTrainer.MeshMaker.Ring;

namespace SlipTrainer
{
    /// <summary>Models the opponent and connects the parts to OpponentView, which moves them.</summary>
    static class BoxerBuilder
    {
        static Material skin, vest, shorts, trim, guard, dark, lips;

        public static OpponentView Build()
        {
            skin = Kit.Paint("Skin", new Color(0.62f, 0.4f, 0.28f), 0.42f);
            vest = Kit.Paint("Vest", new Color(0.05f, 0.13f, 0.36f), 0.15f);
            shorts = Kit.Paint("Shorts", new Color(0.04f, 0.08f, 0.22f), 0.35f);
            trim = Kit.Paint("Trim", new Color(0.9f, 0.9f, 0.88f), 0.25f);
            guard = Kit.Paint("Headguard", new Color(0.55f, 0.03f, 0.04f), 0.55f);
            dark = Kit.Paint("Dark", new Color(0.03f, 0.03f, 0.035f), 0.4f);
            lips = Kit.Paint("Lips", new Color(0.4f, 0.17f, 0.14f), 0.35f);
            Material leftGlove = Kit.Paint("LeftGlove", new Color(0.78f, 0.04f, 0.04f), 0.68f);
            Material rightGlove = Kit.Paint("RightGlove", new Color(0.04f, 0.2f, 0.78f), 0.68f);

            Transform body = Kit.Group("Opponent", null, new Vector3(0f, 0f, 1.3f));
            var opponent = body.gameObject.AddComponent<OpponentView>();
            var view = new SerializedObject(opponent);

            // The pivot sits at the waist so the chest turns and leans over the hips.
            Transform torso = Kit.Group("Torso", body, new Vector3(0f, 0.98f, 0f));
            Kit.Assign(view, "torso", torso);
            Mesh chest = MeshMaker.Loft("Chest", 32,
                new Ring(-0.1f, 0.13f, 0.1f), new Ring(-0.04f, 0.15f, 0.115f), new Ring(0.08f, 0.148f, 0.11f),
                new Ring(0.22f, 0.182f, 0.132f, -0.014f), new Ring(0.32f, 0.2f, 0.142f, -0.018f),
                new Ring(0.4f, 0.185f, 0.115f), new Ring(0.455f, 0.12f, 0.085f), new Ring(0.475f, 0.05f, 0.05f));
            Kit.Shape("Vest", chest, torso, Vector3.zero, Vector3.one, vest);
            foreach (float x in new[] { -0.085f, 0.085f })
            {
                Kit.Shape("Neck muscle", PrimitiveType.Sphere, torso, new Vector3(x * 0.9f, 0.435f, 0.015f), new Vector3(0.19f, 0.09f, 0.12f), skin, new Vector3(0f, 0f, x > 0f ? -24f : 24f));
            }

            Mesh stripe = MeshMaker.Loft("VestStripe", 32, new Ring(0.13f, 0.158f, 0.115f, -0.004f), new Ring(0.135f, 0.163f, 0.12f, -0.005f), new Ring(0.165f, 0.171f, 0.126f, -0.009f), new Ring(0.17f, 0.166f, 0.12f, -0.009f));
            Kit.Shape("Vest stripe", stripe, torso, Vector3.zero, Vector3.one, trim);

            Transform hips = Kit.Group("Hips", body, new Vector3(0f, 0.86f, 0f));
            Mesh pelvis = MeshMaker.Loft("Pelvis", 32,
                new Ring(-0.13f, 0.1f, 0.09f), new Ring(-0.08f, 0.165f, 0.13f), new Ring(0.02f, 0.17f, 0.13f),
                new Ring(0.1f, 0.152f, 0.118f), new Ring(0.13f, 0.148f, 0.114f));
            Kit.Shape("Shorts top", pelvis, hips, Vector3.zero, Vector3.one, shorts);
            Mesh waistband = MeshMaker.Loft("Waistband", 32,
                new Ring(0f, 0.155f, 0.121f), new Ring(0.01f, 0.161f, 0.126f), new Ring(0.05f, 0.158f, 0.124f), new Ring(0.06f, 0.15f, 0.118f));
            Kit.Shape("Waistband", waistband, hips, new Vector3(0f, 0.09f, 0f), Vector3.one, trim);

            BuildHead(view, body);
            BuildArms(view, body, torso, leftGlove, rightGlove);
            BuildLegs(view, body, hips);

            view.ApplyModifiedPropertiesWithoutUndo();
            return opponent;
        }

        static void BuildHead(SerializedObject view, Transform body)
        {
            Transform head = Kit.Group("Head", body, new Vector3(0f, 1.63f, -0.05f));
            Kit.Assign(view, "head", head);
            Mesh skull = MeshMaker.Loft("Skull", 32,
                new Ring(-0.135f, 0.022f, 0.022f, -0.05f), new Ring(-0.12f, 0.045f, 0.045f, -0.04f), new Ring(-0.07f, 0.07f, 0.078f, -0.018f),
                new Ring(0f, 0.083f, 0.098f), new Ring(0.07f, 0.083f, 0.1f, 0.006f), new Ring(0.12f, 0.055f, 0.068f, 0.008f), new Ring(0.14f, 0.012f, 0.015f, 0.008f));
            Kit.Shape("Skull", skull, head, Vector3.zero, Vector3.one, skin);
            Kit.Shape("Neck", PrimitiveType.Capsule, head, new Vector3(0f, -0.15f, 0.025f), new Vector3(0.115f, 0.1f, 0.115f), skin, new Vector3(-8f, 0f, 0f));

            foreach (float x in new[] { -1f, 1f })
            {
                Kit.Shape("Eye", PrimitiveType.Sphere, head, new Vector3(x * 0.034f, 0.012f, -0.083f), new Vector3(0.028f, 0.017f, 0.02f), trim);
                Kit.Shape("Pupil", PrimitiveType.Sphere, head, new Vector3(x * 0.033f, 0.012f, -0.0915f), new Vector3(0.012f, 0.013f, 0.007f), dark);
                Kit.Shape("Brow", PrimitiveType.Capsule, head, new Vector3(x * 0.035f, 0.033f, -0.09f), new Vector3(0.011f, 0.021f, 0.012f), dark, new Vector3(0f, 0f, 90f + x * 12f));
                Kit.Shape("Cheek guard", PrimitiveType.Sphere, head, new Vector3(x * 0.076f, -0.04f, -0.052f), new Vector3(0.05f, 0.1f, 0.09f), guard, new Vector3(0f, 0f, x * -8f));
            }
            Kit.Shape("Nose", PrimitiveType.Sphere, head, new Vector3(0f, -0.018f, -0.098f), new Vector3(0.024f, 0.045f, 0.034f), skin, new Vector3(-14f, 0f, 0f));
            Kit.Shape("Nose tip", PrimitiveType.Sphere, head, new Vector3(0f, -0.033f, -0.106f), new Vector3(0.032f, 0.021f, 0.024f), skin);
            Kit.Shape("Mouth", PrimitiveType.Capsule, head, new Vector3(0f, -0.066f, -0.091f), new Vector3(0.01f, 0.022f, 0.01f), lips, new Vector3(0f, 0f, 90f));

            Mesh shell = MeshMaker.OpenShell("HeadguardShell", p => p.y < -0.72f || (p.z < -0.2f && Mathf.Abs(p.x) < 0.66f && p.y < 0.36f));
            Kit.Shape("Headguard", shell, head, new Vector3(0f, 0.005f, 0.008f), new Vector3(0.103f, 0.15f, 0.123f), guard);
            Kit.Shape("Forehead pad", PrimitiveType.Sphere, head, new Vector3(0f, 0.082f, -0.054f), new Vector3(0.176f, 0.088f, 0.112f), guard, new Vector3(24f, 0f, 0f));
            Kit.Shape("Forehead label", PrimitiveType.Sphere, head, new Vector3(0f, 0.088f, -0.104f), new Vector3(0.068f, 0.022f, 0.016f), trim, new Vector3(30f, 0f, 0f));
        }

        // Limb meshes run from -1 to 1 and are stretched between the joints by OpponentView.
        static void BuildArms(SerializedObject view, Transform body, Transform torso, Material leftGlove, Material rightGlove)
        {
            Mesh upperArm = MeshMaker.Loft("UpperArm", 24, new Ring(-1f, 0.05f, 0.05f), new Ring(-0.5f, 0.057f, 0.058f), new Ring(0f, 0.059f, 0.06f), new Ring(0.6f, 0.046f, 0.047f), new Ring(1f, 0.041f, 0.041f));
            Mesh forearm = MeshMaker.Loft("Forearm", 24, new Ring(-1f, 0.041f, 0.041f), new Ring(-0.55f, 0.051f, 0.05f), new Ring(0.1f, 0.043f, 0.042f), new Ring(1f, 0.031f, 0.031f));
            Mesh cuff = MeshMaker.Loft("Cuff", 24, new Ring(0f, 0.045f, 0.045f), new Ring(0.01f, 0.054f, 0.054f), new Ring(0.07f, 0.052f, 0.052f), new Ring(0.1f, 0.058f, 0.058f));
            foreach (float side in new[] { 1f, -1f })
            {
                string name = side > 0f ? "left" : "right";
                Material leather = side > 0f ? leftGlove : rightGlove;
                Transform shoulder = Kit.Group(name + " shoulder", torso, new Vector3(side * 0.205f, 0.375f, 0f));
                Kit.Shape("Deltoid", PrimitiveType.Sphere, shoulder, new Vector3(-side * 0.005f, 0.005f, 0f), new Vector3(0.145f, 0.14f, 0.14f), skin);
                Kit.Assign(view, name + ".shoulder", shoulder);
                Kit.Assign(view, name + ".upperArm", Kit.Shape(name + " upper arm", upperArm, body, new Vector3(side * 0.25f, 1.2f, 0f), new Vector3(1f, 0.18f, 1f), skin));
                Kit.Assign(view, name + ".elbow", Kit.Shape(name + " elbow", PrimitiveType.Sphere, body, new Vector3(side * 0.28f, 1.1f, 0f), Vector3.one * 0.083f, skin));
                Kit.Assign(view, name + ".forearm", Kit.Shape(name + " forearm", forearm, body, new Vector3(side * 0.2f, 1.25f, -0.15f), new Vector3(1f, 0.18f, 1f), skin));

                Transform glove = BuildGlove(name + " glove", body, new Vector3(side * 0.13f, 1.45f, -0.3f), side, cuff, leather, trim);
                Kit.Assign(view, name + ".glove", glove);
            }
        }

        /// <summary>A glove pointing along +Z. Its thumb is on the side facing the other hand; side is 1 for a left hand.</summary>
        public static Transform BuildGlove(string name, Transform parent, Vector3 position, float side, Mesh cuff, Material leather, Material strap)
        {
            Transform glove = Kit.Group(name, parent, position);
            Kit.Shape("Fist", PrimitiveType.Sphere, glove, new Vector3(0f, 0f, 0.012f), new Vector3(0.155f, 0.148f, 0.18f), leather);
            Kit.Shape("Knuckles", PrimitiveType.Sphere, glove, new Vector3(0f, 0.014f, 0.05f), new Vector3(0.148f, 0.118f, 0.112f), leather);
            Kit.Shape("Thumb", PrimitiveType.Capsule, glove, new Vector3(side * 0.066f, 0.012f, 0.012f), new Vector3(0.052f, 0.052f, 0.052f), leather, new Vector3(80f, side * -14f, 0f));
            Kit.Shape("Cuff", cuff, glove, new Vector3(0f, 0f, -0.15f), Vector3.one, leather, new Vector3(90f, 0f, 0f));
            Kit.Shape("Wrist strap", cuff, glove, new Vector3(0f, 0f, -0.125f), new Vector3(1.05f, 0.42f, 1.05f), strap, new Vector3(90f, 0f, 0f));
            return glove;
        }

        static void BuildLegs(SerializedObject view, Transform body, Transform hips)
        {
            Mesh thigh = MeshMaker.Loft("Thigh", 24, new Ring(-1f, 0.095f, 0.1f), new Ring(-0.3f, 0.098f, 0.1f), new Ring(0.5f, 0.07f, 0.072f), new Ring(1f, 0.054f, 0.056f));
            Mesh shortLeg = MeshMaker.Loft("ShortsLeg", 24, new Ring(-1f, 0.108f, 0.112f), new Ring(-0.3f, 0.118f, 0.122f), new Ring(0.4f, 0.125f, 0.128f), new Ring(0.42f, 0.11f, 0.11f));
            Mesh shin = MeshMaker.Loft("Shin", 24, new Ring(-1f, 0.052f, 0.052f), new Ring(-0.45f, 0.062f, 0.064f), new Ring(0.3f, 0.044f, 0.045f), new Ring(1f, 0.038f, 0.038f));
            Mesh boot = MeshMaker.Loft("Boot", 24, new Ring(-0.02f, 0.05f, 0.05f), new Ring(0f, 0.056f, 0.056f), new Ring(0.5f, 0.054f, 0.056f), new Ring(1f, 0.046f, 0.048f));
            foreach (float side in new[] { 1f, -1f })
            {
                string name = side > 0f ? "frontLeg" : "backLeg";
                float x = side * 0.095f;
                Kit.Assign(view, name + ".hip", Kit.Group(name + " hip", hips, new Vector3(x, -0.02f, 0f)));
                Transform thighBone = Kit.Shape(name + " thigh", thigh, body, new Vector3(x, 0.65f, -0.1f), new Vector3(1f, 0.23f, 1f), skin);
                Kit.Shape("Shorts leg", shortLeg, thighBone, Vector3.zero, Vector3.one, shorts);
                Kit.Assign(view, name + ".thigh", thighBone);
                Kit.Assign(view, name + ".knee", Kit.Shape(name + " knee", PrimitiveType.Sphere, body, new Vector3(x, 0.45f, -0.15f), Vector3.one * 0.112f, skin));
                Transform shinBone = Kit.Shape(name + " shin", shin, body, new Vector3(x, 0.25f, -0.1f), new Vector3(1f, 0.2f, 1f), skin);
                Kit.Shape("Boot shaft", boot, shinBone, Vector3.zero, Vector3.one, dark);
                Kit.Assign(view, name + ".shin", shinBone);
                Transform foot = Kit.Group(name + " foot", body, new Vector3(x, 0.09f, 0f));
                Kit.Shape("Boot", PrimitiveType.Sphere, foot, new Vector3(0f, -0.025f, 0.055f), new Vector3(0.105f, 0.1f, 0.27f), dark);
                Kit.Shape("Sole", PrimitiveType.Sphere, foot, new Vector3(0f, -0.062f, 0.055f), new Vector3(0.112f, 0.04f, 0.28f), trim);
                Kit.Assign(view, name + ".foot", foot);
            }
        }
    }
}

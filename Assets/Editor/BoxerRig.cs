using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Gets the skeleton of any person-shaped model ready for BoxerBody, which looks for bones by name.</summary>
    static class BoxerRig
    {
        const float SmallestSensible = 1.5f, TallestSensible = 2.2f, UsualHeight = 1.85f;
        const float HandLength = 0.17f;

        /// <summary>Our name for a bone, then what common tools call it. {0} is Left or Right.</summary>
        static readonly string[][] Sided =
        {
            new[] { "{0}Shoulder", "{0}Collar" }, new[] { "{0}UpperArm", "{0}Arm" }, new[] { "{0}LowerArm", "{0}ForeArm" }, new[] { "{0}Hand" },
            new[] { "{0}UpperLeg", "{0}UpLeg", "{0}Thigh" }, new[] { "{0}LowerLeg", "{0}Leg", "{0}Calf" }, new[] { "{0}Foot" }, new[] { "{0}Toes", "{0}ToeBase", "{0}Toe" },
        };
        static readonly string[][] Middle = { new[] { "Hips", "Pelvis" }, new[] { "Neck" }, new[] { "Head" } };

        /// <summary>Renames the bones, stands the model on the floor and makes it a sensible size. 0 keeps the model's own height.</summary>
        public static void Prepare(GameObject model, float height)
        {
            NameBones(model.transform);
            (float low, float high) = Extent(model);
            float tall = high - low;
            float wanted = height > 0f ? height : tall < SmallestSensible || tall > TallestSensible ? UsualHeight : tall;
            if (Mathf.Abs(low) > 0.03f * tall)
                foreach (Transform part in model.transform) part.position += Vector3.down * low;
            model.transform.localScale *= wanted / tall;
        }

        static void NameBones(Transform model)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
                if (part != model) bones.TryAdd(Plain(part.name), part);

            var names = new Dictionary<Transform, string>();
            foreach (string[] options in Middle.Concat(new[] { "Left", "Right" }.SelectMany(side => Sided.Select(o => o.Select(n => string.Format(n, side)).ToArray()))))
            {
                Transform bone = options.Select(o => bones.GetValueOrDefault(Plain(o))).FirstOrDefault(b => b != null);
                if (bone == null)
                    throw new Exception("The model has no bone called " + options[0] + ". Make it again with a skeleton (rigging) for a person.");
                names[bone] = options[0];
            }

            // The number of back bones and their names differ, so they are taken in order from the hips up.
            Transform hips = names.First(n => n.Value == "Hips").Key;
            var back = new List<Transform>();
            for (Transform bone = names.First(n => n.Value == "Neck").Key.parent; bone != null && bone != hips; bone = bone.parent) back.Insert(0, bone);
            if (back.Count < 3) throw new Exception("The model needs 3 back bones between the hips and the neck, but it has " + back.Count + ".");
            for (int i = 0; i < back.Count; i++) names[back[i]] = "Back" + i;
            names[back[0]] = "Spine";
            names[back[back.Count - 2]] = "Chest";
            names[back[back.Count - 1]] = "UpperChest";
            foreach (KeyValuePair<Transform, string> bone in names) bone.Key.name = bone.Value;

            foreach (string side in new[] { "Left", "Right" })
            {
                string tip = side + "MiddleDistalEnd";
                if (bones.ContainsKey(Plain(tip))) continue;
                Transform hand = names.First(n => n.Value == side + "Hand").Key;
                Transform end = Kit.Group(tip, hand);
                end.position = hand.position + (hand.position - hand.parent.position).normalized * HandLength;
            }
        }

        /// <summary>A bone's name without the extras that some tools add, such as "mixamorig:Left_Arm".</summary>
        static string Plain(string name)
        {
            string plain = new string(name.Substring(name.LastIndexOf(':') + 1).Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return plain.StartsWith("mixamorig") ? plain.Substring("mixamorig".Length) : plain;
        }

        /// <summary>The height of the soles and of the top of the head.</summary>
        static (float low, float high) Extent(GameObject model)
        {
            float low = float.MaxValue, high = float.MinValue;
            var mesh = new Mesh();
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.BakeMesh(mesh, true);
                foreach (Vector3 vertex in mesh.vertices)
                {
                    float y = skin.transform.TransformPoint(vertex).y - model.transform.position.y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }
            UnityEngine.Object.DestroyImmediate(mesh);
            if (high <= low) throw new Exception("The model has no skeleton. Make it again with rigging turned on.");
            return (low, high);
        }
    }
}

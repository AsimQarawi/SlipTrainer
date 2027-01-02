using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SlipTrainer.Tests
{
    public class BoxerBodyTests
    {
        static readonly Quaternion[] Chests =
        {
            Quaternion.Euler(-4f, 22f, 0f), Quaternion.Euler(-18f, 0f, 0f) * Quaternion.Euler(0f, 14f, 0f),
            Quaternion.Euler(3f, 0f, 0f) * Quaternion.Euler(0f, 50f, 0f), Quaternion.Euler(6f, 2f, 0f)
        };

        static BoxerBody[] Bodies()
        {
            LandingTests.Stage();
            BoxerBody[] bodies = Object.FindObjectsByType<BoxerBody>(FindObjectsInactive.Include);
            foreach (BoxerBody body in bodies) body.transform.parent.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return bodies;
        }

        static BoxerPose Pose(Quaternion chest, Vector3 left, Vector3 right) => new BoxerPose
        {
            HipDrop = 0.08f, Chest = chest, Head = Quaternion.identity, Hips = Quaternion.identity,
            Left = new GlovePose { Position = left, ElbowSide = new Vector3(0.35f, -1f, 0f) },
            Right = new GlovePose { Position = right, ElbowSide = new Vector3(-0.35f, -1f, 0f) },
            Front = new FootPose { Position = new Vector3(0.15f, 0f, -0.25f) }, Back = new FootPose { Position = new Vector3(-0.17f, 0f, 0.28f) }
        };

        [Test]
        public void ArmsStayOutOfTheBody()
        {
            var wrong = new List<string>();
            foreach (BoxerBody body in Bodies())
                foreach (Quaternion chest in Chests)
                {
                    float deepest = 0f, tightest = 180f; string where = "";
                    for (float x = -0.05f; x <= 0.3f; x += 0.05f)
                        for (float y = 1f; y <= 1.66f; y += 0.06f)
                            for (float z = -0.5f; z <= -0.16f; z += 0.05f)
                            {
                                // The back hand always rests near the chin, never at the belt or on the far side.
                                body.Apply(Pose(chest, new Vector3(x, y, z), new Vector3(-Mathf.Max(x, 0.05f), Mathf.Max(y, 1.4f), Mathf.Max(z, -0.28f))));
                                foreach (bool left in new[] { true, false })
                                {
                                    (float depth, float angle) = body.ArmCheck(left);
                                    if (depth > deepest) { deepest = depth; where = (left ? "left " : "right ") + new Vector3(x, y, z); }
                                    tightest = Mathf.Min(tightest, angle);
                                }
                            }
                    if (deepest > 0.01f || tightest < 47.5f) wrong.Add(body.name + " chest " + chest.eulerAngles + ": " + (deepest * 100f).ToString("0.0") + " cm deep at " + where + ", elbow " + tightest.ToString("0"));
                }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void ArmsDoNotJump()
        {
            var wrong = new List<string>();
            foreach (BoxerBody body in Bodies())
                foreach (Quaternion chest in Chests)
                {
                    float fastest = 0f;
                    Vector3 where = Vector3.zero;
                    for (float y = 1f; y <= 1.66f; y += 0.06f)
                        for (float z = -0.45f; z <= -0.16f; z += 0.07f)
                        {
                            BodyPoints before = default;
                            for (int i = 0; i <= 35; i++)
                            {
                                var left = new Vector3(-0.05f + i * 0.01f, y, z);
                                body.Apply(Pose(chest, left, new Vector3(-left.x, y, z)));
                                BodyPoints now = body.Points;
                                float moved = i == 0 ? 0f : Mathf.Max(Vector3.Distance(before.Left, now.Left), Vector3.Distance(before.Right, now.Right));
                                if (moved > fastest) { fastest = moved; where = left; }
                                before = now;
                            }
                        }
                    if (fastest > 0.04f) wrong.Add(body.name + " chest " + chest.eulerAngles + ": " + (fastest * 100f).ToString("0.0") + " cm at " + where);
                }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void MeasurementsAreStored()
        {
            foreach (BoxerBody body in Bodies())
            {
                var saved = new UnityEditor.SerializedObject(body);
                foreach (string side in new[] { "wide", "front", "back" })
                {
                    var values = saved.FindProperty(side);
                    Assert.IsNotNull(values, side + " is not stored");
                    Assert.AreEqual(12, values.arraySize, body.name + " " + side);
                    for (int i = 0; i < 12; i++) Assert.That(values.GetArrayElementAtIndex(i).floatValue, NUnit.Framework.Is.InRange(0.03f, 0.35f), body.name + " " + side + " " + i);
                }
            }
        }

        [Test]
        public void NothingIsAllocated()
        {
            BoxerBody body = Bodies().First();
            BoxerPose pose = Pose(Chests[0], new Vector3(0.05f, 1.3f, -0.2f), new Vector3(-0.05f, 1.3f, -0.2f));
            body.Apply(pose);
            Assert.That(() => { body.Apply(pose); }, Is.Not.AllocatingGCMemory());
        }
    }
}

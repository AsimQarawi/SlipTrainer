using System.Collections.Generic;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Makes all the people around the ring as one mesh. The Crowd shader lights and moves them.</summary>
    class CrowdBuilder
    {
        struct Person
        {
            public Matrix4x4 Place;
            public float Rhythm, Lively;
        }

        static readonly Color[] Clothes =
        {
            new Color(0.2f, 0.23f, 0.34f), new Color(0.62f, 0.14f, 0.13f), new Color(0.14f, 0.3f, 0.52f), new Color(0.72f, 0.7f, 0.66f),
            new Color(0.13f, 0.13f, 0.15f), new Color(0.75f, 0.55f, 0.16f), new Color(0.18f, 0.38f, 0.27f), new Color(0.42f, 0.24f, 0.44f),
        };
        static readonly Color[] Skins = { new Color(0.86f, 0.65f, 0.52f), new Color(0.72f, 0.5f, 0.37f), new Color(0.5f, 0.32f, 0.22f), new Color(0.33f, 0.21f, 0.15f) };
        static readonly Color[] Hair = { new Color(0.07f, 0.05f, 0.05f), new Color(0.2f, 0.12f, 0.07f), new Color(0.45f, 0.3f, 0.15f), new Color(0.45f, 0.45f, 0.46f) };

        readonly System.Random random = new System.Random(11);
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector4> people = new List<Vector4>();
        readonly List<int> triangles = new List<int>();

        float Chance => (float)random.NextDouble();

        /// <summary>Quieter colours, so the people do not draw the eye away from the boxer.</summary>
        static Color Dull(Color colour) => Color.Lerp(colour, new Color(1f, 1f, 1f) * colour.grayscale, 0.35f);

        T Any<T>(T[] options) => options[random.Next(options.Length)];

        /// <summary>Someone in the stands, at the height of their chest, facing -Z of "turn".</summary>
        public void Add(Vector3 chest, Quaternion turn)
        {
            bool standing = Chance < 0.14f;
            if (standing) chest += Vector3.up * 0.3f;
            var person = new Person
            {
                Place = Matrix4x4.TRS(chest, turn, new Vector3(0.92f + Chance * 0.18f, 0.94f + Chance * 0.12f, 1f)),
                Rhythm = Chance,
                Lively = 0.35f + 0.65f * Chance
            };
            Color cloth = Dull(Any(Clothes)) * (0.7f + 0.4f * Chance), skin = Any(Skins), hair = Any(Hair);
            Body(person, cloth, skin, standing);
            Head(person, skin, Chance < 0.12f ? Dull(Any(Clothes)) : Chance < 0.1f ? skin : hair, Chance < 0.35f);

            float pose = Chance;
            bool sleeves = Chance < 0.6f;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 shoulder = new Vector3(side * 0.2f, 0.1f, 0f), elbow, hand;
                bool phone = pose < 0.07f && side > 0f;
                if (phone) (elbow, hand) = (new Vector3(0.25f, 0.06f, -0.24f), new Vector3(0.12f, 0.33f, -0.36f));
                else if (pose < 0.17f) (elbow, hand) = (new Vector3(side * 0.34f, 0.3f, -0.05f), new Vector3(side * 0.27f, 0.6f, -0.08f));
                else if (pose < 0.42f) (elbow, hand) = (new Vector3(side * 0.27f, -0.14f, -0.13f), new Vector3(side * 0.04f, 0f, -0.32f));
                else (elbow, hand) = (new Vector3(side * 0.27f, -0.17f, -0.04f), new Vector3(side * 0.1f, -0.3f, -0.27f));
                Arm(person, shoulder, elbow, hand, cloth, sleeves ? cloth : skin, skin, phone ? 0f : 1f);
                if (phone) Phone(person, hand + new Vector3(0f, 0.07f, -0.03f));
            }
        }

        /// <summary>A judge at a table: dark suit, white collar, hands still.</summary>
        public void AddJudge(Vector3 chest, Quaternion turn)
        {
            var person = new Person { Place = Matrix4x4.TRS(chest, turn, Vector3.one), Rhythm = Chance, Lively = 0f };
            Color suit = new Color(0.1f, 0.11f, 0.15f), skin = Any(Skins);
            Body(person, suit, new Color(0.85f, 0.85f, 0.85f), false);
            Head(person, skin, Any(Hair), false);
            foreach (float side in new[] { -1f, 1f })
                Arm(person, new Vector3(side * 0.2f, 0.1f, 0f), new Vector3(side * 0.27f, -0.14f, -0.12f), new Vector3(side * 0.1f, -0.16f, -0.36f), suit, suit, skin, 0f);
        }

        void Body(in Person person, Color cloth, Color collar, bool standing)
        {
            Tube(person, 8, new[]
            {
                (new Vector3(0f, standing ? -0.95f : -0.5f, 0f), 0.17f, 0.13f, cloth, 0f),
                (new Vector3(0f, -0.2f, 0f), 0.18f, 0.13f, cloth, 0.6f),
                (new Vector3(0f, 0.06f, 0f), 0.23f, 0.13f, cloth, 1f),
                (new Vector3(0f, 0.15f, 0f), 0.15f, 0.1f, cloth, 1f),
                (new Vector3(0f, 0.19f, 0f), 0.06f, 0.06f, collar, 1f),
                (new Vector3(0f, 0.26f, 0f), 0.05f, 0.05f, collar, 1f)
            });
        }

        void Head(in Person person, Color skin, Color hair, bool longHair)
        {
            Person low = person;
            low.Place *= Matrix4x4.Translate(Vector3.down * 0.045f);
            Tube(low, 8, new[]
            {
                (new Vector3(0f, 0.22f, -0.015f), 0.03f, 0.035f, skin, 1f),
                (new Vector3(0f, 0.27f, -0.015f), 0.068f, 0.08f, skin, 1f),
                (new Vector3(0f, 0.36f, -0.005f), 0.082f, 0.095f, skin, 1f),
                (new Vector3(0f, 0.4f, 0.005f), 0.088f, 0.1f, hair, 1f),
                (new Vector3(0f, 0.46f, 0.01f), 0.065f, 0.075f, hair, 1f),
                (new Vector3(0f, 0.485f, 0.01f), 0.004f, 0.004f, hair, 1f)
            });
            float hairEnd = longHair ? 0.14f : 0.3f;
            Tube(low, 6, new[]
            {
                (new Vector3(0f, hairEnd, 0.05f), 0.055f, 0.035f, hair, 1f),
                (new Vector3(0f, 0.38f, 0.045f), 0.086f, 0.07f, hair, 1f),
                (new Vector3(0f, 0.44f, 0.03f), 0.06f, 0.06f, hair, 1f)
            });
        }

        void Arm(in Person person, Vector3 shoulder, Vector3 elbow, Vector3 hand, Color upper, Color lower, Color skin, float lift)
        {
            int first = points.Count;
            Tube(person, 5, new[]
            {
                (shoulder, 0.055f, 0.055f, upper, 1f), (elbow, 0.045f, 0.045f, upper, 1f), (Vector3.Lerp(elbow, hand, 0.75f), 0.035f, 0.035f, lower, 1f), (hand, 0.042f, 0.042f, skin, 1f)
            });
            // In a cheer the elbow goes up a little and the hand a lot.
            for (int i = first; i < points.Count; i++)
            {
                Vector4 data = people[i];
                int ring = Mathf.Min(3, (i - first) / 5);
                data.z = lift * (ring == 0 ? 0f : ring == 1 ? 0.45f : ring == 2 ? 0.9f : 1f);
                people[i] = data;
            }
        }

        void Phone(in Person person, Vector3 at)
        {
            int first = points.Count;
            foreach ((float x, float y) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                Point(person, at + new Vector3(x * 0.045f, y * 0.028f, 0f), new Color(0.75f, 0.87f, 1f), 1f, 1f);
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        /// <summary>A closed tube through rings of points, given bottom to top. Each ring lies flat.</summary>
        void Tube(in Person person, int sides, (Vector3 at, float wide, float deep, Color colour, float bob)[] rings)
        {
            int first = points.Count;
            foreach (var ring in rings)
                for (int s = 0; s < sides; s++)
                {
                    float angle = (s + 0.5f) * Mathf.PI * 2f / sides;
                    Point(person, ring.at + new Vector3(Mathf.Cos(angle) * ring.wide, 0f, Mathf.Sin(angle) * ring.deep), ring.colour, ring.bob, 0f);
                }
            for (int r = 0; r < rings.Length - 1; r++)
            {
                // An arm that hangs down is listed from top to bottom, which would turn it inside out.
                bool up = rings[r + 1].at.y >= rings[r].at.y;
                for (int s = 0; s < sides; s++)
                {
                    int a = first + r * sides + s, b = first + r * sides + (s + 1) % sides;
                    triangles.AddRange(up ? new[] { a, a + sides, b, b, a + sides, b + sides } : new[] { a, b, a + sides, b, b + sides, a + sides });
                }
            }
        }

        void Point(in Person person, Vector3 at, Color colour, float bob, float flash)
        {
            points.Add(person.Place.MultiplyPoint3x4(at));
            // Unity does not convert the colours in a mesh, as it does for materials.
            Color linear = colour.linear;
            linear.a = bob;
            colours.Add(linear);
            people.Add(new Vector4(person.Rhythm, person.Lively, 0f, flash));
        }

        public Mesh Finish()
        {
            var mesh = new Mesh { name = "Crowd", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetColors(colours);
            mesh.SetUVs(0, people);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            Bounds bounds = mesh.bounds;
            bounds.Expand(1.5f); // room for the jumping, which Unity cannot see
            mesh.bounds = bounds;
            return MeshMaker.Save(mesh);
        }
    }
}

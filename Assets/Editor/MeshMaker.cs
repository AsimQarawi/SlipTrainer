using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Generates the smooth shapes that Unity's basic primitives cannot make.</summary>
    static class MeshMaker
    {
        public struct Ring
        {
            public float Y, RadiusX, RadiusZ, OffsetZ;
            public Ring(float y, float radiusX, float radiusZ, float offsetZ = 0f)
            {
                Y = y; RadiusX = radiusX; RadiusZ = radiusZ; OffsetZ = offsetZ;
            }
        }

        /// <summary>A closed body made of oval cross-sections, listed bottom to top.</summary>
        public static Mesh Loft(string name, int sides, params Ring[] outline)
        {
            Ring[] rings = Smooth(outline, 5);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (Ring ring in rings)
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * ring.RadiusX, ring.Y, Mathf.Sin(angle) * ring.RadiusZ + ring.OffsetZ));
                }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * sides + s, b = r * sides + (s + 1) % sides;
                    triangles.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
                }
            Ring low = rings[0], high = rings[rings.Length - 1];
            int bottom = vertices.Count, top = bottom + 1, last = (rings.Length - 1) * sides;
            vertices.Add(new Vector3(0f, low.Y, low.OffsetZ));
            vertices.Add(new Vector3(0f, high.Y, high.OffsetZ));
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                triangles.AddRange(new[] { bottom, s, next, top, last + next, last + s });
            }
            return Finish(name, vertices, triangles);
        }

        /// <summary>A sphere of radius 1 with the parts that match "open" left out.</summary>
        public static Mesh OpenShell(string name, Func<Vector3, bool> open)
        {
            const int Sides = 64, Rows = 48;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r <= Rows; r++)
                for (int s = 0; s < Sides; s++)
                {
                    float down = r * Mathf.PI / Rows, around = s * Mathf.PI * 2f / Sides;
                    vertices.Add(new Vector3(Mathf.Sin(down) * Mathf.Cos(around), -Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(around)));
                }
            for (int r = 0; r < Rows; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                    if (open((vertices[a] + vertices[b + Sides]) * 0.5f)) continue;
                    triangles.AddRange(new[] { a, a + Sides, b, b, a + Sides, b + Sides });
                }
            return Finish(name, vertices, triangles);
        }

        /// <summary>A soft block from -1 to 1 on every side, like a cushion.</summary>
        public static Mesh Cushion(string name)
        {
            const int Sides = 28, Rows = 14;
            const float Squareness = 0.3f;
            float Square(float value) => Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), Squareness);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r <= Rows; r++)
                for (int s = 0; s < Sides; s++)
                {
                    float down = r * Mathf.PI / Rows, around = s * Mathf.PI * 2f / Sides, wide = Square(Mathf.Sin(down));
                    vertices.Add(new Vector3(wide * Square(Mathf.Cos(around)), -Square(Mathf.Cos(down)), wide * Square(Mathf.Sin(around))));
                }
            for (int r = 0; r < Rows; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                    triangles.AddRange(new[] { a, a + Sides, b, b, a + Sides, b + Sides });
                }
            return Finish(name, vertices, triangles);
        }

        public static Mesh Combine(string name, List<CombineInstance> parts)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            return Save(mesh);
        }

        static Mesh Finish(string name, List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Save(mesh);
        }

        public static Mesh Save(Mesh mesh)
        {
            string path = "Assets/Meshes/" + mesh.name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Ring[] Smooth(Ring[] outline, int steps)
        {
            var result = new List<Ring>();
            for (int i = 0; i < outline.Length - 1; i++)
            {
                Ring before = outline[Math.Max(0, i - 1)], from = outline[i], to = outline[i + 1], after = outline[Math.Min(outline.Length - 1, i + 2)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    result.Add(new Ring(
                        Mathf.Lerp(from.Y, to.Y, t),
                        Mathf.Max(0.001f, Curve(before.RadiusX, from.RadiusX, to.RadiusX, after.RadiusX, t)),
                        Mathf.Max(0.001f, Curve(before.RadiusZ, from.RadiusZ, to.RadiusZ, after.RadiusZ, t)),
                        Curve(before.OffsetZ, from.OffsetZ, to.OffsetZ, after.OffsetZ, t)));
                }
            }
            result.Add(outline[outline.Length - 1]);
            return result.ToArray();
        }

        static float Curve(float a, float b, float c, float d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }
}

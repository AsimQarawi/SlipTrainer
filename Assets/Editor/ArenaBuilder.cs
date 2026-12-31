using System.Collections.Generic;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Builds the ring, the hall, the crowd and the lights.</summary>
    static class ArenaBuilder
    {
        const float Half = 3.05f;
        const float CentreZ = 1.5f;
        static readonly float[] RopeHeights = { 0.42f, 0.74f, 1.06f, 1.38f };

        const string Title = "SLIP TRAINER";

        public static void Build()
        {
            Transform arena = Kit.Group("Arena", null);
            Transform ring = Kit.Group("Ring", arena, new Vector3(0f, 0f, CentreZ));
            BuildRing(ring);
            BuildCorners(ring);
            Merge(ring);
            Transform hall = Kit.Group("Hall", arena, new Vector3(0f, 0f, CentreZ));
            BuildRingside(hall);
            BuildLampRig(hall);
            Merge(hall);
            BuildCrowd(hall);
            BuildGlow(hall);
            BuildLights(Kit.Group("Lights", arena));
        }

        static void BuildRing(Transform ring)
        {
            Material canvas = Kit.Paint("Canvas", Color.white, 0.12f, Kit.Draw("Canvas", 2048, CanvasPixel));
            Material apron = Kit.Paint("Apron", Color.white, 0.25f, Kit.Draw("Apron", 1024, ApronPixel));
            Material steel = Kit.Paint("Steel", new Color(0.32f, 0.34f, 0.38f), 0.7f);
            Material red = Kit.Paint("CornerRed", new Color(0.72f, 0.05f, 0.05f), 0.45f);
            Material blue = Kit.Paint("CornerBlue", new Color(0.05f, 0.17f, 0.68f), 0.45f);
            Material white = Kit.Paint("CornerWhite", new Color(0.85f, 0.85f, 0.85f), 0.45f);
            Material dark = Kit.Paint("RingFrame", new Color(0.03f, 0.035f, 0.06f), 0.3f);

            float size = Half * 2f + 0.9f;
            Kit.Shape("Canvas", PrimitiveType.Quad, ring, Vector3.zero, new Vector3(size, size, 1f), canvas, new Vector3(90f, 0f, 0f));
            Kit.Shape("Frame", PrimitiveType.Cube, ring, new Vector3(0f, -0.51f, 0f), new Vector3(size, 1f, size), dark);
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                Kit.Shape("Apron", PrimitiveType.Quad, ring, turn * new Vector3(0f, -0.5f, -size / 2f - 0.012f), new Vector3(size, 1f, 1f), apron, new Vector3(0f, side * 90f, 0f));
                Kit.Shape("Edge", PrimitiveType.Cylinder, ring, turn * new Vector3(0f, -0.02f, -size / 2f), new Vector3(0.06f, size / 2f, 0.06f), white, new Vector3(0f, side * 90f, 90f));
            }

            Material[] ropes = { blue, white, white, red };
            for (int i = 0; i < RopeHeights.Length; i++)
                foreach (float at in new[] { -Half, Half })
                {
                    Vector3 rope = new Vector3(0.042f, Half, 0.042f);
                    Kit.Shape("Rope", PrimitiveType.Cylinder, ring, new Vector3(0f, RopeHeights[i], at), rope, ropes[i], new Vector3(0f, 0f, 90f));
                    Kit.Shape("Rope", PrimitiveType.Cylinder, ring, new Vector3(at, RopeHeights[i], 0f), rope, ropes[i], new Vector3(90f, 0f, 0f));
                }
            foreach (float along in new[] { -1f, 1f })
                foreach (float at in new[] { -Half, Half })
                {
                    Kit.Shape("Rope tie", PrimitiveType.Cube, ring, new Vector3(along, 0.9f, at), new Vector3(0.035f, 0.98f, 0.014f), white);
                    Kit.Shape("Rope tie", PrimitiveType.Cube, ring, new Vector3(at, 0.9f, along), new Vector3(0.014f, 0.98f, 0.035f), white);
                    foreach (float height in RopeHeights)
                    {
                        Kit.Shape("Rope clip", PrimitiveType.Cylinder, ring, new Vector3(along, height, at), new Vector3(0.056f, 0.035f, 0.056f), dark, new Vector3(0f, 0f, 90f));
                        Kit.Shape("Rope clip", PrimitiveType.Cylinder, ring, new Vector3(at, height, along), new Vector3(0.056f, 0.035f, 0.056f), dark, new Vector3(90f, 0f, 0f));
                    }
                }

            Mesh cushion = MeshMaker.Cushion("Cushion");
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    // Red behind the opponent's left, blue behind their right, white on the player's side.
                    Material pad = z < 0f ? white : x > 0f ? red : blue;
                    Vector3 corner = new Vector3(x * Half, 0f, z * Half), post = corner + new Vector3(x * 0.24f, 0f, z * 0.24f);
                    var facing = new Vector3(0f, Mathf.Atan2(-x, -z) * Mathf.Rad2Deg, 0f);
                    Kit.Shape("Post", PrimitiveType.Cylinder, ring, post + Vector3.up * 0.3f, new Vector3(0.14f, 1.32f, 0.14f), steel);
                    Kit.Shape("Post cap", PrimitiveType.Sphere, ring, post + Vector3.up * 1.63f, new Vector3(0.18f, 0.1f, 0.18f), pad);
                    foreach (float height in RopeHeights)
                    {
                        Kit.Shape("Turnbuckle", PrimitiveType.Cylinder, ring, Vector3.Lerp(corner, post, 0.45f) + Vector3.up * height, new Vector3(0.05f, 0.14f, 0.05f), steel, facing + new Vector3(90f, 0f, 0f));
                        Kit.Shape("Corner pad", cushion, ring, corner + new Vector3(x * -0.02f, height, z * -0.02f), new Vector3(0.17f, 0.13f, 0.065f), pad, facing);
                    }
                }
        }

        /// <summary>The boxers' corners: a stool, a bucket with a bottle, and steps up to the ring.</summary>
        static void BuildCorners(Transform ring)
        {
            Material steel = Kit.Paint("Steel", new Color(0.32f, 0.34f, 0.38f), 0.7f);
            Material water = Kit.Paint("Bottle", new Color(0.55f, 0.75f, 0.9f), 0.8f);
            foreach (float side in new[] { -1f, 1f })
            {
                Material colour = Kit.Paint(side > 0f ? "CornerRed" : "CornerBlue", side > 0f ? new Color(0.72f, 0.05f, 0.05f) : new Color(0.05f, 0.17f, 0.68f), 0.45f);
                Vector3 floor = new Vector3(side * 4.05f, -1f, 3f);
                Kit.Shape("Stool", PrimitiveType.Cylinder, ring, floor + Vector3.up * 0.5f, new Vector3(0.38f, 0.035f, 0.38f), colour);
                Kit.Shape("Stool leg", PrimitiveType.Cylinder, ring, floor + Vector3.up * 0.25f, new Vector3(0.06f, 0.25f, 0.06f), steel);
                Kit.Shape("Stool foot", PrimitiveType.Cylinder, ring, floor + Vector3.up * 0.015f, new Vector3(0.32f, 0.015f, 0.32f), steel);
                Kit.Shape("Bucket", PrimitiveType.Cylinder, ring, floor + new Vector3(0f, 0.15f, -0.5f), new Vector3(0.28f, 0.15f, 0.28f), colour);
                Kit.Shape("Bottle", PrimitiveType.Cylinder, ring, floor + new Vector3(0.03f, 0.33f, -0.5f), new Vector3(0.07f, 0.12f, 0.07f), water);
                for (int step = 0; step < 3; step++)
                    Kit.Shape("Step", PrimitiveType.Cube, ring, new Vector3(side * 2.4f, -0.88f + step * 0.25f, 4.15f - step * 0.22f), new Vector3(0.8f, 0.05f, 0.26f), steel);
                foreach (float edge in new[] { -0.4f, 0.4f })
                    Kit.Shape("Step side", PrimitiveType.Cube, ring, new Vector3(side * 2.4f + edge, -0.64f, 3.92f), new Vector3(0.04f, 0.06f, 0.9f), steel, new Vector3(48f, 0f, 0f));
            }
        }

        /// <summary>How much of a line lies at this point: 1 inside it, fading over about a pixel.</summary>
        static float Band(float value, float from, float to) => Mathf.Clamp01((value - from) / 0.0015f) * Mathf.Clamp01((to - value) / 0.0015f);

        static Color CanvasPixel(float x, float y)
        {
            float distance = Mathf.Sqrt(x * x + y * y), edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            Color cloth = new Color(0.46f, 0.51f, 0.58f), navy = new Color(0.07f, 0.12f, 0.29f), red = new Color(0.62f, 0.08f, 0.08f), pale = new Color(0.62f, 0.66f, 0.72f);
            Color result = Color.Lerp(cloth, pale, Band(distance, -1f, 0.3f) * 0.45f);
            result = Color.Lerp(result, navy, Band(distance, 0.335f, 0.36f));
            result = Color.Lerp(result, red, Band(distance, 0.3f, 0.315f));
            if (BlockText.Covers(Title, (x + 0.235f) / 0.47f, (y + 0.035f) / 0.07f)) result = Color.Lerp(result, navy, 0.85f);

            // Each corner has its boxer's colour: red and blue at the far side.
            float corner = Mathf.Abs(x) + Mathf.Abs(y);
            result = Color.Lerp(result, y < 0f ? new Color(0.72f, 0.74f, 0.78f) : x > 0f ? red : navy, Band(corner, 1.38f, 3f));
            result = Color.Lerp(result, red, Band(edge, 0.84f, 0.86f));
            result = Color.Lerp(result, navy, Band(edge, 0.86f, 2f));

            // The canvas is sewn from wide strips, and pulled tight with small creases.
            float seam = Mathf.Abs(Mathf.Repeat(x * 2f + 0.5f, 1f) - 0.5f);
            float weave = Mathf.PerlinNoise(x * 9f + 20f, y * 9f + 20f) * 0.07f + Mathf.PerlinNoise(x * 260f + 300f, y * 260f + 300f) * 0.06f;
            float crease = Mathf.PerlinNoise(x * 5f + 80f, y * 40f + 10f) * 0.04f;
            // Scuffs collect in the middle, where the boxers stand.
            float scuff = Mathf.Clamp01(Mathf.PerlinNoise(x * 24f + 50f, y * 7f + 50f) - 0.62f) * Mathf.Clamp01(1.1f - distance);
            float drops = Mathf.Clamp01(Mathf.PerlinNoise(x * 60f + 7f, y * 60f + 90f) - 0.83f) * Mathf.Clamp01(0.8f - distance);
            result *= 0.9f + weave + crease - scuff * 0.5f - drops * 0.9f - (seam < 0.004f ? 0.12f : 0f);
            result.a = 1f;
            return result;
        }

        /// <summary>The cloth around the ring. It is much wider than it is high.</summary>
        static Color ApronPixel(float x, float y)
        {
            Color result = Color.Lerp(new Color(0.03f, 0.05f, 0.13f), new Color(0.07f, 0.11f, 0.27f), y * 0.5f + 0.5f);
            if (y > 0.78f || y < -0.86f) result = new Color(0.6f, 0.08f, 0.08f);
            if (BlockText.Covers(Title, (x + 0.42f) / 0.84f, (y + 0.33f) / 0.72f)) result = new Color(0.9f, 0.78f, 0.42f);
            foreach (float star in new[] { -0.7f, 0.7f })
                if (BlockText.Covers("*", (x - star + 0.045f) / 0.09f, (y + 0.33f) / 0.72f)) result = new Color(0.75f, 0.1f, 0.1f);
            result *= 0.86f + 0.14f * Mathf.Sin(x * 150f) + (Mathf.PerlinNoise(x * 14f + 5f, 3f) - 0.5f) * 0.25f;
            result.a = 1f;
            return result;
        }

        /// <summary>The floor, the seats, the lit boards around the ring and the judges' tables.</summary>
        static void BuildRingside(Transform hall)
        {
            Material floor = Kit.Paint("HallFloor", new Color(0.035f, 0.04f, 0.055f), 0.45f);
            Material stand = Kit.Paint("Stand", new Color(0.04f, 0.045f, 0.065f), 0.15f);
            Material frame = Kit.Paint("BoardFrame", new Color(0.06f, 0.065f, 0.08f), 0.5f);
            Material board = Kit.Screen("Board", Kit.Draw("Board", 1024, BoardPixel));
            Material table = Kit.Paint("Table", new Color(0.07f, 0.09f, 0.2f), 0.2f);
            Kit.Shape("Hall floor", PrimitiveType.Cube, hall, new Vector3(0f, -1.05f, 0f), new Vector3(40f, 0.1f, 40f), floor);
            for (int side = 0; side < 4; side++)
            {
                float angle = side * 90f;
                Quaternion facing = Quaternion.Euler(0f, angle, 0f);
                for (int row = 0; row < Rows; row++)
                    Kit.Shape("Stand", PrimitiveType.Cube, hall, facing * new Vector3(0f, RowHeight(row) - 0.55f, RowBack(row) + 0.2f), new Vector3(StandWidth(row), 0.5f, 0.95f), stand, new Vector3(0f, angle, 0f));
                Kit.Shape("Board", PrimitiveType.Quad, hall, facing * new Vector3(0f, -0.69f, 4.9f), new Vector3(9.7f, 0.5f, 1f), board, new Vector3(0f, angle, 0f));
                Kit.Shape("Board frame", PrimitiveType.Cube, hall, facing * new Vector3(0f, -0.7f, 4.95f), new Vector3(9.86f, 0.6f, 0.08f), frame, new Vector3(0f, angle, 0f));
                if (side != 0) Kit.Shape("Table", PrimitiveType.Cube, hall, facing * JudgeTable, new Vector3(1.5f, 0.68f, 0.36f), table, new Vector3(0f, angle, 0f));
            }
        }

        const int Rows = 6;
        static readonly Vector3 JudgeTable = new Vector3(0f, -0.66f, 4.1f);
        static float RowBack(int row) => 5.5f + row * 0.95f;
        static float RowHeight(int row) => -0.75f + row * 0.42f;
        /// <summary>The seats get wider towards the back, so the four sides meet at the corners.</summary>
        static float StandWidth(int row) => 2f * RowBack(row) - 0.5f;

        static Color BoardPixel(float x, float y)
        {
            const string Words = "SLIP TRAINER * SLIP TRAINER";
            Color result = Color.Lerp(new Color(0.02f, 0.04f, 0.16f), new Color(0.05f, 0.1f, 0.34f), Mathf.Abs(x));
            if (BlockText.Covers(Words, (x + 0.88f) / 1.76f, (y + 0.52f) / 1.04f)) result = new Color(1f, 0.82f, 0.35f);
            if (Mathf.Abs(y) > 0.88f) result = new Color(0.8f, 0.12f, 0.12f);
            result.a = 1f;
            return result;
        }

        static void BuildCrowd(Transform hall)
        {
            var crowd = new CrowdBuilder();
            var random = new System.Random(5);
            for (int side = 0; side < 4; side++)
            {
                Quaternion facing = Quaternion.Euler(0f, side * 90f, 0f);
                for (int row = 0; row < Rows; row++)
                {
                    float edge = StandWidth(row) / 2f - 0.3f;
                    for (float x = -edge; x <= edge; x += 0.62f)
                    {
                        // Empty seats, and stairs up the middle of each side.
                        if (random.NextDouble() < 0.08 || Mathf.Abs(Mathf.Abs(x) - 3.4f) < 0.31f) continue;
                        Vector3 chest = facing * new Vector3(x + (float)random.NextDouble() * 0.16f, RowHeight(row) + 0.28f + (float)random.NextDouble() * 0.08f, RowBack(row));
                        crowd.Add(chest, facing * Quaternion.Euler(0f, (float)random.NextDouble() * 30f - 15f, 0f));
                    }
                }
                if (side != 0) crowd.AddJudge(facing * (JudgeTable + new Vector3(0f, 0.52f, 0.4f)), facing);
            }
            Kit.Shape("Crowd", crowd.Finish(), hall, Vector3.zero, Vector3.one, Kit.Plain("Crowd", "SlipTrainer/Crowd"));
        }

        const float TrussHalf = 3.7f, TrussHeight = 4.7f;

        /// <summary>A square of steel bars above the ring, with lamps on every side.</summary>
        static void BuildLampRig(Transform hall)
        {
            Material steel = Kit.Paint("Steel", new Color(0.32f, 0.34f, 0.38f), 0.7f);
            Material lamp = Kit.Paint("Lamp", Color.white, 0.5f, null, new Color(2.2f, 2.1f, 1.8f));
            for (int side = 0; side < 4; side++)
            {
                Quaternion facing = Quaternion.Euler(0f, side * 90f, 0f);
                Vector3 turned = new Vector3(0f, side * 90f, 0f);
                foreach (float y in new[] { -0.2f, 0.2f })
                    Kit.Shape("Truss bar", PrimitiveType.Cylinder, hall, facing * new Vector3(0f, TrussHeight + y, TrussHalf), new Vector3(0.07f, TrussHalf, 0.07f), steel, turned + new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 14; i++)
                    Kit.Shape("Truss brace", PrimitiveType.Cylinder, hall, facing * new Vector3(-3.4f + i * 0.52f, TrussHeight, TrussHalf), new Vector3(0.035f, 0.32f, 0.035f), steel, turned + new Vector3(0f, 0f, i % 2 == 0 ? 51f : -51f));
                foreach (float x in Lamps)
                {
                    Kit.Shape("Lamp housing", PrimitiveType.Cylinder, hall, facing * new Vector3(x, TrussHeight - 0.4f, TrussHalf - 0.05f), new Vector3(0.34f, 0.14f, 0.34f), steel, turned + new Vector3(50f, 0f, 0f));
                    Kit.Shape("Lamp", PrimitiveType.Sphere, hall, facing * new Vector3(x, TrussHeight - 0.49f, TrussHalf - 0.15f), new Vector3(0.27f, 0.2f, 0.2f), lamp, turned + new Vector3(50f, 0f, 0f));
                }
            }
        }

        static readonly float[] Lamps = { -2.4f, -0.8f, 0.8f, 2.4f };

        /// <summary>A soft halo on every lamp, and faint beams of light that the headset leaves out.</summary>
        static void BuildGlow(Transform hall)
        {
            Texture2D halo = Kit.Draw("Halo", 128, (x, y) =>
            {
                float fade = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return Color.white * (fade * fade * fade);
            });
            Texture2D ray = Kit.Draw("Beam", 256, (x, y) =>
            {
                float down = 0.5f - y * 0.5f, wide = 0.12f + 0.88f * down;
                float across = Mathf.Clamp01(1f - Mathf.Abs(x) / wide);
                return Color.white * (across * across * (3f - 2f * across) * (1f - down) * Mathf.Clamp01(down * 12f));
            });
            Material glow = Kit.Glow("LampGlow", new Color(0.5f, 0.52f, 0.6f, 0.45f), halo);
            Material light = Kit.Glow("LightBeam", new Color(0.4f, 0.45f, 0.6f, 0.07f), ray);
            Transform beams = Kit.Group("Beams", hall);
            for (int side = 0; side < 4; side++)
            {
                Quaternion facing = Quaternion.Euler(0f, side * 90f, 0f);
                foreach (float x in Lamps)
                    Kit.Shape("Lamp glow", PrimitiveType.Quad, hall, facing * new Vector3(x, TrussHeight - 0.49f, TrussHalf - 0.35f), Vector3.one * 1.7f, glow, new Vector3(0f, side * 90f, 0f));
                foreach (float x in new[] { -2.4f, 2.4f })
                {
                    Vector3 from = facing * new Vector3(x, TrussHeight - 0.45f, TrussHalf - 0.2f), to = facing * new Vector3(x * 0.55f, 0f, 1.7f);
                    Transform beam = Kit.Shape("Beam", PrimitiveType.Quad, beams, (from + to) / 2f, new Vector3(1.9f, Vector3.Distance(from, to), 1f), light);
                    beam.rotation = Quaternion.LookRotation(facing * Vector3.forward, from - to);
                }
            }
        }

        /// <summary>Joins the parts that share a material into one, because every separate part costs the headset time.</summary>
        static void Merge(Transform parent)
        {
            var parts = new Dictionary<Material, List<CombineInstance>>();
            var old = new List<GameObject>();
            foreach (MeshFilter part in parent.GetComponentsInChildren<MeshFilter>())
            {
                Material material = part.GetComponent<Renderer>().sharedMaterial;
                if (!parts.TryGetValue(material, out List<CombineInstance> list)) parts[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = part.sharedMesh, transform = parent.worldToLocalMatrix * part.transform.localToWorldMatrix });
                old.Add(part.gameObject);
            }
            foreach (GameObject each in old) Object.DestroyImmediate(each);
            foreach (KeyValuePair<Material, List<CombineInstance>> group in parts)
                Kit.Shape(group.Key.name, MeshMaker.Combine(parent.name + group.Key.name, group.Value), parent, Vector3.zero, Vector3.one, group.Key);
        }

        static void BuildLights(Transform lights)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.27f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.17f, 0.18f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.13f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.045f);
            RenderSettings.fogStartDistance = 4.5f;
            RenderSettings.fogEndDistance = 15f;

            Spot("Key light", lights, new Vector3(-1.7f, 4.6f, -1.4f), new Vector3(0f, 0.9f, 1.4f), 75f, 2.1f, new Color(1f, 0.95f, 0.86f), true);
            Spot("Fill light", lights, new Vector3(2.6f, 2.8f, -1.2f), new Vector3(0f, 1.2f, 1.3f), 70f, 0.8f, new Color(0.75f, 0.85f, 1f), false);
            Spot("Rim light", lights, new Vector3(2f, 4f, 4.8f), new Vector3(0f, 1.3f, 1.2f), 60f, 1.9f, new Color(0.6f, 0.75f, 1f), false);
            Spot("Ring light", lights, new Vector3(0f, 6.5f, 2f), new Vector3(0f, 0f, 2f), 95f, 0.75f, new Color(1f, 0.97f, 0.92f), false);
        }

        static void Spot(string name, Transform parent, Vector3 position, Vector3 aim, float angle, float intensity, Color color, bool shadows)
        {
            var light = Kit.Group(name, parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.transform.rotation = Quaternion.LookRotation(aim - position);
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.55f;
            light.range = 13f;
            light.intensity = intensity;
            light.color = color;
            light.renderMode = LightRenderMode.ForcePixel;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.75f;
        }
    }
}

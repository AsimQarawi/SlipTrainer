using System.Collections.Generic;
using UnityEngine;
using Ring = SlipTrainer.MeshMaker.Ring;

namespace SlipTrainer
{
    /// <summary>Builds the ring, the hall, the crowd and the lights.</summary>
    static class ArenaBuilder
    {
        const float Half = 3.05f;
        const float CentreZ = 1.5f;
        static readonly float[] RopeHeights = { 0.42f, 0.74f, 1.06f, 1.38f };

        public static void Build()
        {
            Transform arena = Kit.Group("Arena", null);
            BuildRing(Kit.Group("Ring", arena, new Vector3(0f, 0f, CentreZ)));
            Transform hall = Kit.Group("Hall", arena, new Vector3(0f, 0f, CentreZ));
            BuildCrowd(hall);
            BuildLampRig(hall);
            BuildLights(Kit.Group("Lights", arena));
        }

        static void BuildRing(Transform ring)
        {
            Material canvas = Kit.Paint("Canvas", Color.white, 0.12f, Kit.Draw("Canvas", 1024, CanvasPixel));
            Material apron = Kit.Paint("Apron", new Color(0.05f, 0.07f, 0.14f), 0.3f);
            Material steel = Kit.Paint("Steel", new Color(0.32f, 0.34f, 0.38f), 0.7f);
            Material red = Kit.Paint("CornerRed", new Color(0.72f, 0.05f, 0.05f), 0.45f);
            Material blue = Kit.Paint("CornerBlue", new Color(0.05f, 0.17f, 0.68f), 0.45f);
            Material white = Kit.Paint("CornerWhite", new Color(0.85f, 0.85f, 0.85f), 0.45f);

            float size = Half * 2f + 0.9f;
            Kit.Shape("Canvas", PrimitiveType.Quad, ring, Vector3.zero, new Vector3(size, size, 1f), canvas, new Vector3(90f, 0f, 0f));
            Kit.Shape("Apron", PrimitiveType.Cube, ring, new Vector3(0f, -0.51f, 0f), new Vector3(size, 1f, size), apron);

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
                }

            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    // Red behind the opponent's left, blue behind their right, white on the player's side.
                    Material pad = z < 0f ? white : x > 0f ? red : blue;
                    Vector3 corner = new Vector3(x * Half, 0f, z * Half);
                    Kit.Shape("Post", PrimitiveType.Cylinder, ring, corner + new Vector3(x * 0.2f, 0.3f, z * 0.2f), new Vector3(0.13f, 1.3f, 0.13f), steel);
                    Kit.Shape("Post cap", PrimitiveType.Sphere, ring, corner + new Vector3(x * 0.2f, 1.6f, z * 0.2f), Vector3.one * 0.15f, steel);
                    Kit.Shape("Corner pad", PrimitiveType.Capsule, ring, corner + new Vector3(x * -0.03f, 0.9f, z * -0.03f), new Vector3(0.26f, 0.62f, 0.26f), pad);
                }
        }

        static Color CanvasPixel(float x, float y)
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            float weave = Mathf.PerlinNoise(x * 9f + 20f, y * 9f + 20f) * 0.07f + Mathf.PerlinNoise(x * 170f + 300f, y * 170f + 300f) * 0.05f;
            Color cloth = new Color(0.42f, 0.47f, 0.54f);
            Color navy = new Color(0.08f, 0.13f, 0.3f);
            Color red = new Color(0.62f, 0.09f, 0.09f);
            Color result = cloth;
            if (distance > 0.335f && distance < 0.36f) result = navy;
            if (distance > 0.3f && distance < 0.315f) result = red;
            if (edge > 0.84f) result = red;
            if (edge > 0.86f) result = navy;
            // Scuffs collect in the middle, where the boxers stand.
            float scuff = Mathf.Clamp01(Mathf.PerlinNoise(x * 24f + 50f, y * 7f + 50f) - 0.62f) * Mathf.Clamp01(1.1f - distance);
            result *= 0.93f + weave - scuff * 0.55f;
            result.a = 1f;
            return result;
        }

        static void BuildCrowd(Transform hall)
        {
            Material floor = Kit.Paint("HallFloor", new Color(0.035f, 0.04f, 0.055f), 0.45f);
            Material stand = Kit.Paint("Stand", new Color(0.04f, 0.045f, 0.065f), 0.15f);
            Kit.Shape("Hall floor", PrimitiveType.Cube, hall, new Vector3(0f, -1.05f, 0f), new Vector3(40f, 0.1f, 40f), floor);

            Mesh head = MeshMaker.Loft("FanHead", 8, new Ring(-0.13f, 0.03f, 0.03f), new Ring(-0.05f, 0.09f, 0.09f), new Ring(0.05f, 0.1f, 0.1f), new Ring(0.13f, 0.03f, 0.03f));
            Mesh shoulders = MeshMaker.Loft("FanBody", 8, new Ring(-0.55f, 0.2f, 0.17f), new Ring(0f, 0.24f, 0.15f), new Ring(0.12f, 0.19f, 0.11f), new Ring(0.2f, 0.06f, 0.06f));
            Color[] clothes =
            {
                new Color(0.16f, 0.18f, 0.25f), new Color(0.32f, 0.11f, 0.11f), new Color(0.12f, 0.2f, 0.32f),
                new Color(0.34f, 0.32f, 0.3f), new Color(0.12f, 0.12f, 0.13f),
            };
            Color[] skins = { new Color(0.55f, 0.37f, 0.27f), new Color(0.33f, 0.21f, 0.15f), new Color(0.66f, 0.48f, 0.37f) };
            var clothParts = new List<CombineInstance>[clothes.Length];
            var skinParts = new List<CombineInstance>[skins.Length];
            for (int i = 0; i < clothParts.Length; i++) clothParts[i] = new List<CombineInstance>();
            for (int i = 0; i < skinParts.Length; i++) skinParts[i] = new List<CombineInstance>();

            var random = new System.Random(11);
            // Stands behind the opponent, then to the left and right.
            foreach (float angle in new[] { 0f, -90f, 90f })
            {
                Quaternion facing = Quaternion.Euler(0f, angle, 0f);
                for (int row = 0; row < 6; row++)
                {
                    float back = 5.4f + row * 0.95f;
                    float step = -0.75f + row * 0.42f;
                    Kit.Shape("Stand", PrimitiveType.Cube, hall, facing * new Vector3(0f, step - 0.55f, back + 0.2f), new Vector3(15f, 0.5f, 0.95f), stand, new Vector3(0f, angle, 0f));
                    for (float x = -7f; x <= 7f; x += 0.62f)
                    {
                        if (random.NextDouble() < 0.1) continue;
                        Vector3 seat = facing * new Vector3(x + (float)random.NextDouble() * 0.16f, step + 0.3f + (float)random.NextDouble() * 0.12f, back);
                        Quaternion turn = facing * Quaternion.Euler(0f, (float)random.NextDouble() * 30f - 15f, 0f);
                        clothParts[random.Next(clothes.Length)].Add(new CombineInstance { mesh = shoulders, transform = Matrix4x4.TRS(seat, turn, Vector3.one) });
                        skinParts[random.Next(skins.Length)].Add(new CombineInstance { mesh = head, transform = Matrix4x4.TRS(seat + Vector3.up * 0.31f, turn, Vector3.one) });
                    }
                }
            }
            for (int i = 0; i < clothes.Length; i++)
                Kit.Shape("Crowd clothes " + i, MeshMaker.Combine("CrowdClothes" + i, clothParts[i]), hall, Vector3.zero, Vector3.one, Kit.Paint("Crowd" + i, clothes[i], 0.1f));
            for (int i = 0; i < skins.Length; i++)
                Kit.Shape("Crowd faces " + i, MeshMaker.Combine("CrowdFaces" + i, skinParts[i]), hall, Vector3.zero, Vector3.one, Kit.Paint("CrowdSkin" + i, skins[i], 0.2f));
        }

        static void BuildLampRig(Transform hall)
        {
            Material steel = Kit.Paint("Steel", new Color(0.32f, 0.34f, 0.38f), 0.7f);
            Material lamp = Kit.Paint("Lamp", Color.white, 0.5f, null, new Color(2.2f, 2.1f, 1.8f));
            Texture2D halo = Kit.Draw("Halo", 128, (x, y) =>
            {
                float fade = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return Color.white * (fade * fade * fade);
            });
            Material glow = Kit.Glow("LampGlow", new Color(0.5f, 0.52f, 0.6f, 0.45f), halo);

            foreach (float y in new[] { 4.45f, 4.85f })
                Kit.Shape("Truss bar", PrimitiveType.Cylinder, hall, new Vector3(0f, y, 4.6f), new Vector3(0.07f, 7f, 0.07f), steel, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 28; i++)
                Kit.Shape("Truss brace", PrimitiveType.Cylinder, hall, new Vector3(-6.75f + i * 0.5f, 4.65f, 4.6f), new Vector3(0.035f, 0.32f, 0.035f), steel, new Vector3(0f, 0f, i % 2 == 0 ? 51f : -51f));
            for (int i = -3; i <= 3; i++)
            {
                Kit.Shape("Lamp housing", PrimitiveType.Cylinder, hall, new Vector3(i * 1.6f, 4.25f, 4.55f), new Vector3(0.34f, 0.14f, 0.34f), steel, new Vector3(50f, 0f, 0f));
                Kit.Shape("Lamp", PrimitiveType.Sphere, hall, new Vector3(i * 1.6f, 4.16f, 4.45f), new Vector3(0.27f, 0.2f, 0.2f), lamp, new Vector3(50f, 0f, 0f));
                Kit.Shape("Lamp glow", PrimitiveType.Quad, hall, new Vector3(i * 1.6f, 4.16f, 4.25f), Vector3.one * 1.9f, glow);
            }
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

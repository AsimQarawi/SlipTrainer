using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Small helpers shared by the scene builders.</summary>
    static class Kit
    {
        public static Transform Group(string name, Transform parent, Vector3 position = default)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        public static Transform Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 angles = default)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
            return Place(shape.transform, parent, position, scale, material, angles);
        }

        public static Transform Shape(string name, Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 angles = default)
        {
            var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
            return Place(shape.transform, parent, position, scale, material, angles);
        }

        static Transform Place(Transform shape, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 angles)
        {
            shape.SetParent(parent, false);
            shape.localPosition = position;
            shape.localEulerAngles = angles;
            shape.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        public static Material Paint(string name, Color color, float smoothness = 0.2f, Texture texture = null, Color glow = default)
        {
            Material material = LoadOrCreate(name, "Standard");
            material.color = color;
            material.mainTexture = texture;
            material.SetFloat("_Glossiness", smoothness);
            if (glow.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.SetColor("_EmissionColor", glow);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Glow(string name, Color color, Texture texture)
        {
            Material material = LoadOrCreate(name, "Legacy Shaders/Particles/Additive");
            material.SetColor("_TintColor", color);
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A picture that shines by itself, like a display.</summary>
        public static Material Screen(string name, Texture texture)
        {
            Material material = LoadOrCreate(name, "Unlit/Texture");
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A material that uses a shader's own settings.</summary>
        public static Material Plain(string name, string shader) => LoadOrCreate(name, shader);

        static Material LoadOrCreate(string name, string shaderName)
        {
            string path = "Assets/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new Exception("Missing shader " + shaderName);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Draws a square texture; x and y passed to "pixel" run from -1 to 1.</summary>
        public static Texture2D Draw(string name, int size, Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = pixel((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
            texture.SetPixels(pixels);
            string path = "Assets/Textures/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void Assign(SerializedObject target, string field, UnityEngine.Object value)
        {
            SerializedProperty property = target.FindProperty(field);
            if (property == null) throw new Exception("No field " + field);
            property.objectReferenceValue = value;
        }
    }
}

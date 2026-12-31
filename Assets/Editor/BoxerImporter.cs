using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Turns one downloaded GLB file into the body files the game uses, and makes a boxer that wears it.</summary>
    public static class BoxerImporter
    {
        const int ShineSize = 1024;

        /// <summary>
        /// Adds a boxer, or gives an existing one a new body. The name is used for the files, such as "Hammer".
        /// Nothing is changed when the model cannot be used.
        /// </summary>
        public static BoxerCard Import(string glb, string name)
        {
            CheckName(name);
            var made = new Dictionary<string, byte[]>();
            byte[] model = File.ReadAllBytes(glb);
            made[".glb"] = model;
            Pictures(model, made);

            // Kept in memory, to put back if the new model does not work.
            var before = BoxerBuilder.Parts.ToDictionary(part => part, part => File.Exists(PathOf(name, part)) ? File.ReadAllBytes(PathOf(name, part)) : null);
            try
            {
                Write(name, made);
                Try(name);
            }
            catch
            {
                Write(name, before);
                throw;
            }
            return Card(name);
        }

        static string PathOf(string body, string part) => BoxerBuilder.Models + body + part;

        static void CheckName(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'))
                throw new Exception("Use only letters and numbers in the file name, such as Hammer.");
            if (name.Equals("Glove", StringComparison.OrdinalIgnoreCase)) throw new Exception("The name Glove is used for the gloves.");
        }

        static void Write(string name, Dictionary<string, byte[]> files)
        {
            foreach (KeyValuePair<string, byte[]> file in files)
                if (file.Value != null) File.WriteAllBytes(PathOf(name, file.Key), file.Value);
                else AssetDatabase.DeleteAsset(PathOf(name, file.Key));
            AssetDatabase.Refresh();
        }

        /// <summary>Loads the model and prepares it once, so a bad one is found now and not when the scene is built.</summary>
        static void Try(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(name, ".glb"));
            if (asset == null) throw new Exception("Unity could not read this GLB file.");
            GameObject model = UnityEngine.Object.Instantiate(asset);
            try
            {
                BoxerRig.Prepare(model, 0f);
                int triangles = model.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(s => s.sharedMesh.triangles.Length / 3);
                if (triangles > 60000) Debug.LogWarning(name + " has " + triangles + " triangles. About 30000 runs better on the headset.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(model);
            }
        }

        static BoxerCard Card(string name)
        {
            Directory.CreateDirectory(BoxerBuilder.Boxers);
            string path = BoxerBuilder.Boxers + name + ".asset";
            var card = AssetDatabase.LoadAssetAtPath<BoxerCard>(path);
            if (card == null)
            {
                card = ScriptableObject.CreateInstance<BoxerCard>();
                card.title = name;
                AssetDatabase.CreateAsset(card, path);
            }
            card.body = name;
            EditorUtility.SetDirty(card);
            AssetDatabase.SaveAssets();
            return card;
        }

        // ---------- The pictures inside a GLB ----------

#pragma warning disable 0649 // filled in from the file
        [Serializable] class Gltf { public Material[] materials; public Picture[] textures; public Image[] images; public View[] bufferViews; }
        [Serializable] class Material { public Surface pbrMetallicRoughness; public Slot normalTexture; }
        [Serializable] class Surface { public Slot baseColorTexture; public Slot metallicRoughnessTexture; }
        [Serializable] class Slot { public int index = -1; }
        [Serializable] class Picture { public int source = -1; }
        [Serializable] class Image { public int bufferView = -1; public string mimeType; }
        [Serializable] class View { public int byteOffset; public int byteLength; }
#pragma warning restore 0649

        static void Pictures(byte[] glb, Dictionary<string, byte[]> made)
        {
            if (glb.Length < 28 || Encoding.ASCII.GetString(glb, 0, 4) != "glTF") throw new Exception("This is not a GLB file.");
            int length = BitConverter.ToInt32(glb, 12);
            int data = 28 + length;
            var file = JsonUtility.FromJson<Gltf>(Encoding.UTF8.GetString(glb, 20, length));
            Material material = file.materials?.FirstOrDefault(m => m.pbrMetallicRoughness != null && m.pbrMetallicRoughness.baseColorTexture != null && m.pbrMetallicRoughness.baseColorTexture.index >= 0);
            if (material == null) throw new Exception("The model has no colours. Make it again with textures turned on.");

            Texture2D Open(Slot slot)
            {
                if (slot == null || slot.index < 0) return null;
                int source = file.textures[slot.index].source;
                if (source < 0 || file.images[source].bufferView < 0) throw new Exception("The pictures in this GLB have a format Unity cannot read. Export it with PNG or JPG textures inside.");
                View view = file.bufferViews[file.images[source].bufferView];
                var bytes = new byte[view.byteLength];
                Buffer.BlockCopy(glb, data + view.byteOffset, bytes, 0, view.byteLength);
                var texture = new Texture2D(2, 2);
                if (!texture.LoadImage(bytes)) throw new Exception("The pictures in this GLB have a format Unity cannot read. Export it with PNG or JPG textures inside.");
                return texture;
            }

            Texture2D colour = Open(material.pbrMetallicRoughness.baseColorTexture);
            made["-color.jpg"] = colour.EncodeToJPG(92);
            Texture2D bumps = Open(material.normalTexture) ?? Plain(new Color(0.5f, 0.5f, 1f));
            made["-normal.png"] = bumps.EncodeToPNG();
            Texture2D rough = Open(material.pbrMetallicRoughness.metallicRoughnessTexture) ?? Plain(new Color(0f, 0.6f, 0f));
            made["-shine.png"] = Shine(rough);
            foreach (Texture2D texture in new[] { colour, bumps, rough }) UnityEngine.Object.DestroyImmediate(texture);
        }

        static Texture2D Plain(Color colour)
        {
            var texture = new Texture2D(4, 4);
            texture.SetPixels(Enumerable.Repeat(colour, 16).ToArray());
            return texture;
        }

        /// <summary>glTF keeps roughness in green and metal in blue. Unity wants metal in red and smoothness in alpha.</summary>
        static byte[] Shine(Texture2D rough)
        {
            int step = Mathf.Max(1, rough.width / ShineSize), width = rough.width / step, height = rough.height / step;
            Color32[] from = rough.GetPixels32();
            var to = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int green = 0, blue = 0;
                    for (int b = 0; b < step; b++)
                        for (int a = 0; a < step; a++)
                        {
                            Color32 pixel = from[(y * step + b) * rough.width + x * step + a];
                            green += pixel.g;
                            blue += pixel.b;
                        }
                    byte metal = (byte)(blue / (step * step));
                    to[y * width + x] = new Color32(metal, metal, metal, (byte)(255 - green / (step * step)));
                }
            var shine = new Texture2D(width, height, TextureFormat.RGBA32, false);
            shine.SetPixels32(to);
            byte[] png = shine.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(shine);
            return png;
        }
    }
}

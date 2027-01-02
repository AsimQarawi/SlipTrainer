using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Puts the 3D boxers and their gloves in the scene and connects them to OpponentView, which moves them.</summary>
    static class BoxerBuilder
    {
        public const string Models = "Assets/Models/", Boxers = "Assets/Boxers/";
        /// <summary>The files that make up one body: the shape, its colours, its bumps and its shine.</summary>
        public static readonly string[] Parts = { ".glb", "-color.jpg", "-normal.png", "-shine.png" };
        /// <summary>From the wrist to the middle of the glove.</summary>
        const float Fist = 0.09f;
        /// <summary>Metres from the knuckles to the end of the cuff.</summary>
        const float GloveLength = 0.29f;
        /// <summary>The bare hands are shrunk so they stay hidden inside the gloves.</summary>
        const float HandScale = 0.6f;

        public static OpponentView Build()
        {
            Transform root = Kit.Group("Opponent", null, new Vector3(0f, 0f, 1.3f));
            var opponent = root.gameObject.AddComponent<OpponentView>();
            var view = new SerializedObject(opponent);
            Material left = GlovePaint("LeftGlove", new Color(0.8f, 0.03f, 0.03f));
            Material right = GlovePaint("RightGlove", new Color(0.03f, 0.17f, 0.8f));

            BoxerCard[] cards = AllBoxers().Where(HasBody).ToArray();
            if (cards.Length == 0) throw new Exception("There are no boxers in " + Boxers);
            SerializedProperty boxers = view.FindProperty("boxers"), bodies = view.FindProperty("bodies");
            boxers.arraySize = bodies.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++)
            {
                boxers.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
                bodies.GetArrayElementAtIndex(i).objectReferenceValue = BuildBody(cards[i], root, left, right, i == 0);
            }
            view.ApplyModifiedPropertiesWithoutUndo();
            return opponent;
        }

        /// <summary>Every boxer file in the project, easiest first.</summary>
        public static BoxerCard[] AllBoxers() => AssetDatabase.FindAssets("t:BoxerCard")
            .Select(id => AssetDatabase.LoadAssetAtPath<BoxerCard>(AssetDatabase.GUIDToAssetPath(id)))
            .OrderBy(card => card.difficulty).ThenBy(card => card.name, StringComparer.Ordinal).ToArray();

        /// <summary>One boxer without a body must not stop the others.</summary>
        static bool HasBody(BoxerCard card)
        {
            foreach (string part in Parts)
                if (!File.Exists(Models + card.body + part))
                {
                    Debug.LogError("Left out the boxer \"" + card.name + "\": there is no " + Models + card.body + part, card);
                    return false;
                }
            return true;
        }

        static BoxerBody BuildBody(BoxerCard card, Transform root, Material left, Material right, bool visible)
        {
            GameObject model = UnityEngine.Object.Instantiate(Load<GameObject>(card.body + ".glb"), root);
            model.name = card.name;
            BoxerRig.Prepare(model, card.height);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Material paint = ModelPaint(card.body, card.body, Color.white, 0.55f);
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterials = Enumerable.Repeat(paint, skin.sharedMesh.subMeshCount).ToArray();
                skin.updateWhenOffscreen = true;
            }

            WearGlove(model.transform, "Left", 1f, left);
            WearGlove(model.transform, "Right", -1f, right);

            var body = model.AddComponent<BoxerBody>();
            var fields = new SerializedObject(body);
            fields.FindProperty("fist").floatValue = Fist;
            fields.ApplyModifiedPropertiesWithoutUndo();
            body.Measure();
            EditorUtility.SetDirty(body);
            model.SetActive(visible);
            return body;
        }

        static void WearGlove(Transform model, string hand, float side, Material leather)
        {
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Transform wrist = bones.First(b => b.name == hand + "Hand");
            Vector3 along = (bones.First(b => b.name == hand + "MiddleDistalEnd").position - wrist.position).normalized;
            // The models stand with their thumbs pointing forwards.
            Vector3 thumb = Vector3.ProjectOnPlane(model.forward, along).normalized;
            Transform glove = BuildGlove(hand + " glove", wrist, Vector3.zero, side, leather);
            glove.SetPositionAndRotation(wrist.position + along * Fist, Quaternion.LookRotation(along, Vector3.Cross(along, thumb * side)));
            // The gloves stay the same size on every body.
            glove.localScale = Vector3.one / (HandScale * wrist.lossyScale.x);
            glove.localPosition /= HandScale;
            wrist.localScale = Vector3.one * HandScale;
        }

        /// <summary>A glove pointing along +Z. Its thumb is on the side facing the other hand; side is 1 for a left hand.</summary>
        public static Transform BuildGlove(string name, Transform parent, Vector3 position, float side, Material leather)
        {
            Transform glove = Kit.Group(name, parent, position);
            // The model is a left glove standing upright, with its thumb along +Z and the back of the hand along +X.
            Transform fit = Kit.Shape("Leather", GloveMesh(), glove, Vector3.zero, Vector3.one, leather);
            fit.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            Transform mirror = Kit.Group("Fit", glove, new Vector3(0f, 0f, -0.2f * GloveLength));
            mirror.localScale = new Vector3(side, 1f, 1f) * GloveLength;
            fit.SetParent(mirror, false);
            return glove;
        }

        /// <summary>The glove with the extra data its bump map needs.</summary>
        static Mesh GloveMesh()
        {
            const string Path = "Assets/Meshes/Glove.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
            if (mesh != null) return mesh;
            mesh = UnityEngine.Object.Instantiate(Load<GameObject>("Glove.glb").GetComponentInChildren<MeshFilter>().sharedMesh);
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, Path);
            return mesh;
        }

        public static Material GlovePaint(string name, Color color) => ModelPaint(name, "Glove", color, 0.75f);

        /// <summary>A material that uses the pictures made for a model: its colours, bumps and shine.</summary>
        static Material ModelPaint(string name, string model, Color tint, float shine)
        {
            Material material = Kit.Paint(name, tint, shine, Picture(model + "-color.jpg", false));
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_BumpMap", Picture(model + "-normal.png", true));
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetTexture("_MetallicGlossMap", Picture(model + "-shine.png", false, false));
            material.SetFloat("_GlossMapScale", shine);
            return material;
        }

        static Texture2D Picture(string file, bool bumps, bool colour = true)
        {
            var importer = AssetImporter.GetAtPath(Models + file) as TextureImporter;
            if (importer == null) throw new Exception("Missing " + Models + file);
            importer.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = colour && !bumps;
            importer.maxTextureSize = colour && !bumps ? 2048 : 1024;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return Load<Texture2D>(file);
        }

        static T Load<T>(string file) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Models + file);
            if (asset == null) throw new Exception("Missing " + Models + file);
            return asset;
        }
    }
}

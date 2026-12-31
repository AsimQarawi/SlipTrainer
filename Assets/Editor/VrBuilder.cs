using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace SlipTrainer
{
    /// <summary>Turns on VR for Windows and adds the headset, hands and floating screen to the scene.</summary>
    static class VrBuilder
    {
        public static void Build(Transform rig, TrainerGame game, SparGame spar, OpponentView opponent, PlayerView player, UIDocument document)
        {
            Shader overlay = Shader.Find("SlipTrainer/Overlay");
            if (overlay == null) throw new Exception("Missing Overlay shader");
            Material leather = BoxerBuilder.GlovePaint("PlayerGlove", new Color(0.12f, 0.12f, 0.13f));
            Material beamPaint = Kit.Paint("Beam", new Color(1f, 0.8f, 0.3f), 0f, null, new Color(1f, 0.7f, 0.2f));

            Transform left = BuildHand("Left hand", rig, 1f, leather, beamPaint, out Transform leftBeam);
            Transform right = BuildHand("Right hand", rig, -1f, leather, beamPaint, out Transform rightBeam);

            // A coloured edge that flashes around the view when a punch is judged.
            Texture2D edge = Kit.Draw("Edge", 256, (x, y) => new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 0.8f, (Mathf.Sqrt(x * x + y * y) - 0.42f) / 0.5f)));
            Material flashPaint = Overlay("HitFlash", overlay, edge, 1f, 8f);
            Transform flash = Kit.Shape("Hit flash", PrimitiveType.Quad, player.transform, new Vector3(0f, 0f, 0.35f), Vector3.one * 1.3f, flashPaint);

            Transform screen = Kit.Shape("VR screen", PrimitiveType.Quad, null, new Vector3(0f, 1.55f, 1.8f), new Vector3(2.3f, 1.29f, 1f), Overlay("VrScreen", overlay, null, 0f, 4f));

            var vrRig = rig.gameObject.AddComponent<VrRig>();
            var boxer = rig.gameObject.AddComponent<PlayerBoxer>();
            var boxerFields = new SerializedObject(boxer);
            Kit.Assign(boxerFields, "view", player);
            Kit.Assign(boxerFields, "leftHand", left);
            Kit.Assign(boxerFields, "rightHand", right);
            boxerFields.ApplyModifiedPropertiesWithoutUndo();

            var sparFields = new SerializedObject(spar);
            Kit.Assign(sparFields, "game", game);
            Kit.Assign(sparFields, "opponent", opponent);
            Kit.Assign(sparFields, "player", player);
            Kit.Assign(sparFields, "keyboardBoxer", boxer);
            Kit.Assign(sparFields, "rig", vrRig);
            Kit.Assign(sparFields, "leftHand", left);
            Kit.Assign(sparFields, "rightHand", right);
            sparFields.ApplyModifiedPropertiesWithoutUndo();

            var rigFields = new SerializedObject(vrRig);
            Kit.Assign(rigFields, "game", game);
            Kit.Assign(rigFields, "opponent", opponent);
            Kit.Assign(rigFields, "player", player);
            Kit.Assign(rigFields, "leftHand", left);
            Kit.Assign(rigFields, "rightHand", right);
            Kit.Assign(rigFields, "flash", flash.GetComponent<Renderer>());
            rigFields.ApplyModifiedPropertiesWithoutUndo();

            var panelFields = new SerializedObject(rig.gameObject.AddComponent<VrPanel>());
            Kit.Assign(panelFields, "game", game);
            Kit.Assign(panelFields, "document", document);
            Kit.Assign(panelFields, "opponent", opponent);
            Kit.Assign(panelFields, "head", player.transform);
            Kit.Assign(panelFields, "surface", screen.GetComponent<Renderer>());
            Kit.Assign(panelFields, "leftBeam", leftBeam);
            Kit.Assign(panelFields, "rightBeam", rightBeam);
            panelFields.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform BuildHand(string name, Transform rig, float side, Material leather, Material beamPaint, out Transform beam)
        {
            Transform hand = Kit.Group(name, rig, new Vector3(side * -0.2f, 1.3f, 0.3f));
            BoxerBuilder.BuildGlove("Glove", hand, new Vector3(0f, 0f, 0.03f), side, leather);
            beam = Kit.Group("Beam", hand);
            Kit.Shape("Line", PrimitiveType.Cube, beam, new Vector3(0f, 0f, 0.5f), new Vector3(0.004f, 0.004f, 1f), beamPaint);
            return hand;
        }

        static Material Overlay(string name, Shader shader, Texture texture, float straight, float depthTest)
        {
            string path = "Assets/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = texture;
            material.SetFloat("_Straight", straight);
            material.SetFloat("_ZTest", depthTest);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Turns on OpenXR for Windows (Standalone) or for the headset itself (Android).</summary>
        public static void EnableOpenXR(BuildTargetGroup platform)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget all) || all == null)
            {
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.Refresh();
                all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(all, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, all, true);
            }
            if (!all.HasSettingsForBuildTarget(platform)) all.CreateDefaultSettingsForBuildTarget(platform);
            if (!all.HasManagerSettingsForBuildTarget(platform)) all.CreateDefaultManagerSettingsForBuildTarget(platform);
            XRGeneralSettings settings = all.SettingsForBuildTarget(platform);
            settings.InitManagerOnStart = true;
            if (!XRPackageMetadataStore.AssignLoader(settings.Manager, typeof(OpenXRLoader).FullName, platform))
                throw new Exception("Could not turn on OpenXR");
            EditorUtility.SetDirty(all);

            FeatureHelpers.RefreshFeatures(platform);
            OpenXRSettings openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(platform);
            bool headset = platform == BuildTargetGroup.Android;
            // Drawing both eyes at once is much cheaper, which the headset needs.
            openXR.renderMode = headset ? OpenXRSettings.RenderMode.SinglePassInstanced : OpenXRSettings.RenderMode.MultiPass;
            var needed = new List<Type> { typeof(OculusTouchControllerProfile), typeof(MetaQuestTouchPlusControllerProfile), typeof(MetaQuestTouchProControllerProfile) };
            if (headset) needed.Add(typeof(MetaQuestFeature));
            foreach (Type type in needed)
            {
                var feature = openXR.GetFeature(type);
                if (feature == null) throw new Exception("Missing OpenXR feature " + type.Name);
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }
            EditorUtility.SetDirty(openXR);
            AssetDatabase.SaveAssets();
        }
    }
}

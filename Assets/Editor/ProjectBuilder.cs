using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace SlipTrainer
{
    /// <summary>Creates the whole scene and makes the Windows build.</summary>
    public static class ProjectBuilder
    {
        const string ScenePath = "Assets/Scenes/SlipTrainer.unity";

        [MenuItem("Slip Trainer/Rebuild Scene with All Boxers (overwrites it)")]
        public static void SetUp()
        {
            PlayerSettings.productName = "Slip Trainer";
            PlayerSettings.companyName = "Slip Trainer";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            UseInputSystem();
            SmoothShapes();
            foreach (string folder in new[] { "Scenes", "Materials", "Meshes", "Textures" }) Directory.CreateDirectory("Assets/" + folder);
            AssetDatabase.Refresh();
            VrBuilder.EnableOpenXR(BuildTargetGroup.Standalone);
            BuildScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Slip Trainer/Build Windows Game")]
        public static void BuildWindows() => Build("Build/SlipTrainer.exe", BuildTarget.StandaloneWindows64);

        /// <summary>Makes the app that is installed on the headset and runs without a PC.</summary>
        [MenuItem("Slip Trainer/Build Headset App (Quest)")]
        public static void BuildHeadset()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new Exception("Install the Android tools first: AndroidSetup/Install-AndroidTools.ps1");

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sliptrainer.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            VrBuilder.EnableOpenXR(BuildTargetGroup.Android);

            Directory.CreateDirectory("Build");
            Build("Build/SlipTrainer.apk", BuildTarget.Android);
        }

        static void Build(string path, BuildTarget target)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        }

        static void UseInputSystem()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SmoothShapes()
        {
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.antiAliasing = 4;
                // With fewer, the shoulders and elbows of the boxers fold.
                if (QualitySettings.skinWeights < SkinWeights.FourBones) QualitySettings.skinWeights = SkinWeights.FourBones;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ArenaBuilder.Build();
            OpponentView opponent = BoxerBuilder.Build();

            Transform rig = Kit.Group("Player Rig", null);
            var cameraObject = new GameObject("Player Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(rig, false);
            cameraObject.transform.position = new Vector3(0f, 1.6f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            var player = cameraObject.AddComponent<PlayerView>();

            var trainer = new GameObject("Trainer");
            var game = trainer.AddComponent<TrainerGame>();
            var spar = trainer.AddComponent<SparGame>();
            var gameFields = new SerializedObject(game);
            Kit.Assign(gameFields, "spar", spar);
            Kit.Assign(gameFields, "opponent", opponent);
            Kit.Assign(gameFields, "player", player);
            gameFields.ApplyModifiedPropertiesWithoutUndo();

            var document = trainer.AddComponent<UIDocument>();
            document.panelSettings = Panel();
            var hudFields = new SerializedObject(trainer.AddComponent<TrainerHud>());
            Kit.Assign(hudFields, "game", game);
            Kit.Assign(hudFields, "styles", Load<StyleSheet>("Assets/UI/Trainer.uss"));
            hudFields.ApplyModifiedPropertiesWithoutUndo();

            var mood = new SerializedObject(trainer.AddComponent<CrowdMood>());
            Kit.Assign(mood, "game", game);
            mood.ApplyModifiedPropertiesWithoutUndo();

            MenuBuilder.Build(trainer, game, opponent, camera);
            VrBuilder.Build(rig, game, spar, opponent, player, document);

            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save " + ScenePath);
        }

        static PanelSettings Panel()
        {
            const string Path = "Assets/UI/Panel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Path);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, Path);
            }
            panel.themeStyleSheet = Load<ThemeStyleSheet>("Assets/UI/Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.Shrink;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new Exception("Missing " + path);
            return asset;
        }
    }
}

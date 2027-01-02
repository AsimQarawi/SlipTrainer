using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Adds what the menus need to the scene: the moving camera, the boxers' pictures and the sound.</summary>
    static class MenuBuilder
    {
        public static void Build(GameObject trainer, TrainerGame game, OpponentView opponent, Camera camera)
        {
            GetOrAdd<AudioListener>(camera.gameObject);

            var audio = new SerializedObject(GetOrAdd<GameAudio>(trainer));
            Kit.Assign(audio, "game", game);
            Kit.Assign(audio, "mood", trainer.GetComponent<CrowdMood>());
            audio.ApplyModifiedPropertiesWithoutUndo();

            var menuCamera = new SerializedObject(GetOrAdd<MenuCamera>(trainer));
            Kit.Assign(menuCamera, "game", game);
            Kit.Assign(menuCamera, "opponent", opponent);
            Kit.Assign(menuCamera, "view", camera);
            menuCamera.ApplyModifiedPropertiesWithoutUndo();

            var portraits = GetOrAdd<Portraits>(trainer);
            var portraitFields = new SerializedObject(portraits);
            Kit.Assign(portraitFields, "opponent", opponent);
            portraitFields.ApplyModifiedPropertiesWithoutUndo();

            var hud = new SerializedObject(trainer.GetComponent<TrainerHud>());
            Kit.Assign(hud, "portraits", portraits);
            hud.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Puts them in the saved scene and leaves everything else in it alone.</summary>
        public static void AddToScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SlipTrainer.unity");
            var game = UnityEngine.Object.FindAnyObjectByType<TrainerGame>();
            Build(game.gameObject, game, UnityEngine.Object.FindAnyObjectByType<OpponentView>(), Camera.main);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save the scene");
        }

        static T GetOrAdd<T>(GameObject target) where T : Component => target.TryGetComponent(out T found) ? found : target.AddComponent<T>();
    }
}

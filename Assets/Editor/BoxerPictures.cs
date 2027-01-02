using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Photographs every boxer in their guard, block and punches, to check a new body or style by eye.</summary>
    static class BoxerPictures
    {
        const string Folder = "Build/Pictures/";
        const int Width = 330, Height = 520;
        const float Frame = 1f / 60f;
        /// <summary>A spare layer.</summary>
        const int Layer = 30;

        [MenuItem("Slip Trainer/Take Pictures of All Boxers")]
        public static void Take()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene("Assets/Scenes/SlipTrainer.unity", OpenSceneMode.Single);
            OpponentView view = UnityEngine.Object.FindObjectsByType<OpponentView>(FindObjectsInactive.Include)[0];
            view.gameObject.SetActive(true);
            typeof(OpponentView).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, null);
            foreach (SkinnedMeshRenderer skin in view.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.forceMatrixRecalculationPerRender = true;

            var lens = new GameObject("Lens").AddComponent<Camera>();
            lens.enabled = false;
            lens.nearClipPlane = 0.05f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.25f, 0.27f, 0.3f);

            // Only the boxer and a plain floor, without the menus and ropes.
            lens.cullingMask = 1 << Layer;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.position = new Vector3(0f, view.transform.position.y - 0.002f, 0f);
            floor.layer = Layer;
            foreach (Transform part in view.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Layer;

            var moments = new List<(string name, float turn, Action pose)> { ("front", 0f, () => { }), ("side", 90f, () => { }), ("corner", -50f, () => { }) };
            Sheet(view, lens, "guards", moments);

            Action Block() => () => { for (int i = 0; i < 60; i++) { view.Walk(view.Home, 0f, Frame); view.Defend(1f, 0f, 0f, Frame); view.ShowGuard(Frame); } };
            Action Tired() => () => { view.Stamina = 0f; view.ShowGuard(Frame); };
            Action Throw(PunchType punch, float until) => () => { for (float done = 0f; done < until; done += 0.04f) view.ShowPunch(punch, done, Frame); view.ShowPunch(punch, until, Frame); };
            var punches = new List<(string, float, Action)> { ("block", 30f, Block()), ("tired", 30f, Tired()) };
            foreach (PunchType punch in Enum.GetValues(typeof(PunchType)))
                foreach (float until in new[] { 0.3f, 0.7f, 1f }) punches.Add((punch + " " + until, punch == PunchType.Jab || punch == PunchType.LeftHook ? -50f : 50f, Throw(punch, until)));
            for (int i = 0; i < punches.Count; i += 6) Sheet(view, lens, "moves" + (i / 6 + 1), punches.GetRange(i, Mathf.Min(6, punches.Count - i)));
            Debug.Log("PICTURES DONE");
        }

        /// <summary>One row for each moment, one column for each boxer.</summary>
        static void Sheet(OpponentView view, Camera lens, string name, List<(string name, float turn, Action pose)> moments)
        {
            int count = view.Boxers.Count;
            var film = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            var sheet = new Texture2D(count * film.width, moments.Count * film.height, TextureFormat.RGB24, false);
            for (int row = 0; row < moments.Count; row++)
                for (int column = 0; column < count; column++)
                {
                    view.Leave();
                    view.Show(view.Boxers[column]);
                    view.Enter(view.Home, 0f);
                    view.AimAt(new Vector3(0f, 1.6f, view.Home.z - 1.3f));
                    for (int i = 0; i < 60; i++) { view.Walk(view.Home, 0f, Frame); view.ShowGuard(Frame); }
                    moments[row].pose();
                    Quaternion look = Quaternion.Euler(6f, moments[row].turn, 0f);
                    lens.transform.SetPositionAndRotation(new Vector3(view.Points.Hips.x, view.Home.y + 0.98f, view.Points.Hips.z) + look * Vector3.back * 3.4f, look);
                    lens.fieldOfView = 36f;
                    lens.targetTexture = film;
                    lens.Render();
                    RenderTexture.active = film;
                    sheet.ReadPixels(new Rect(0, 0, film.width, film.height), column * film.width, (moments.Count - 1 - row) * film.height);
                    RenderTexture.active = null;
                    lens.targetTexture = null;
                }
            File.WriteAllBytes(Folder + name + ".png", sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
            UnityEngine.Object.DestroyImmediate(film);
        }
    }
}

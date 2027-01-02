using System.Collections.Generic;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Photographs every boxer when the game starts, for the menus. New boxers get a picture by themselves.</summary>
    [DefaultExecutionOrder(200)] // after everyone is posed, before the picture is drawn
    public class Portraits : MonoBehaviour
    {
        [SerializeField] OpponentView opponent;

        /// <summary>A spare layer for the player's own gloves and the floating screen.</summary>
        const int NotInPictures = 9;

        public static void KeepOut(Transform thing)
        {
            foreach (Transform part in thing.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = NotInPictures;
        }

        readonly Dictionary<BoxerCard, RenderTexture> faces = new Dictionary<BoxerCard, RenderTexture>();
        readonly Dictionary<BoxerCard, RenderTexture> bodies = new Dictionary<BoxerCard, RenderTexture>();
        Camera lens;
        int taken;

        public RenderTexture Face(BoxerCard boxer) => faces[boxer];

        /// <summary>Head to toe. Only made for the headset, where the boxer does not stand behind the menus.</summary>
        public RenderTexture Body(BoxerCard boxer) => bodies.TryGetValue(boxer, out RenderTexture picture) ? picture : null;

        void Awake()
        {
            foreach (BoxerCard boxer in opponent.Boxers)
            {
                faces[boxer] = Film(360, 260);
                if (VrRig.Active) bodies[boxer] = Film(560, 720);
            }
            lens = new GameObject("Portrait camera").AddComponent<Camera>();
            lens.transform.SetParent(transform, false);
            lens.enabled = false;
            lens.cullingMask = ~(1 << NotInPictures);
            lens.stereoTargetEye = StereoTargetEyeMask.None;
            lens.nearClipPlane = 0.05f;
            lens.farClipPlane = 60f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = RenderSettings.fogColor;
        }

        void OnDestroy()
        {
            foreach (RenderTexture film in faces.Values) Destroy(film);
            foreach (RenderTexture film in bodies.Values) Destroy(film);
        }

        /// <summary>One boxer in each frame, so the start screen keeps moving.</summary>
        void LateUpdate()
        {
            if (taken >= opponent.Boxers.Count) return;
            BoxerCard boxer = opponent.Boxers[taken++], before = opponent.Shown;
            bool visible = opponent.gameObject.activeSelf;
            opponent.gameObject.SetActive(true);
            opponent.Show(boxer);
            foreach (SkinnedMeshRenderer skin in opponent.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.forceMatrixRecalculationPerRender = true;
            opponent.ShowGuard(0f);

            Vector3 head = opponent.Points.Head;
            Take(faces[boxer], head + Vector3.down * 0.02f, 4f, 16f, 1f, 26f); // from a little above, over the gloves
            if (Body(boxer) != null) Take(Body(boxer), opponent.Home + Vector3.up * 1.02f, 8f, 6f, 2.3f, 52f);

            opponent.Show(before);
            opponent.ShowGuard(0f);
            opponent.gameObject.SetActive(visible);
        }

        void Take(RenderTexture film, Vector3 target, float turn, float tip, float distance, float view)
        {
            Quaternion look = Quaternion.Euler(tip, turn, 0f);
            lens.transform.SetPositionAndRotation(target + look * Vector3.back * distance, look);
            lens.fieldOfView = view;
            lens.targetTexture = film;
            lens.Render();
            lens.targetTexture = null;
        }

        static RenderTexture Film(int width, int height) => new RenderTexture(width, height, 24) { antiAliasing = 4 };
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SlipTrainer
{
    /// <summary>Shows the interface on a floating screen in VR, operated by pointing and pulling a trigger.</summary>
    [DefaultExecutionOrder(-190)]
    public class VrPanel : MonoBehaviour
    {
        const int Width = 1280, Height = 720;
        const float Sharpness = 1.75f;

        [SerializeField] TrainerGame game;
        [SerializeField] UIDocument document;
        [SerializeField] OpponentView opponent;
        [SerializeField] Renderer surface;
        [SerializeField] Transform leftBeam;
        [SerializeField] Transform rightBeam;

        InputAction leftTrigger, rightTrigger;
        PanelSettings settings;
        RenderTexture texture;
        Material material;
        Button pointedAt;
        bool useLeft;

        void Awake()
        {
            surface.gameObject.SetActive(VrRig.Active);
            leftBeam.gameObject.SetActive(false);
            rightBeam.gameObject.SetActive(false);
            if (!VrRig.Active)
            {
                enabled = false;
                return;
            }

            texture = new RenderTexture(Mathf.RoundToInt(Width * Sharpness), Mathf.RoundToInt(Height * Sharpness), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                useMipMap = true,
                autoGenerateMips = true,
                anisoLevel = 4,
            };
            settings = Instantiate(document.panelSettings);
            settings.targetTexture = texture;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = Sharpness;
            settings.clearColor = true;
            settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            material = surface.material;
            material.mainTexture = texture;

            leftTrigger = new InputAction("Left trigger", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
            rightTrigger = new InputAction("Right trigger", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            leftTrigger.Enable();
            rightTrigger.Enable();
        }

        void OnDestroy()
        {
            if (texture == null) return;
            leftTrigger.Dispose();
            rightTrigger.Dispose();
            Destroy(settings);
            Destroy(material);
            texture.Release();
            Destroy(texture);
        }

        void LateUpdate()
        {
            bool choosing = game.Paused || game.Screen == TrainerScreen.Menu || game.Screen == TrainerScreen.Results;
            opponent.gameObject.SetActive(!choosing);

            // Menus sit within easy reach of the pointer; during a drill the text hangs above the opponent.
            float width = choosing ? 2.3f : 3.4f;
            surface.transform.position = choosing ? new Vector3(0f, 1.55f, 1.8f) : new Vector3(0f, 1.85f, 2.7f);
            surface.transform.localScale = new Vector3(width, width * Height / Width, 1f);

            bool leftPressed = leftTrigger.WasPressedThisFrame(), rightPressed = rightTrigger.WasPressedThisFrame();
            if (leftPressed) useLeft = true;
            else if (rightPressed) useLeft = false;
            leftBeam.gameObject.SetActive(choosing && useLeft);
            rightBeam.gameObject.SetActive(choosing && !useLeft);
            if (!choosing)
            {
                pointedAt = null;
                return;
            }

            Button target = Point(useLeft ? leftBeam : rightBeam);
            if (target != pointedAt)
            {
                pointedAt = target;
                target?.Focus();
            }
            if (target != null && (leftPressed || rightPressed)) Press(target);
        }

        /// <summary>Stretches the beam to the screen and returns the button it touches, if any.</summary>
        Button Point(Transform beam)
        {
            Transform hand = beam.parent;
            Vector3 origin = hand.position;
            var plane = new Plane(surface.transform.forward, surface.transform.position);
            bool hit = plane.Raycast(new Ray(origin, hand.forward), out float distance) && distance < 6f;
            beam.localScale = new Vector3(1f, 1f, hit ? distance : 3f);
            if (!hit) return null;

            Vector3 local = surface.transform.InverseTransformPoint(origin + hand.forward * distance);
            if (Mathf.Abs(local.x) > 0.5f || Mathf.Abs(local.y) > 0.5f) return null;
            VisualElement root = document.rootVisualElement;
            VisualElement element = root.panel.Pick(new Vector2((local.x + 0.5f) * Width, (0.5f - local.y) * Height));
            while (element != null && !(element is Button)) element = element.parent;
            return element != null && element.enabledInHierarchy ? (Button)element : null;
        }

        static void Press(Button button)
        {
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }
    }
}

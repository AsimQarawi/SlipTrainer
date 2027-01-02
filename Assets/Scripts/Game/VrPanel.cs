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
        [SerializeField] Transform head;
        [SerializeField] Transform leftBeam;
        [SerializeField] Transform rightBeam;

        InputAction leftTrigger, rightTrigger;
        PanelSettings settings;
        RenderTexture texture;
        Material material;
        Button pointedAt;
        bool useLeft;
        bool wasChoosing;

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

            Portraits.KeepOut(surface.transform);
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
            bool choosing = game.Choosing;
            opponent.gameObject.SetActive(!choosing);

            // Menus sit within easy reach of the pointer; during a drill the text hangs above the opponent.
            float width = choosing ? 2.3f : 3.4f;
            if (game.Spar.Running) FollowBout(choosing);
            else surface.transform.SetPositionAndRotation(choosing ? new Vector3(0f, 1.55f, 1.8f) : new Vector3(0f, 1.85f, 2.7f), Quaternion.identity);
            wasChoosing = choosing;
            surface.transform.localScale = new Vector3(width, width * Height / Width, 1f);

            bool leftPressed = leftTrigger.WasPressedThisFrame(), rightPressed = rightTrigger.WasPressedThisFrame();
            if (leftPressed) useLeft = true;
            else if (rightPressed) useLeft = false;
            leftBeam.gameObject.SetActive(choosing && useLeft);
            rightBeam.gameObject.SetActive(choosing && !useLeft);
            if (choosing && game.Spar.Measuring)
            {
                // Arms are out to the sides now, so any trigger means "measure me".
                leftBeam.gameObject.SetActive(false);
                rightBeam.gameObject.SetActive(false);
                if (leftPressed || rightPressed) game.Spar.FinishMeasuring();
                return;
            }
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

        /// <summary>In a bout the screen hangs behind and above the opponent. A menu opens in front of the player and stays there.</summary>
        void FollowBout(bool choosing)
        {
            Transform place = surface.transform;
            Vector3 eyes = head.position;
            if (choosing)
            {
                Vector3 ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                // It only moves again when the player comes back facing another way.
                if (wasChoosing && Vector3.Angle(ahead, place.forward) < 75f && Vector3.Distance(eyes, place.position) < 3f) return;
                place.SetPositionAndRotation(eyes + ahead * 1.8f + Vector3.down * 0.05f, Quaternion.LookRotation(ahead));
                return;
            }
            Vector3 toOpponent = Vector3.ProjectOnPlane(game.Spar.OpponentFeet - eyes, Vector3.up).normalized;
            float follow = wasChoosing ? 1f : 1f - Mathf.Exp(-5f * Time.deltaTime);
            Quaternion turn = Quaternion.Slerp(place.rotation, Quaternion.LookRotation(toOpponent), follow);
            place.SetPositionAndRotation(eyes + turn * new Vector3(0f, 0.25f, 2.7f), turn);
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

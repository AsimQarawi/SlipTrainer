using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;

namespace SlipTrainer
{
    /// <summary>
    /// Runs the game on a VR headset: tracks the head and hands, and turns head
    /// movement into dodges. Switches itself off when no headset is found, which
    /// leaves the keyboard version.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class VrRig : MonoBehaviour
    {
        /// <summary>Where the opponent expects the player's eyes. The rig is moved to match, so any height (or a chair) works.</summary>
        static readonly Vector3 EyePoint = new Vector3(0f, 1.6f, 0f);

        [SerializeField] TrainerGame game;
        [SerializeField] OpponentView opponent;
        [SerializeField] PlayerView player;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform rightHand;
        [SerializeField] Renderer flash;

        InputAction headPosition, recenter, pause;
        Material flashMaterial;
        Vector3 neutral;
        Vector3 restingAt;
        float restingFor;
        Dodge lastDodge;
        bool punching;
        bool calibrated;
        float lostFor;
        float flashStrength;

        /// <summary>Lets a test run VR mode with simulated devices.</summary>
        public static bool Simulate { get; set; }
        public static bool Active { get; private set; }

        void Awake()
        {
            XRGeneralSettings settings = XRGeneralSettings.Instance;
            Active = Simulate || (settings != null && settings.Manager != null && settings.Manager.activeLoader != null);
            leftHand.gameObject.SetActive(Active);
            rightHand.gameObject.SetActive(Active);
            flash.gameObject.SetActive(Active);
            if (!Active)
            {
                enabled = false;
                return;
            }

            if (Application.isMobilePlatform) HeadsetGraphics.Lighten();
            else Application.runInBackground = true;
            player.enabled = false;
            Track(player.gameObject, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
            Track(leftHand.gameObject, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/pointerRotation");
            Track(rightHand.gameObject, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/pointerRotation");

            headPosition = new InputAction("Head", InputActionType.Value, "<XRHMD>/centerEyePosition");
            recenter = new InputAction("Recenter", InputActionType.Button, "<XRController>/secondaryButton");
            pause = new InputAction("Pause", InputActionType.Button, "<XRController>{LeftHand}/menu");
            headPosition.Enable();
            recenter.Enable();
            pause.Enable();

            flashMaterial = flash.material;
            game.DrillStarted += OnDrillStarted;
            game.PunchJudged += OnPunchJudged;
        }

        void OnDestroy()
        {
            if (headPosition == null) return;
            headPosition.Dispose();
            recenter.Dispose();
            pause.Dispose();
            Destroy(flashMaterial);
            game.DrillStarted -= OnDrillStarted;
            game.PunchJudged -= OnPunchJudged;
        }

        void Update()
        {
            flashStrength = Mathf.MoveTowards(flashStrength, 0f, Time.deltaTime * 2f);
            flash.enabled = flashStrength > 0f;
            Color color = flashMaterial.color;
            color.a = flashStrength;
            flashMaterial.color = color;

            if (!calibrated && headPosition.ReadValue<Vector3>().sqrMagnitude < 0.0001f) return; // no head position yet
            if (!calibrated || recenter.WasPressedThisFrame()) Recenter(true);
            if (pause.WasPressedThisFrame()) game.SetPaused(!game.Paused);
            FindLostPlayer();
            WatchForDodge();
        }

        /// <summary>Puts the player's head at the eye point, optionally facing the opponent.</summary>
        void Recenter(bool turn)
        {
            Transform head = player.transform;
            if (turn) transform.RotateAround(head.position, Vector3.up, -head.eulerAngles.y);
            transform.position += EyePoint - head.position;
            calibrated = true;
            lostFor = 0f;
            punching = false;
        }

        /// <summary>In the menus, recentres by itself, for example after the headset is picked up from a desk.</summary>
        void FindLostPlayer()
        {
            Transform head = player.transform;
            bool inMenu = game.Screen == TrainerScreen.Menu || game.Screen == TrainerScreen.Results;
            bool lost = Vector3.Distance(head.position, EyePoint) > 0.45f || Mathf.Abs(Mathf.DeltaAngle(0f, head.eulerAngles.y)) > 75f;
            lostFor = inMenu && lost ? lostFor + Time.deltaTime : 0f;
            if (lostFor > 1.2f) Recenter(true);
        }

        void WatchForDodge()
        {
            Vector3 head = player.transform.position;
            bool playing = game.Screen == TrainerScreen.Drill && !game.Paused;
            if (!playing || game.Drill.Phase != DrillPhase.Punching)
            {
                punching = false;
                // Between punches the opponent squares up to wherever the player now stands.
                if (!playing || game.Drill.Phase == DrillPhase.Waiting) opponent.Follow(head - EyePoint);
                return;
            }

            if (!punching)
            {
                punching = true;
                neutral = restingAt = head;
                restingFor = 0f;
                lastDodge = Dodge.None;
            }
            FindGuard(head);
            Vector3 moved = head - neutral;
            Dodge dodge = HeadDodge.Read(moved.x, moved.y, moved.z);
            if (dodge == lastDodge) return;
            lastDodge = dodge;
            if (dodge != Dodge.None) game.Press(dodge);
        }

        /// <summary>
        /// Corrects the guard position when the player had already dodged as the punch began.
        /// Otherwise a lesson, which waits for the right move, could never be answered.
        /// </summary>
        void FindGuard(Vector3 head)
        {
            neutral.y = Mathf.Max(neutral.y, head.y);
            if (!game.Drill.IsLearn) return;
            if (Vector3.Distance(head, restingAt) > 0.03f)
            {
                restingAt = head;
                restingFor = 0f;
                return;
            }
            restingFor += Time.deltaTime;
            if (restingFor < 0.6f) return;
            neutral.x = head.x;
            neutral.z = head.z;
        }

        void OnDrillStarted()
        {
            if (calibrated) Recenter(false);
        }

        void OnPunchJudged(Attempt attempt)
        {
            bool clean = attempt.Outcome == Outcome.Clean;
            flashMaterial.color = clean ? new Color(0.2f, 0.9f, 0.4f) : new Color(1f, 0.08f, 0.06f);
            flashStrength = clean ? 0.25f : 0.55f;
            Buzz(XRController.leftHand, clean);
            Buzz(XRController.rightHand, clean);
        }

        static void Buzz(InputDevice controller, bool clean)
        {
            if (controller is XRControllerWithRumble rumble) rumble.SendImpulse(clean ? 0.2f : 0.9f, clean ? 0.05f : 0.25f);
        }

        static void Track(GameObject target, string position, string rotation)
        {
            var driver = target.AddComponent<TrackedPoseDriver>();
            driver.ignoreTrackingState = true;
            driver.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value, position));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value, rotation));
        }
    }
}

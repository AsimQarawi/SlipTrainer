using System.Collections.Generic;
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

        const float WalkSpeed = 1.3f, DeadZone = 0.2f, TurnStep = 30f;
        const float LostSeconds = 1f;

        InputAction headPosition, recenter, pause;
        InputAction headTracked, walk, look, leftTrigger, rightTrigger;
        bool inBout, lookReady, wasTracked;
        float untrackedFor;
        Vector3 facing;
        float eyeHeight;
        bool floorAsked;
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
            Portraits.KeepOut(leftHand);
            Portraits.KeepOut(rightHand);
            Portraits.KeepOut(flash.transform);
            Track(player.gameObject, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
            Track(leftHand.gameObject, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/pointerRotation");
            Track(rightHand.gameObject, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/pointerRotation");

            headPosition = new InputAction("Head", InputActionType.Value, "<XRHMD>/centerEyePosition");
            recenter = new InputAction("Recenter", InputActionType.Button, "<XRController>/secondaryButton");
            pause = new InputAction("Pause", InputActionType.Button, "<XRController>{LeftHand}/menu");
            headTracked = new InputAction("Headset seen", InputActionType.Button, "<XRHMD>/isTracked");
            walk = new InputAction("Walk", InputActionType.Value, "<XRController>{LeftHand}/thumbstick");
            look = new InputAction("Turn", InputActionType.Value, "<XRController>{RightHand}/thumbstick");
            leftTrigger = new InputAction("Rise left", InputActionType.Button, "<XRController>{LeftHand}/triggerPressed");
            rightTrigger = new InputAction("Rise right", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            foreach (InputAction action in new[] { headTracked, walk, look, leftTrigger, rightTrigger }) action.Enable();
            headPosition.Enable();
            recenter.Enable();
            pause.Enable();

            flashMaterial = flash.material;
            game.DrillStarted += OnDrillStarted;
            game.PunchJudged += OnPunchJudged;
            game.Spar.HitLanded += OnHitLanded;
        }

        void OnDestroy()
        {
            if (headPosition == null) return;
            headPosition.Dispose();
            recenter.Dispose();
            pause.Dispose();
            foreach (InputAction action in new[] { headTracked, walk, look, leftTrigger, rightTrigger }) action.Dispose();
            Destroy(flashMaterial);
            game.DrillStarted -= OnDrillStarted;
            game.PunchJudged -= OnPunchJudged;
            game.Spar.HitLanded -= OnHitLanded;
        }

        void Update()
        {
            flashStrength = Mathf.MoveTowards(flashStrength, 0f, Time.deltaTime * 2f);
            bool down = inBout && game.Spar.Me.Down;
            if (down)
            {
                flashMaterial.color = Color.black;
                flashStrength = 1f;
            }
            flash.enabled = flashStrength > 0f;
            Color color = flashMaterial.color;
            color.a = flashStrength;
            flashMaterial.color = color;

            if (!calibrated && headPosition.ReadValue<Vector3>().sqrMagnitude < 0.0001f) return; // no head position yet
            AskForFloor();
            PauseWhenTakenOff();
            if (!calibrated || recenter.WasPressedThisFrame()) Recenter(true);
            if (pause.WasPressedThisFrame()) game.SetPaused(!game.Paused);
            FindLostPlayer();
            WatchForDodge();
        }

        // ---------- Sparring ----------

        /// <summary>A trigger was pulled this frame.</summary>
        public bool TriggerPulled => leftTrigger.WasPressedThisFrame() || rightTrigger.WasPressedThisFrame();

        /// <summary>Stands the player at a place in the ring, at their own height, facing the opponent.</summary>
        public void EnterBout(Vector3 feet, float eyes)
        {
            inBout = true;
            eyeHeight = eyes;
            facing = Vector3.forward;
            transform.position += new Vector3(feet.x, 0f, feet.z) - new Vector3(player.transform.position.x, 0f, player.transform.position.z);
            Recenter(true);
        }

        public void LeaveBout()
        {
            inBout = false;
            Recenter(true);
        }

        /// <summary>
        /// Moves the player with the sticks and keeps them inside the ropes, also when they walk for real.
        /// Returns the metres moved with the stick. "jumped" is true when the view was turned at once.
        /// </summary>
        public float Steer(Vector3 opponentFeet, bool down, float deltaSeconds, out bool jumped)
        {
            Transform head = player.transform;
            facing = opponentFeet - head.position;
            jumped = false;
            Vector3 step = Vector3.zero;
            if (!down)
            {
                Vector2 stick = walk.ReadValue<Vector2>();
                float push = Mathf.Clamp01((stick.magnitude - DeadZone) / (1f - DeadZone));
                if (push > 0f)
                    step = Quaternion.Euler(0f, head.eulerAngles.y, 0f) * new Vector3(stick.x, 0f, stick.y).normalized * (push * WalkSpeed * deltaSeconds);

                float turn = look.ReadValue<Vector2>().x;
                if (Mathf.Abs(turn) < 0.4f) lookReady = true;
                else if (lookReady && Mathf.Abs(turn) > 0.7f)
                {
                    lookReady = false;
                    jumped = true;
                    transform.RotateAround(head.position, Vector3.up, Mathf.Sign(turn) * TurnStep);
                }
            }

            Vector3 at = head.position;
            (float x, float z) = RingBounds.Keep(at.x + step.x, at.z + step.z - SparGame.CentreZ, opponentFeet.x, opponentFeet.z - SparGame.CentreZ);
            Vector3 moved = new Vector3(x - at.x, 0f, z + SparGame.CentreZ - at.z);
            transform.position += moved;
            return step == Vector3.zero ? 0f : Mathf.Min(step.magnitude, moved.magnitude);
        }

        void OnHitLanded(bool byPlayer, HitZone zone, float lost)
        {
            if (byPlayer) return;
            bool blocked = zone == HitZone.Glove;
            flashMaterial.color = blocked ? new Color(0.5f, 0.7f, 1f) : new Color(1f, 0.08f, 0.06f);
            flashStrength = blocked ? 0.2f : 0.6f * SavedOptions.Current.FlashStrength;
            for (int i = 0; i < 2; i++) Buzz(i, blocked ? 0.4f : 0.9f, blocked ? 0.06f : 0.25f);
        }

        /// <summary>Shakes a controller: 0 is the left one, 1 the right.</summary>
        public void Buzz(int hand, float strength, float seconds)
        {
            var controller = hand == 0 ? XRController.leftHand : XRController.rightHand;
            if (controller is XRControllerWithRumble rumble) rumble.SendImpulse(strength, seconds);
        }

        // ---------- Measuring and tracking ----------

        /// <summary>Whether the headset knows where the floor is, so it can measure height.</summary>
        public static bool CanMeasureBody { get; private set; }

        /// <summary>For someone standing straight with both arms out to the sides.</summary>
        public BodyProfile MeasureBody() =>
            BodyProfile.Measure(player.transform.localPosition.y, Vector3.Distance(leftHand.localPosition, rightHand.localPosition));

        void AskForFloor()
        {
            if (floorAsked) return;
            floorAsked = true;
            CanMeasureBody = Simulate;
            var systems = new List<UnityEngine.XR.XRInputSubsystem>();
            SubsystemManager.GetSubsystems(systems);
            foreach (UnityEngine.XR.XRInputSubsystem system in systems)
                if (system.TrySetTrackingOriginMode(UnityEngine.XR.TrackingOriginModeFlags.Floor)) CanMeasureBody = true;
        }

        /// <summary>Taking the headset off in the middle of a bout pauses it.</summary>
        void PauseWhenTakenOff()
        {
            bool seen = headTracked.IsPressed();
            wasTracked |= seen; // some headsets never report this
            untrackedFor = wasTracked && !seen ? untrackedFor + Time.deltaTime : 0f;
            if (inBout && untrackedFor > LostSeconds) game.SetPaused(true);
        }

        void OnApplicationPause(bool stopped)
        {
            if (stopped && inBout) game.SetPaused(true);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && inBout && Application.isMobilePlatform) game.SetPaused(true);
        }

        /// <summary>Puts the player's head at the eye point, optionally facing the opponent.</summary>
        void Recenter(bool turn)
        {
            Transform head = player.transform;
            float wanted = inBout ? Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg : 0f;
            if (turn) transform.RotateAround(head.position, Vector3.up, wanted - head.eulerAngles.y);
            // In a bout the player stays where they are in the ring; only the height is set again.
            Vector3 eyes = inBout ? new Vector3(head.position.x, eyeHeight, head.position.z) : EyePoint;
            transform.position += eyes - head.position;
            calibrated = true;
            lostFor = 0f;
            punching = false;
        }

        /// <summary>In the menus, recentres by itself, for example after the headset is picked up from a desk.</summary>
        void FindLostPlayer()
        {
            Transform head = player.transform;
            bool inMenu = game.Choosing && !game.Paused && !game.Spar.Measuring;
            bool lost = Vector3.Distance(head.position, EyePoint) > 0.45f || Mathf.Abs(Mathf.DeltaAngle(0f, head.eulerAngles.y)) > 75f;
            lostFor = inMenu && lost ? lostFor + Time.deltaTime : 0f;
            if (lostFor > 1.2f) Recenter(true);
        }

        void WatchForDodge()
        {
            if (inBout) return;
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
            flashStrength = clean ? 0.25f : 0.55f * SavedOptions.Current.FlashStrength;
            for (int i = 0; i < 2; i++) Buzz(i, clean ? 0.2f : 0.9f, clean ? 0.05f : 0.25f);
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

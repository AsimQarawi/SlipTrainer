using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlipTrainer
{
    /// <summary>Runs a sparring bout: moves both boxers, finds the hits and keeps the rules.</summary>
    [DefaultExecutionOrder(50)] // after the player's view has moved
    public class SparGame : MonoBehaviour
    {
        /// <summary>Where the middle of the ring is.</summary>
        public const float CentreZ = 1.5f;
        const string HeightKey = "SlipTrainer.Height", ArmKey = "SlipTrainer.Arm", ArmSetKey = "SlipTrainer.ArmSet";
        const float WeakestHit = 2f, StrongestExtra = 8f;
        /// <summary>From arm length to how far away, head to head, the player can hit.</summary>
        const float ReachBeyondArm = 0.3f;
        /// <summary>The share of a punch after which the opponent can no longer change their aim.</summary>
        const float AimFixedAt = 0.6f;
        const float StrikeStartsAt = 0.35f;
        const float RetractSeconds = 0.35f;
        const float WaitAfterEnd = 3.5f;
        /// <summary>Seconds the opponent's legs need to get going, and to turn.</summary>
        const float WalkEase = 0.1f, TurnEase = 0.07f, PlayerEase = 0.35f;

        [SerializeField] TrainerGame game;
        [SerializeField] OpponentView opponent;
        [SerializeField] PlayerView player;
        [SerializeField] PlayerBoxer keyboardBoxer;
        [SerializeField] VrRig rig;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform rightHand;

        readonly PunchReader[] readers = new PunchReader[2];
        readonly Vector3[] handBefore = new Vector3[2], gloveBefore = new Vector3[2];
        Vector3 headBefore, faceBefore;
        BodyPoints themBefore;
        bool fresh;

        OpponentBrain brain;
        SparStyle style;
        Vector3 themFeet;
        float themTurn, themTurnGoal, themTurnSpeed;
        Ease themSpeedX, themSpeedZ;
        /// <summary>How fast the player walks. Smoothed, so a slip of the head does not count.</summary>
        Ease playerSpeedX, playerSpeedZ;
        Footwork themFeetDo;
        bool themPunching;
        PunchType themPunch;
        float themProgress, themStrength, themRetract;
        float endedFor;
        float wordLeft;

        public bool Running { get; private set; }
        public BoxerCard Rival { get; private set; }
        public SparMatch Match { get; private set; }
        public Fighter Me { get; private set; }
        public Fighter Them { get; private set; }
        public BodyProfile Body { get; private set; }
        public bool Measuring { get; private set; }
        public int Thrown { get; private set; }
        public int Landed { get; private set; }
        public int TheirThrown { get; private set; }
        public int TheirLanded { get; private set; }
        /// <summary>Metres per second. Only measured in VR.</summary>
        public float FastestPunch { get; private set; }
        /// <summary>What just happened, such as "Clean" or "Blocked".</summary>
        public string Word { get; private set; } = "";
        public bool WordIsGood { get; private set; }
        public Vector3 OpponentFeet => themFeet;
        public bool OpponentPunching => themPunching;
        public PunchType OpponentPunch => themPunch;
        public float OpponentProgress => themProgress;

        /// <summary>True when the player landed it, the place, and the health it cost.</summary>
        public event Action<bool, HitZone, float> HitLanded;

        void Awake() =>
            Body = new BodyProfile(PlayerPrefs.GetFloat(HeightKey, BodyProfile.Default.Height), PlayerPrefs.GetFloat(ArmKey, BodyProfile.Default.ArmLength));

        // ---------- The player's body ----------

        public void ChangeHeight(float metres)
        {
            float height = new BodyProfile(Body.Height + metres, Body.ArmLength).Height;
            Save(new BodyProfile(height, PlayerPrefs.GetInt(ArmSetKey, 0) == 1 ? Body.ArmLength : BodyProfile.UsualArm(height)));
        }

        public void ChangeArm(float metres)
        {
            PlayerPrefs.SetInt(ArmSetKey, 1);
            Save(new BodyProfile(Body.Height, Body.ArmLength + metres));
        }

        public void StartMeasuring() => Measuring = true;

        public void FinishMeasuring(bool keep = true)
        {
            if (Measuring && keep)
            {
                PlayerPrefs.SetInt(ArmSetKey, 1);
                Save(rig.MeasureBody());
            }
            Measuring = false;
        }

        void Save(BodyProfile body)
        {
            Body = body;
            PlayerPrefs.SetFloat(HeightKey, body.Height);
            PlayerPrefs.SetFloat(ArmKey, body.ArmLength);
            PlayerPrefs.Save();
        }

        // ---------- The bout ----------

        public void Begin(BoxerCard boxer) => Begin(boxer, new System.Random());

        public void Begin(BoxerCard boxer, System.Random random)
        {
            Rival = boxer;
            style = boxer.Style;
            brain = new OpponentBrain(style, random);
            Match = new SparMatch(style.RiseAt, SavedOptions.Current.RoundMinutes * 60f);
            Me = new Fighter();
            Them = new Fighter();
            Thrown = Landed = TheirThrown = TheirLanded = 0;
            FastestPunch = 0f;
            Word = "";
            endedFor = 0f;
            themPunching = false;
            themRetract = 0f;
            for (int i = 0; i < 2; i++) readers[i] = new PunchReader();

            Vector3 start = new Vector3(0f, 0f, CentreZ - 1f);
            themFeet = new Vector3(0f, 0f, CentreZ + 1f);
            themTurn = themTurnGoal = themTurnSpeed = 0f;
            themSpeedX = themSpeedZ = playerSpeedX = playerSpeedZ = new Ease(0f);
            themFeetDo = Footwork.Walk;
            opponent.Show(boxer);
            opponent.Enter(themFeet, themTurn);
            if (VrRig.Active) rig.EnterBout(start, Body.EyeHeight);
            else keyboardBoxer.Enter(start, 0f, Body);
            fresh = true;
            Running = true;
        }

        /// <summary>Puts everything back for the menus and lessons. The score stays readable.</summary>
        public void Leave()
        {
            if (!Running) return;
            Running = false;
            opponent.Leave();
            if (VrRig.Active) rig.LeaveBout();
            else keyboardBoxer.Leave();
        }

        void LateUpdate()
        {
            if (!Running) return;
            if (game.Paused)
            {
                fresh = true;
                return;
            }
            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            if (seconds <= 0f) return;

            RunClock(seconds);
            if (!Running) return;
            bool fighting = Match.Phase == SparPhase.Fighting;
            bool down = Me.Down;
            wordLeft -= seconds;
            if (wordLeft <= 0f) Word = "";

            MovePlayer(fighting, down, seconds);
            Vector3 face = Face();
            MoveOpponent(face, fighting, seconds);
            BodyPoints them = opponent.Points;

            if (fresh) Remember(face, them);
            if (fighting)
            {
                if (VrRig.Active) ReadHands(them);
                else ReadKeyboardPunch(them);
                if (Match.Phase == SparPhase.Fighting) CheckTheirPunch(face, them);
            }
            Remember(face, them);
            fresh = false;
        }

        void RunClock(float seconds)
        {
            SparPhase before = Match.Phase;
            Match.Tick(seconds);
            if (Match.Phase == SparPhase.Count && Match.PlayerDown && Rising()) Match.PressToRise();
            if (Match.Phase == SparPhase.Over)
            {
                endedFor += seconds;
                if (endedFor > WaitAfterEnd) game.FinishSparring();
            }
            else
            {
                // Real boxers hold their hands up all the time, so in VR that only slows recovery.
                Me.Tick(seconds, !Guarding ? 1f : VrRig.Active ? 0.5f : 0f);
                Them.Tick(seconds);
            }
            if (Match.Phase == before) return;
            if (before == SparPhase.Count && Match.Phase == SparPhase.Fighting) (Match.PlayerDown ? Me : Them).GetUp();
            if (Match.Phase == SparPhase.Rest)
            {
                Me.Rest();
                Them.Rest();
            }
        }

        /// <summary>The player covers their face. It stops punches, but costs recovery.</summary>
        bool Guarding => VrRig.Active ? HitTest.Covers(Glove(0), Glove(1), Face()) : keyboardBoxer.Guarding;

        bool Rising() => VrRig.Active ? rig.TriggerPulled : Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        void MovePlayer(bool fighting, bool down, float seconds)
        {
            float walked;
            if (VrRig.Active)
            {
                walked = rig.Steer(themFeet, down, seconds, out bool jumped);
                fresh |= jumped;
            }
            else walked = keyboardBoxer.Tick(themFeet, themBefore, fighting, down, Them.Down, seconds);
            Me.Moved(walked);
        }

        /// <summary>The middle of the player's head, a little behind the eyes.</summary>
        Vector3 Face()
        {
            Transform eyes = player.transform;
            return eyes.position - Vector3.ProjectOnPlane(eyes.forward, Vector3.up).normalized * 0.08f;
        }

        // ---------- The opponent ----------

        void MoveOpponent(Vector3 face, bool fighting, float seconds)
        {
            Vector3 toPlayer = new Vector3(face.x - themFeet.x, 0f, face.z - themFeet.z);
            float distance = toPlayer.magnitude;
            Vector3 ahead = distance > 0.01f ? toPlayer / distance : Quaternion.Euler(0f, themTurn, 0f) * Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            var order = default(BrainOrder);
            themRetract = Mathf.Max(0f, themRetract - seconds);
            if (!fresh && seconds > 0f)
            {
                playerSpeedX.To((face.x - faceBefore.x) / seconds, PlayerEase, seconds);
                playerSpeedZ.To((face.z - faceBefore.z) / seconds, PlayerEase, seconds);
            }

            if (fighting)
            {
                order = brain.Tick(new BrainView
                {
                    Distance = distance,
                    OwnReach = style.Reach,
                    PlayerReach = Body.ArmLength + ReachBeyondArm,
                    OwnStamina = Them.Stamina,
                    RopeDistance = RingBounds.Edge - Mathf.Max(Mathf.Abs(themFeet.x), Mathf.Abs(themFeet.z - CentreZ)),
                    CentreSide = Vector3.Dot(new Vector3(0f, 0f, CentreZ) - themFeet, side),
                    OwnPunching = themPunching || themRetract > 0f,
                    PlayerPunching = PlayerPunching(distance, out Hand hand),
                    PlayerHand = hand,
                    PlayerSide = playerSpeedX.Value * side.x + playerSpeedZ.Value * side.z
                }, seconds);
                if (order.Action == BrainAction.Punch) StartTheirPunch(order.Punch);
            }
            else
            {
                if (themPunching) EndTheirPunch();
                if (!Them.Down && distance < 1.7f) order.Forward = -style.Speed;
            }
            blocking = order.Action == BrainAction.Block;
            if (order.Feet == Footwork.Stumble && themFeetDo != Footwork.Stumble) opponent.Stumble();
            themFeetDo = order.Feet;

            if (Them.Down) themSpeedX = themSpeedZ = new Ease(0f);
            else
            {
                Vector3 speed = ahead * order.Forward + side * order.Side;
                Vector3 step = new Vector3(themSpeedX.To(speed.x, WalkEase, seconds), 0f, themSpeedZ.To(speed.z, WalkEase, seconds)) * seconds;
                Vector3 wanted = themFeet + step;
                (float x, float z) = RingBounds.Keep(wanted.x, wanted.z - CentreZ, face.x, face.z - CentreZ);
                themFeet = new Vector3(x, 0f, z + CentreZ);
                Them.Moved(step.magnitude);
            }

            bool aiming = !themPunching || themProgress < AimFixedAt;
            if (aiming && !Them.Down) themTurnGoal = OpponentView.HeadingTo(themFeet, face);
            themTurn = Mathf.SmoothDampAngle(themTurn, themTurnGoal, ref themTurnSpeed, TurnEase, themPunching ? 180f : 360f, seconds);
            opponent.Stamina = Them.Stamina;
            opponent.Walk(themFeet, themTurn, seconds, order.Feet == Footwork.Pivot);
            if (aiming) opponent.AimAt(face);
            bool lying = Them.Down && !Match.OpponentRising;
            opponent.Defend(blocking ? 1f : 0f, order.Action == BrainAction.Slip ? order.SlipSide : 0f, lying ? 1f : 0f, seconds);

            if (themPunching)
            {
                themProgress = Mathf.Min(1f, themProgress + seconds / style.PunchSeconds);
                opponent.ShowPunch(themPunch, themProgress, seconds);
            }
            else opponent.ShowGuard(seconds);
        }

        bool blocking;

        bool PlayerPunching(float distance, out Hand hand)
        {
            bool left = VrRig.Active ? readers[0].Live : keyboardBoxer.Striking == 0;
            hand = left ? Hand.Left : Hand.Right;
            if (distance > Body.ArmLength + ReachBeyondArm + 0.4f) return false;
            return VrRig.Active ? readers[0].Live || readers[1].Live : keyboardBoxer.Striking >= 0;
        }

        void StartTheirPunch(PunchType punch)
        {
            themPunching = true;
            themPunch = punch;
            themProgress = 0f;
            themStrength = Them.Throw(0.5f) * 2f;
            TheirThrown++;
        }

        void EndTheirPunch()
        {
            themPunching = false;
            themRetract = RetractSeconds;
            opponent.StopPunch(themProgress);
        }

        void CheckTheirPunch(Vector3 face, in BodyPoints them)
        {
            if (!themPunching) return;
            if (themProgress > StrikeStartsAt)
            {
                bool left = themPunch == PunchType.Jab || themPunch == PunchType.LeftHook;
                Vector3 from = left ? themBefore.Left : themBefore.Right, to = left ? them.Left : them.Right;
                bool hit = HitTest.Sweep(from, to, faceBefore, face, HitTest.HeadRadius, out float when);
                bool blocked = Guarding && hit;
                if (VrRig.Active)
                    for (int i = 0; i < 2; i++)
                        if (HitTest.Raised(Glove(i), face) && HitTest.Sweep(from, to, gloveBefore[i], Glove(i), HitTest.GuardRadius, out float gloveWhen) && (!hit || gloveWhen <= when))
                            blocked = true;
                if (hit || blocked)
                {
                    TakeTheirPunch(blocked ? HitZone.Glove : HitZone.Head);
                    EndTheirPunch();
                    return;
                }
            }
            if (themProgress >= 1f) EndTheirPunch();
        }

        void TakeTheirPunch(HitZone zone)
        {
            float lost = Me.Take(zone, style.Damage * themStrength);
            Match.Hit(false, lost);
            if (zone == HitZone.Head)
            {
                TheirLanded++;
                if (!VrRig.Active) player.TakeHit();
            }
            Say(zone == HitZone.Head ? "Hit!" : "You blocked it", zone != HitZone.Head);
            HitLanded?.Invoke(false, zone, lost);
            if (Me.Down) Match.KnockDown(true);
        }

        // ---------- The player's punches ----------

        Vector3 Glove(int hand) => (hand == 0 ? leftHand : rightHand).TransformPoint(0f, 0f, 0.03f);

        void ReadHands(in BodyPoints them)
        {
            // Measured inside the tracked space, so moving with the stick adds no speed.
            float seconds = Time.deltaTime;
            Vector3 head = player.transform.localPosition;
            for (int i = 0; i < 2 && Match.Phase == SparPhase.Fighting; i++)
            {
                Vector3 hand = (i == 0 ? leftHand : rightHand).localPosition;
                Vector3 move = hand - handBefore[i], fromHead = move - (head - headBefore);
                float speed = Mathf.Min(move.magnitude, fromHead.magnitude) / seconds;
                float away = (Vector3.Distance(hand, head) - Vector3.Distance(handBefore[i], headBefore)) / seconds;
                if (readers[i].Update(speed, away, seconds)) Thrown++;
                if (readers[i].JustMissed) Me.Throw(readers[i].Power);
                if (!readers[i].Live || !Hits(i, them, out HitZone zone)) continue;
                float power = readers[i].Power;
                FastestPunch = Mathf.Max(FastestPunch, readers[i].Peak);
                readers[i].Landed();
                LandPunch(zone, power);
                rig.Buzz(i, 0.3f + 0.7f * power, 0.08f);
            }
        }

        void ReadKeyboardPunch(in BodyPoints them)
        {
            if (keyboardBoxer.JustStarted) Thrown++;
            int hand = keyboardBoxer.Striking;
            if (hand < 0) return;
            if (Hits(hand, them, out HitZone zone))
            {
                LandPunch(zone, keyboardBoxer.Power);
                keyboardBoxer.Landed();
            }
            else if (keyboardBoxer.JustEnded)
            {
                Me.Throw(keyboardBoxer.Power);
                keyboardBoxer.Landed();
            }
        }

        bool Hits(int hand, in BodyPoints them, out HitZone zone)
        {
            if (!VrRig.Active)
            {
                bool high = keyboardBoxer.AimsAtHead;
                zone = !high ? HitZone.Body : blocking ? HitZone.Glove : HitZone.Head;
                return HitTest.Aimed(high, gloveBefore[hand], Glove(hand), themBefore, them);
            }
            HitZone? first = HitTest.First(gloveBefore[hand], Glove(hand), themBefore, them, blocking);
            zone = first ?? HitZone.Glove;
            // A block that is still going up counts, or a fast punch could never be stopped.
            if (blocking && zone == HitZone.Head) zone = HitZone.Glove;
            return first.HasValue;
        }

        void LandPunch(HitZone zone, float power)
        {
            float left = Me.Throw(power);
            float lost = Them.Take(zone, WeakestHit + StrongestExtra * left);
            Match.Hit(true, lost);
            if (zone != HitZone.Glove) Landed++;
            opponent.Flinch(zone, left);
            Say(zone == HitZone.Glove ? "Blocked" : zone == HitZone.Body ? "Body!" : left > 0.6f ? "Big hit!" : "Clean!", zone != HitZone.Glove);
            HitLanded?.Invoke(true, zone, lost);
            if (!Them.Down) return;
            if (themPunching) EndTheirPunch();
            Match.KnockDown(false);
        }

        void Say(string word, bool good)
        {
            Word = word;
            WordIsGood = good;
            wordLeft = 0.8f;
        }

        void Remember(Vector3 face, in BodyPoints them)
        {
            faceBefore = face;
            themBefore = them;
            headBefore = player.transform.localPosition;
            for (int i = 0; i < 2; i++)
            {
                handBefore[i] = (i == 0 ? leftHand : rightHand).localPosition;
                gloveBefore[i] = Glove(i);
            }
        }
    }
}

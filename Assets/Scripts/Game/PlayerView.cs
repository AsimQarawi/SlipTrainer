using UnityEngine;

namespace SlipTrainer
{
    /// <summary>The player's head: moves the camera for each dodge and jolts it on a hit.</summary>
    public class PlayerView : MonoBehaviour
    {
        const float DodgeSeconds = 0.08f, ReturnSeconds = 0.18f, JoltSeconds = 0.03f, LeanSeconds = 0.12f;

        Vector3 home;
        Quaternion homeRotation;
        Vector3 startPosition;
        Quaternion startRotation;
        Vector3 offset;
        Vector3 velocity;
        float tilt;
        float tiltVelocity;
        float pitch;
        float pitchVelocity;
        float jolt;
        Ease shownJolt, shownLean;

        public Dodge Dodge { get; set; }
        /// <summary>Degrees the head leans over while walking sideways. Positive leans left.</summary>
        public float Lean { get; set; }
        /// <summary>Where the eyes are when not dodging.</summary>
        public Vector3 Eye => home;

        /// <summary>Stands the player somewhere else in the ring. The view turns to "turn" degrees and tips down by "tip".</summary>
        public void Place(Vector3 eye, float turn, float tip = 0f)
        {
            home = eye;
            homeRotation = Quaternion.Euler(tip, turn, 0f);
        }

        public void ReturnHome()
        {
            home = startPosition;
            homeRotation = startRotation;
            Lean = 0f;
        }

        void Awake()
        {
            home = startPosition = transform.position;
            homeRotation = startRotation = transform.rotation;
        }

        public void TakeHit() => jolt = 1f;

        void LateUpdate()
        {
            Vector3 targetOffset;
            float targetTilt = 0f;
            float targetPitch = 0f;
            switch (Dodge)
            {
                case Dodge.SlipLeft: targetOffset = new Vector3(-0.42f, -0.08f, 0f); targetTilt = 12f; break;
                case Dodge.SlipRight: targetOffset = new Vector3(0.42f, -0.08f, 0f); targetTilt = -12f; break;
                case Dodge.RollUnder: targetOffset = new Vector3(0f, -0.45f, 0f); targetPitch = -14f; break; // eyes up on the punch
                case Dodge.LeanBack: targetOffset = new Vector3(0f, 0.02f, -0.5f); break;
                default: targetOffset = Vector3.zero; break;
            }

            float smooth = Dodge == Dodge.None ? ReturnSeconds : DodgeSeconds;
            offset = Vector3.SmoothDamp(offset, targetOffset, ref velocity, smooth);
            tilt = Mathf.SmoothDamp(tilt, targetTilt, ref tiltVelocity, smooth);
            pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, smooth);
            jolt = Mathf.MoveTowards(jolt, 0f, Time.deltaTime * 3f);
            float nod = shownJolt.To(jolt * jolt, JoltSeconds, Time.deltaTime);
            float lean = shownLean.To(Lean, LeanSeconds, Time.deltaTime);

            transform.position = home + homeRotation * offset;
            transform.rotation = homeRotation * Quaternion.Euler(pitch - 14f * nod, 0f, tilt + lean);
        }
    }
}

using System;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>
    /// Everything about one boxer: who they are and how they fight. The files are in Assets/Boxers;
    /// click one to change it. Every boxer is offered in training and in sparring.
    /// </summary>
    [CreateAssetMenu(menuName = "Slip Trainer/Boxer", fileName = "NewBoxer")]
    public class BoxerCard : ScriptableObject
    {
        [Header("Who they are")]
        public string title = "New boxer";
        [Tooltip("One or two words under the name, such as Quick")]
        public string label = "Balanced";
        [TextArea] public string description = "Say how this boxer fights.";
        [Tooltip("1 is easiest, 5 is hardest. Shown as dots, and sets the place in the list. The numbers below decide how hard they really are.")]
        [Range(1, 5)] public int difficulty = 3;
        [Tooltip("The name of the 3D body files in Assets/Models, without .glb")]
        public string body = "Coach";
        [Tooltip("Metres. 0 keeps the size of the 3D body.")]
        [Range(0f, 2f)] public float height = 0f;

        [Header("How they move")]
        [Tooltip("0 is a beginner, 1 is a pro. Sets the stance, how steady the hands are, and the footwork.")]
        [Range(0f, 1f)] public float skill = 0.5f;
        [Tooltip("0 is calm and flat-footed, 1 is always bouncing")]
        [Range(0f, 1f)] public float energy = 0.5f;
        [Tooltip("Where the hands rest. To block, everyone lifts both gloves to the face.")]
        public GuardStyle guard = GuardStyle.Basic;

        [Header("Speed")]
        [Tooltip("Seconds a punch takes to land in sparring. Lower is faster.")]
        [Range(0.3f, 2f)] public float punchSeconds = 0.7f;
        [Tooltip("Metres per second on their feet")]
        [Range(0.3f, 2f)] public float walkSpeed = 1f;
        [Tooltip("Shortest and longest rest between attacks, in seconds")]
        public Vector2 rest = new Vector2(1f, 2.2f);

        [Header("Power")]
        [Tooltip("Health one clean punch takes from the player, who has 100")]
        [Range(1f, 30f)] public float damage = 7f;
        [Tooltip("The count at which they get up after a knockdown. Lower is tougher.")]
        [Range(1, 9)] public int riseAt = 7;

        [Header("Distance")]
        [Tooltip("Metres they stay outside the player's reach. Below 0 they come inside it, like a pressure fighter.")]
        [Range(-0.4f, 0.5f)] public float gap = 0.15f;
        [Tooltip("How near they must be to punch, in metres")]
        [Range(0.9f, 1.4f)] public float reach = 1.3f;

        [Header("Defence")]
        [Tooltip("The share of the player's punches they try to stop")]
        [Range(0f, 1f)] public float defence = 0.4f;
        [Tooltip("Of those, the share they slip. They block the others.")]
        [Range(0f, 1f)] public float slipShare = 0.5f;
        [Tooltip("Of the punches they stopped, the share they answer with a counter")]
        [Range(0f, 1f)] public float counterShare = 0.2f;

        [Header("Punches")]
        [Tooltip("Punches thrown in a row. One is picked at random for each attack, so list a favourite twice. Practice uses them too.")]
        public Combo[] combos = { new Combo(PunchType.Jab, PunchType.Cross) };
        [Tooltip("What they throw back after stopping a punch from the player's left or right hand")]
        public Counter[] counters = Array.Empty<Counter>();

        /// <summary>How they stand, hold their hands and idle.</summary>
        public FightStyle Look => new FightStyle(skill, energy, guard);

        public SparStyle Style => new SparStyle
        {
            PunchSeconds = Mathf.Max(0.2f, punchSeconds),
            RestMin = Mathf.Max(0f, Mathf.Min(rest.x, rest.y)),
            RestMax = Mathf.Max(0f, rest.x, rest.y),
            Damage = damage,
            Defence = defence,
            SlipShare = slipShare,
            CounterShare = counterShare,
            Speed = walkSpeed,
            Gap = gap,
            Reach = reach,
            RiseAt = riseAt,
            Combos = combos,
            Counters = counters,
            Skill = skill
        };
    }
}

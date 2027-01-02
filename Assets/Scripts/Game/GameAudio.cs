using System.Linq;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Plays every sound: the menus, the bell, the punches and the crowd.</summary>
    public class GameAudio : MonoBehaviour
    {
        const float QuietAfterSelect = 0.25f;
        const int Variants = 4;

        [SerializeField] TrainerGame game;
        [SerializeField] CrowdMood mood;

        AudioSource effects, crowd;
        AudioClip tick, select, bell, lastBell;
        AudioClip[] punches, blocks;
        float selectedAt = -1f;
        TrainerScreen screenBefore;
        SparPhase phaseBefore;
        int next;

        public static GameAudio Current { get; private set; }

        void Awake()
        {
            Current = this;
            effects = Source();
            crowd = Source();
            tick = Clip("Tick", SoundMaker.Tick());
            select = Clip("Select", SoundMaker.Select());
            bell = Clip("Bell", SoundMaker.Bell(1));
            lastBell = Clip("Last bell", SoundMaker.Bell(3));
            punches = Enumerable.Range(1, Variants).Select(i => Clip("Punch", SoundMaker.Punch(i))).ToArray();
            blocks = Enumerable.Range(1, Variants).Select(i => Clip("Block", SoundMaker.Block(i))).ToArray();
            crowd.clip = Clip("Crowd", SoundMaker.Crowd(8f, 1));
            crowd.loop = true;
            crowd.volume = 0f;
            crowd.Play();
            game.PunchJudged += OnPunchJudged;
            game.Spar.HitLanded += OnHitLanded;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            game.PunchJudged -= OnPunchJudged;
            game.Spar.HitLanded -= OnHitLanded;
            foreach (AudioClip clip in punches.Concat(blocks).Concat(new[] { tick, select, bell, lastBell, crowd.clip })) Destroy(clip);
        }

        /// <summary>Another button is lit up. Silent when that is only because a new screen opened.</summary>
        public void Tick()
        {
            if (Time.unscaledTime - selectedAt > QuietAfterSelect) Play(tick, 1f);
        }

        public void Select()
        {
            selectedAt = Time.unscaledTime;
            Play(select, 1f);
        }

        void OnPunchJudged(Attempt attempt)
        {
            if (attempt.Outcome != Outcome.Clean) Play(punches[next++ % Variants], 0.9f);
        }

        void OnHitLanded(bool byPlayer, HitZone zone, float lost)
        {
            AudioClip[] clips = zone == HitZone.Glove ? blocks : punches;
            Play(clips[next++ % Variants], Mathf.Clamp(0.55f + lost * 0.045f, 0.55f, 1f));
        }

        void Update()
        {
            RingBells();
            float loud = (0.3f + 0.7f * mood.Level) * (game.Choosing ? 0.5f : 1f) * SavedOptions.Current.Crowd / Options.Loudest;
            crowd.volume = Mathf.MoveTowards(crowd.volume, loud, Time.unscaledDeltaTime * 1.5f);
        }

        void RingBells()
        {
            TrainerScreen screen = game.Screen;
            if (screen == TrainerScreen.Drill && screenBefore == TrainerScreen.Countdown) Play(bell, 0.8f);
            screenBefore = screen;

            SparPhase phase = screen == TrainerScreen.Sparring && game.Spar.Match != null ? game.Spar.Match.Phase : SparPhase.Ready;
            if (phase != phaseBefore)
            {
                if (phase == SparPhase.Fighting && phaseBefore != SparPhase.Count) Play(bell, 1f);
                if (phase == SparPhase.Rest || phase == SparPhase.Over) Play(lastBell, 1f);
            }
            phaseBefore = phase;
        }

        void Play(AudioClip clip, float loud) => effects.PlayOneShot(clip, loud * SavedOptions.Current.Effects / Options.Loudest);

        AudioSource Source()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        static AudioClip Clip(string name, float[] sound)
        {
            AudioClip clip = AudioClip.Create(name, sound.Length, 1, SoundMaker.Rate, false);
            clip.SetData(sound, 0);
            return clip;
        }
    }
}

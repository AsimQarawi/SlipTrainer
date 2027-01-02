using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Keeps the settings between games and puts them to work.</summary>
    public static class SavedOptions
    {
        const string Key = "SlipTrainer.Option.";
        /// <summary>The project's quality levels used for low, medium and high.</summary>
        static readonly string[] QualityNames = { "Low", "Medium", "Ultra" };

        public static Options Current { get; private set; } = new Options();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            var first = new Options();
            Current = new Options
            {
                RoundMinutes = PlayerPrefs.GetInt(Key + "Round", first.RoundMinutes),
                KeyHints = PlayerPrefs.GetInt(Key + "Hints", 1) == 1,
                Quality = PlayerPrefs.GetInt(Key + "Quality", first.Quality),
                HitFlash = PlayerPrefs.GetInt(Key + "Flash", first.HitFlash),
                Master = PlayerPrefs.GetInt(Key + "Master", first.Master),
                Crowd = PlayerPrefs.GetInt(Key + "Crowd", first.Crowd),
                Effects = PlayerPrefs.GetInt(Key + "Effects", first.Effects)
            };
            Current.Changed += Save;
            Apply();
        }

        static void Save()
        {
            PlayerPrefs.SetInt(Key + "Round", Current.RoundMinutes);
            PlayerPrefs.SetInt(Key + "Hints", Current.KeyHints ? 1 : 0);
            PlayerPrefs.SetInt(Key + "Quality", Current.Quality);
            PlayerPrefs.SetInt(Key + "Flash", Current.HitFlash);
            PlayerPrefs.SetInt(Key + "Master", Current.Master);
            PlayerPrefs.SetInt(Key + "Crowd", Current.Crowd);
            PlayerPrefs.SetInt(Key + "Effects", Current.Effects);
            PlayerPrefs.Save();
            Apply();
        }

        static void Apply()
        {
            AudioListener.volume = Current.Master / (float)Options.Loudest;
            if (Application.isMobilePlatform) return; // the headset app has its own fixed quality
            int level = System.Array.IndexOf(QualitySettings.names, QualityNames[Current.Quality]);
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
        }

        /// <summary>Unity remembers this one by itself.</summary>
        public static bool FullScreen
        {
            get => Screen.fullScreen;
            set
            {
                if (value) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }
    }
}

using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Reads/writes the volume settings and stores them in PlayerPrefs so the player keeps their
    /// choices after closing the browser. The sliders call into this class, which forwards the
    /// value to AudioManager (AudioMixer) immediately.
    ///
    /// Keys used: MusicVolume, SFXVolume, MasterVolume (all 0..1).
    /// </summary>
    public static class SettingsManager
    {
        public const string MusicKey = "MusicVolume";
        public const string SfxKey = "SFXVolume";
        public const string MasterKey = "MasterVolume";

        private const float DefaultMusic = 0.7f;
        private const float DefaultSfx = 0.8f;
        private const float DefaultMaster = 0.9f;

        private static bool _loaded;

        public static float Music { get; private set; } = DefaultMusic;
        public static float Sfx { get; private set; } = DefaultSfx;
        public static float Master { get; private set; } = DefaultMaster;

        /// <summary>Loads the saved values once per game session.</summary>
        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            Music = PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
            Sfx = PlayerPrefs.GetFloat(SfxKey, DefaultSfx);
            Master = PlayerPrefs.GetFloat(MasterKey, DefaultMaster);
        }

        /// <summary>Pushes the stored values into the audio system of the current scene.</summary>
        public static void ApplyAll(AudioManager audioManager)
        {
            EnsureLoaded();
            if (audioManager == null) return;
            audioManager.SetMasterVolume(Master);
            audioManager.SetMusicVolume(Music);
            audioManager.SetSfxVolume(Sfx);
        }

        public static void SetMusic(float value)
        {
            EnsureLoaded();
            Music = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, Music);
            PlayerPrefs.Save();
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(Music);
        }

        public static void SetSfx(float value)
        {
            EnsureLoaded();
            Sfx = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, Sfx);
            PlayerPrefs.Save();
            if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(Sfx);
        }

        public static void SetMaster(float value)
        {
            EnsureLoaded();
            Master = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterKey, Master);
            PlayerPrefs.Save();
            if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(Master);
        }

        /// <summary>Used by the "Reset" button on the settings panel.</summary>
        public static void ResetToDefaults()
        {
            EnsureLoaded();
            SetMaster(DefaultMaster);
            SetMusic(DefaultMusic);
            SetSfx(DefaultSfx);
        }
    }
}

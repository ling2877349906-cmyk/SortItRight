using UnityEngine;
using UnityEngine.Audio;

namespace SortItRight
{
    /// <summary>
    /// Central place for music and sound effects.
    /// Audio is routed through an AudioMixer (Master -> Music / SFX groups) so the sliders on the
    /// Settings panel really change the loudness instead of just looking busy.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mixer")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Music")]
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip gameMusic;

        [Header("Sound effects")]
        [SerializeField] private AudioClip clickSfx;
        [SerializeField] private AudioClip correctSfx;
        [SerializeField] private AudioClip wrongSfx;
        [SerializeField] private AudioClip winSfx;
        [SerializeField] private AudioClip gameOverSfx;
        [SerializeField] private AudioClip countdownSfx;

        // True when the mixer really has our exposed parameters (it always should, but the game
        // must not break if somebody rebuilds the mixer and forgets one).
        private bool _mixerReady;

        public bool MusicPlaying => musicSource != null && musicSource.isPlaying;

        /// <summary>The mixer used by this scene (also handy for debugging and tests).</summary>
        public AudioMixer Mixer => mixer;

        void Awake()
        {
            Instance = this;

            // Groups are wired at build time, but looking them up again keeps the game working if
            // the mixer is rebuilt and the serialized references go missing.
            if (mixer != null)
            {
                if (musicGroup == null) musicGroup = FindGroup("Music");
                if (sfxGroup == null) sfxGroup = FindGroup("SFX");
            }

            if (musicSource != null)
            {
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.outputAudioMixerGroup = musicGroup;
            }
            if (sfxSource != null)
            {
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.outputAudioMixerGroup = sfxGroup;
            }

            _mixerReady = mixer != null && mixer.SetFloat("MusicVolume", 0f);
            SettingsManager.ApplyAll(this);
        }

        private AudioMixerGroup FindGroup(string groupName)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(groupName);
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }

        // ------------------------------------------------------------- music --
        public void PlayMenuMusic() { PlayMusic(menuMusic); }
        public void PlayGameMusic() { PlayMusic(gameMusic); }

        public void StopMusic()
        {
            if (musicSource != null) musicSource.Stop();
        }

        private void PlayMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.Play();
        }

        // --------------------------------------------------------- one shots --
        public void PlayClick() { PlaySfx(clickSfx); }
        public void PlayCorrect() { PlaySfx(correctSfx); }
        public void PlayWrong() { PlaySfx(wrongSfx); }
        public void PlayWin() { PlaySfx(winSfx); }
        public void PlayGameOver() { PlaySfx(gameOverSfx); }
        public void PlayCountdown() { PlaySfx(countdownSfx); }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip);
        }

        // ------------------------------------------------------------ volume --
        // Values are 0..1 coming from the UI sliders, the mixer wants decibels.
        public static float ToDecibel(float linear)
        {
            return Mathf.Log10(Mathf.Max(linear, 0.0001f)) * 20f;
        }

        public void SetMasterVolume(float linear)
        {
            float db = ToDecibel(linear);
            if (_mixerReady && ApplyMixer("MasterVolume", db)) return;
            AudioListener.volume = Mathf.Clamp01(linear);
        }

        public void SetMusicVolume(float linear)
        {
            float db = ToDecibel(linear);
            if (_mixerReady && ApplyMixer("MusicVolume", db)) return;
            if (musicSource != null) musicSource.volume = Mathf.Clamp01(linear);
        }

        public void SetSfxVolume(float linear)
        {
            float db = ToDecibel(linear);
            if (_mixerReady && ApplyMixer("SFXVolume", db)) return;
            if (sfxSource != null) sfxSource.volume = Mathf.Clamp01(linear);
        }

        /// <summary>
        /// Writes an exposed mixer parameter and confirms that the value really changed.
        /// AudioMixer.SetFloat only works once the mixer is live in the audio engine, so the
        /// result is checked instead of trusted.
        /// </summary>
        private bool ApplyMixer(string parameter, float decibel)
        {
            if (mixer == null) return false;
            if (!mixer.SetFloat(parameter, decibel)) return false;
            float current;
            return mixer.GetFloat(parameter, out current) && Mathf.Abs(current - decibel) < 0.05f;
        }
    }
}

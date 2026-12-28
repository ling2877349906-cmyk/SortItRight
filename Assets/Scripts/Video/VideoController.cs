using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Plays StreamingAssets/introduction.mp4 with Unity's VideoPlayer and offers the required
    /// Play / Pause / Resume / Skip controls.
    ///
    /// WebGL notes:
    ///  - the url is built with forward slashes, because on WebGL streamingAssetsPath is an
    ///    http(s) address rather than a folder,
    ///  - Prepare() is called explicitly so the browser can download the file first,
    ///  - autoplay is avoided: playback only starts from the player's click.
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public class VideoController : MonoBehaviour
    {
        public const string VideoFileName = "introduction.mp4";

        [Header("Output")]
        [SerializeField] private RawImage screen;
        [SerializeField] private VideoPlayer videoPlayer;

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button skipButton;

        [Header("Optional UI")]
        [SerializeField] private GameObject startGameHint;

        private RenderTexture _runtimeTexture;

        public bool IsPrepared { get; private set; }
        public bool IsPlaying => videoPlayer != null && videoPlayer.isPlaying;

        void Awake()
        {
            if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();

            videoPlayer.playOnAwake = false;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;

            // One render texture shared by the VideoPlayer and the RawImage on screen.
            if (videoPlayer.targetTexture == null)
            {
                _runtimeTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
                _runtimeTexture.Create();
                videoPlayer.targetTexture = _runtimeTexture;
            }
            if (screen != null)
            {
                screen.texture = videoPlayer.targetTexture;
                screen.color = Color.white;
                screen.enabled = true;
            }

            videoPlayer.loopPointReached += HandleFinished;
            videoPlayer.prepareCompleted += HandlePrepared;

            if (playButton != null) playButton.onClick.AddListener(PlayVideo);
            if (pauseButton != null) pauseButton.onClick.AddListener(PauseVideo);
            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeVideo);
            if (skipButton != null) skipButton.onClick.AddListener(SkipVideo);
        }

        void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= HandleFinished;
                videoPlayer.prepareCompleted -= HandlePrepared;
            }
            if (_runtimeTexture != null)
            {
                if (videoPlayer != null && videoPlayer.targetTexture == _runtimeTexture)
                    videoPlayer.targetTexture = null;
                _runtimeTexture.Release();
                Destroy(_runtimeTexture);
            }
        }

        /// <summary>Prepares the clip so the first Play is instant.</summary>
        public void PrepareVideo()
        {
            if (videoPlayer == null || IsPrepared) return;

            string url = DataManager.StreamingPath(VideoFileName);
            videoPlayer.url = url;
            videoPlayer.Prepare();
            Debug.Log("[VideoController] Preparing video: " + url);
        }

        private void HandlePrepared(VideoPlayer source)
        {
            IsPrepared = true;
            Debug.Log("[VideoController] Video ready.");
        }

        public void PlayVideo()
        {
            if (videoPlayer == null) return;
            if (!IsPrepared)
            {
                PrepareVideo();
                // Play() also prepares when needed; PlaybackEngine handles the delay.
            }
            videoPlayer.Play();
            UpdateButtons();
        }

        public void PauseVideo()
        {
            if (videoPlayer != null && videoPlayer.isPlaying) videoPlayer.Pause();
            UpdateButtons();
        }

        public void ResumeVideo()
        {
            if (videoPlayer != null && videoPlayer.isPaused) videoPlayer.Play();
            UpdateButtons();
        }

        /// <summary>Stops the clip and lets the player continue to the game.</summary>
        public void SkipVideo()
        {
            if (videoPlayer != null) videoPlayer.Stop();
            ShowStartGameHint();
        }

        private void HandleFinished(VideoPlayer source)
        {
            ShowStartGameHint();
        }

        private void ShowStartGameHint()
        {
            if (startGameHint != null) startGameHint.SetActive(true);
        }

        private void UpdateButtons()
        {
            // Keeping the buttons in a sane state without hiding them (visibility of system status).
            if (playButton != null) playButton.interactable = !IsPlaying;
            if (pauseButton != null) pauseButton.interactable = IsPlaying;
            if (resumeButton != null) resumeButton.interactable = videoPlayer != null && videoPlayer.isPaused;
        }
    }
}

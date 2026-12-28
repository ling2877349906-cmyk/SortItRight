using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Drives the real game through a short scripted play-through (menu -> how to play -> tutorial
    /// -> game -> pause -> result) and saves one PNG per frame. A separate editor step encodes the
    /// frames into the demo MP4 with Unity's MediaEncoder.
    ///
    /// Only active when Unity is launched with -recordDemo; in a normal play session this object
    /// does nothing.
    /// </summary>
    public class DemoDirector : MonoBehaviour
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int Fps = 30;

        private RenderTexture _rt;
        private Texture2D _tex;
        private Canvas _canvas;
        private Camera _cam;
        private int _frame;
        private string _folder;
        private bool _done;

        private void Awake()
        {
            if (!DemoSession.IsRecording)
            {
                enabled = false;
                return;
            }
            DontDestroyOnLoad(gameObject);
            Time.captureFramerate = Fps;

            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/demo_frames"));
            Directory.CreateDirectory(_folder);
            foreach (string f in Directory.GetFiles(_folder, "*.png")) File.Delete(f);

            _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            _rt.Create();
            _tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);

            Debug.Log("[DemoDirector] recording demo -> " + _folder);
            StartCoroutine(Play());
        }

        // ------------------------------------------------------- timeline ----
        private IEnumerator WaitFrames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private IEnumerator WaitForScene(string sceneName, int maxFrames = 180)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                if (SceneManager.GetActiveScene().name == sceneName) yield break;
                yield return null;
            }
        }

        private static WasteCategory OtherCategory(WasteCategory correct)
        {
            foreach (WasteCategory c in System.Enum.GetValues(typeof(WasteCategory)))
                if (c != correct) return c;
            return WasteCategory.General;
        }

        private IEnumerator Play()
        {
            // -------- Main menu -> Choose Your Shift ----------------------------
            yield return WaitFrames(35);                       // ~1.2 s

            MainMenuController menu = FindAnyObjectByType<MainMenuController>();
            if (menu != null)
            {
                menu.OnPlayClicked();                          // opens the chapter panel
                yield return WaitFrames(50);                   // chapter panel ~1.7 s
                switch (DemoSession.ChapterToRecord)
                {
                    case 2: menu.OnClassicClicked(); break;
                    case 3: menu.OnChapter2Clicked(); break;
                    case 4: menu.OnChapter3Clicked(); break;
                    default: menu.OnChapter1Clicked(); break;
                }
            }

            yield return WaitForScene("Tutorial");
            yield return WaitFrames(55);                       // first dialogue line
            StoryController story = FindAnyObjectByType<StoryController>();
            if (story != null)
            {
                story.OnNextClicked();                         // second line
                yield return WaitFrames(55);
                story.SkipDialogue();                          // show the rules
            }
            yield return WaitFrames(50);                       // tutorial rules

            TutorialController tutorial = FindAnyObjectByType<TutorialController>();
            if (tutorial != null) tutorial.OnStartGame();

            yield return WaitForScene("GameScene");
            yield return WaitFrames(20);

            // -------- wait for the JSON questions -------------------------------
            QuestionManager qm = null;
            float waited = 0f;
            while (waited < 6f)
            {
                qm = FindAnyObjectByType<QuestionManager>();
                if (qm != null && qm.HasQuestions && qm.Current != null) break;
                waited += Time.deltaTime;
                yield return null;
            }
            yield return WaitFrames(20);

            // -------- play a round: mostly correct, one wrong, one pause -------
            for (int i = 0; i < 10; i++)
            {
                if (qm == null || GameManager.Instance == null || qm.Current == null) break;

                yield return WaitFrames(36);                   // let the item be read

                if (i == 4)
                {
                    PauseMenuController pause = FindAnyObjectByType<PauseMenuController>();
                    if (pause != null) pause.Pause();
                    yield return WaitFrames(40);               // pause menu ~1.3 s
                    if (pause != null) pause.Resume();
                    yield return WaitFrames(18);
                }

                WasteCategory correct = qm.Current.category.ToCategory();

                // Shift 2: rinse a dirty item before sorting it
                if (GameSession.Mode == GameMode.Rainy && qm.Current.dirty)
                {
                    GameManager.Instance.OnRinseClicked();
                    yield return WaitFrames(20);
                }

                WasteCategory choice = (i == 1) ? OtherCategory(correct) : correct;
                GameManager.Instance.SubmitAnswer(choice);

                yield return WaitFrames(44);                   // feedback ~1.5 s
            }

            yield return WaitForScene("ResultScene", 120);
            yield return WaitFrames(70);                       // result screen ~2.3 s

            Finish();
        }

        // ------------------------------------------------------ capturing ---
        private void LateUpdate()
        {
            if (_done) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas != null && canvas != _canvas)
            {
                _canvas = canvas;
                // Render the UI into the frame buffer: switch the overlay canvas to a
                // world-space canvas of exactly 1920x1080 units that a camera can render.
                canvas.renderMode = RenderMode.WorldSpace;
                RectTransform rt = (RectTransform)canvas.transform;
                rt.sizeDelta = new Vector2(1920f, 1080f);
                rt.position = Vector3.zero;
                rt.localScale = Vector3.one;
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                    scaler.scaleFactor = 1f;
                }
            }
            if (_canvas == null) return;

            _cam.orthographic = true;
            _cam.orthographicSize = 540f;
            _cam.transform.position = new Vector3(0f, 0f, -10f);
            _cam.transform.rotation = Quaternion.identity;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 100f;
            _cam.clearFlags = CameraClearFlags.SolidColor;

            Canvas.ForceUpdateCanvases();
            _cam.targetTexture = _rt;
            _cam.Render();
            _cam.targetTexture = null;

            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            _tex.Apply();
            RenderTexture.active = null;

            File.WriteAllBytes(Path.Combine(_folder, string.Format("frame_{0:D4}.png", _frame)),
                               _tex.EncodeToPNG());
            _frame++;
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            Time.captureFramerate = 0;
            Debug.Log("[DemoDirector] DEMO_RECORD_DONE frames=" + _frame +
                      " seconds=" + (_frame / (float)Fps));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            Time.captureFramerate = 0;
            if (_rt != null) _rt.Release();
        }
    }
}

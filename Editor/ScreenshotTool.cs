using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Renders the real scenes to PNG files for the project report (Main Menu, How to Play,
    /// Settings, Tutorial, Video, HUD, Feedback, Pause, Win, Game Over).
    ///
    /// The UI is temporarily switched from Screen Space Overlay to World Space with a 1920x1080
    /// canvas so the layout is exactly 1:1 with the RT resolution. The scene is never saved, so
    /// the shipped scenes keep their normal Overlay canvas.
    /// </summary>
    public static class ScreenshotTool
    {
        private const int W = 1920;
        private const int H = 1080;

        public static string OutputFolder
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/Screenshots")); }
        }

        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputFolder);
            CaptureMainMenu();
            CaptureTutorial();
            CaptureGameScene();
            CaptureResult(true);
            CaptureResult(false);
            AssetDatabase.Refresh();
            Debug.Log("[ScreenshotTool] Screenshots written to " + OutputFolder);
        }

        // ------------------------------------------------------------ scenes --
        private static Scene Open(string sceneName)
        {
            return EditorSceneManager.OpenScene(BuildKit.ScenesRoot + "/" + sceneName + ".unity",
                                                OpenSceneMode.Single);
        }

        private static Camera PrepareCanvas()
        {
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            Camera cam = UnityEngine.Object.FindAnyObjectByType<Camera>();

            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = (RectTransform)canvas.transform;
            rt.sizeDelta = new Vector2(W, H);
            rt.position = Vector3.zero;
            rt.localScale = Vector3.one;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
            }

            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.orthographic = true;
            cam.orthographicSize = H / 2f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            return cam;
        }

        private static void Render(Camera cam, string fileName)
        {
            RenderTexture rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            string path = Path.Combine(OutputFolder, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            RenderTexture.ReleaseTemporary(rt);
            Debug.Log("[ScreenshotTool] " + path);
        }

        private static void ShowPanel(string name, bool show)
        {
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) t.gameObject.SetActive(show);
            }
        }

        // ----------------------------------------------------------- captures --
        private static void CaptureMainMenu()
        {
            Open("MainMenu");
            Camera cam = PrepareCanvas();
            Render(cam, "01_main_menu.png");

            ShowPanel("HowToPlayPanel", true);
            Canvas.ForceUpdateCanvases();
            Render(cam, "02_how_to_play.png");
            ShowPanel("HowToPlayPanel", false);

            ShowPanel("SettingsPanel", true);
            Canvas.ForceUpdateCanvases();
            Render(cam, "03_settings.png");
        }

        private static void CaptureTutorial()
        {
            Open("Tutorial");
            Camera cam = PrepareCanvas();
            Render(cam, "04_tutorial.png");

            ShowPanel("VideoPanel", true);
            Canvas.ForceUpdateCanvases();
            Render(cam, "05_video_player.png");
        }

        private static void CaptureGameScene()
        {
            Scene scene = Open("GameScene");
            Camera cam = PrepareCanvas();

            ShowPanel("LoadingPanel", false);
            ShowPanel("ErrorPanel", false);

            // Feed the HUD with a realistic mid-round state through its public API.
            UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            SpriteLibrary library = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(BuildKit.SpriteLibraryPath);
            if (ui != null)
            {
                ui.ShowLoading(false);
                ui.SetScore(40);
                ui.SetCounts(3, 1);
                ui.SetQuestionNumber(4, GameSession.QuestionsPerRound);
                ui.SetTimer(37f);
                RecyclingItem item = new RecyclingItem
                {
                    id = 3,
                    itemName = "Plastic Water Bottle",
                    category = "Plastic",
                    description = "An empty plastic water bottle.",
                    explanation = "Empty plastic bottles may be accepted in recycling programmes.",
                    imageName = "plastic_bottle"
                };
                ui.ShowItem(item, library != null ? library.Get(item.imageName) : null);
            }
            Canvas.ForceUpdateCanvases();
            Render(cam, "06_game_hud.png");

            if (ui != null)
            {
                ui.ShowFeedback(true, "Correct! +10 Points",
                    "Empty plastic bottles may be accepted in recycling programmes.");
            }
            Canvas.ForceUpdateCanvases();
            Render(cam, "07_answer_feedback.png");

            if (ui != null) ui.HideFeedback();
            ShowPanel("PausePanel", true);
            Canvas.ForceUpdateCanvases();
            Render(cam, "08_pause_menu.png");
        }

        private static void CaptureResult(bool won)
        {
            Open("ResultScene");
            Camera cam = PrepareCanvas();

            GameSession.Score = won ? 90 : 50;
            GameSession.CorrectCount = won ? 9 : 4;
            GameSession.WrongCount = won ? 1 : 5;
            GameSession.Won = won;

            ResultController controller = UnityEngine.Object.FindAnyObjectByType<ResultController>();
            if (controller != null)
            {
                MethodInfo start = typeof(ResultController).GetMethod("Start",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                start?.Invoke(controller, null);
            }

            Canvas.ForceUpdateCanvases();
            Render(cam, won ? "09_result_win.png" : "10_result_lose.png");
        }
    }
}

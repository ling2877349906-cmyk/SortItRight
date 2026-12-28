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

        /// <summary>Finds a named object under the canvas, including inactive panels.</summary>
        private static Transform FindDeep(string name)
        {
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return null;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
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

            ShowPanel("SettingsPanel", false);
            ShowPanel("ChapterPanel", true);
            Canvas.ForceUpdateCanvases();
            Render(cam, "11_chapter_select.png");
            ShowPanel("ChapterPanel", false);
        }

        private static void CaptureTutorial()
        {
            Open("Tutorial");
            Camera cam = PrepareCanvas();
            Render(cam, "04_tutorial.png");

            ShowPanel("VideoPanel", true);
            Canvas.ForceUpdateCanvases();
            Render(cam, "05_video_player.png");

            ShowPanel("VideoPanel", false);
            ShowPanel("DialoguePanel", true);
            Transform spk = FindDeep("Speaker");
            Transform body = FindDeep("Body");
            Transform port = FindDeep("Portrait");
            if (spk != null) spk.GetComponent<TMP_Text>().text = "Uncle Ahmad";
            if (body != null)
            {
                TMP_Text bt = body.GetComponent<TMP_Text>();
                bt.text = "Today is our monthly review. The truck leaves in 60 seconds with the last 10 items on the belt.";
                bt.maxVisibleCharacters = 9999;
            }
            if (port != null)
            {
                Sprite p = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/portrait_ahmad.png");
                Image pi = port.GetComponent<Image>();
                pi.sprite = p; pi.enabled = p != null; pi.preserveAspect = true;
            }
            Canvas.ForceUpdateCanvases();
            Render(cam, "12_story_dialogue.png");
            ShowPanel("DialoguePanel", false);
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

            // conveyor shift view: belt visible, card sliding, combo + contamination HUD
            if (ui != null)
            {
                ui.SetBeltVisible(true);
                ui.SetChapterTitle("SHIFT 1 - MORNING SHIFT");
                ui.SetItemCardX(-160f);
                ui.SetCombo(3);
                ui.SetContamination(40);
            }
            Canvas.ForceUpdateCanvases();
            Render(cam, "13_conveyor_belt.png");

            if (ui != null)
            {
                ui.SetBeltVisible(false);
                ui.SetChapterTitle("CLASSIC SHIFT");
                ui.ResetItemCard();
                ui.SetCombo(0);
                ui.SetContamination(0);
            }

            // Shift 2 - rainy afternoon: rain, dirty item and the RINSE button
            if (ui != null)
            {
                ui.SetRainVisible(true);
                ui.SetChapterTitle("SHIFT 2 - RAINY AFTERNOON");
                RecyclingItem dirtyItem = new RecyclingItem
                {
                    id = 2,
                    itemName = "Cardboard Box",
                    category = "Paper",
                    description = "A clean cardboard box.",
                    explanation = "Clean and dry cardboard can be recycled.",
                    imageName = "cardboard_box",
                    dirty = true
                };
                ui.ShowItem(dirtyItem, library != null ? library.Get(dirtyItem.imageName) : null);
                ui.SetRinseVisible(true);
                ui.SetCombo(0);
                ui.SetContamination(25);
            }
            Canvas.ForceUpdateCanvases();
            Render(cam, "14_rainy_rinse.png");

            if (ui != null)
            {
                ui.SetRainVisible(false);
                ui.SetRinseVisible(false);
            }

            // Shift 3 - night shift: blackout flashlight and the repair mini-game panel
            if (ui != null)
            {
                ui.SetNightVisible(true);
                ui.SetChapterTitle("SHIFT 3 - NIGHT SHIFT");
                ui.SetContamination(10);
                RecyclingItem glassItem = new RecyclingItem
                {
                    id = 7,
                    itemName = "Glass Jar",
                    category = "Glass",
                    description = "An empty glass jar.",
                    explanation = "Accepted glass containers can be recycled.",
                    imageName = "glass_jar"
                };
                ui.ShowItem(glassItem, library != null ? library.Get(glassItem.imageName) : null);
            }
            Transform spotT = FindDeep("Spotlight");
            if (spotT != null) ((RectTransform)spotT).anchoredPosition = new Vector2(0f, -120f);
            Transform repairPanel = FindDeep("RepairPanel");
            if (repairPanel != null)
            {
                repairPanel.gameObject.SetActive(true);
                Transform cnt = FindDeep("Countdown");
                if (cnt != null) cnt.GetComponent<TMP_Text>().text = "4s";
            }
            Canvas.ForceUpdateCanvases();
            Render(cam, "15_night_shift.png");
            if (repairPanel != null) repairPanel.gameObject.SetActive(false);
            if (ui != null)
            {
                ui.SetNightVisible(false);
                ui.SetContamination(0);
            }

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
            GameSession.Stars = won ? 3 : 0;
            GameSession.EndingText = won
                ? "The truck leaves full of clean recycling. The centre is saved for another month!"
                : "The truck left... but tomorrow is another shift. Let's try again!";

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

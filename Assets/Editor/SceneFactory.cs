using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.UI;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Builds the four scenes (MainMenu, Tutorial, GameScene, ResultScene) with the full UI,
    /// wires every button and every manager reference, then registers them in Build Settings.
    /// Nothing is created by hand in the editor, so the project can always be regenerated.
    /// </summary>
    public static class SceneFactory
    {
        // ----------------------------------------------------------- entry ----
        public static void BuildAll()
        {
            BuildMainMenu();
            BuildTutorial();
            BuildGameScene();
            BuildResultScene();
            SetupBuildSettings();
            Debug.Log("[SceneFactory] All scenes built.");
        }

        private static Scene NewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return scene;
        }

        private static void SaveScene(Scene scene, string fileName)
        {
            string path = BuildKit.ScenesRoot + "/" + fileName + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[SceneFactory] Saved " + path);
        }

        // -------------------------------------------------------- helpers -----
        private static GameObject BuildRoot(string sceneName, Color background, Canvas canvas)
        {
            Camera cam = BuildKit.CreateCamera(background);
            canvas = BuildKit.CreateCanvas();
            BuildKit.CreateEventSystem();
            return cam.gameObject;
        }

        private static Image Background(Transform canvas, string spriteName)
        {
            Image bg = BuildKit.NewImage(canvas, "Background", BuildKit.Spr("Backgrounds/" + spriteName),
                                      Color.white, Image.Type.Simple, false);
            BuildKit.Stretch(bg.rectTransform);
            return bg;
        }

        private static GameObject DimLayer(Transform canvas, string name)
        {
            Image dim = BuildKit.NewImage(canvas, name, null, BuildKit.DIM);
            dim.raycastTarget = true;
            BuildKit.Stretch(dim.rectTransform);
            return dim.gameObject;
        }

        private static RectTransform PanelCard(GameObject panel, string name, float w, float h)
        {
            Image card = BuildKit.NewImage(panel.transform, name, BuildKit.Spr("UI/ui_card_9s.png"),
                                        Color.white, Image.Type.Sliced, true);
            BuildKit.PlaceCentered(card.rectTransform, BuildKit.W / 2f, BuildKit.H / 2f, w, h);
            BuildKit.AddShadow(card, new Color(0.10f, 0.20f, 0.14f, 0.28f), new Vector2(0f, -10f));
            return card.rectTransform;
        }

        private static Sprite BtnSprite(string name) { return BuildKit.Spr("UI/" + name); }

        private static Button Secondary(Transform parent, string label, float x, float y, float w, float h,
                                        UnityAction onClick, float size = 28f)
        {
            return BuildKit.NewButton(parent, label.Replace(" ", ""), label, x, y, w, h,
                                   BtnSprite("btn_secondary_9s.png"), Color.white, BuildKit.INK, size, onClick);
        }

        private static Button Primary(Transform parent, string label, float x, float y, float w, float h,
                                      UnityAction onClick, float size = 28f)
        {
            return BuildKit.NewButton(parent, label.Replace(" ", ""), label, x, y, w, h,
                                   BtnSprite("btn_primary_9s.png"), BuildKit.GREEN, Color.white, size, onClick);
        }

        private static Button Ghost(Transform parent, string label, float x, float y, float w, float h,
                                    UnityAction onClick, float size = 24f)
        {
            return BuildKit.NewButton(parent, label.Replace(" ", ""), label, x, y, w, h,
                                   BtnSprite("btn_secondary_9s.png"), Color.white, BuildKit.INK_LIGHT, size, onClick);
        }

        // =============================================================== MAIN MENU
        public static void BuildMainMenu()
        {
            Scene scene = NewScene();
            Canvas canvas = null;
            GameObject camObj = BuildRoot("MainMenu", BuildKit.BG, canvas);
            canvas = Object.FindAnyObjectByType<Canvas>();
            Transform root = canvas.transform;

            Background(root, "bg_menu.png");

            // --- logo + tagline -------------------------------------------------
            Image logo = BuildKit.NewSprite(root, "Logo", BuildKit.Spr("UI/ui_logo.png"), Color.white,
                                         110f, 70f, 700f, 181f);
            BuildKit.AddShadow(logo, new Color(0.1f, 0.2f, 0.15f, 0.12f), new Vector2(0f, -4f));

            var tagline = BuildKit.NewLabelAt(root, "Tagline",
                "Sort your waste. Keep it clean.", 30f, BuildKit.INK_LIGHT, 116f, 262f, 700f, 40f,
                TextAlignmentOptions.Left);
            tagline.characterSpacing = 2f;

            // --- info pill ------------------------------------------------------
            Image pill = BuildKit.NewImage(root, "InfoPill", BuildKit.Spr("UI/ui_chip_9s.png"),
                                        Color.white, Image.Type.Sliced, false);
            BuildKit.Place(pill.rectTransform, 116f, 318f, 420f, 54f);
            var pillText = BuildKit.NewLabel(pill.transform, "Text", "10 items      60 seconds      1 player",
                                         22f, BuildKit.INK, TextAlignmentOptions.Center, true);
            BuildKit.Stretch(pillText.rectTransform, 8f, 4f, 8f, 4f);

            // --- illustration ---------------------------------------------------
            Image illustration = BuildKit.NewSprite(root, "Illustration",
                                                 BuildKit.Spr("UI/illustration_menu.png"), Color.white,
                                                 940f, 210f, 880f, 749f);
            illustration.gameObject.AddComponent<SimpleFloat>();
            BuildKit.WireFloat(illustration.GetComponent<SimpleFloat>(), "amplitude", 10f);

            // --- menu buttons ---------------------------------------------------
            RectTransform menu = BuildKit.NewRect("MenuButtons", root);
            BuildKit.Stretch(menu);
            MainMenuController controller = camObj.AddComponent<MainMenuController>();

            Primary(menu, "Play", 116f, 420f, 420f, 92f, controller.OnPlayClicked, 34f);
            Secondary(menu, "How to Play", 116f, 536f, 420f, 92f, controller.OnHowToPlayClicked, 30f);
            Secondary(menu, "Settings", 116f, 652f, 420f, 92f, controller.OnSettingsClicked, 30f);
            Secondary(menu, "About", 116f, 768f, 420f, 92f, controller.OnAboutClicked, 30f);

            // --- footer ---------------------------------------------------------
            var footer = BuildKit.NewLabelAt(root, "SdgLine",
                "UN SDG 12 ?Responsible Consumption and Production", 24f, BuildKit.GREEN,
                116f, 906f, 1100f, 36f, TextAlignmentOptions.Left, true);
            var disclaimer = BuildKit.NewLabelAt(root, "Disclaimer",
                "Recycling rules may vary by location. Always follow your local recycling guidelines.",
                20f, BuildKit.INK_LIGHT, 116f, 948f, 1300f, 34f, TextAlignmentOptions.Left);
            var version = BuildKit.NewLabelAt(root, "Version",
                "BTPR2033 Multimedia Design    Unity 6", 18f, BuildKit.GREY,
                1400f, 1010f, 420f, 30f, TextAlignmentOptions.Right);

            // --- panels ---------------------------------------------------------
            GameObject chapterPanel = BuildChapterPanel(root, controller, out TMP_Text c1Best, out TMP_Text classicBest);
            GameObject howTo = BuildHowToPlayPanel(root, controller);
            GameObject settings = BuildSettingsPanel(root, "SettingsPanel", 900f, 660f, controller.OnBackClicked);
            GameObject about = BuildAboutPanel(root, controller);

            BuildKit.Wire(controller, "chapterPanel", chapterPanel);
            BuildKit.Wire(controller, "chapter1BestText", c1Best);
            BuildKit.Wire(controller, "classicBestText", classicBest);
            BuildKit.Wire(controller, "howToPlayPanel", howTo);
            BuildKit.Wire(controller, "settingsPanel", settings);
            BuildKit.Wire(controller, "aboutPanel", about);
            BuildKit.Wire(controller, "menuButtonsRoot", menu.gameObject);

            BuildAudio(camObj, true);
            SaveScene(scene, "MainMenu");
        }

        private static GameObject BuildChapterPanel(Transform root, MainMenuController controller,
                                                    out TMP_Text chapter1Best, out TMP_Text classicBest)
        {
            GameObject panel = DimLayer(root, "ChapterPanel");
            RectTransform card = PanelCard(panel, "Card", 1200f, 820f);

            BuildKit.NewLabelAt(card, "Title", "CHOOSE YOUR SHIFT", 52f, BuildKit.GREEN, 70f, 40f, 1060f, 70f,
                                TextAlignmentOptions.Left, true);
            BuildKit.NewLabelAt(card, "Subtitle",
                "The truck arrives in 60 seconds. Which shift will you take?",
                24f, BuildKit.INK_LIGHT, 70f, 110f, 1060f, 36f, TextAlignmentOptions.Left);

            // Shift 1 - conveyor belt
            Primary(card, "Shift 1  -  Morning Shift (Conveyor Belt)", 70f, 180f, 760f, 96f,
                    controller.OnChapter1Clicked, 28f);
            chapter1Best = BuildKit.NewLabelAt(card, "Chapter1Best", "", 22f, BuildKit.GREEN,
                                               850f, 208f, 300f, 40f, TextAlignmentOptions.Left, true);

            // Shift 2 / 3 - playable
            Secondary(card, "Shift 2  -  Rainy Afternoon (Rinse & Rain)", 70f, 310f, 760f, 96f,
                      controller.OnChapter2Clicked, 26f);
            Secondary(card, "Shift 3  -  Night Shift (Blackout & Repair)", 70f, 440f, 760f, 96f,
                      controller.OnChapter3Clicked, 26f);

            // Classic shift - the original quiz
            Secondary(card, "Classic Shift  -  Original Quiz", 70f, 570f, 760f, 96f,
                      controller.OnClassicClicked, 28f);
            classicBest = BuildKit.NewLabelAt(card, "ClassicBest", "", 22f, BuildKit.GREEN,
                                              850f, 598f, 300f, 40f, TextAlignmentOptions.Left, true);

            Primary(card, "Back", 900f, 710f, 230f, 68f, controller.OnBackClicked, 26f);

            panel.SetActive(false);
            return panel;
        }

        private static GameObject BuildHowToPlayPanel(Transform root, MainMenuController controller)
        {
            GameObject panel = DimLayer(root, "HowToPlayPanel");
            RectTransform card = PanelCard(panel, "Card", 1150f, 780f);

            BuildKit.NewLabelAt(card, "Title", "HOW TO PLAY", 52f, BuildKit.GREEN, 60f, 40f, 1030f, 70f,
                             TextAlignmentOptions.Left, true);

            string body =
                "<b>Goal</b>\n" +
                "Sort 10 waste items into the right bin before the 60 second timer runs out.\n\n" +
                "<b>How to play</b>\n" +
                "1. Look at the item in the middle of the screen.\n" +
                "2. Click the bin you think it belongs to: Paper & Cardboard, Plastic, Metal, Glass or General Waste.\n" +
                "3. A correct answer gives +10 points. A wrong answer costs 5 points (the score never goes below 0).\n" +
                "4. Reach 70 points or more to win the challenge.\n\n" +
                "<b>Good to know</b>\n" +
                "Empty and rinse bottles and cans when you can ?clean recycling is worth much more.\n" +
                "Used tissues and food scraps are not dry recycling, so they belong in general waste.";

            var bodyText = BuildKit.NewLabelAt(card, "Body", body, 24f, BuildKit.INK, 60f, 120f, 1030f, 500f,
                                            TextAlignmentOptions.TopLeft);
            bodyText.lineSpacing = 8f;

            var note = BuildKit.NewLabelAt(card, "Note",
                "\"Recycling rules may vary by location. Always follow your local recycling guidelines.\"",
                20f, BuildKit.INK_LIGHT, 60f, 626f, 1030f, 40f, TextAlignmentOptions.Left);

            Primary(card, "Got it", 870f, 680f, 220f, 68f, controller.OnBackClicked, 26f);
            panel.SetActive(false);
            return panel;
        }

        private static GameObject BuildAboutPanel(Transform root, MainMenuController controller)
        {
            GameObject panel = DimLayer(root, "AboutPanel");
            RectTransform card = PanelCard(panel, "Card", 1150f, 820f);

            BuildKit.NewLabelAt(card, "Title", "ABOUT THIS GAME", 52f, BuildKit.GREEN, 60f, 40f, 1030f, 70f,
                             TextAlignmentOptions.Left, true);

            string body =
                "<b>Sort It Right: Recycling Challenge</b>\n" +
                "A short 2D educational sorting game about everyday household waste, built in Unity 6 for BTPR2033 Multimedia Design.\n\n" +
                "<b>Why this game exists</b>\n" +
                "A 2025 study of household waste separation in Greater Kuala Lumpur (Chen, Nath & Lechner, 2025) reported that " +
                "65% of respondents were unaware of the current waste separation policy, while 93% said they would separate waste " +
                "at home if the right facilities existed. The missing piece is everyday practice ?which is exactly what this game offers.\n\n" +
                "<b>SDG 12.5</b>\n" +
                "\"By 2030, substantially reduce waste generation through prevention, reduction, recycling and reuse.\"\n\n" +
                "<b>Team roles</b>\n" +
                "Member A ?Game logic, JSON data, question flow\n" +
                "Member B ?GUI and HUD, scenes and navigation\n" +
                "Member C ?Audio, video and settings\n\n" +
                "<b>Built with</b> Unity 6  C#  TextMeshPro  AudioMixer  VideoPlayer";

            var bodyText = BuildKit.NewLabelAt(card, "Body", body, 22f, BuildKit.INK, 60f, 120f, 1030f, 560f,
                                            TextAlignmentOptions.TopLeft);
            bodyText.lineSpacing = 7f;

            var note = BuildKit.NewLabelAt(card, "Note",
                "All art, music, sound effects and the introduction video were created for this project.",
                18f, BuildKit.INK_LIGHT, 60f, 690f, 1030f, 34f, TextAlignmentOptions.Left);

            Primary(card, "Back", 870f, 720f, 220f, 68f, controller.OnBackClicked, 26f);
            panel.SetActive(false);
            return panel;
        }

        /// <summary>Reusable settings panel (used by MainMenu and by the Pause menu).</summary>
        private static GameObject BuildSettingsPanel(Transform root, string name, float w, float h,
                                                     UnityAction onBack)
        {
            GameObject panel = DimLayer(root, name);
            RectTransform card = PanelCard(panel, "Card", w, h);

            BuildKit.NewLabelAt(card, "Title", "SETTINGS", 48f, BuildKit.GREEN, 60f, 40f, w - 120f, 64f,
                             TextAlignmentOptions.Left, true);

            var subtitle = BuildKit.NewLabelAt(card, "Subtitle", "Audio is adjusted instantly while you drag.",
                                            20f, BuildKit.INK_LIGHT, 60f, 100f, w - 120f, 34f,
                                            TextAlignmentOptions.Left);

            float y = 160f;
            Slider music = BuildSettingRow(card, "Music", "Music Volume", y, w, out TMP_Text musicValue);
            Slider sfx = BuildSettingRow(card, "Sfx", "Sound Effects", y + 110f, w, out TMP_Text sfxValue);
            Slider master = BuildSettingRow(card, "Master", "Master Volume", y + 220f, w, out TMP_Text masterValue);

            var hint = BuildKit.NewLabelAt(card, "Hint",
                "Volume is saved with PlayerPrefs and restored the next time you play.",
                18f, BuildKit.GREY, 60f, y + 320f, w - 120f, 34f, TextAlignmentOptions.Left);

            Button reset = Ghost(card, "Reset to defaults", 60f, h - 130f, 280f, 64f, null, 22f);
            Button back = Primary(card, "Back", w - 280f, h - 130f, 220f, 64f, onBack, 26f);

            SettingsPanelUI ui = panel.AddComponent<SettingsPanelUI>();
            BuildKit.Wire(ui, "musicSlider", music);
            BuildKit.Wire(ui, "sfxSlider", sfx);
            BuildKit.Wire(ui, "masterSlider", master);
            BuildKit.Wire(ui, "musicValueLabel", musicValue);
            BuildKit.Wire(ui, "sfxValueLabel", sfxValue);
            BuildKit.Wire(ui, "masterValueLabel", masterValue);
            BuildKit.Wire(ui, "backButton", back);
            BuildKit.Wire(ui, "resetButton", reset);
            BuildKit.Wire(ui, "panelRoot", panel);

            panel.SetActive(false);
            return panel;
        }

        private static Slider BuildSettingRow(RectTransform card, string prefix, string label, float y,
                                              float cardWidth, out TMP_Text valueLabel)
        {
            var caption = BuildKit.NewLabelAt(card, prefix + "Label", label, 26f, BuildKit.INK,
                                           60f, y, 400f, 38f, TextAlignmentOptions.Left, true);
            Slider slider = BuildKit.NewSlider(card, prefix + "Slider", 60f, y + 42f, cardWidth - 300f,
                                            BuildKit.GREEN);
            valueLabel = BuildKit.NewLabelAt(card, prefix + "Value", "70%", 24f, BuildKit.GREEN,
                                          cardWidth - 200f, y + 42f, 140f, 48f,
                                          TextAlignmentOptions.Right, true);
            return slider;
        }

        // =============================================================== TUTORIAL
        public static void BuildTutorial()
        {
            Scene scene = NewScene();
            GameObject camObj = BuildRoot("Tutorial", BuildKit.BG, null);
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform root = canvas.transform;

            Background(root, "bg_game.png");

            Image card = BuildKit.NewImage(root, "RulesCard", BuildKit.Spr("UI/ui_card_9s.png"),
                                        Color.white, Image.Type.Sliced, true);
            BuildKit.Place(card.rectTransform, 160f, 96f, 1600f, 740f);
            BuildKit.AddShadow(card, new Color(0.10f, 0.20f, 0.14f, 0.22f), new Vector2(0f, -8f));
            RectTransform cardRect = card.rectTransform;

            BuildKit.NewLabelAt(cardRect, "Title", "HOW TO PLAY", 56f, BuildKit.GREEN, 60f, 44f, 900f, 72f,
                             TextAlignmentOptions.Left, true);
            BuildKit.NewLabelAt(cardRect, "Subtitle", "One click per item. Ten items. Sixty seconds.",
                             28f, BuildKit.INK_LIGHT, 60f, 118f, 1400f, 40f, TextAlignmentOptions.Left);

            BuildRuleRow(cardRect, "timer", "Icons/icon_timer.png", "60 seconds countdown for 10 questions.", 200f);
            BuildRuleRow(cardRect, "star", "Icons/icon_star.png", "Correct answer: +10 points.", 290f);
            BuildRuleRow(cardRect, "cross", "Icons/icon_cross.png", "Wrong answer: -5 points (the score never goes below 0).", 380f);
            BuildRuleRow(cardRect, "check", "Icons/icon_check.png", "Reach 70 points or more to win the challenge.", 470f);

            Image divider = BuildKit.NewImage(cardRect, "Divider", null, new Color(0.82f, 0.88f, 0.82f, 1f));
            BuildKit.Place(divider.rectTransform, 60f, 566f, 1480f, 2f);

            var disclaimer = BuildKit.NewLabelAt(cardRect, "Disclaimer",
                "\"Recycling rules may vary by location. Always follow your local recycling guidelines.\"",
                22f, BuildKit.INK_LIGHT, 60f, 590f, 1480f, 70f, TextAlignmentOptions.Left);
            disclaimer.lineSpacing = 6f;

            TutorialController controller = camObj.AddComponent<TutorialController>();
            Primary(root, "Start Game", 600f, 880f, 340f, 88f, controller.OnStartGame, 32f);
            Secondary(root, "Watch Introduction", 160f, 880f, 420f, 88f, controller.OnWatchIntroduction, 26f);
            Ghost(root, "Back", 960f, 880f, 200f, 88f, controller.OnBackToMenu, 24f);

            // ---------------- video panel -------------------------------------
            GameObject videoPanel = DimLayer(root, "VideoPanel");
            RectTransform videoCard = PanelCard(videoPanel, "Card", 1520f, 900f);

            BuildKit.NewLabelAt(videoCard, "Title", "INTRODUCTION", 40f, BuildKit.GREEN, 100f, 28f, 900f, 56f,
                             TextAlignmentOptions.Left, true);
            var vsub = BuildKit.NewLabelAt(videoCard, "Subtitle",
                "A 15 second look at why sorting waste matters.", 20f, BuildKit.INK_LIGHT,
                100f, 76f, 900f, 34f, TextAlignmentOptions.Left);

            RectTransform screenRect = BuildKit.NewRect("Screen", videoCard);
            BuildKit.Place(screenRect, 100f, 120f, 1320f, 742f);
            RawImage raw = screenRect.gameObject.AddComponent<RawImage>();
            raw.color = new Color(0.12f, 0.16f, 0.14f, 1f);
            raw.raycastTarget = false;

            GameObject videoGo = new GameObject("VideoSystem", typeof(VideoPlayer));
            VideoPlayer player = videoGo.GetComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>(BuildKit.RenderTexturePath);
            VideoController video = videoGo.AddComponent<VideoController>();

            Button play = Secondary(videoCard, "Play", 100f, 876f, 160f, 60f, null, 24f);
            Button pause = Secondary(videoCard, "Pause", 276f, 876f, 160f, 60f, null, 24f);
            Button resume = Secondary(videoCard, "Resume", 452f, 876f, 170f, 60f, null, 24f);
            Button skip = Secondary(videoCard, "Skip", 638f, 876f, 160f, 60f, null, 24f);
            Button startNow = Primary(videoCard, "Start Game", 1200f, 876f, 220f, 60f, null, 24f);

            Button closeX = BuildKit.IconButton(videoCard, "Close", BtnSprite("btn_secondary_9s.png"),
                                                BuildKit.Spr("Icons/icon_cross.png"), 1420f, 24f, 60f,
                                                Color.white, null);
            UnityEventTools.AddPersistentListener(closeX.onClick, new UnityAction(controller.OnCloseVideo));
            UnityEventTools.AddPersistentListener(startNow.onClick, new UnityAction(controller.OnStartGame));

            BuildKit.Wire(video, "screen", raw);
            BuildKit.Wire(video, "videoPlayer", player);
            BuildKit.Wire(video, "playButton", play);
            BuildKit.Wire(video, "pauseButton", pause);
            BuildKit.Wire(video, "resumeButton", resume);
            BuildKit.Wire(video, "skipButton", skip);
            BuildKit.Wire(video, "startGameHint", startNow.gameObject);

            BuildKit.Wire(controller, "rulesPanel", card.gameObject);
            BuildKit.Wire(controller, "videoPanel", videoPanel);
            BuildKit.Wire(controller, "videoController", video);

            videoPanel.SetActive(false);

            // ---------------- story dialogue panel -------------------------------
            GameObject dialoguePanel = DimLayer(root, "DialoguePanel");
            RectTransform dlgCard = PanelCard(dialoguePanel, "Card", 1560f, 760f);

            Image portrait = BuildKit.NewSprite(dlgCard, "Portrait", BuildKit.Spr("UI/portrait_ahmad.png"),
                                                Color.white, 80f, 150f, 420f, 420f);
            var speaker = BuildKit.NewLabelAt(dlgCard, "Speaker", "Uncle Ahmad", 40f, BuildKit.GREEN,
                                              540f, 70f, 900f, 60f, TextAlignmentOptions.Left, true);
            var body = BuildKit.NewLabelAt(dlgCard, "Body", "...", 30f, BuildKit.INK,
                                           540f, 150f, 900f, 420f, TextAlignmentOptions.TopLeft);
            body.lineSpacing = 10f;
            Button nextBtn = Primary(dlgCard, "Next", 1160f, 640f, 260f, 76f, null, 30f);
            Button skipBtn = Ghost(dlgCard, "Skip", 880f, 640f, 220f, 76f, null, 26f);

            StoryController story = camObj.AddComponent<StoryController>();
            BuildKit.Wire(story, "dialoguePanel", dialoguePanel);
            BuildKit.Wire(story, "portrait", portrait);
            BuildKit.Wire(story, "speakerText", speaker);
            BuildKit.Wire(story, "bodyText", body);
            BuildKit.Wire(story, "nextButton", nextBtn);
            BuildKit.Wire(story, "skipButton", skipBtn);
            BuildKit.Wire(story, "ahmadSprite", BuildKit.Spr("UI/portrait_ahmad.png"));
            BuildKit.Wire(story, "r3cySprite", BuildKit.Spr("UI/portrait_r3cy.png"));
            BuildKit.Wire(story, "tutorialController", controller);
            dialoguePanel.SetActive(false);

            BuildAudio(camObj, true);
            SaveScene(scene, "Tutorial");
        }

        private static void BuildRuleRow(RectTransform card, string id, string iconPath, string text, float y)
        {
            Image icon = BuildKit.NewSprite(card, id + "Icon", BuildKit.Spr(iconPath), Color.white,
                                         62f, y, 56f, 56f);
            var label = BuildKit.NewLabelAt(card, id + "Text", text, 30f, BuildKit.INK, 140f, y - 2f, 1400f, 60f,
                                        TextAlignmentOptions.Left);
        }

        // ============================================================== GAMEPLAY
        public static void BuildGameScene()
        {
            Scene scene = NewScene();
            GameObject camObj = BuildRoot("GameScene", BuildKit.BG, null);
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform root = canvas.transform;

            Background(root, "bg_game.png");

            // conveyor belt strip (shown only in the conveyor shift)
            Image belt = BuildKit.NewSprite(root, "Belt", BuildKit.Spr("UI/belt_strip.png"), Color.white,
                                            0f, 660f, 1920f, 120f, false);

            // rain layer (shown only in Shift 2 - Rainy Afternoon)
            RectTransform rain = BuildKit.NewRect("Rain", root);
            BuildKit.Stretch(rain);
            RainEffect2D rainFx = rain.gameObject.AddComponent<RainEffect2D>();
            BuildKit.Wire(rainFx, "dropSprite", BuildKit.Spr("UI/raindrop.png"));
            rain.gameObject.SetActive(false);

            // ---------------- top HUD -----------------------------------------
            var level = BuildKit.NewLabelAt(root, "LevelLabel", "RECYCLING CHALLENGE", 28f, BuildKit.GREEN,
                                         80f, 32f, 520f, 44f, TextAlignmentOptions.Left, true);
            level.characterSpacing = 6f;

            Image questionPill = BuildKit.NewImage(root, "QuestionPill", BuildKit.Spr("UI/ui_chip_9s.png"),
                                                Color.white, Image.Type.Sliced, false);
            BuildKit.Place(questionPill.rectTransform, 700f, 30f, 340f, 58f);
            var questionText = BuildKit.NewLabel(questionPill.transform, "Text", "Question 1 / 10", 25f,
                                              BuildKit.INK, TextAlignmentOptions.Center, true);
            BuildKit.Stretch(questionText.rectTransform, 8f, 4f, 8f, 4f);

            Image timerChip = BuildKit.NewImage(root, "TimerChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                             Color.white, Image.Type.Sliced, false);
            BuildKit.Place(timerChip.rectTransform, 1250f, 26f, 240f, 66f);
            BuildKit.NewSprite(timerChip.transform, "Icon", BuildKit.Spr("Icons/icon_timer.png"), Color.white,
                            12f, 14f, 38f, 38f);
            var timerText = BuildKit.NewLabelAt(timerChip.transform, "Text", "60s", 30f, BuildKit.GREEN,
                                             54f, 10f, 150f, 46f, TextAlignmentOptions.Left, true);

            Image scoreChip = BuildKit.NewImage(root, "ScoreChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                             Color.white, Image.Type.Sliced, false);
            BuildKit.Place(scoreChip.rectTransform, 1508f, 26f, 210f, 66f);
            BuildKit.NewSprite(scoreChip.transform, "Icon", BuildKit.Spr("Icons/icon_star.png"), BuildKit.YELLOW,
                            12f, 14f, 38f, 38f);
            var scoreText = BuildKit.NewLabelAt(scoreChip.transform, "Text", "0", 30f, BuildKit.INK,
                                             54f, 10f, 140f, 46f, TextAlignmentOptions.Left, true);

            // ---------------- correct / wrong counters -------------------------
            Image correctChip = BuildKit.NewImage(root, "CorrectChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                               Color.white, Image.Type.Sliced, false);
            BuildKit.Place(correctChip.rectTransform, 80f, 104f, 170f, 54f);
            BuildKit.NewSprite(correctChip.transform, "Icon", BuildKit.Spr("Icons/icon_check.png"), Color.white,
                            10f, 10f, 34f, 34f);
            var correctText = BuildKit.NewLabelAt(correctChip.transform, "Text", "0", 26f, BuildKit.GREEN,
                                                50f, 6f, 100f, 42f, TextAlignmentOptions.Left, true);

            Image wrongChip = BuildKit.NewImage(root, "WrongChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                             Color.white, Image.Type.Sliced, false);
            BuildKit.Place(wrongChip.rectTransform, 266f, 104f, 170f, 54f);
            BuildKit.NewSprite(wrongChip.transform, "Icon", BuildKit.Spr("Icons/icon_cross.png"), Color.white,
                            10f, 10f, 34f, 34f);
            var wrongText = BuildKit.NewLabelAt(wrongChip.transform, "Text", "0", 26f, BuildKit.RED,
                                             50f, 6f, 100f, 42f, TextAlignmentOptions.Left, true);

            // ---------------- combo + contamination ----------------------------
            var comboText = BuildKit.NewLabelAt(root, "ComboText", "", 30f, BuildKit.ORANGE,
                                                80f, 162f, 420f, 46f, TextAlignmentOptions.Left, true);

            Image contChip = BuildKit.NewImage(root, "ContaminationChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                               Color.white, Image.Type.Sliced, false);
            BuildKit.Place(contChip.rectTransform, 470f, 104f, 340f, 54f);
            BuildKit.NewLabelAt(contChip.transform, "Label", "Contamination", 18f, BuildKit.INK_LIGHT,
                                14f, 6f, 150f, 40f, TextAlignmentOptions.Left, true);
            Image barBg = BuildKit.NewImage(contChip.transform, "BarBg", null, new Color(0.86f, 0.90f, 0.86f, 1f));
            BuildKit.Place(barBg.rectTransform, 168f, 20f, 110f, 14f);
            Image contFill = BuildKit.NewImage(contChip.transform, "BarFill", null, BuildKit.GREEN);
            BuildKit.Place(contFill.rectTransform, 168f, 20f, 110f, 14f);
            contFill.type = Image.Type.Filled;
            contFill.fillMethod = Image.FillMethod.Horizontal;
            contFill.fillOrigin = 0;
            contFill.fillAmount = 0f;
            var contText = BuildKit.NewLabelAt(contChip.transform, "Value", "0%", 18f, BuildKit.INK,
                                               286f, 6f, 50f, 40f, TextAlignmentOptions.Left, true);

            // ---------------- item card ----------------------------------------
            GameObject itemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFactory.ItemDisplayPath);
            GameObject itemGo = (GameObject)PrefabUtility.InstantiatePrefab(itemPrefab, root);
            RectTransform itemRect = (RectTransform)itemGo.transform;
            BuildKit.Place(itemRect, 560f, 150f, 800f, 560f);

            Image itemImage = itemGo.transform.Find("ItemImage").GetComponent<Image>();
            var itemName = itemGo.transform.Find("ItemName").GetComponent<TextMeshProUGUI>();
            var itemPrompt = itemGo.transform.Find("Prompt").GetComponent<TextMeshProUGUI>();
            var itemDesc = itemGo.transform.Find("Description").GetComponent<TextMeshProUGUI>();
            CanvasGroup itemGroup = itemGo.GetComponent<CanvasGroup>();

            // Rinse button (Shift 2): shown only when the current item is dirty
            Button rinseBtn = BuildKit.NewButton(itemGo.transform, "RinseButton", "RINSE", 280f, 486f, 240f, 64f,
                                                 BtnSprite("btn_primary_9s.png"), BuildKit.BLUE, Color.white, 26f, null);
            rinseBtn.gameObject.SetActive(false);

            // ---------------- feedback ------------------------------------------
            GameObject feedbackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFactory.FeedbackPanelPath);
            GameObject feedbackGo = (GameObject)PrefabUtility.InstantiatePrefab(feedbackPrefab, root);
            RectTransform feedbackRect = (RectTransform)feedbackGo.transform;
            BuildKit.PlaceCentered(feedbackRect, 960f, 792f, 640f, 112f);

            Image feedbackBadge = feedbackGo.transform.Find("Badge").GetComponent<Image>();
            var feedbackTitle = feedbackGo.transform.Find("FeedbackTitle").GetComponent<TextMeshProUGUI>();
            var feedbackDetail = feedbackGo.transform.Find("FeedbackDetail").GetComponent<TextMeshProUGUI>();
            CanvasGroup feedbackGroup = feedbackGo.GetComponent<CanvasGroup>();

            // ---------------- bin buttons ---------------------------------------
            GameObject binPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFactory.BinButtonPath);
            WasteCategory[] order =
            {
                WasteCategory.Paper, WasteCategory.Plastic, WasteCategory.Metal,
                WasteCategory.Glass, WasteCategory.General
            };
            string[] binSprites = { "paper", "plastic", "metal", "glass", "general" };
            RecyclingBinButton[] bins = new RecyclingBinButton[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                GameObject binGo = (GameObject)PrefabUtility.InstantiatePrefab(binPrefab, root);
                RectTransform binRect = (RectTransform)binGo.transform;
                // Buttons were 300x170 before usability testing; testers said they were hard to hit
                // quickly, so they are now 10% larger with more breathing room.
                BuildKit.Place(binRect, 100f + i * 344f, 856f, 330f, 184f);

                RecyclingBinButton bin = binGo.GetComponent<RecyclingBinButton>();
                bin.Configure(order[i], BuildKit.Spr("Bins/bin_" + binSprites[i] + ".png"),
                              BuildKit.CategoryColor(order[i]));
                EditorUtility.SetDirty(bin);
                bins[i] = bin;
            }

            // ---------------- pause button --------------------------------------
            PauseMenuController pause = camObj.AddComponent<PauseMenuController>();
            Button pauseBtn = BuildKit.IconButton(root, "PauseButton", BtnSprite("btn_secondary_9s.png"),
                                BuildKit.Spr("Icons/icon_pause.png"), 1770f, 24f, 74f, Color.white,
                                null);
            UnityEventTools.AddPersistentListener(pauseBtn.onClick, new UnityAction(pause.Pause));

            // ---------------- night overlay (Shift 3) ---------------------------
            RectTransform night = BuildKit.NewRect("NightOverlay", root);
            BuildKit.Stretch(night);
            Image spot = BuildKit.NewImage(night, "Spotlight", BuildKit.Spr("UI/night_spotlight.png"), Color.white,
                                           Image.Type.Simple, false);
            RectTransform spotRt = spot.rectTransform;
            spotRt.anchorMin = spotRt.anchorMax = new Vector2(0.5f, 0.5f);
            spotRt.pivot = new Vector2(0.5f, 0.5f);
            spotRt.sizeDelta = new Vector2(3600f, 3600f);
            spotRt.anchoredPosition = Vector2.zero;
            NightOverlay2D nightFx = night.gameObject.AddComponent<NightOverlay2D>();
            BuildKit.Wire(nightFx, "spotlight", spotRt);
            night.gameObject.SetActive(false);

            // ---------------- repair mini-game (Shift 3) ------------------------
            RectTransform repairRoot = BuildKit.NewRect("RepairMiniGame", root);
            BuildKit.Stretch(repairRoot);
            Image repairCard = BuildKit.NewImage(repairRoot, "RepairPanel", BuildKit.Spr("UI/ui_card_9s.png"),
                                                 Color.white, Image.Type.Sliced, true);
            BuildKit.Place(repairCard.rectTransform, 500f, 230f, 920f, 230f);
            BuildKit.NewLabelAt(repairCard.rectTransform, "Title", "REPAIR THE BELT!", 34f, BuildKit.RED,
                                0f, 18f, 920f, 48f, TextAlignmentOptions.Center, true);
            var repairCount = BuildKit.NewLabelAt(repairCard.rectTransform, "Countdown", "5s", 28f, BuildKit.INK,
                                                  760f, 22f, 120f, 40f, TextAlignmentOptions.Right, true);
            Button[] spots = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                spots[i] = BuildKit.NewButton(repairCard.rectTransform, "Spot" + i, "FIX", 70f + i * 270f, 90f,
                                              240f, 100f, BtnSprite("btn_primary_9s.png"), BuildKit.AMBER,
                                              Color.white, 30f, null);
            }
            RepairMiniGame repair = repairRoot.gameObject.AddComponent<RepairMiniGame>();
            BuildKit.Wire(repair, "panel", repairCard.gameObject);
            BuildKit.WireArray(repair, "spots", spots.Cast<Object>().ToList());
            BuildKit.Wire(repair, "countdownText", repairCount);
            repairCard.gameObject.SetActive(false);

            // ---------------- overlay panels ------------------------------------
            GameObject pausePanel = BuildPausePanel(root, pause, out GameObject pauseButtons, out GameObject pauseSettings);

            GameObject loading = DimLayer(root, "LoadingPanel");
            var loadingText = BuildKit.NewLabelAt(loading.transform, "Text", "Loading waste items...", 34f,
                                               BuildKit.WHITE, 0f, 480f, BuildKit.W, 60f);
            loadingText.alignment = TextAlignmentOptions.Center;

            GameObject errorPanel = DimLayer(root, "ErrorPanel");
            RectTransform errorCard = PanelCard(errorPanel, "Card", 900f, 380f);
            BuildKit.NewLabelAt(errorCard, "Title", "DATA ERROR", 40f, BuildKit.RED, 50f, 40f, 800f, 60f,
                             TextAlignmentOptions.Left, true);
            var errorText = BuildKit.NewLabelAt(errorCard, "Message", "...", 22f, BuildKit.INK, 50f, 120f, 800f, 140f,
                                             TextAlignmentOptions.TopLeft);
            Button backToMenu = Primary(errorCard, "Main Menu", 620f, 280f, 230f, 64f, pause.MainMenu, 24f);
            errorPanel.SetActive(false);

            // ---------------- managers ------------------------------------------
            GameObject systems = new GameObject("GameSystems");
            DataManager data = systems.AddComponent<DataManager>();
            QuestionManager questions = systems.AddComponent<QuestionManager>();
            GameTimer timer = systems.AddComponent<GameTimer>();
            GameManager manager = systems.AddComponent<GameManager>();
            AudioManager audio = BuildAudio(systems, false);
            SpriteLibrary library = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(BuildKit.SpriteLibraryPath);

            UIManager ui = systems.AddComponent<UIManager>();
            BuildKit.Wire(ui, "scoreText", scoreText);
            BuildKit.Wire(ui, "timerText", timerText);
            BuildKit.Wire(ui, "questionText", questionText);
            BuildKit.Wire(ui, "correctText", correctText);
            BuildKit.Wire(ui, "wrongText", wrongText);
            BuildKit.Wire(ui, "itemImage", itemImage);
            BuildKit.Wire(ui, "itemNameText", itemName);
            BuildKit.Wire(ui, "itemDescriptionText", itemDesc);
            BuildKit.Wire(ui, "itemGroup", itemGroup);
            BuildKit.Wire(ui, "itemImageRect", itemImage.rectTransform);
            BuildKit.Wire(ui, "feedbackPanel", feedbackGo);
            BuildKit.Wire(ui, "feedbackGroup", feedbackGroup);
            BuildKit.Wire(ui, "feedbackBadge", feedbackBadge);
            BuildKit.Wire(ui, "feedbackTitle", feedbackTitle);
            BuildKit.Wire(ui, "feedbackDetail", feedbackDetail);
            BuildKit.Wire(ui, "okIcon", BuildKit.Spr("Icons/icon_check_white.png"));
            BuildKit.Wire(ui, "failIcon", BuildKit.Spr("Icons/icon_cross_white.png"));
            BuildKit.Wire(ui, "pausePanel", pausePanel);
            BuildKit.Wire(ui, "loadingPanel", loading);
            BuildKit.Wire(ui, "errorPanel", errorPanel);
            BuildKit.Wire(ui, "errorText", errorText);
            BuildKit.Wire(ui, "chapterText", level);
            BuildKit.Wire(ui, "comboText", comboText);
            BuildKit.Wire(ui, "contaminationFill", contFill);
            BuildKit.Wire(ui, "contaminationText", contText);
            BuildKit.Wire(ui, "beltImage", belt.gameObject);
            BuildKit.Wire(ui, "rainObject", rain.gameObject);
            BuildKit.Wire(ui, "nightObject", night.gameObject);
            BuildKit.Wire(ui, "rinseButton", rinseBtn.gameObject);
            BuildKit.Wire(ui, "itemCardRect", itemRect);

            BuildKit.Wire(manager, "dataManager", data);
            BuildKit.Wire(manager, "questionManager", questions);
            BuildKit.Wire(manager, "gameTimer", timer);
            BuildKit.Wire(manager, "ui", ui);
            BuildKit.Wire(manager, "audioManager", audio);
            BuildKit.Wire(manager, "itemSprites", library);
            BuildKit.Wire(manager, "repairGame", repair);
            BuildKit.WireArray(manager, "binButtons", bins.Cast<Object>().ToList());
            BuildKit.WireFloat(manager, "feedbackSeconds", 1.25f);
            UnityEventTools.AddPersistentListener(rinseBtn.onClick, new UnityAction(manager.OnRinseClicked));

            BuildKit.WireFloat(timer, "startingTime", GameSession.StartingTime);

            BuildKit.Wire(pause, "pausePanel", pausePanel);
            BuildKit.Wire(pause, "pauseButtonsRoot", pauseButtons);
            BuildKit.Wire(pause, "settingsPanel", pauseSettings);

            SaveScene(scene, "GameScene");
        }

        private static GameObject BuildPausePanel(Transform root, PauseMenuController pause,
                                                  out GameObject buttonsRoot, out GameObject settingsPanel)
        {
            GameObject panel = DimLayer(root, "PausePanel");
            RectTransform card = PanelCard(panel, "Card", 880f, 660f);

            BuildKit.NewLabelAt(card, "Title", "PAUSED", 54f, BuildKit.GREEN, 0f, 44f, 880f, 76f,
                             TextAlignmentOptions.Center, true);
            BuildKit.NewLabelAt(card, "Subtitle", "The timer is stopped while this menu is open.",
                             22f, BuildKit.INK_LIGHT, 0f, 118f, 880f, 36f, TextAlignmentOptions.Center);

            RectTransform group = BuildKit.NewRect("PauseButtons", card);
            BuildKit.Stretch(group);
            buttonsRoot = group.gameObject;

            Primary(group, "Resume", 200f, 180f, 480f, 84f, pause.Resume, 30f);
            Secondary(group, "Restart", 200f, 286f, 480f, 84f, pause.Restart, 30f);
            Secondary(group, "Settings", 200f, 392f, 480f, 84f, pause.OpenSettings, 30f);
            Secondary(group, "Main Menu", 200f, 498f, 480f, 84f, pause.MainMenu, 30f);

            settingsPanel = BuildSettingsPanel(root, "PauseSettingsPanel", 900f, 660f, pause.CloseSettings);
            panel.SetActive(false);
            return panel;
        }

        // =============================================================== RESULT
        public static void BuildResultScene()
        {
            Scene scene = NewScene();
            GameObject camObj = BuildRoot("ResultScene", BuildKit.BG, null);
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform root = canvas.transform;

            Image background = Background(root, "bg_result_win.png");

            Image card = BuildKit.NewImage(root, "ResultCard", BuildKit.Spr("UI/ui_card_9s.png"),
                                        Color.white, Image.Type.Sliced, true);
            BuildKit.Place(card.rectTransform, 460f, 80f, 1000f, 760f);
            BuildKit.AddShadow(card, new Color(0.10f, 0.20f, 0.14f, 0.25f), new Vector2(0f, -8f));
            RectTransform c = card.rectTransform;

            Image illustration = BuildKit.NewSprite(c, "Illustration",
                                                 BuildKit.Spr("UI/illustration_win.png"), Color.white,
                                                 380f, 30f, 240f, 240f);

            RectTransform starRow = BuildKit.NewRect("StarRow", c);
            BuildKit.Place(starRow, 400f, 276f, 200f, 34f);
            for (int i = 0; i < 3; i++)
            {
                BuildKit.NewSprite(starRow, "Star" + i, BuildKit.Spr("Icons/icon_star.png"), BuildKit.YELLOW,
                                62f + i * 38f, i == 1 ? 0f : 6f, 30f, 30f);
            }

            var title = BuildKit.NewLabelAt(c, "Title", "YOU WIN!", 76f, BuildKit.GREEN, 0f, 302f, 1000f, 86f,
                                         TextAlignmentOptions.Center, true);
            var subtitle = BuildKit.NewLabelAt(c, "Subtitle", "Great Job!", 30f, BuildKit.INK,
                                            0f, 388f, 1000f, 40f, TextAlignmentOptions.Center);

            Image accent = BuildKit.NewImage(c, "AccentBar", BuildKit.Spr("UI/ui_badge_9s.png"),
                                          BuildKit.GREEN, Image.Type.Sliced, false);
            BuildKit.Place(accent.rectTransform, 400f, 438f, 200f, 8f);

            BuildKit.NewLabelAt(c, "ScoreCaption", "FINAL SCORE", 20f, BuildKit.GREY, 0f, 458f, 1000f, 26f,
                             TextAlignmentOptions.Center, true);
            var scoreValue = BuildKit.NewLabelAt(c, "ScoreValue", "0 / 100", 58f, BuildKit.INK, 0f, 486f, 1000f, 76f,
                                              TextAlignmentOptions.Center, true);

            // correct / wrong summary chips
            Image correctChip = BuildKit.NewImage(c, "CorrectChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                               Color.white, Image.Type.Sliced, false);
            BuildKit.Place(correctChip.rectTransform, 250f, 578f, 230f, 96f);
            BuildKit.NewSprite(correctChip.transform, "Icon", BuildKit.Spr("Icons/icon_check.png"), Color.white,
                            18f, 28f, 40f, 40f);
            var correctValue = BuildKit.NewLabelAt(correctChip.transform, "Value", "0", 38f, BuildKit.GREEN,
                                                70f, 14f, 120f, 46f, TextAlignmentOptions.Left, true);
            BuildKit.NewLabelAt(correctChip.transform, "Caption", "CORRECT", 15f, BuildKit.INK_LIGHT,
                             70f, 60f, 140f, 24f, TextAlignmentOptions.Left, true);

            Image wrongChip = BuildKit.NewImage(c, "WrongChip", BuildKit.Spr("UI/ui_chip_9s.png"),
                                             Color.white, Image.Type.Sliced, false);
            BuildKit.Place(wrongChip.rectTransform, 520f, 578f, 230f, 96f);
            BuildKit.NewSprite(wrongChip.transform, "Icon", BuildKit.Spr("Icons/icon_cross.png"), Color.white,
                            18f, 28f, 40f, 40f);
            var wrongValue = BuildKit.NewLabelAt(wrongChip.transform, "Value", "0", 38f, BuildKit.RED,
                                              70f, 14f, 120f, 46f, TextAlignmentOptions.Left, true);
            BuildKit.NewLabelAt(wrongChip.transform, "Caption", "WRONG", 15f, BuildKit.INK_LIGHT,
                             70f, 60f, 140f, 24f, TextAlignmentOptions.Left, true);

            var message = BuildKit.NewLabelAt(c, "Message", "", 21f, BuildKit.INK_LIGHT, 80f, 690f, 840f, 56f,
                                           TextAlignmentOptions.Center);
            message.lineSpacing = 4f;

            ResultController controller = camObj.AddComponent<ResultController>();
            Button again = Primary(root, "Play Again", 600f, 880f, 340f, 88f, controller.OnPlayAgain, 30f);
            Secondary(root, "Main Menu", 970f, 880f, 300f, 88f, controller.OnMainMenu, 26f);

            BuildKit.Wire(controller, "titleText", title);
            BuildKit.Wire(controller, "subtitleText", subtitle);
            BuildKit.Wire(controller, "scoreText", scoreValue);
            BuildKit.Wire(controller, "correctText", correctValue);
            BuildKit.Wire(controller, "wrongText", wrongValue);
            BuildKit.Wire(controller, "messageText", message);
            BuildKit.Wire(controller, "illustration", illustration);
            BuildKit.Wire(controller, "background", background);
            BuildKit.Wire(controller, "accentBar", accent);
            BuildKit.Wire(controller, "starRow", starRow.gameObject);
            BuildKit.Wire(controller, "winIllustration", BuildKit.Spr("UI/illustration_win.png"));
            BuildKit.Wire(controller, "loseIllustration", BuildKit.Spr("UI/illustration_gameover.png"));
            BuildKit.Wire(controller, "winBackground", BuildKit.Spr("Backgrounds/bg_result_win.png"));
            BuildKit.Wire(controller, "loseBackground", BuildKit.Spr("Backgrounds/bg_result_lose.png"));
            BuildKit.Wire(controller, "playAgainLabel", again.GetComponentInChildren<TextMeshProUGUI>());

            BuildAudio(camObj, true);
            SaveScene(scene, "ResultScene");
        }

        // ================================================================ audio
        private static AudioManager BuildAudio(GameObject host, bool menuMusic)
        {
            AudioManager audio = host.AddComponent<AudioManager>();

            AudioSource music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.7f;

            AudioSource sfx = host.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.loop = false;

            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(BuildKit.MixerPath);
            AudioMixerGroup musicGroup = null;
            AudioMixerGroup sfxGroup = null;
            if (mixer != null)
            {
                musicGroup = mixer.FindMatchingGroups("Music").FirstOrDefault();
                sfxGroup = mixer.FindMatchingGroups("SFX").FirstOrDefault();
            }

            BuildKit.Wire(audio, "mixer", mixer);
            BuildKit.Wire(audio, "musicGroup", musicGroup);
            BuildKit.Wire(audio, "sfxGroup", sfxGroup);
            BuildKit.Wire(audio, "musicSource", music);
            BuildKit.Wire(audio, "sfxSource", sfx);
            BuildKit.Wire(audio, "menuMusic", LoadClip("Music/menu_music.wav"));
            BuildKit.Wire(audio, "gameMusic", LoadClip("Music/game_music.wav"));
            BuildKit.Wire(audio, "clickSfx", LoadClip("SFX/sfx_click.wav"));
            BuildKit.Wire(audio, "correctSfx", LoadClip("SFX/sfx_correct.wav"));
            BuildKit.Wire(audio, "wrongSfx", LoadClip("SFX/sfx_wrong.wav"));
            BuildKit.Wire(audio, "winSfx", LoadClip("SFX/sfx_win.wav"));
            BuildKit.Wire(audio, "gameOverSfx", LoadClip("SFX/sfx_gameover.wav"));
            BuildKit.Wire(audio, "countdownSfx", LoadClip("SFX/sfx_countdown.wav"));
            return audio;
        }

        private static AudioClip LoadClip(string relative)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(BuildKit.AudioRoot + "/" + relative);
        }

        // ======================================================== build list ---
        public static void SetupBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BuildKit.ScenesRoot + "/MainMenu.unity", true),
                new EditorBuildSettingsScene(BuildKit.ScenesRoot + "/Tutorial.unity", true),
                new EditorBuildSettingsScene(BuildKit.ScenesRoot + "/GameScene.unity", true),
                new EditorBuildSettingsScene(BuildKit.ScenesRoot + "/ResultScene.unity", true),
            };
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[SceneFactory] Build settings updated with " + scenes.Count + " scenes.");
        }
    }
}

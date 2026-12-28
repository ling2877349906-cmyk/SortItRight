using TMPro;
using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Main menu buttons and the pop-up panels (Choose Your Shift, How to Play, Settings, About).
    /// Every button wired here does something - no dead clicks.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject chapterPanel;
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject aboutPanel;

        [Header("Buttons")]
        [SerializeField] private GameObject menuButtonsRoot;

        [Header("Best stars")]
        [SerializeField] private TMP_Text chapter1BestText;
        [SerializeField] private TMP_Text classicBestText;

        void Start()
        {
            CloseAllPanels();
            RefreshBestStars();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }

        private void RefreshBestStars()
        {
            if (chapter1BestText != null)
            {
                int s = PlayerPrefs.GetInt("Stars_1", 0);
                chapter1BestText.text = s > 0 ? "Best: " + s + " / 3 stars" : "";
            }
            if (classicBestText != null)
            {
                int s = PlayerPrefs.GetInt("Stars_2", 0);
                classicBestText.text = s > 0 ? "Best: " + s + " / 3 stars" : "";
            }
        }

        // ------------------------------------------------------------ Play ----
        public void OnPlayClicked()
        {
            if (chapterPanel != null) OpenPanel(chapterPanel);
            else SceneNavigation.LoadTutorial();
        }

        public void OnChapter1Clicked()
        {
            StartChapter(GameMode.Conveyor, 1, "SHIFT 1 - MORNING SHIFT");
        }

        public void OnClassicClicked()
        {
            StartChapter(GameMode.Classic, 2, "CLASSIC SHIFT");
        }

        public void OnChapter2Clicked()
        {
            StartChapter(GameMode.Rainy, 3, "SHIFT 2 - RAINY AFTERNOON");
        }

        public void OnChapter3Clicked()
        {
            StartChapter(GameMode.Night, 4, "SHIFT 3 - NIGHT SHIFT");
        }

        private void StartChapter(GameMode mode, int chapter, string title)
        {
            GameSession.Mode = mode;
            GameSession.Chapter = chapter;
            GameSession.ChapterTitle = title;
            SceneNavigation.LoadTutorial();
        }

        // ---------------------------------------------------------- Panels ----
        public void OnHowToPlayClicked() { OpenPanel(howToPlayPanel); }
        public void OnSettingsClicked() { OpenPanel(settingsPanel); }
        public void OnAboutClicked() { OpenPanel(aboutPanel); }

        public void CloseAllPanels()
        {
            if (chapterPanel != null) chapterPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            if (menuButtonsRoot != null) menuButtonsRoot.SetActive(true);
        }

        private void OpenPanel(GameObject panel)
        {
            if (panel == null) return;
            CloseAllPanels();
            panel.SetActive(true);
            if (menuButtonsRoot != null) menuButtonsRoot.SetActive(false);
        }

        public void OnBackClicked()
        {
            CloseAllPanels();
        }

        public void OnQuitClicked()
        {
            SceneNavigation.Quit();
        }
    }
}

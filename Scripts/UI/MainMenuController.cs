using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Main menu buttons and the three pop-up panels (How to Play, Settings, About).
    /// Every button wired here does something - no dead clicks.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject aboutPanel;

        [Header("Buttons")]
        [SerializeField] private GameObject menuButtonsRoot;

        void Start()
        {
            CloseAllPanels();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }

        // ------------------------------------------------------------ Play ----
        public void OnPlayClicked()
        {
            SceneNavigation.LoadTutorial();
        }

        // ---------------------------------------------------------- Panels ----
        public void OnHowToPlayClicked() { OpenPanel(howToPlayPanel); }
        public void OnSettingsClicked() { OpenPanel(settingsPanel); }
        public void OnAboutClicked() { OpenPanel(aboutPanel); }

        public void CloseAllPanels()
        {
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

        // Closing from a "Back" button that lives inside a panel.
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

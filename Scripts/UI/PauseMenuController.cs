using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Pause menu inside GameScene (implemented as a UI panel, as allowed by the specification).
    /// Resume / Restart / Settings / Main Menu, plus ESC as a shortcut.
    /// While the menu is open the game is frozen (Time.timeScale = 0), so the timer stops and
    /// answers cannot be submitted.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject pauseButtonsRoot;
        [SerializeField] private GameObject settingsPanel;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsOpen && settingsPanel != null && settingsPanel.activeSelf)
                {
                    CloseSettings();
                    return;
                }
                Toggle();
            }
        }

        public bool IsOpen => pausePanel != null && pausePanel.activeSelf;

        public void Toggle()
        {
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.State == GameManager.GameState.Paused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (GameManager.Instance == null) return;
            CloseSettings();
            GameManager.Instance.PauseGame();
            if (pauseButtonsRoot != null) pauseButtonsRoot.SetActive(true);
        }

        public void Resume()
        {
            if (GameManager.Instance == null) return;
            CloseSettings();
            GameManager.Instance.ResumeGame();
        }

        public void Restart()
        {
            CloseSettings();
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
            else SceneNavigation.LoadGameScene();
        }

        public void OpenSettings()
        {
            if (pauseButtonsRoot != null) pauseButtonsRoot.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (pauseButtonsRoot != null) pauseButtonsRoot.SetActive(true);
        }

        public void MainMenu()
        {
            CloseSettings();
            if (GameManager.Instance != null) GameManager.Instance.GoToMainMenu();
            else SceneNavigation.LoadMainMenu();
        }
    }
}

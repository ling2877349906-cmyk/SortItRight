using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Tutorial scene: the story dialogue plays first (StoryController), then this screen shows
    /// the rules. The player can always press Start Game right away.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject rulesPanel;
        [SerializeField] private GameObject videoPanel;

        [Header("Video")]
        [SerializeField] private VideoController videoController;

        void Start()
        {
            bool hasStory = FindAnyObjectByType<StoryController>() != null;
            if (rulesPanel != null) rulesPanel.SetActive(!hasStory);
            if (videoPanel != null) videoPanel.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }

        public void HideRules()
        {
            if (rulesPanel != null) rulesPanel.SetActive(false);
        }

        public void ShowRules()
        {
            if (rulesPanel != null) rulesPanel.SetActive(true);
        }

        public void OnWatchIntroduction()
        {
            if (videoPanel != null) videoPanel.SetActive(true);
            if (rulesPanel != null) rulesPanel.SetActive(false);
            if (videoController != null)
            {
                videoController.PrepareVideo();
                videoController.PlayVideo();
            }
        }

        public void OnCloseVideo()
        {
            if (videoPanel != null) videoPanel.SetActive(false);
            if (rulesPanel != null) rulesPanel.SetActive(true);
        }

        public void OnStartGame()
        {
            SceneNavigation.LoadGameScene();
        }

        public void OnBackToMenu()
        {
            SceneNavigation.LoadMainMenu();
        }
    }
}

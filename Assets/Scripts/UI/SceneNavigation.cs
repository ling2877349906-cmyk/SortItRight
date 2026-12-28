using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItRight
{
    /// <summary>
    /// Thin wrapper around SceneManager so scene names live in one place
    /// and a paused game (Time.timeScale = 0) is always resumed before switching.
    /// </summary>
    public static class SceneNavigation
    {
        public const string MainMenu = "MainMenu";
        public const string Tutorial = "Tutorial";
        public const string GameScene = "GameScene";
        public const string ResultScene = "ResultScene";

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;                    // never carry a frozen frame into a new scene
            SceneManager.LoadScene(sceneName);
        }

        public static void LoadMainMenu() { Load(MainMenu); }
        public static void LoadTutorial() { Load(Tutorial); }
        public static void LoadGameScene() { Load(GameScene); }
        public static void LoadResultScene() { Load(ResultScene); }

        public static void Quit()
        {
#if UNITY_WEBGL
            // Application.Quit does nothing inside a browser tab, so just go back to the menu.
            Load(MainMenu);
#else
            Application.Quit();
#endif
        }
    }
}

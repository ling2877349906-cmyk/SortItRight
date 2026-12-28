using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Opens the main menu, adds the DemoDirector to the open scene (not saved) and enters play
    /// mode. The director stops the editor by itself after the result screen.
    ///
    /// Batch: -recordDemo -executeMethod SortItRight.EditorTools.RecordDemoVideo.Run
    /// </summary>
    public static class RecordDemoVideo
    {
        public static void Run()
        {
            string frames = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/demo_frames"));
            Directory.CreateDirectory(frames);
            foreach (string f in Directory.GetFiles(frames, "*.png")) File.Delete(f);

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            GameObject go = new GameObject("DemoDirector");
            go.AddComponent<SortItRight.DemoDirector>();

            Debug.Log("[RecordDemoVideo] entering play mode; frames -> " + frames);
            EditorApplication.isPlaying = true;
        }
    }
}

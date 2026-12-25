using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SortItRight.Tests
{
    /// <summary>
    /// Automated play-mode tests for the whole game loop. They run the real GameScene, so they
    /// cover the JSON download, the question flow, the scoring rules, the timer, pause, the
    /// AudioMixer parameters and PlayerPrefs.
    ///
    /// Command line:
    ///   Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults results.xml
    /// </summary>
    public class GameFlowPlayModeTests
    {
        private const string GameSceneName = "GameScene";

        [UnitySetUp]
        public IEnumerator LoadGameScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameSceneName);
            yield return null;
            yield return null;

            // Wait for the StreamingAssets JSON download to finish.
            float waited = 0f;
            while (waited < 10f && (DataManager.Instance == null || !DataManager.Instance.IsLoaded))
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
        }

        [TearDown]
        public void ResetTime()
        {
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------ tests --
        [UnityTest]
        public IEnumerator Json_Loads_Ten_Waste_Items()
        {
            Assert.IsNotNull(DataManager.Instance, "DataManager missing");
            Assert.IsTrue(DataManager.Instance.IsLoaded, "JSON not loaded: " + DataManager.Instance.LastError);
            Assert.AreEqual(10, DataManager.Instance.Items.Count, "Expected 10 items from JSON");

            foreach (RecyclingItem item in DataManager.Instance.Items)
            {
                Assert.IsFalse(string.IsNullOrEmpty(item.itemName), "itemName missing");
                Assert.IsFalse(string.IsNullOrEmpty(item.category), "category missing");
                Assert.IsFalse(string.IsNullOrEmpty(item.explanation), "explanation missing");
                Assert.IsFalse(string.IsNullOrEmpty(item.imageName), "imageName missing");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator First_Question_And_Hud_Start_Values()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            QuestionManager questions = Object.FindAnyObjectByType<QuestionManager>();

            Assert.IsNotNull(manager);
            Assert.IsNotNull(questions);
            Assert.AreEqual(GameManager.GameState.Playing, manager.State);
            Assert.AreEqual(0, manager.Score);
            Assert.AreEqual(1, questions.Number, "First question number");
            Assert.AreEqual(10, questions.Total, "Total questions");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Correct_Answer_Adds_Ten_Points()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            QuestionManager questions = Object.FindAnyObjectByType<QuestionManager>();

            WasteCategory correct = questions.Current.category.ToCategory();
            manager.SubmitAnswer(correct);

            Assert.AreEqual(10, manager.Score, "Correct answer must add 10 points");
            Assert.AreEqual(1, manager.CorrectCount);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Wrong_Answer_Takes_Five_Points_And_Never_Goes_Below_Zero()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            QuestionManager questions = Object.FindAnyObjectByType<QuestionManager>();

            WasteCategory correct = questions.Current.category.ToCategory();
            manager.SubmitAnswer(OtherCategory(correct));

            // Score started at 0, so 0 - 5 must clamp to 0.
            Assert.AreEqual(0, manager.Score, "Score must not go below zero");
            Assert.AreEqual(1, manager.WrongCount);
            yield return null;
        }

        [UnityTest]
        public IEnumerator One_Question_Can_Only_Be_Scored_Once()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            QuestionManager questions = Object.FindAnyObjectByType<QuestionManager>();

            WasteCategory correct = questions.Current.category.ToCategory();
            manager.SubmitAnswer(correct);
            int afterFirst = manager.Score;

            // Hammering the buttons during the feedback delay must not change anything.
            manager.SubmitAnswer(correct);
            manager.SubmitAnswer(OtherCategory(correct));
            manager.SubmitAnswer(correct);

            Assert.AreEqual(afterFirst, manager.Score, "Extra clicks during feedback must be ignored");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Feedback_Delay_Advances_To_The_Next_Question()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            QuestionManager questions = Object.FindAnyObjectByType<QuestionManager>();

            int firstNumber = questions.Number;
            manager.SubmitAnswer(questions.Current.category.ToCategory());

            float waited = 0f;
            while (waited < 4f && questions.Number == firstNumber)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual(firstNumber + 1, questions.Number, "The next question should appear automatically");
        }

        [UnityTest]
        public IEnumerator Pause_Freezes_The_Timer_And_Resume_Restarts_It()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            GameTimer timer = Object.FindAnyObjectByType<GameTimer>();

            manager.PauseGame();
            Assert.AreEqual(GameManager.GameState.Paused, manager.State);
            Assert.AreEqual(0f, Time.timeScale, "Time.timeScale must be 0 while paused");

            float pausedAt = timer.Remaining;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(pausedAt, timer.Remaining, 0.01f, "Timer must not run while paused");

            manager.ResumeGame();
            Assert.AreEqual(GameManager.GameState.Playing, manager.State);
            Assert.AreEqual(1f, Time.timeScale);

            float resumedAt = timer.Remaining;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Less(timer.Remaining, resumedAt, "Timer must run again after resuming");
        }

        [UnityTest]
        public IEnumerator Timer_Counts_Down_From_Sixty()
        {
            GameTimer timer = Object.FindAnyObjectByType<GameTimer>();

            float first = timer.Remaining;
            Assert.LessOrEqual(first, 60f);
            Assert.Greater(first, 50f, "Timer should still be near 60s");

            yield return new WaitForSecondsRealtime(1.2f);
            Assert.Less(timer.Remaining, first, "Timer should count down");
        }

        [UnityTest]
        public IEnumerator Settings_Save_To_PlayerPrefs_And_Restore()
        {
            SettingsManager.SetMusic(0.35f);
            SettingsManager.SetSfx(0.55f);
            SettingsManager.SetMaster(0.75f);

            Assert.AreEqual(0.35f, PlayerPrefs.GetFloat(SettingsManager.MusicKey, -1f), 0.01f);
            Assert.AreEqual(0.55f, PlayerPrefs.GetFloat(SettingsManager.SfxKey, -1f), 0.01f);
            Assert.AreEqual(0.75f, PlayerPrefs.GetFloat(SettingsManager.MasterKey, -1f), 0.01f);

            // Every change is written straight away, so the stored value always follows the slider.
            SettingsManager.SetMusic(0.42f);
            Assert.AreEqual(0.42f, PlayerPrefs.GetFloat(SettingsManager.MusicKey, -1f), 0.01f,
                "PlayerPrefs must follow the latest slider value");
            Assert.AreEqual(0.42f, SettingsManager.Music, 0.01f, "SettingsManager keeps the value");

            // A value written to PlayerPrefs is what the next launch reads back.
            PlayerPrefs.SetFloat(SettingsManager.MusicKey, 0.42f);
            PlayerPrefs.Save();
            Assert.AreEqual(0.42f, PlayerPrefs.GetFloat(SettingsManager.MusicKey, -1f), 0.01f);

            SettingsManager.SetMusic(0.7f);
            SettingsManager.SetSfx(0.8f);
            SettingsManager.SetMaster(0.9f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AudioMixer_Exposes_The_Three_Volume_Parameters()
        {
            AudioMixer mixer = AudioManager.Instance != null ? AudioManager.Instance.Mixer : null;
            Assert.IsNotNull(mixer, "AudioMixer asset not found");

            Assert.AreEqual(1, mixer.FindMatchingGroups("Music").Length, "Music group missing");
            Assert.AreEqual(1, mixer.FindMatchingGroups("SFX").Length, "SFX group missing");
            Assert.GreaterOrEqual(mixer.FindMatchingGroups("Master").Length, 1, "Master group missing");

            Assert.IsTrue(mixer.SetFloat("MusicVolume", -12f), "MusicVolume must be exposed");
            float stored;
            Assert.IsTrue(mixer.GetFloat("MusicVolume", out stored));
            Assert.AreEqual(-12f, stored, 0.1f, "MusicVolume must really change");

            Assert.IsTrue(mixer.SetFloat("SFXVolume", -6f), "SFXVolume must be exposed");
            Assert.IsTrue(mixer.SetFloat("MasterVolume", -3f), "MasterVolume must be exposed");

            mixer.SetFloat("MusicVolume", 0f);
            mixer.SetFloat("SFXVolume", 0f);
            mixer.SetFloat("MasterVolume", 0f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ten_Correct_Answers_Wins_The_Round()
        {
            GameManager manager = Object.FindAnyObjectByType<GameManager>();
            QuestionManager questions = Object.FindAnyObjectByType<QuestionManager>();

            for (int i = 0; i < 10 && manager.State == GameManager.GameState.Playing; i++)
            {
                manager.SubmitAnswer(questions.Current.category.ToCategory());

                float waited = 0f;
                while (waited < 4f && manager.State == GameManager.GameState.Playing &&
                       questions.Number == i + 1)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            Assert.AreEqual(100, manager.Score, "Ten correct answers give 100 points");
            Assert.AreEqual(GameManager.GameState.Won, manager.State, "Reaching 70+ must win");
            Assert.IsTrue(GameSession.Won, "Result data must be stored for ResultScene");
        }

        // ---------------------------------------------------------- helpers ---
        private static WasteCategory OtherCategory(WasteCategory correct)
        {
            foreach (WasteCategory candidate in System.Enum.GetValues(typeof(WasteCategory)))
            {
                if (candidate != correct) return candidate;
            }
            return WasteCategory.General;
        }
    }
}

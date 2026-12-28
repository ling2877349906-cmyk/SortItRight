using System.Collections;
using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// The brain of the game scene.
    ///
    /// Core rules (unchanged from the original brief): 10 items, 60 seconds, +10 correct,
    /// -5 wrong (never below 0), win at 70 points.
    ///
    /// New story layer:
    ///  - Conveyor mode (Shift 1): the item card slides along a belt; if it falls off the end
    ///    before the player answers, it counts as a wrong answer.
    ///  - Combo: consecutive correct answers earn a bonus (+5 from the 3rd, +10 from the 6th).
    ///  - Contamination: wrong answers / missed items add 20; correct answers remove 5; at 100
    ///    the bag is spoiled and the round is lost.
    ///  - Stars (1-3) are saved in PlayerPrefs per chapter, together with the unlock flag.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum GameState { MainMenu, Tutorial, Playing, Paused, Won, Lost }

        public static GameManager Instance { get; private set; }

        [Header("Systems")]
        [SerializeField] private DataManager dataManager;
        [SerializeField] private QuestionManager questionManager;
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private UIManager ui;
        [SerializeField] private AudioManager audioManager;

        [Header("Content")]
        [SerializeField] private RecyclingBinButton[] binButtons;
        [SerializeField] private SpriteLibrary itemSprites;
        [SerializeField] private RepairMiniGame repairGame;

        [Header("Rules")]
        [SerializeField] private float feedbackSeconds = 1.25f;
        [SerializeField] private float beltSeconds = 12f;

        public GameState State { get; private set; } = GameState.Playing;
        public int Score { get; private set; }
        public int CorrectCount { get; private set; }
        public int WrongCount { get; private set; }

        private bool _acceptingInput;
        private bool _roundOver;
        private bool _needsRinse;
        private Coroutine _beltRoutine;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (gameTimer != null)
            {
                gameTimer.OnTick += HandleTimerTick;
                gameTimer.OnSecondPassed += HandleSecondPassed;
                gameTimer.OnTimeUp += HandleTimeUp;
            }
            StartCoroutine(StartRoundRoutine());
        }

        private IEnumerator StartRoundRoutine()
        {
            SetBinInteractable(false);
            if (ui != null)
            {
                ui.ShowPausePanel(false);
                ui.HideFeedback();
                ui.ShowLoading(true);
            }

            // 1) external data first - nothing else can work without it
            yield return StartCoroutine(dataManager.LoadRoutine());

            if (!dataManager.IsLoaded)
            {
                if (ui != null)
                {
                    ui.ShowLoading(false);
                    ui.ShowError(dataManager.LastError);
                }
                yield break;
            }

            // 2) build the question order
            dataManager.GiveItemsTo(questionManager);
            if (!questionManager.ShowFirst())
            {
                if (ui != null)
                {
                    ui.ShowLoading(false);
                    ui.ShowError("The item list is empty.");
                }
                yield break;
            }

            // 3) reset the round
            Score = 0;
            CorrectCount = 0;
            WrongCount = 0;
            _roundOver = false;
            GameSession.Combo = 0;
            GameSession.MaxCombo = 0;
            GameSession.Contamination = 0;
            GameSession.Stars = 0;
            GameSession.EndingText = "";

            if (ui != null)
            {
                ui.SetScore(Score);
                ui.SetCounts(CorrectCount, WrongCount);
                ui.SetCombo(0);
                ui.SetContamination(0);
                ui.SetChapterTitle(GameSession.ChapterTitle);
                ui.SetBeltVisible(GameSession.Mode == GameMode.Conveyor);
                ui.SetRainVisible(GameSession.Mode == GameMode.Rainy);
                ui.SetNightVisible(GameSession.Mode == GameMode.Night);
                ui.SetRinseVisible(false);
                ui.ResetItemCard();
                ui.ShowLoading(false);
            }
            if (audioManager != null) audioManager.PlayGameMusic();

            if (repairGame != null)
            {
                repairGame.OnResult -= HandleRepairResult;
                repairGame.OnResult += HandleRepairResult;
                if (GameSession.Mode == GameMode.Night) repairGame.StartGame();
                else repairGame.StopGame();
            }

            ShowCurrentQuestion();

            // 4) start the clock
            State = GameState.Playing;
            if (gameTimer != null) gameTimer.StartTimer(GameSession.StartingTime);
        }

        private void ShowCurrentQuestion()
        {
            RecyclingItem item = questionManager.Current;
            if (item == null) return;

            Sprite sprite = itemSprites != null ? itemSprites.Get(item.imageName) : null;
            if (ui != null)
            {
                ui.SetQuestionNumber(questionManager.Number, questionManager.Total);
                ui.ShowItem(item, sprite);
                ui.ResetItemCard();
            }
            _needsRinse = GameSession.Mode == GameMode.Rainy && item.dirty;
            if (ui != null) ui.SetRinseVisible(_needsRinse);
            SetBinInteractable(true);
            _acceptingInput = true;

            if (_beltRoutine != null) StopCoroutine(_beltRoutine);
            _beltRoutine = null;
            if (GameSession.Mode == GameMode.Conveyor)
                _beltRoutine = StartCoroutine(BeltRoutine());
        }

        // ------------------------------------------------------- conveyor -----
        private IEnumerator BeltRoutine()
        {
            float t = 0f;
            while (State == GameState.Playing && _acceptingInput && !_roundOver)
            {
                t += Time.deltaTime / Mathf.Max(1f, beltSeconds);
                if (ui != null) ui.SetItemCardX(Mathf.Lerp(UIManager.BeltStartX, UIManager.BeltEndX, t));
                if (t >= 1f)
                {
                    HandleBeltMissed();
                    yield break;
                }
                yield return null;
            }
        }

        private void HandleBeltMissed()
        {
            if (State != GameState.Playing || _roundOver) return;

            _acceptingInput = false;
            SetBinInteractable(false);
            questionManager.MarkAnswered();

            RecyclingItem item = questionManager.Current;
            WasteCategory correct = item != null ? item.category.ToCategory() : WasteCategory.General;

            WrongCount++;
            Score = Mathf.Max(0, Score - GameSession.PointsWrong);
            GameSession.Combo = 0;
            AddContamination(20);

            if (audioManager != null) audioManager.PlayWrong();
            if (ui != null)
            {
                ui.ShowFeedback(false, "Too slow! -" + GameSession.PointsWrong + " Points",
                    "It fell off the belt. It belongs in " + correct.DisplayName() + ".");
                ui.SetScore(Score);
                ui.SetCounts(CorrectCount, WrongCount);
                ui.SetCombo(0);
            }
            StartCoroutine(NextQuestionRoutine());
        }

        // ------------------------------------------------------- answers ------
        /// <summary>Called by RecyclingBinButton when the player clicks a bin.</summary>
        public void SubmitAnswer(WasteCategory choice)
        {
            if (State != GameState.Playing || _acceptingInput == false || _roundOver) return;

            RecyclingItem item = questionManager.Current;
            if (item == null) return;

            _acceptingInput = false;
            SetBinInteractable(false);
            questionManager.MarkAnswered();
            if (_beltRoutine != null)
            {
                StopCoroutine(_beltRoutine);
                _beltRoutine = null;
            }
            if (ui != null) ui.ResetItemCard();

            WasteCategory correct = item.category.ToCategory();
            bool isCorrect = choice == correct && !_needsRinse;
            if (_needsRinse)
            {
                if (ui != null) ui.SetRinseVisible(false);
            }

            if (isCorrect)
            {
                GameSession.Combo++;
                if (GameSession.Combo > GameSession.MaxCombo) GameSession.MaxCombo = GameSession.Combo;
                int bonus = GameSession.Combo >= 6 ? 10 : (GameSession.Combo >= 3 ? 5 : 0);
                Score = Mathf.Min(100, Score + GameSession.PointsCorrect + bonus);   // never above 100
                CorrectCount++;
                AddContamination(-5);
                if (audioManager != null) audioManager.PlayCorrect();
                if (ui != null)
                {
                    string title = "Correct! +" + (GameSession.PointsCorrect + bonus) + " Points";
                    if (bonus > 0) title += "   COMBO x" + GameSession.Combo;
                    ui.ShowFeedback(true, title, item.explanation);
                }
            }
            else
            {
                GameSession.Combo = 0;
                Score = Mathf.Max(0, Score - GameSession.PointsWrong);
                WrongCount++;
                AddContamination(20);
                if (audioManager != null) audioManager.PlayWrong();
                if (ui != null)
                {
                    string wrongDetail = "It belongs in " + correct.DisplayName() + ". " + item.explanation;
                    if (_needsRinse)
                        wrongDetail = "It still has mud on it! Press RINSE first, then sort it into " +
                                      correct.DisplayName() + ".";
                    ui.ShowFeedback(false, "Wrong Answer! -" + GameSession.PointsWrong + " Points", wrongDetail);
                }
            }

            if (ui != null)
            {
                ui.SetScore(Score);
                ui.SetCounts(CorrectCount, WrongCount);
                ui.SetCombo(GameSession.Combo);
            }

            StartCoroutine(NextQuestionRoutine());
        }

        private void AddContamination(int delta)
        {
            GameSession.Contamination = Mathf.Clamp(GameSession.Contamination + delta, 0, 100);
            if (ui != null) ui.SetContamination(GameSession.Contamination);
        }

        /// <summary>Shift 2: the Rinse button cleans a dirty item so it can be sorted.</summary>
        public void OnRinseClicked()
        {
            if (State != GameState.Playing || !_acceptingInput || !_needsRinse) return;
            _needsRinse = false;
            if (ui != null)
            {
                ui.SetRinseVisible(false);
                ui.ShowFeedback(true, "Rinsed!", "Clean and ready - now choose the right bin.");
            }
            if (audioManager != null) audioManager.PlayClick();
            StartCoroutine(HideFeedbackLater(1.0f));
        }

        private IEnumerator HideFeedbackLater(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (!_roundOver && State == GameState.Playing && _acceptingInput && ui != null)
                ui.HideFeedback();
        }

        /// <summary>Shift 3: result of the belt repair mini-game.</summary>
        private void HandleRepairResult(bool success)
        {
            if (_roundOver || State != GameState.Playing) return;
            if (success)
            {
                AddContamination(-10);
                if (ui != null) ui.ShowFeedback(true, "Belt repaired!", "Contamination -10%");
            }
            else
            {
                AddContamination(15);
                if (audioManager != null) audioManager.PlayWrong();
                if (ui != null) ui.ShowFeedback(false, "Belt jammed!", "Contamination +15%");
            }
            StartCoroutine(HideFeedbackLater(1.1f));
        }

        private IEnumerator NextQuestionRoutine()
        {
            yield return new WaitForSeconds(feedbackSeconds);

            if (_roundOver || State != GameState.Playing) yield break;

            if (ui != null) ui.HideFeedback();

            if (GameSession.Contamination >= 100)
            {
                EndRound(false, false);
                yield break;
            }

            if (questionManager.ShowNext())
            {
                ShowCurrentQuestion();
            }
            else
            {
                EndRound(Score >= GameSession.WinScore, false);
            }
        }

        private void HandleTimerTick(float remaining)
        {
            if (ui != null) ui.SetTimer(remaining);
        }

        private void HandleSecondPassed(int secondsLeft)
        {
            if (secondsLeft <= 5 && secondsLeft > 0 && audioManager != null)
                audioManager.PlayCountdown();
        }

        private void HandleTimeUp()
        {
            if (_roundOver) return;
            EndRound(Score >= GameSession.WinScore, true);
        }

        /// <summary>Finishes the round, stores the result and opens ResultScene.</summary>
        private void EndRound(bool won, bool timeExpired)
        {
            if (_roundOver) return;
            _roundOver = true;
            _acceptingInput = false;
            State = won ? GameState.Won : GameState.Lost;

            if (_beltRoutine != null)
            {
                StopCoroutine(_beltRoutine);
                _beltRoutine = null;
            }
            SetBinInteractable(false);
            if (gameTimer != null) gameTimer.StopTimer();
            if (repairGame != null) repairGame.StopGame();
            if (ui != null) ui.SetRinseVisible(false);

            int stars = 0;
            if (won) stars = Score >= 90 ? 3 : (Score >= 80 ? 2 : 1);

            GameSession.Score = Score;
            GameSession.CorrectCount = CorrectCount;
            GameSession.WrongCount = WrongCount;
            GameSession.QuestionsAnswered = Mathf.Max(questionManager.Number, CorrectCount + WrongCount);
            GameSession.Won = won;
            GameSession.TimeExpired = timeExpired;
            GameSession.TimeLeft = gameTimer != null ? gameTimer.Remaining : 0f;
            GameSession.Stars = stars;
            GameSession.EndingText = StoryController.GetEnding(GameSession.Chapter, won);
            if (string.IsNullOrEmpty(GameSession.EndingText))
                GameSession.EndingText = won ? "Great job!" : "Don't give up - try again!";

            // save best stars and unlock the next chapter
            string starKey = "Stars_" + GameSession.Chapter;
            int best = Mathf.Max(PlayerPrefs.GetInt(starKey, 0), stars);
            PlayerPrefs.SetInt(starKey, best);
            if (won) PlayerPrefs.SetInt("Unlocked_" + (GameSession.Chapter + 1), 1);
            PlayerPrefs.Save();

            if (audioManager != null)
            {
                if (won) audioManager.PlayWin();
                else audioManager.PlayGameOver();
            }
            if (ui != null) ui.HideFeedback();

            StartCoroutine(LoadResultRoutine());
        }

        private IEnumerator LoadResultRoutine()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            SceneNavigation.LoadResultScene();
        }

        // ----------------------------------------------------------- pause ----
        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            _acceptingInput = false;
            SetBinInteractable(false);
            Time.timeScale = 0f;
            if (ui != null) ui.ShowPausePanel(true);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            State = GameState.Playing;
            if (ui != null) ui.ShowPausePanel(false);
            if (gameTimer != null && gameTimer.HasTimeUp == false) _acceptingInput = true;
            SetBinInteractable(true);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneNavigation.LoadGameScene();
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneNavigation.LoadMainMenu();
        }

        private void SetBinInteractable(bool value)
        {
            if (binButtons == null) return;
            foreach (RecyclingBinButton bin in binButtons)
            {
                if (bin != null) bin.SetInteractable(value);
            }
        }
    }
}

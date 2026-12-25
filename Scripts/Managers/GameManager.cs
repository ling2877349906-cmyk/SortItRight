using System.Collections;
using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// The brain of the game scene.
    ///
    /// State machine: Playing -> Paused -> Playing, and Playing -> Won / Lost.
    /// It owns the score (correct +10, wrong -5, never below 0), drives the question flow,
    /// decides when the round is over and stores the result for ResultScene.
    ///
    /// It talks to the other systems through clear references instead of doing their work:
    ///   DataManager      - reads the JSON
    ///   QuestionManager  - order of questions
    ///   GameTimer        - 60s countdown
    ///   UIManager        - HUD and feedback
    ///   AudioManager     - music and sound effects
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

        [Header("Rules")]
        [SerializeField] private float feedbackSeconds = 1.25f;

        public GameState State { get; private set; } = GameState.Playing;
        public int Score { get; private set; }
        public int CorrectCount { get; private set; }
        public int WrongCount { get; private set; }

        private bool _acceptingInput;
        private bool _roundOver;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;   // a previous pause must not freeze a fresh scene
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

            // 3) reset the score and show the first question
            Score = 0;
            CorrectCount = 0;
            WrongCount = 0;
            _roundOver = false;

            if (ui != null)
            {
                ui.SetScore(Score);
                ui.SetCounts(CorrectCount, WrongCount);
                ui.ShowLoading(false);
            }
            if (audioManager != null) audioManager.PlayGameMusic();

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
            }
            SetBinInteractable(true);
            _acceptingInput = true;
        }

        /// <summary>Called by RecyclingBinButton when the player clicks a bin.</summary>
        public void SubmitAnswer(WasteCategory choice)
        {
            if (State != GameState.Playing || _acceptingInput == false || _roundOver) return;

            RecyclingItem item = questionManager.Current;
            if (item == null) return;

            _acceptingInput = false;
            SetBinInteractable(false);
            questionManager.MarkAnswered();

            WasteCategory correct = item.category.ToCategory();
            bool isCorrect = choice == correct;

            if (isCorrect)
            {
                Score += GameSession.PointsCorrect;
                CorrectCount++;
                if (audioManager != null) audioManager.PlayCorrect();
                if (ui != null)
                    ui.ShowFeedback(true, "Correct! +" + GameSession.PointsCorrect + " Points", item.explanation);
            }
            else
            {
                Score = Mathf.Max(0, Score - GameSession.PointsWrong);
                WrongCount++;
                if (audioManager != null) audioManager.PlayWrong();
                if (ui != null)
                    ui.ShowFeedback(false, "Wrong Answer! -" + GameSession.PointsWrong + " Points",
                        "It belongs in " + correct.DisplayName() + ". " + item.explanation);
            }

            if (ui != null)
            {
                ui.SetScore(Score);
                ui.SetCounts(CorrectCount, WrongCount);
            }

            StartCoroutine(NextQuestionRoutine());
        }

        private IEnumerator NextQuestionRoutine()
        {
            // Feedback stays up for ~1.25s; WaitForSeconds already respects pause
            // because Time.timeScale = 0 stops scaled time.
            yield return new WaitForSeconds(feedbackSeconds);

            if (_roundOver || State != GameState.Playing) yield break;

            if (ui != null) ui.HideFeedback();

            if (questionManager.ShowNext())
            {
                ShowCurrentQuestion();
            }
            else
            {
                // all questions answered -> win when the score is high enough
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

            SetBinInteractable(false);
            if (gameTimer != null) gameTimer.StopTimer();

            GameSession.Score = Score;
            GameSession.CorrectCount = CorrectCount;
            GameSession.WrongCount = WrongCount;
            GameSession.QuestionsAnswered = Mathf.Max(questionManager.Number, CorrectCount + WrongCount);
            GameSession.Won = won;
            GameSession.TimeExpired = timeExpired;
            GameSession.TimeLeft = gameTimer != null ? gameTimer.Remaining : 0f;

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
            // Realtime so the sound is not cut off and a pause cannot block the transition.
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

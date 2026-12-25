namespace SortItRight
{
    /// <summary>
    /// Static data passed between GameScene and ResultScene.
    /// A scene cannot hand a local variable to the next scene, so the final results of the
    /// round are stored here right before SceneManager.LoadScene("ResultScene") is called.
    /// </summary>
    public static class GameSession
    {
        public const int QuestionsPerRound = 10;
        public const int StartingTime = 60;
        public const int PointsCorrect = 10;
        public const int PointsWrong = 5;
        public const int WinScore = 70;

        public static int Score;
        public static int CorrectCount;
        public static int WrongCount;
        public static int QuestionsAnswered;
        public static bool Won;
        public static float TimeLeft;
        public static bool TimeExpired;

        public static void Reset()
        {
            Score = 0;
            CorrectCount = 0;
            WrongCount = 0;
            QuestionsAnswered = 0;
            Won = false;
            TimeLeft = StartingTime;
            TimeExpired = false;
        }
    }
}

namespace SortItRight
{
    public enum GameMode
    {
        Classic,     // original 10-question quiz
        Conveyor,    // Shift 1: items slide along a belt, sort before they fall off
        Rainy,       // Shift 2: dirty items must be rinsed first, rain is falling
        Night        // Shift 3: blackout flashlight + repair the belt
    }

    /// <summary>
    /// Static data passed between scenes (Tutorial -> GameScene -> ResultScene).
    /// The selected chapter/mode is set on the main menu and is NOT reset by Reset(), so
    /// "Play Again" keeps the player on the same shift.
    /// </summary>
    public static class GameSession
    {
        public const int QuestionsPerRound = 10;
        public const int StartingTime = 60;
        public const int PointsCorrect = 10;
        public const int PointsWrong = 5;
        public const int WinScore = 70;

        // ---- selected chapter (kept across Reset) ---------------------------
        public static GameMode Mode = GameMode.Classic;
        public static int Chapter = 2;                  // id in stories.json
        public static string ChapterTitle = "CLASSIC SHIFT";

        // ---- per-round state -------------------------------------------------
        public static int Score;
        public static int CorrectCount;
        public static int WrongCount;
        public static int QuestionsAnswered;
        public static bool Won;
        public static float TimeLeft;
        public static bool TimeExpired;

        // ---- new gameplay state ---------------------------------------------
        public static int Combo;
        public static int MaxCombo;
        public static int Contamination;   // 0..100
        public static int Stars;           // 0..3
        public static string EndingText = "";

        public static void Reset()
        {
            Score = 0;
            CorrectCount = 0;
            WrongCount = 0;
            QuestionsAnswered = 0;
            Won = false;
            TimeLeft = StartingTime;
            TimeExpired = false;
            Combo = 0;
            MaxCombo = 0;
            Contamination = 0;
            Stars = 0;
            EndingText = "";
        }
    }
}

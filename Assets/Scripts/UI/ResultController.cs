using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// ResultScene: shows YOU WIN or GAME OVER depending on GameSession, together with the score,
    /// the number of correct/wrong answers and a short encouraging or learning message.
    /// The whole card changes colour and illustration for the two outcomes.
    /// </summary>
    public class ResultController : MonoBehaviour
    {
        [Header("Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text correctText;
        [SerializeField] private TMP_Text wrongText;
        [SerializeField] private TMP_Text messageText;

        [Header("Visuals")]
        [SerializeField] private Image illustration;
        [SerializeField] private Image background;
        [SerializeField] private Image accentBar;
        [SerializeField] private GameObject starRow;

        [Header("Sprites")]
        [SerializeField] private Sprite winIllustration;
        [SerializeField] private Sprite loseIllustration;
        [SerializeField] private Sprite winBackground;
        [SerializeField] private Sprite loseBackground;

        [Header("Buttons")]
        [SerializeField] private TMP_Text playAgainLabel;

        [SerializeField] private Color winColor = new Color(0.18f, 0.49f, 0.20f);
        [SerializeField] private Color loseColor = new Color(0.90f, 0.22f, 0.21f);

        void Start()
        {
            bool won = GameSession.Won;
            Color accent = won ? winColor : loseColor;

            if (titleText != null)
            {
                titleText.text = won ? "YOU WIN!" : "GAME OVER";
                titleText.color = accent;
            }
            if (subtitleText != null)
                subtitleText.text = won ? "Great Job!" : "Don't Give Up!";
            if (scoreText != null)
                scoreText.text = GameSession.Score + " / 100";
            if (correctText != null)
                correctText.text = GameSession.CorrectCount.ToString();
            if (wrongText != null)
                wrongText.text = GameSession.WrongCount.ToString();
            if (messageText != null)
            {
                messageText.text = !string.IsNullOrEmpty(GameSession.EndingText)
                    ? GameSession.EndingText
                    : (won
                        ? "You know exactly which bin every item belongs to.\nKeep sorting at home - every clean bin makes recycling work better."
                        : "Recycling gets easier with practice.\nRemember: clean paper, plastic, metal and glass go in their own bins, and dirty items like used tissues or food scraps go to general waste.");
            }
            if (illustration != null)
                illustration.sprite = won ? winIllustration : loseIllustration;
            if (background != null)
                background.sprite = won ? winBackground : loseBackground;
            if (accentBar != null)
                accentBar.color = accent;
            if (starRow != null)
            {
                int stars = Mathf.Clamp(GameSession.Stars, 0, 3);
                starRow.SetActive(stars > 0);
                for (int i = 0; i < starRow.transform.childCount; i++)
                    starRow.transform.GetChild(i).gameObject.SetActive(i < stars);
            }
            if (playAgainLabel != null)
                playAgainLabel.text = won ? "Play Again" : "Try Again";

            if (AudioManager.Instance != null)
            {
                if (won) AudioManager.Instance.PlayWin();
                else AudioManager.Instance.PlayGameOver();
            }
        }

        public void OnPlayAgain()
        {
            GameSession.Reset();
            SceneNavigation.LoadGameScene();
        }

        public void OnMainMenu()
        {
            GameSession.Reset();
            SceneNavigation.LoadMainMenu();
        }
    }
}

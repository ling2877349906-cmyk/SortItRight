using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Everything the player can see inside GameScene: HUD texts, the item card, the feedback
    /// bubble and the pause/loading/error layers. GameManager only tells it *what* changed,
    /// this class decides *how* it looks (usability: visibility of system status).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private TMP_Text correctText;
        [SerializeField] private TMP_Text wrongText;

        [Header("Item card")]
        [SerializeField] private Image itemImage;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text itemDescriptionText;
        [SerializeField] private CanvasGroup itemGroup;
        [SerializeField] private RectTransform itemImageRect;

        [Header("Feedback")]
        [SerializeField] private GameObject feedbackPanel;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private Image feedbackBadge;
        [SerializeField] private TMP_Text feedbackTitle;
        [SerializeField] private TMP_Text feedbackDetail;
        [SerializeField] private Sprite okIcon;
        [SerializeField] private Sprite failIcon;

        [Header("Overlays")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject errorPanel;
        [SerializeField] private TMP_Text errorText;

        [Header("Colours")]
        [SerializeField] private Color normalTimeColor = new Color(0.18f, 0.49f, 0.20f);
        [SerializeField] private Color warningTimeColor = new Color(1f, 0.60f, 0f);
        [SerializeField] private Color dangerTimeColor = new Color(0.90f, 0.22f, 0.21f);
        [SerializeField] private Color correctColor = new Color(0.18f, 0.49f, 0.20f);
        [SerializeField] private Color wrongColor = new Color(0.90f, 0.22f, 0.21f);

        private Vector3 _itemBaseScale = Vector3.one;

        void Awake()
        {
            if (itemImageRect != null) _itemBaseScale = itemImageRect.localScale;
            if (feedbackPanel != null) feedbackPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (loadingPanel != null) loadingPanel.SetActive(true);
            if (errorPanel != null) errorPanel.SetActive(false);
        }

        // ------------------------------------------------------------- HUD ----
        public void SetScore(int score)
        {
            if (scoreText != null) scoreText.text = score.ToString();
        }

        public void SetTimer(float seconds)
        {
            if (timerText == null) return;
            int shown = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            timerText.text = shown + "s";
            timerText.color = shown <= 10 ? dangerTimeColor : (shown <= 20 ? warningTimeColor : normalTimeColor);
        }

        public void SetQuestionNumber(int number, int total)
        {
            if (questionText != null) questionText.text = "Question " + number + " / " + total;
        }

        public void SetCounts(int correct, int wrong)
        {
            if (correctText != null) correctText.text = correct.ToString();
            if (wrongText != null) wrongText.text = wrong.ToString();
        }

        // -------------------------------------------------------- item card ---
        public void ShowItem(RecyclingItem item, Sprite sprite)
        {
            if (item == null) return;
            if (itemImage != null)
            {
                itemImage.sprite = sprite;
                itemImage.enabled = sprite != null;
                itemImage.preserveAspect = true;
            }
            if (itemNameText != null) itemNameText.text = item.itemName;
            if (itemDescriptionText != null) itemDescriptionText.text = item.description;
            if (itemGroup != null) itemGroup.alpha = 1f;
            if (itemImageRect != null)
            {
                // small "pop" so the eye follows the new item
                itemImageRect.localScale = _itemBaseScale * 0.94f;
            }
        }

        void Update()
        {
            if (itemImageRect == null) return;
            Vector3 target = _itemBaseScale;
            if (!Mathf.Approximately(itemImageRect.localScale.x, target.x))
            {
                Vector3 s = Vector3.Lerp(itemImageRect.localScale, target, Time.unscaledDeltaTime * 10f);
                itemImageRect.localScale = s;
            }
        }

        // -------------------------------------------------------- feedback ----
        public void ShowFeedback(bool correct, string title, string detail)
        {
            if (feedbackPanel != null) feedbackPanel.SetActive(true);
            if (feedbackGroup != null) feedbackGroup.alpha = 1f;
            if (feedbackBadge != null) feedbackBadge.color = correct ? correctColor : wrongColor;
            if (feedbackTitle != null)
            {
                feedbackTitle.text = title;
                feedbackTitle.color = correct ? correctColor : wrongColor;
            }
            if (feedbackDetail != null) feedbackDetail.text = detail;
            if (feedbackBadge != null)
            {
                Image iconImage = feedbackBadge.transform.Find("FeedbackIcon")?.GetComponent<Image>();
                if (iconImage != null)
                {
                    iconImage.sprite = correct ? okIcon : failIcon;
                    iconImage.enabled = iconImage.sprite != null;
                }
            }
        }

        public void HideFeedback()
        {
            if (feedbackPanel != null) feedbackPanel.SetActive(false);
        }

        // -------------------------------------------------------- overlays ----
        public void ShowPausePanel(bool show)
        {
            if (pausePanel != null) pausePanel.SetActive(show);
        }

        public void ShowLoading(bool show)
        {
            if (loadingPanel != null) loadingPanel.SetActive(show);
        }

        /// <summary>Shown when recycling_items.json cannot be read, so the game never dies silently.</summary>
        public void ShowError(string message)
        {
            if (errorPanel != null) errorPanel.SetActive(true);
            if (errorText != null)
                errorText.text = "Something went wrong while loading the waste items.\n\n" + message;
        }
    }
}

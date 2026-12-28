using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Everything the player can see inside GameScene: HUD texts, the item card, the feedback
    /// bubble, the combo / contamination indicators and the pause/loading/error layers.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public const float BeltStartX = -880f;
        public const float BeltEndX = 1960f;

        [Header("HUD")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private TMP_Text correctText;
        [SerializeField] private TMP_Text wrongText;

        [Header("Story HUD")]
        [SerializeField] private TMP_Text chapterText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private Image contaminationFill;
        [SerializeField] private TMP_Text contaminationText;
        [SerializeField] private GameObject beltImage;
        [SerializeField] private GameObject rainObject;
        [SerializeField] private GameObject nightObject;
        [SerializeField] private GameObject rinseButton;

        [Header("Item card")]
        [SerializeField] private RectTransform itemCardRect;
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
        private Vector2 _cardBase;

        void Awake()
        {
            if (itemImageRect != null) _itemBaseScale = itemImageRect.localScale;
            if (itemCardRect != null) _cardBase = itemCardRect.anchoredPosition;
            if (feedbackPanel != null) feedbackPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (loadingPanel != null) loadingPanel.SetActive(true);
            if (errorPanel != null) errorPanel.SetActive(false);
            if (comboText != null) comboText.text = "";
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

        // ------------------------------------------------------- story HUD ----
        public void SetChapterTitle(string title)
        {
            if (chapterText != null) chapterText.text = title;
        }

        public void SetCombo(int combo)
        {
            if (comboText == null) return;
            comboText.text = combo >= 2 ? "COMBO x" + combo : "";
        }

        public void SetContamination(int value)
        {
            float k = Mathf.Clamp01(value / 100f);
            if (contaminationFill != null)
            {
                contaminationFill.fillAmount = k;
                contaminationFill.color = k < 0.5f ? Color.Lerp(new Color(0.18f, 0.49f, 0.20f), new Color(1f, 0.60f, 0f), k * 2f)
                                                      : Color.Lerp(new Color(1f, 0.60f, 0f), new Color(0.90f, 0.22f, 0.21f), (k - 0.5f) * 2f);
            }
            if (contaminationText != null) contaminationText.text = value + "%";
        }

        public void SetBeltVisible(bool visible)
        {
            if (beltImage != null) beltImage.SetActive(visible);
        }

        public void SetRainVisible(bool visible)
        {
            if (rainObject != null) rainObject.SetActive(visible);
        }

        public void SetNightVisible(bool visible)
        {
            if (nightObject != null) nightObject.SetActive(visible);
        }

        public void SetRinseVisible(bool visible)
        {
            if (rinseButton != null) rinseButton.SetActive(visible);
        }

        public void ResetItemCard()
        {
            if (itemCardRect != null) itemCardRect.anchoredPosition = _cardBase;
        }

        public void SetItemCardX(float x)
        {
            if (itemCardRect != null) itemCardRect.anchoredPosition = new Vector2(x, _cardBase.y);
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
            if (itemImageRect != null) itemImageRect.localScale = _itemBaseScale * 0.94f;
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

        public void ShowError(string message)
        {
            if (errorPanel != null) errorPanel.SetActive(true);
            if (errorText != null)
                errorText.text = "Something went wrong while loading the waste items.\n\n" + message;
        }
    }
}

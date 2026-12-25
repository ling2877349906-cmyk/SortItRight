using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// One of the five bin buttons at the bottom of GameScene.
    /// Responsibilities:
    ///  - report which bin the player clicked,
    ///  - hover / press feedback (scale animation + cursor feel),
    ///  - lock itself while the answer feedback is showing (usability: error prevention).
    /// </summary>
    public class RecyclingBinButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private WasteCategory category = WasteCategory.Paper;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform visual;
        [SerializeField] private Image badge;          // coloured circle behind the icon
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private CanvasGroup canvasGroup;

        private const float HoverScale = 1.06f;
        private const float PressScale = 0.96f;

        private float _scale = 1f;
        private bool _hover;
        private bool _pressed;

        public WasteCategory Category => category;
        public Button Button => button;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (visual == null) visual = transform as RectTransform;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

            if (button != null)
            {
                button.onClick.AddListener(OnClick);
                button.transition = Selectable.Transition.None; // we animate ourselves
            }
            _scale = visual != null ? visual.localScale.x : 1f;
        }

        /// <summary>Fills the button with data coming from the category (name, icon, colour).</summary>
        public void Configure(WasteCategory newCategory, Sprite binIcon, Color accent)
        {
            category = newCategory;
            if (label != null) label.text = newCategory.DisplayName();
            if (icon != null) icon.sprite = binIcon;
            if (badge != null) badge.color = accent;
        }

        private void OnClick()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.SubmitAnswer(category);
        }

        void OnDisable()
        {
            _hover = false;
            _pressed = false;
        }

        void Update()
        {
            float target = _pressed ? PressScale : (_hover ? HoverScale : 1f);
            if (Mathf.Approximately(_scale, target)) return;
            _scale = Mathf.Lerp(_scale, target, Time.unscaledDeltaTime * 14f);
            if (visual != null) visual.localScale = new Vector3(_scale, _scale, 1f);
        }

        public void OnPointerEnter(PointerEventData eventData) { _hover = true; }
        public void OnPointerExit(PointerEventData eventData) { _hover = false; _pressed = false; }

        /// <summary>Enables/disables clicking and dims the button while the feedback is on screen.</summary>
        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
            if (canvasGroup != null) canvasGroup.alpha = value ? 1f : 0.55f;
            if (!value) { _hover = false; _pressed = false; }
        }

        /// <summary>Momentary highlight used when the correct bin is revealed.</summary>
        public void Highlight(bool on)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = on ? 1f : 0.55f;
            }
        }
    }
}

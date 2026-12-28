using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Drives the Settings panel (three sliders + Back). The same component is used by MainMenu
    /// and by the Pause menu, so both screens behave and sound identical.
    /// Slider values are pushed into SettingsManager on every change, which means the volume
    /// changes while dragging and is written to PlayerPrefs at the same time.
    /// </summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider masterSlider;

        [SerializeField] private TMP_Text musicValueLabel;
        [SerializeField] private TMP_Text sfxValueLabel;
        [SerializeField] private TMP_Text masterValueLabel;

        [SerializeField] private Button backButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private GameObject panelRoot;

        private bool _binding;

        void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;
            Bind();
        }

        void OnEnable()
        {
            RefreshFromSettings();
        }

        private void Bind()
        {
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterChanged);
            if (resetButton != null) resetButton.onClick.AddListener(ResetDefaults);
        }

        private void OnDestroy()
        {
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetDefaults);
        }

        /// <summary>Copies the saved PlayerPrefs values into the sliders without firing callbacks.</summary>
        public void RefreshFromSettings()
        {
            SettingsManager.EnsureLoaded();
            _binding = true;
            if (musicSlider != null) musicSlider.value = SettingsManager.Music;
            if (sfxSlider != null) sfxSlider.value = SettingsManager.Sfx;
            if (masterSlider != null) masterSlider.value = SettingsManager.Master;
            _binding = false;
            UpdateLabels();
        }

        private void OnMusicChanged(float v)
        {
            if (_binding) return;
            SettingsManager.SetMusic(v);
            UpdateLabels();
        }

        private void OnSfxChanged(float v)
        {
            if (_binding) return;
            SettingsManager.SetSfx(v);
            UpdateLabels();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); // instant feedback
        }

        private void OnMasterChanged(float v)
        {
            if (_binding) return;
            SettingsManager.SetMaster(v);
            UpdateLabels();
        }

        private void ResetDefaults()
        {
            SettingsManager.ResetToDefaults();
            RefreshFromSettings();
        }

        private void UpdateLabels()
        {
            if (musicValueLabel != null)
                musicValueLabel.text = Mathf.RoundToInt((musicSlider != null ? musicSlider.value : SettingsManager.Music) * 100f) + "%";
            if (sfxValueLabel != null)
                sfxValueLabel.text = Mathf.RoundToInt((sfxSlider != null ? sfxSlider.value : SettingsManager.Sfx) * 100f) + "%";
            if (masterValueLabel != null)
                masterValueLabel.text = Mathf.RoundToInt((masterSlider != null ? masterSlider.value : SettingsManager.Master) * 100f) + "%";
        }

        public void Show(bool show)
        {
            if (panelRoot != null) panelRoot.SetActive(show);
            if (show) RefreshFromSettings();
        }
    }
}

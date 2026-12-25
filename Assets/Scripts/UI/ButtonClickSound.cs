using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Plays the button click sound. Attached to every UI button so all of them sound the same
    /// (usability: consistency and standards).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonClickSound : MonoBehaviour
    {
        private Button _button;

        void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(Play);
        }

        private void Play()
        {
            if (AudioManager.Instance != null && _button.interactable)
                AudioManager.Instance.PlayClick();
        }
    }
}

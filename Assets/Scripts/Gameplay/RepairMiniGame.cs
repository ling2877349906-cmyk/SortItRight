using System;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>
    /// Shift 3 repair mini-game: every few seconds the belt fails and three blinking spots appear.
    /// The player must click all three before the timer runs out. Success removes contamination,
    /// failure adds contamination. Runs only while the round is playing.
    /// </summary>
    public class RepairMiniGame : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button[] spots;
        [SerializeField] private TMPro.TMP_Text countdownText;
        [SerializeField] private float windowSeconds = 5f;
        [SerializeField] private float intervalSeconds = 9f;

        public Action<bool> OnResult;

        private float _timer;
        private float _window;
        private int _remaining;
        private bool _active;
        private bool _running;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (spots != null)
            {
                for (int i = 0; i < spots.Length; i++)
                {
                    int idx = i;
                    if (spots[i] != null) spots[i].onClick.AddListener(() => OnSpotClicked(idx));
                }
            }
        }

        public void StartGame()
        {
            _running = true;
            _active = false;
            _timer = 4f;
            if (panel != null) panel.SetActive(false);
        }

        public void StopGame()
        {
            _running = false;
            _active = false;
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (!_running) return;

            if (!_active)
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f) BeginRepair();
                return;
            }

            _window -= Time.deltaTime;
            if (countdownText != null) countdownText.text = Mathf.CeilToInt(Mathf.Max(0f, _window)) + "s";
            if (_window <= 0f) EndRepair(false);
        }

        private void BeginRepair()
        {
            _active = true;
            _window = windowSeconds;
            _remaining = spots != null ? spots.Length : 0;
            if (panel != null) panel.SetActive(true);
            if (spots != null)
            {
                foreach (Button b in spots)
                {
                    if (b == null) continue;
                    b.gameObject.SetActive(true);
                    b.interactable = true;
                }
            }
        }

        private void OnSpotClicked(int index)
        {
            if (!_active || spots == null || index < 0 || index >= spots.Length) return;
            Button b = spots[index];
            if (b == null || !b.interactable) return;
            b.interactable = false;
            _remaining--;
            if (_remaining <= 0) EndRepair(true);
        }

        private void EndRepair(bool success)
        {
            _active = false;
            _timer = intervalSeconds;
            if (panel != null) panel.SetActive(false);
            OnResult?.Invoke(success);
        }
    }
}

using System;
using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// 60 second countdown for the game scene.
    ///
    /// Pausing: Unity's Time.timeScale = 0 makes Time.deltaTime become 0, so this timer
    /// automatically freezes while the pause menu is open and continues when it is closed.
    /// </summary>
    public class GameTimer : MonoBehaviour
    {
        public event Action<float> OnTick;      // called every frame with the remaining seconds
        public event Action<int> OnSecondPassed; // called once per second (used for countdown beeps)
        public event Action OnTimeUp;            // called once when the clock reaches 0

        [SerializeField] private float startingTime = GameSession.StartingTime;

        public float Remaining { get; private set; }
        public bool IsRunning { get; private set; }
        public bool HasTimeUp { get; private set; }

        private int _lastWholeSecond = -1;

        void Awake()
        {
            Remaining = startingTime;
        }

        public void StartTimer(float seconds = -1f)
        {
            Remaining = seconds > 0f ? seconds : startingTime;
            HasTimeUp = false;
            IsRunning = true;
            _lastWholeSecond = Mathf.CeilToInt(Remaining);
            OnTick?.Invoke(Remaining);
        }

        public void StopTimer()
        {
            IsRunning = false;
        }

        void Update()
        {
            if (!IsRunning || HasTimeUp) return;

            Remaining -= Time.deltaTime;
            OnTick?.Invoke(Mathf.Max(0f, Remaining));

            int whole = Mathf.CeilToInt(Remaining);
            if (whole != _lastWholeSecond)
            {
                _lastWholeSecond = whole;
                if (whole > 0) OnSecondPassed?.Invoke(whole);
            }

            if (Remaining <= 0f)
            {
                Remaining = 0f;
                HasTimeUp = true;
                IsRunning = false;
                OnTimeUp?.Invoke();
            }
        }
    }
}

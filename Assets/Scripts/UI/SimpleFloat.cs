using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Very small "alive" animation: drifts a RectTransform up and down a few pixels.
    /// Used on the menu illustration and the item card so the UI does not look frozen.
    /// Uses unscaled time, so it keeps moving while the game is paused.
    /// </summary>
    public class SimpleFloat : MonoBehaviour
    {
        [SerializeField] private float amplitude = 8f;
        [SerializeField] private float speed = 1.1f;
        [SerializeField] private float rotation = 1.2f;

        private RectTransform _rect;
        private Vector2 _startPos;
        private float _phase;

        void Awake()
        {
            _rect = transform as RectTransform;
            if (_rect != null) _startPos = _rect.anchoredPosition;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        void Update()
        {
            if (_rect == null) return;
            float t = Time.unscaledTime * speed + _phase;
            _rect.anchoredPosition = _startPos + new Vector2(0f, Mathf.Sin(t) * amplitude);
            if (!Mathf.Approximately(rotation, 0f))
                _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * rotation);
        }
    }
}

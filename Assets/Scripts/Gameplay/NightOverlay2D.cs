using UnityEngine;

namespace SortItRight
{
    /// <summary>
    /// Shift 3 blackout: a big dark mask with a transparent hole that follows the mouse
    /// (the player's flashlight). During automated demo recording the light moves by itself
    /// so the recorded video shows the mechanic.
    /// </summary>
    public class NightOverlay2D : MonoBehaviour
    {
        [SerializeField] private RectTransform spotlight;
        [SerializeField] private float autoRadiusX = 420f;
        [SerializeField] private float autoRadiusY = 190f;

        private RectTransform _canvasRect;

        private void Start()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) _canvasRect = canvas.GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (spotlight == null) return;

            Vector2 pos;
            if (DemoSession.IsRecording)
            {
                float t = Time.unscaledTime;
                pos = new Vector2(Mathf.Sin(t * 0.9f) * autoRadiusX,
                                  Mathf.Cos(t * 0.7f) * autoRadiusY - 80f);
            }
            else
            {
                Vector2 screen = Input.mousePosition;
                if (_canvasRect != null &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 local))
                    pos = local;
                else
                    pos = Vector2.zero;
            }

            spotlight.anchoredPosition = pos;
        }
    }
}

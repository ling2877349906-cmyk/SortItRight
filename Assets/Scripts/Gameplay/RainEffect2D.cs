using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SortItRight
{
    /// <summary>Falls of cartoon raindrops for Shift 2 (Rainy Afternoon). Pure UI, no physics.</summary>
    public class RainEffect2D : MonoBehaviour
    {
        [SerializeField] private Sprite dropSprite;
        [SerializeField] private int dropCount = 46;

        private readonly List<RectTransform> _drops = new List<RectTransform>();
        private readonly List<float> _speeds = new List<float>();
        private RectTransform _area;

        private void Start()
        {
            _area = (RectTransform)transform;
            for (int i = 0; i < dropCount; i++)
            {
                GameObject go = new GameObject("Drop");
                go.transform.SetParent(transform, false);
                Image img = go.AddComponent<Image>();
                img.sprite = dropSprite;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, Random.Range(0.35f, 0.8f));
                RectTransform rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(18f, 44f);
                rt.anchoredPosition = new Vector2(Random.Range(0f, 1920f), -Random.Range(0f, 1080f));
                rt.localRotation = Quaternion.Euler(0f, 0f, 12f);
                _drops.Add(rt);
                _speeds.Add(Random.Range(520f, 980f));
            }
        }

        private void Update()
        {
            if (_area == null) return;
            for (int i = 0; i < _drops.Count; i++)
            {
                RectTransform rt = _drops[i];
                Vector2 p = rt.anchoredPosition;
                p.y -= _speeds[i] * Time.deltaTime;
                p.x -= _speeds[i] * 0.18f * Time.deltaTime;
                if (p.y < -60f)
                {
                    p.y = 1120f;
                    p.x = Random.Range(0f, 1920f);
                }
                rt.anchoredPosition = p;
            }
        }
    }
}

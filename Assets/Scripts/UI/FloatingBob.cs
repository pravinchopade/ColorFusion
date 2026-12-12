using UnityEngine;

namespace ColorFusion.UI
{
    public class FloatingBob : MonoBehaviour
    {
        public float Amplitude = 8f;
        public float Frequency = 2.2f;

        private Vector2 _startPos;
        private RectTransform _rectTransform;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            if (_rectTransform != null) _startPos = _rectTransform.anchoredPosition;
        }

        private void OnEnable()
        {
            if (_rectTransform != null) _startPos = _rectTransform.anchoredPosition;
        }

        private void Update()
        {
            if (_rectTransform == null) return;
            float offset = Mathf.Sin(Time.unscaledTime * Frequency) * Amplitude;
            _rectTransform.anchoredPosition = new Vector2(_startPos.x, _startPos.y + offset);
        }
    }
}

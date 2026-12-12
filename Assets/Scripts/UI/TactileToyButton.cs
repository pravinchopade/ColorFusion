using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using ColorFusion.Services;

namespace ColorFusion.UI
{
    /// <summary>
    /// Tactile 3D Cap/Lip button physics with spring rebound and haptic click.
    /// </summary>
    public class TactileToyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Header("Layering & Physics Settings")]
        [SerializeField] private RectTransform _targetCap;
        [SerializeField] private float _pressDepthY = -1.5f;
        [SerializeField] private float _pressScale = 0.992f;
        [SerializeField] private float _springDuration = 0.06f;

        private Vector3 _originalLocalPos;
        private Vector3 _originalScale;
        private RectTransform _rectTransform;
        private Button _button;
        private Coroutine _springCoroutine;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _button = GetComponent<Button>();

            if (_targetCap == null)
            {
                Transform cap = transform.Find("Cap") ?? transform.Find("Face") ?? transform.Find("Btn");
                if (cap != null)
                {
                    _targetCap = cap.GetComponent<RectTransform>();
                }
            }

            if (_targetCap == null)
            {
                _targetCap = _rectTransform;
            }

            if (_targetCap != null)
            {
                _originalLocalPos = _targetCap.localPosition;
                _originalScale = _targetCap.localScale;
                if (_originalScale == Vector3.zero) _originalScale = Vector3.one;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_targetCap == null) return;
            if (_button != null && !_button.interactable) return;

            if (_springCoroutine != null) StopCoroutine(_springCoroutine);

            _targetCap.localPosition = _originalLocalPos + new Vector3(0, _pressDepthY, 0);
            _targetCap.localScale = _originalScale * _pressScale;

            HapticService.Instance?.PlayLightTick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_targetCap == null) return;
            if (_button != null && !_button.interactable)
            {
                _targetCap.localPosition = _originalLocalPos;
                _targetCap.localScale = _originalScale;
                return;
            }
            if (_springCoroutine != null) StopCoroutine(_springCoroutine);
            _springCoroutine = StartCoroutine(DoSpringRebound());
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_targetCap == null) return;
            if (_springCoroutine != null) StopCoroutine(_springCoroutine);
            _targetCap.localPosition = _originalLocalPos;
            _targetCap.localScale = _originalScale;
            _springCoroutine = null;
        }

        public void OnPointerClick(PointerEventData eventData) { }

        private IEnumerator DoSpringRebound()
        {
            float elapsed = 0f;
            Vector3 startPos = _targetCap.localPosition;
            Vector3 startScale = _targetCap.localScale;

            while (elapsed < _springDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / _springDuration);
                float eased = 1f - (1f - t) * (1f - t);

                _targetCap.localPosition = Vector3.Lerp(startPos, _originalLocalPos, eased);
                _targetCap.localScale = Vector3.Lerp(startScale, _originalScale, eased);

                yield return null;
            }

            _targetCap.localPosition = _originalLocalPos;
            _targetCap.localScale = _originalScale;
            _springCoroutine = null;
        }

        private void OnDisable()
        {
            if (_targetCap != null)
            {
                _targetCap.localPosition = _originalLocalPos;
                _targetCap.localScale = _originalScale;
            }
            _springCoroutine = null;
        }
    }
}

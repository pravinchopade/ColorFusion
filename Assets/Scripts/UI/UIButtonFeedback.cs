using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ColorFusion.Services;

namespace ColorFusion.UI
{
    /// <summary>
    /// Adds tactile press-scale feedback and click audio to UI Buttons.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float PressedScale = 0.94f;
        public float PressDepthY = -5f;
        public float AnimDuration = 0.08f;
        public bool PlayClickSound = true;

        private Button _button;
        private RectTransform _rectTransform;
        private RectTransform _capTransform;
        private Vector3 _capOriginalPos;
        private Coroutine _scaleRoutine;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _rectTransform = GetComponent<RectTransform>();
            Transform cap = transform.Find("Cap");
            if (cap != null)
            {
                _capTransform = cap.GetComponent<RectTransform>();
                if (_capTransform != null) _capOriginalPos = _capTransform.localPosition;
            }
        }

        private void OnDisable()
        {
            if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
            if (_capTransform != null) _capTransform.localPosition = _capOriginalPos;
            _scaleRoutine = null;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            HapticService.Instance?.PlayLightTick();
            if (_capTransform != null)
                _capTransform.localPosition = _capOriginalPos + new Vector3(0f, PressDepthY, 0f);
            AnimateScale(PressedScale, overshoot: false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_button != null && _button.interactable && PlayClickSound)
            {
                AudioService.Instance?.PlayButtonClick();
            }
            if (_capTransform != null)
                _capTransform.localPosition = _capOriginalPos;
            AnimateScale(1f, overshoot: true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_capTransform != null)
                _capTransform.localPosition = _capOriginalPos;
            AnimateScale(1f, overshoot: false);
        }

        private void AnimateScale(float target, bool overshoot)
        {
            if (!gameObject.activeInHierarchy || _rectTransform == null) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(ScaleRoutine(target, overshoot));
        }

        private IEnumerator ScaleRoutine(float target, bool overshoot)
        {
            float start = _rectTransform.localScale.x;
            float duration = overshoot ? AnimDuration * 1.6f : AnimDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 2f);
                float s = Mathf.Lerp(start, target, eased);
                if (overshoot)
                {
                    s *= 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
                }
                _rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
            _rectTransform.localScale = Vector3.one * target;
            _scaleRoutine = null;
        }
    }
}

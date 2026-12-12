using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ColorFusion.Services;

namespace ColorFusion.UI
{
    [RequireComponent(typeof(Button))]
    public class ToggleSwitch : MonoBehaviour
    {
        [Header("Visual Components")]
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private RectTransform _handle;

        [Header("Colors & Positions")]
        [SerializeField] private Color _onColor = new Color(0.06f, 0.73f, 0.51f, 1f);
        [SerializeField] private Color _offColor = new Color(0.28f, 0.33f, 0.41f, 1f);
        [SerializeField] private float _handleOffX = -24f;
        [SerializeField] private float _handleOnX = 24f;
        [SerializeField] private float _animationDuration = 0.18f;

        public bool IsOn { get; private set; } = true;
        public event Action<bool> OnValueChanged;

        private Button _button;
        private Coroutine _animationCoroutine;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.AddListener(Toggle);
            }
        }

        public void Configure(Image background, RectTransform handle, float offX = -24f, float onX = 24f)
        {
            _backgroundImage = background;
            _handle = handle;
            _handleOffX = offX;
            _handleOnX = onX;
            ApplyImmediate(IsOn);
        }

        public void SetState(bool isOn, bool animate = true)
        {
            IsOn = isOn;

            if (_animationCoroutine != null) StopCoroutine(_animationCoroutine);

            if (animate && gameObject.activeInHierarchy)
            {
                _animationCoroutine = StartCoroutine(AnimateSwitch(isOn));
            }
            else
            {
                ApplyImmediate(isOn);
            }
        }

        public void Toggle()
        {
            HapticService.Instance?.PlayLightTick();
            AudioService.Instance?.PlayButtonClick();
            SetState(!IsOn, true);
            OnValueChanged?.Invoke(IsOn);
        }

        private void ApplyImmediate(bool isOn)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.color = isOn ? _onColor : _offColor;
            }

            if (_handle != null)
            {
                _handle.anchoredPosition = new Vector2(isOn ? _handleOnX : _handleOffX, _handle.anchoredPosition.y);
            }
        }

        private IEnumerator AnimateSwitch(bool isOn)
        {
            Color startColor = _backgroundImage != null ? _backgroundImage.color : _offColor;
            Color targetColor = isOn ? _onColor : _offColor;

            float startX = _handle != null ? _handle.anchoredPosition.x : 0f;
            float targetX = isOn ? _handleOnX : _handleOffX;

            float elapsed = 0f;
            while (elapsed < _animationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / _animationDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3);

                if (_backgroundImage != null)
                    _backgroundImage.color = Color.Lerp(startColor, targetColor, ease);

                if (_handle != null)
                    _handle.anchoredPosition = new Vector2(Mathf.Lerp(startX, targetX, ease), _handle.anchoredPosition.y);

                yield return null;
            }

            ApplyImmediate(isOn);
            _animationCoroutine = null;
        }
    }
}

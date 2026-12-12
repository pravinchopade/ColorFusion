using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using ColorFusion.Core;
using ColorFusion.UI;

namespace ColorFusion.Gameplay
{
    /// <summary>
    /// Visual representation of a single Color Fusion tile with tactile 3D cap/lip,
    /// smooth slide, spawn-pop, merge-splash, swipe-preview dimming/highlight,
    /// Bleach target press-release feedback, idle pulse, and squash-collapse break.
    /// </summary>
    public class TileView : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("UI References")]
        public Image BackgroundImage;
        public Image BorderImage;
        public Image GeometricIconImage;
        public Image GlowOverlayImage;
        public GameObject SelectionIndicator;
        public TextMeshProUGUI LabelText;
        public TextMeshProUGUI SymbolText;

        public int TileId { get; private set; }
        public GridPosition GridPos { get; private set; }
        public ColorType ColorValue { get; private set; }

        private RectTransform _rectTransform;
        private Coroutine _moveRoutine;
        private Coroutine _scaleRoutine;
        private Coroutine _wiggleRoutine;
        private Coroutine _pulseRoutine;
        private Action<GridPosition> _onClickCallback;
        private Action<TileView> _onPointerDownCallback;
        private Action<TileView> _onPointerUpCallback;
        private BoardController _boardController;

        private bool _isMergingPreview;
        private bool _isDimmedPreview;
        private bool _isBleachTarget;

        private static readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>();

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            ColorFusionTheme.OnTileSymbolsChanged += UpdateVisuals;
            ColorFusionTheme.OnThemeChanged += UpdateVisuals;
        }

        private void OnDisable()
        {
            ColorFusionTheme.OnTileSymbolsChanged -= UpdateVisuals;
            ColorFusionTheme.OnThemeChanged -= UpdateVisuals;
        }

        public void Initialize(TileModel model, Vector2 anchoredPos, Action<GridPosition> onClick)
        {
            Initialize(model, anchoredPos, onClick, null, null);
        }

        public void Initialize(
            TileModel model,
            Vector2 anchoredPos,
            Action<GridPosition> onClick,
            Action<TileView> onPointerDown,
            Action<TileView> onPointerUp)
        {
            TileId = model.Id;
            GridPos = model.Position;
            _onClickCallback = onClick;
            _onPointerDownCallback = onPointerDown;
            _onPointerUpCallback = onPointerUp;
            _boardController = GetComponentInParent<BoardController>();

            _isMergingPreview = false;
            _isDimmedPreview = false;
            _isBleachTarget = false;

            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            _rectTransform.anchoredPosition = anchoredPos;
            _rectTransform.localScale = Vector3.one;
            _rectTransform.localRotation = Quaternion.identity;

            if (GlowOverlayImage != null)
            {
                GlowOverlayImage.color = new Color(1f, 1f, 1f, 0f);
            }
            if (SelectionIndicator != null)
            {
                SelectionIndicator.SetActive(false);
            }

            SetColor(model.Color);
        }

        public void SetGridPosition(GridPosition pos)
        {
            GridPos = pos;
        }

        public void SetColor(ColorType color)
        {
            ColorValue = color;
            UpdateVisuals();
        }

        public void UpdateVisuals()
        {
            TileVisualStyle style = ColorPalette.GetStyle(ColorValue);
            bool dimmed = _isDimmedPreview && !_isMergingPreview && !_isBleachTarget;
            float bgAlpha = dimmed ? 0.30f : 1f;
            float textAlpha = dimmed ? 0.38f : 1f;

            Color bg = style.FillColor;
            Color displayBg = bg;
            if (_isBleachTarget)
            {
                displayBg = Color.Lerp(bg, new Color(0.95f, 0.28f, 0.25f, 1f), 0.42f);
            }
            else if (_isMergingPreview)
            {
                displayBg = Color.Lerp(bg, Color.white, 0.12f);
            }
            else if (dimmed)
            {
                float lum = (bg.r * 0.299f) + (bg.g * 0.587f) + (bg.b * 0.114f);
                displayBg = Color.Lerp(bg, new Color(lum, lum, lum, 1f), 0.70f);
            }
            displayBg.a *= bgAlpha;
            if (BackgroundImage != null) BackgroundImage.color = displayBg;

            Color lip = style.BorderColor;
            Color displayLip = lip;
            if (dimmed)
            {
                float lum = (lip.r * 0.299f) + (lip.g * 0.587f) + (lip.b * 0.114f);
                displayLip = Color.Lerp(lip, new Color(lum, lum, lum, 1f), 0.70f);
            }
            displayLip.a *= dimmed ? 0.24f : 1f;
            if (BorderImage != null) BorderImage.color = displayLip;

            bool showSymbols = ColorFusionTheme.TileSymbolsEnabled;

            if (LabelText != null)
            {
                LabelText.text = style.Label;
                Color txtCol = style.TextColor;
                txtCol.a *= textAlpha;
                LabelText.color = txtCol;
                if (LabelText.rectTransform != null)
                {
                    LabelText.rectTransform.anchoredPosition = showSymbols
                        ? new Vector2(0f, -18f)
                        : Vector2.zero;
                }
            }

            if (SymbolText != null)
            {
                SymbolText.gameObject.SetActive(showSymbols && !string.IsNullOrEmpty(style.Symbol));
                SymbolText.text = style.Symbol;
                Color symCol = style.TextColor;
                symCol.a *= 0.78f * textAlpha;
                SymbolText.color = symCol;
            }

            if (GeometricIconImage != null)
            {
                Sprite icon = showSymbols ? LoadIcon(style.IconResourcePath) : null;
                if (icon != null)
                {
                    GeometricIconImage.sprite = icon;
                    Color icCol = style.IconColor;
                    icCol.a *= textAlpha;
                    GeometricIconImage.color = icCol;
                    GeometricIconImage.enabled = true;
                }
                else
                {
                    GeometricIconImage.enabled = false;
                }
            }

            if (SelectionIndicator != null)
            {
                bool showRing = _isMergingPreview || _isBleachTarget;
                SelectionIndicator.SetActive(showRing);
                if (showRing)
                {
                    var selImg = SelectionIndicator.GetComponent<Image>();
                    if (selImg != null)
                    {
                        selImg.color = _isBleachTarget
                            ? new Color(0.89f, 0.12f, 0.15f, 0.95f)
                            : ColorFusionTheme.GetColor(ThemeRole.OnSurface);
                    }
                }
            }
        }

        public void AnimateSlideTo(Vector2 targetAnchoredPos, float duration)
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(SlideCoroutine(targetAnchoredPos, duration));
        }

        public void AnimateShuffle(Vector2 targetAnchoredPos, float duration = 0.24f)
        {
            if (!gameObject.activeInHierarchy)
            {
                if (_rectTransform != null) _rectTransform.anchoredPosition = targetAnchoredPos;
                return;
            }
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(ShuffleCoroutine(targetAnchoredPos, duration));
        }

        public void AnimateSpawnPop(float duration = 0.16f)
        {
            if (!gameObject.activeInHierarchy)
            {
                if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
                return;
            }
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(SpawnPopCoroutine(duration));
        }

        public void AnimateMergeSplash(float duration = 0.22f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(MergeSplashCoroutine(duration));
        }

        public void AnimateShrinkAndDestroy(float duration = 0.14f)
        {
            if (!gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }
            StartCoroutine(ShrinkAndDestroyCoroutine(duration));
        }

        public void AnimateBreak(Action onComplete = null)
        {
            if (!gameObject.activeInHierarchy)
            {
                onComplete?.Invoke();
                Destroy(gameObject);
                return;
            }
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(BreakRoutine(onComplete));
        }

        public void SetBleachHighlight(bool active)
        {
            if (_wiggleRoutine != null)
            {
                StopCoroutine(_wiggleRoutine);
                _wiggleRoutine = null;
            }

            if (_rectTransform != null)
            {
                _rectTransform.localRotation = Quaternion.identity;
            }

            if (active && gameObject.activeInHierarchy)
            {
                _wiggleRoutine = StartCoroutine(BleachWiggleCoroutine());
            }
        }

        public void SetBleachTarget(bool targeted)
        {
            if (_isBleachTarget == targeted) return;
            _isBleachTarget = targeted;
            if (targeted) SetIdlePulse(false);
            UpdateVisuals();

            float targetScale = targeted ? 1.10f : 1.0f;
            if (!gameObject.activeInHierarchy)
            {
                if (_rectTransform != null) _rectTransform.localScale = Vector3.one * targetScale;
                return;
            }
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(SelectScaleRoutine(targetScale));
        }

        public void SetMergePreviewHighlight(bool active)
        {
            SetSwipePreviewState(isMerging: active, isDimmed: false);
        }

        public void SetSwipePreviewState(bool isMerging, bool isDimmed)
        {
            if (_isMergingPreview == isMerging && _isDimmedPreview == isDimmed) return;
            _isMergingPreview = isMerging;
            _isDimmedPreview = isDimmed;
            if (isMerging) SetIdlePulse(false);

            if (GlowOverlayImage != null)
            {
                GlowOverlayImage.color = isMerging ? new Color(1f, 1f, 1f, 0.35f) : new Color(1f, 1f, 1f, 0f);
            }

            UpdateVisuals();

            float targetScale = isMerging ? 1.07f : (isDimmed ? 0.92f : 1.0f);
            if (_rectTransform != null && _scaleRoutine == null)
            {
                _rectTransform.localScale = Vector3.one * targetScale;
            }
        }

        public void SetIdlePulse(bool active, float speed = 4.2f, float amplitude = 0.055f)
        {
            if (_pulseRoutine != null)
            {
                StopCoroutine(_pulseRoutine);
                _pulseRoutine = null;
            }

            if (active && gameObject.activeInHierarchy)
            {
                _pulseRoutine = StartCoroutine(PulseLoopRoutine(speed, amplitude));
            }
            else if (!_isMergingPreview && !_isBleachTarget && _rectTransform != null)
            {
                _rectTransform.localScale = Vector3.one;
            }
        }

        public void AnimateTapWobble()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(TapWobbleRoutine());
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _onClickCallback?.Invoke(GridPos);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_boardController == null) _boardController = GetComponentInParent<BoardController>();
            if (_boardController != null && !_boardController.IsBleachModeActive)
            {
                _boardController.OnPointerDown(eventData);
                return;
            }
            _onPointerDownCallback?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_boardController == null) _boardController = GetComponentInParent<BoardController>();
            if (_boardController != null && !_boardController.IsBleachModeActive)
            {
                _boardController.OnBeginDrag(eventData);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_boardController == null) _boardController = GetComponentInParent<BoardController>();
            if (_boardController != null && !_boardController.IsBleachModeActive)
            {
                _boardController.OnDrag(eventData);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_boardController == null) _boardController = GetComponentInParent<BoardController>();
            if (_boardController != null && !_boardController.IsBleachModeActive)
            {
                _boardController.OnEndDrag(eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_boardController == null) _boardController = GetComponentInParent<BoardController>();
            if (_boardController != null && !_boardController.IsBleachModeActive)
            {
                _boardController.OnPointerUp(eventData);
                return;
            }
            _onPointerUpCallback?.Invoke(this);
        }

        private IEnumerator SlideCoroutine(Vector2 target, float duration)
        {
            Vector2 start = _rectTransform.anchoredPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _rectTransform.anchoredPosition = Vector2.LerpUnclamped(start, target, eased);
                yield return null;
            }
            _rectTransform.anchoredPosition = target;
            _moveRoutine = null;
        }

        private IEnumerator ShuffleCoroutine(Vector2 target, float duration)
        {
            Vector2 start = _rectTransform.anchoredPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _rectTransform.anchoredPosition = Vector2.Lerp(start, target, eased);
                float arc = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                _rectTransform.localScale = new Vector3(arc, arc, 1f);
                yield return null;
            }
            _rectTransform.anchoredPosition = target;
            _rectTransform.localScale = Vector3.one;
            _moveRoutine = null;
        }

        private IEnumerator SelectScaleRoutine(float targetScale)
        {
            Vector3 start = _rectTransform.localScale;
            Vector3 end = new Vector3(targetScale, targetScale, 1f);
            const float duration = 0.08f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _rectTransform.localScale = Vector3.Lerp(start, end, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            _rectTransform.localScale = end;
            _scaleRoutine = null;
        }

        private IEnumerator PulseLoopRoutine(float speed, float amplitude)
        {
            float t = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime * speed;
                float s = 1f + Mathf.Sin(t) * amplitude;
                _rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }

        private IEnumerator TapWobbleRoutine()
        {
            const float duration = 0.14f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = t < 0.45f
                    ? Mathf.Lerp(1f, 0.91f, t / 0.45f)
                    : Mathf.Lerp(0.91f, 1.04f, (t - 0.45f) / 0.55f);
                _rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            _rectTransform.localScale = Vector3.one;
            _scaleRoutine = null;
        }

        private IEnumerator SpawnPopCoroutine(float duration)
        {
            float elapsed = 0f;
            _rectTransform.localScale = Vector3.zero;
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float u = t - 1f;
                float s = 1f + c3 * u * u * u + c1 * u * u;
                _rectTransform.localScale = Vector3.one * Mathf.Max(0f, s);
                yield return null;
            }
            _rectTransform.localScale = Vector3.one;
            _scaleRoutine = null;
        }

        private IEnumerator MergeSplashCoroutine(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(t * Mathf.PI);
                _rectTransform.localScale = Vector3.one * (1f + 0.22f * pulse);

                if (GlowOverlayImage != null)
                {
                    GlowOverlayImage.color = new Color(1f, 1f, 1f, 0.55f * (1f - t));
                }
                yield return null;
            }
            _rectTransform.localScale = Vector3.one;
            if (GlowOverlayImage != null) GlowOverlayImage.color = new Color(1f, 1f, 1f, 0f);
            _scaleRoutine = null;
        }

        private IEnumerator BreakRoutine(Action onComplete)
        {
            const float squashDur = 0.05f;
            const float collapseDur = 0.11f;
            float elapsed = 0f;

            if (BackgroundImage != null)
            {
                BackgroundImage.color = Color.white;
            }

            while (elapsed < squashDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / squashDur);
                float sx = Mathf.Lerp(1.05f, 1.24f, t);
                float sy = Mathf.Lerp(1.05f, 0.68f, t);
                _rectTransform.localScale = new Vector3(sx, sy, 1f);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < collapseDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / collapseDur);
                float sx = Mathf.Lerp(1.24f, 0f, t);
                float sy = Mathf.Lerp(0.68f, 0f, t);
                _rectTransform.localScale = new Vector3(sx, sy, 1f);

                if (BackgroundImage != null)
                {
                    Color c = BackgroundImage.color;
                    c.a = 1f - t;
                    BackgroundImage.color = c;
                }
                if (BorderImage != null)
                {
                    Color lc = BorderImage.color;
                    lc.a = 1f - t;
                    BorderImage.color = lc;
                }
                yield return null;
            }

            onComplete?.Invoke();
            Destroy(gameObject);
        }

        private IEnumerator ShrinkAndDestroyCoroutine(float duration)
        {
            float elapsed = 0f;
            Vector3 startScale = _rectTransform.localScale;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _rectTransform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }
            Destroy(gameObject);
        }

        private IEnumerator BleachWiggleCoroutine()
        {
            float t = UnityEngine.Random.Range(0f, 6.28f);
            while (true)
            {
                t += Time.deltaTime * 14f;
                float angle = Mathf.Sin(t) * 3.5f;
                _rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
        }

        private static Sprite LoadIcon(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_iconCache.TryGetValue(resourcePath, out Sprite cached)) return cached;

            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded != null)
            {
                _iconCache[resourcePath] = loaded;
            }
            return loaded;
        }

        private void OnDestroy()
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            if (_wiggleRoutine != null) StopCoroutine(_wiggleRoutine);
            if (_pulseRoutine != null) StopCoroutine(_pulseRoutine);
        }
    }
}

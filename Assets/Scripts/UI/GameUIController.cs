using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using ColorFusion.Core;
using ColorFusion.Services;
using ColorFusion.Gameplay;

namespace ColorFusion.UI
{
    public class GameUIController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private BoardController _boardController;

        [Header("Canvas Groups")]
        [SerializeField] private CanvasGroup _inGameCanvasGroup;

        [Header("HUD Panels")]
        [SerializeField] private GameObject _classicHud;
        [SerializeField] private GameObject _objectiveHud;

        [Header("Classic HUD Elements")]
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _bestScoreText;

        [Header("Objective HUD Elements (Levels & Daily)")]
        [SerializeField] private TextMeshProUGUI _modeTitleText;
        [SerializeField] private TextMeshProUGUI _goalLabelText;
        [SerializeField] private TextMeshProUGUI _goalText;
        [SerializeField] private TextMeshProUGUI _movesText;

        [Header("Next Tile Indicator")]
        [SerializeField] private Image _nextTileBg;
        [SerializeField] private Image _nextTileLip;
        [SerializeField] private Image _nextTileIcon;
        [SerializeField] private TextMeshProUGUI _nextTileLabel;

        [Header("Live Merge Callout Bar")]
        [SerializeField] private Image _calloutPillBg;
        [SerializeField] private TextMeshProUGUI _calloutPillText;
        [SerializeField] private TextMeshProUGUI _calloutDescText;

        [Header("Common HUD Buttons")]
        [SerializeField] private Button _homeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _settingsButton;

        [Header("Reset Confirmation Modal")]
        [SerializeField] private GameObject _resetConfirmModal;
        [SerializeField] private Button _resetCancelButton;
        [SerializeField] private Button _resetConfirmButton;

        [Header("Game Over Modal")]
        [SerializeField] private GameObject _gameOverPanel;
        [SerializeField] private TextMeshProUGUI _gameOverTitleText;
        [SerializeField] private TextMeshProUGUI _finalScoreText;
        [SerializeField] private TextMeshProUGUI _gameOverBestScoreText;
        [SerializeField] private Button _watchAdButton;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _gameOverHomeButton;

        [Header("Victory Modal (Levels & Daily)")]
        [SerializeField] private GameObject _victoryPanel;
        [SerializeField] private TextMeshProUGUI _victoryEyebrowText;
        [SerializeField] private TextMeshProUGUI _victoryTitleText;
        [SerializeField] private TextMeshProUGUI _starsText;
        [SerializeField] private GameObject _starsContainer;
        [SerializeField] private Image[] _starIcons;
        [SerializeField] private GameObject _victoryTargetShowcase;
        [SerializeField] private Image _victoryTargetBadgeBg;
        [SerializeField] private Image _victoryTargetBadgeLip;
        [SerializeField] private Image _victoryTargetIcon;
        [SerializeField] private TextMeshProUGUI _victoryTargetCornerSymbolText;
        [SerializeField] private TextMeshProUGUI _victoryTargetSymbolText;
        [SerializeField] private TextMeshProUGUI _victoryTargetNameText;
        [SerializeField] private TextMeshProUGUI _victoryScoreText;
        [SerializeField] private TextMeshProUGUI _victoryMovesLeftText;
        [SerializeField] private GameObject _victoryMovesContainer;
        [SerializeField] private TextMeshProUGUI _victoryComboText;
        [SerializeField] private GameObject _victoryComboContainer;
        [SerializeField] private GameObject _victoryStarBonusPill;
        [SerializeField] private TextMeshProUGUI _victoryStarBonusText;
        [SerializeField] private Button _nextLevelButton;
        [SerializeField] private TextMeshProUGUI _nextLevelButtonText;
        [SerializeField] private Button _victoryReplayButton;
        [SerializeField] private Button _victoryStagesButton;
        [SerializeField] private Button _victoryHomeButton;

        [Header("Booster Tray Elements")]
        [SerializeField] private GameObject _boosterTray;
        [SerializeField] private Button _undoButton;
        [SerializeField] private TextMeshProUGUI _undoBadgeText;
        [SerializeField] private Button _shuffleButton;
        [SerializeField] private TextMeshProUGUI _shuffleBadgeText;
        [SerializeField] private Button _bleachButton;
        [SerializeField] private TextMeshProUGUI _bleachBadgeText;
        [SerializeField] private Image _bleachButtonBg;

        [Header("In-Game Prompt Banner")]
        [SerializeField] private GameObject _promptBanner;
        [SerializeField] private TextMeshProUGUI _promptBannerText;

        public event Action OnRestartClicked;
        public event Action OnHomeClicked;
        public event Action OnNextLevelClicked;
        public event Action OnStagesClicked;

        private Coroutine _fadeCoroutine;
        private Coroutine _toastCoroutine;
        private Coroutine _scoreAnimCoroutine;
        private Coroutine _movesPulseCoroutine;
        private int _displayedScore;
        private int _targetScore;
        private int _lastPulsedMoves = -1;
        private ColorType _lastNextColor = ColorType.Red;
        private ColorType _lastTargetColor = ColorType.None;
        private ColorType _objectiveTargetColor = ColorType.None;

        private TextMeshProUGUI _gameOverRunStatsText;
        private TextMeshProUGUI _victoryRunStatsText;
        private Button _victoryShareButton;
        private Button _gameOverPeekButton;
        private Button _victoryPeekButton;
        private string _pendingDailyShareText;

        private void Awake()
        {
            if (_boardController == null) _boardController = FindAnyObjectByType<BoardController>(FindObjectsInactive.Include);

            if (_homeButton != null) _homeButton.onClick.AddListener(() => { OnBtnTap(); PerformHomeTransition(); });
            if (_retryButton != null) _retryButton.onClick.AddListener(() => { OnBtnTap(); OnRestartClicked?.Invoke(); });
            if (_watchAdButton != null) _watchAdButton.onClick.AddListener(OnWatchAdMovesClicked);
            if (_gameOverHomeButton != null) _gameOverHomeButton.onClick.AddListener(() => { OnBtnTap(); TriggerHomeTransition(); });
            if (_victoryHomeButton != null) _victoryHomeButton.onClick.AddListener(() => { OnBtnTap(); TriggerHomeTransition(); });
            if (_victoryReplayButton != null) _victoryReplayButton.onClick.AddListener(() => { OnBtnTap(); HideAllModals(); OnRestartClicked?.Invoke(); });
            if (_victoryStagesButton != null) _victoryStagesButton.onClick.AddListener(() => { OnBtnTap(); HideAllModals(); OnStagesClicked?.Invoke(); });
            if (_nextLevelButton != null) _nextLevelButton.onClick.AddListener(() => { OnBtnTap(); HideAllModals(); OnNextLevelClicked?.Invoke(); });
            if (_settingsButton != null) _settingsButton.onClick.AddListener(() => { OnBtnTap(); FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include)?.OpenSettings(); });

            if (_restartButton != null) _restartButton.onClick.AddListener(() => { OnBtnTap(); ShowResetConfirm(); });
            if (_resetCancelButton != null) _resetCancelButton.onClick.AddListener(() => { OnBtnTap(); CloseResetConfirm(); });
            if (_resetConfirmButton != null) _resetConfirmButton.onClick.AddListener(() =>
            {
                OnBtnTap();
                if (_resetConfirmModal != null) _resetConfirmModal.SetActive(false);
                OnRestartClicked?.Invoke();
            });

            if (_undoButton != null) _undoButton.onClick.AddListener(() => { OnBtnTap(); _boardController?.PerformUndo(); });
            if (_shuffleButton != null) _shuffleButton.onClick.AddListener(() => { OnBtnTap(); _boardController?.PerformShuffle(); });
            if (_bleachButton != null) _bleachButton.onClick.AddListener(() => { OnBtnTap(); _boardController?.ToggleBleachMode(); });

            if (_boardController != null)
            {
                _boardController.OnBleachModeToggled += HandleBleachToggled;
                _boardController.OnLiveCalloutChanged += HandleLiveCalloutChanged;
            }
        }

        private void Start()
        {
            if (BoosterManager.Instance != null)
            {
                BoosterManager.Instance.OnBoosterCountChanged += HandleBoosterCountChanged;
                BoosterManager.Instance.OnBoosterMessage += ShowPromptToast;
                UpdateBoosterBadges();
            }
            if (_promptBanner != null) _promptBanner.SetActive(false);
            ColorFusionTheme.OnThemeChanged += HandleThemeChanged;
            ColorFusionTheme.OnTileSymbolsChanged += HandleTileSymbolsChanged;
        }

        private void OnDestroy()
        {
            if (_boardController != null)
            {
                _boardController.OnBleachModeToggled -= HandleBleachToggled;
                _boardController.OnLiveCalloutChanged -= HandleLiveCalloutChanged;
            }
            if (BoosterManager.Instance != null)
            {
                BoosterManager.Instance.OnBoosterCountChanged -= HandleBoosterCountChanged;
                BoosterManager.Instance.OnBoosterMessage -= ShowPromptToast;
            }
            ColorFusionTheme.OnThemeChanged -= HandleThemeChanged;
            ColorFusionTheme.OnTileSymbolsChanged -= HandleTileSymbolsChanged;
        }

        private void HandleThemeChanged()
        {
            UpdateBoosterBadges();
            if (_goalText != null && _objectiveTargetColor != ColorType.None)
            {
                _goalText.color = GetReadableTargetColor(_objectiveTargetColor);
            }
            _boardController?.NotifyLiveCallout();
        }

        private void HandleTileSymbolsChanged()
        {
            UpdateNextTilePreview(_lastNextColor);
            if (_lastTargetColor != ColorType.None) ApplyTargetForgedShowcase(_lastTargetColor);
        }

        private void HandleLiveCalloutChanged(string pillText, string descText, Color pillBg, Color pillTextColor)
        {
            if (_calloutPillBg != null) _calloutPillBg.color = pillBg;
            if (_calloutPillText != null)
            {
                _calloutPillText.text = pillText;
                _calloutPillText.color = pillTextColor;
            }
            if (_calloutDescText != null)
            {
                _calloutDescText.text = descText;
                _calloutDescText.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
            }
        }

        private static void OnBtnTap()
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
        }

        private void HandleBoosterCountChanged(BoosterType type, int count) => UpdateBoosterBadges();

        private void UpdateBoosterBadges()
        {
            if (BoosterManager.Instance == null) return;
            UpdateBadge(_undoBadgeText, BoosterManager.Instance.GetCount(BoosterType.Undo));
            UpdateBadge(_shuffleBadgeText, BoosterManager.Instance.GetCount(BoosterType.Shuffle));
            UpdateBadge(_bleachBadgeText, BoosterManager.Instance.GetCount(BoosterType.Bleach));
        }

        private static void UpdateBadge(TextMeshProUGUI txt, int count)
        {
            if (txt == null) return;
            txt.text = count > 0 ? count.ToString() : "+";
        }

        private void HandleBleachToggled(bool active)
        {
            if (_bleachButtonBg != null)
            {
                _bleachButtonBg.color = active
                    ? ColorFusionTheme.GetColor(ThemeRole.PrimaryAction)
                    : ColorFusionTheme.GetColor(ThemeRole.SurfaceContainerLow);
            }
        }

        public void ShowPromptToast(string msg)
        {
            if (_promptBanner == null || _promptBannerText == null) return;
            if (!gameObject.activeInHierarchy) return;
            _promptBannerText.text = msg;
            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ShowToastRoutine());
        }

        private IEnumerator ShowToastRoutine()
        {
            _promptBanner.SetActive(true);
            yield return new WaitForSecondsRealtime(2.2f);
            _promptBanner.SetActive(false);
            _toastCoroutine = null;
        }

        public void HideInGameLayer()
        {
            if (_inGameCanvasGroup != null)
            {
                _inGameCanvasGroup.alpha = 0f;
                _inGameCanvasGroup.interactable = false;
                _inGameCanvasGroup.blocksRaycasts = false;
                _inGameCanvasGroup.gameObject.SetActive(false);
            }
        }

        public void ConfigureForMode(GameMode mode, bool allowRestart = true)
        {
            HideAllModals();

            if (_inGameCanvasGroup != null)
            {
                _inGameCanvasGroup.gameObject.SetActive(true);
                _inGameCanvasGroup.alpha = 1f;
                _inGameCanvasGroup.interactable = true;
                _inGameCanvasGroup.blocksRaycasts = true;
            }

            if (_restartButton != null)
            {
                _restartButton.gameObject.SetActive(allowRestart);
            }

            bool isClassic = (mode == GameMode.Classic);
            if (_classicHud != null) _classicHud.SetActive(isClassic);
            if (_objectiveHud != null) _objectiveHud.SetActive(!isClassic);
            if (isClassic && _modeTitleText != null) _modeTitleText.text = "Classic Mode";

            _displayedScore = 0;
            _targetScore = 0;
            _lastPulsedMoves = -1;
            UpdateBoosterBadges();

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                _fadeCoroutine = StartCoroutine(AnimateFadeIn());
            }
        }

        private IEnumerator AnimateFadeIn()
        {
            if (_inGameCanvasGroup == null) yield break;
            float elapsed = 0f;
            const float duration = 0.20f;
            _inGameCanvasGroup.alpha = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _inGameCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            _inGameCanvasGroup.alpha = 1f;
            _fadeCoroutine = null;
        }

        private void TriggerHomeTransition()
        {
            HideAllModals();
            PerformHomeTransition();
        }

        private void PerformHomeTransition()
        {
            OnHomeClicked?.Invoke();
        }

        public void UpdateClassicScores(int currentScore, int bestScore)
        {
            _targetScore = currentScore;
            if (_bestScoreText != null) _bestScoreText.text = bestScore.ToString("N0");

            if (_scoreText != null)
            {
                if (Application.isPlaying && gameObject.activeInHierarchy && currentScore > _displayedScore)
                {
                    if (_scoreAnimCoroutine != null) StopCoroutine(_scoreAnimCoroutine);
                    _scoreAnimCoroutine = StartCoroutine(AnimateScoreRoutine());
                }
                else
                {
                    _displayedScore = currentScore;
                    _scoreText.text = currentScore.ToString("N0");
                }
            }
        }

        private IEnumerator AnimateScoreRoutine()
        {
            int start = _displayedScore;
            int end = _targetScore;
            const float duration = 0.22f;
            float elapsed = 0f;
            var rt = _scoreText.rectTransform;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _displayedScore = Mathf.RoundToInt(Mathf.Lerp(start, end, 1f - Mathf.Pow(1f - t, 2f)));
                _scoreText.text = _displayedScore.ToString("N0");
                float punch = 1f + 0.12f * Mathf.Sin(t * Mathf.PI);
                rt.localScale = Vector3.one * punch;
                yield return null;
            }

            _displayedScore = end;
            _scoreText.text = end.ToString("N0");
            rt.localScale = Vector3.one;
            _scoreAnimCoroutine = null;
        }

        public void UpdateNextTilePreview(ColorType nextColor)
        {
            _lastNextColor = nextColor;
            TileVisualStyle style = ColorPalette.GetStyle(nextColor);
            if (_nextTileBg != null) _nextTileBg.color = style.FillColor;
            if (_nextTileLip != null) _nextTileLip.color = style.BorderColor;
            if (_nextTileLabel != null)
            {
                _nextTileLabel.text = style.Label;
                _nextTileLabel.color = style.TextColor;
            }
            if (_nextTileIcon != null)
            {
                Sprite icon = ColorFusionTheme.TileSymbolsEnabled ? Resources.Load<Sprite>(style.IconResourcePath) : null;
                _nextTileIcon.sprite = icon;
                _nextTileIcon.color = style.IconColor;
                _nextTileIcon.enabled = icon != null;
                _nextTileIcon.gameObject.SetActive(icon != null);
            }
        }

        public void UpdateLevelObjective(int level, ColorType targetColor, int movesLeft)
        {
            _objectiveTargetColor = targetColor;
            if (_modeTitleText != null) _modeTitleText.text = $"Level {level}";
            if (_goalLabelText != null) _goalLabelText.text = "Target";
            if (_goalText != null)
            {
                _goalText.text = ColorMixingMatrix.GetDisplayName(targetColor);
                _goalText.color = GetReadableTargetColor(targetColor);
            }
            UpdateMovesDisplay(movesLeft);
        }

        public void UpdateDailyObjective(string date, ColorType targetColor, int movesLeft, int streak)
        {
            _objectiveTargetColor = targetColor;
            if (_modeTitleText != null) _modeTitleText.text = "Daily Puzzle";
            if (_goalLabelText != null) _goalLabelText.text = "Target";
            if (_goalText != null)
            {
                _goalText.text = ColorMixingMatrix.GetDisplayName(targetColor);
                _goalText.color = GetReadableTargetColor(targetColor);
            }
            UpdateMovesDisplay(movesLeft);
        }

        private static Color GetReadableTargetColor(ColorType targetColor)
        {
            bool dark = ColorFusionTheme.IsDarkActive;
            switch (targetColor)
            {
                case ColorType.Prism:
                    return ColorFusionTheme.GetColor(ThemeRole.Secondary);
                case ColorType.Supernova:
                    return ColorFusionTheme.GetColor(ThemeRole.Primary);
                case ColorType.Gold:
                case ColorType.Yellow:
                    return dark ? ColorPalette.GetStyle(targetColor).FillColor : ColorFusionTheme.Hex("#B45309");
                case ColorType.Violet:
                case ColorType.Purple:
                    return dark ? ColorFusionTheme.Hex("#C4B5FD") : ColorPalette.GetStyle(targetColor).FillColor;
                default:
                    return ColorPalette.GetStyle(targetColor).FillColor;
            }
        }

        private void UpdateMovesDisplay(int movesLeft)
        {
            if (_movesText == null) return;
            _movesText.text = $"{movesLeft}";
            _movesText.color = movesLeft <= 5
                ? ColorFusionTheme.GetColor(ThemeRole.Error)
                : ColorFusionTheme.GetColor(ThemeRole.OnSurface);

            if (movesLeft > 0 && movesLeft <= 3 && movesLeft != _lastPulsedMoves && gameObject.activeInHierarchy)
            {
                _lastPulsedMoves = movesLeft;
                AudioService.Instance?.PlayLowMoveTick();
                HapticService.Instance?.PlayLightTick();
                if (_movesPulseCoroutine != null) StopCoroutine(_movesPulseCoroutine);
                _movesPulseCoroutine = StartCoroutine(PulseMovesRoutine());
            }
            else if (movesLeft > 3)
            {
                _lastPulsedMoves = -1;
            }
        }

        private IEnumerator PulseMovesRoutine()
        {
            if (_movesText == null) yield break;
            Transform t = _movesText.transform;
            const float duration = 0.20f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (t == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float scale = 1f + Mathf.Sin(p * Mathf.PI) * 0.28f;
                t.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one;
            _movesPulseCoroutine = null;
        }

        public bool IsResetConfirmOpen => _resetConfirmModal != null && _resetConfirmModal.activeSelf;

        public void ShowResetConfirm()
        {
            if (_resetConfirmModal != null)
            {
                ModalAnimator.Show(this, _resetConfirmModal);
            }
            else
            {
                OnRestartClicked?.Invoke();
            }
        }

        public void CloseResetConfirm()
        {
            if (_resetConfirmModal != null) _resetConfirmModal.SetActive(false);
        }

        public bool IsModalActive()
        {
            return (_gameOverPanel != null && _gameOverPanel.activeSelf) ||
                   (_victoryPanel != null && _victoryPanel.activeSelf);
        }

        public void HideAllModals()
        {
            if (_gameOverPanel != null) _gameOverPanel.SetActive(false);
            if (_victoryPanel != null) _victoryPanel.SetActive(false);
            if (_resetConfirmModal != null) _resetConfirmModal.SetActive(false);
        }

        public void ShowGameOver(
            int finalScore,
            int bestScore,
            string subLabelOverride = null,
            ColorType highestColor = ColorType.None,
            int bestCombo = 0,
            string titleOverride = null)
        {
            if (_gameOverPanel == null) return;

            bool showBonusMoves = GameManager.Instance != null &&
                (GameManager.Instance.CurrentMode == GameMode.LevelChallenge ||
                 GameManager.Instance.CurrentMode == GameMode.DailyChallenge);

            SetGameOverDialogLayout(showBonusMoves);
            ModalAnimator.Show(this, _gameOverPanel);

            if (_gameOverTitleText != null)
            {
                _gameOverTitleText.text = !string.IsNullOrEmpty(titleOverride) ? titleOverride : "Out of Moves";
            }
            if (_finalScoreText != null) _finalScoreText.text = finalScore.ToString("N0");
            if (_gameOverBestScoreText != null)
            {
                _gameOverBestScoreText.text = !string.IsNullOrEmpty(subLabelOverride)
                    ? subLabelOverride
                    : $"Best {bestScore:N0}";
            }
            if (_watchAdButton != null) _watchAdButton.gameObject.SetActive(showBonusMoves);

            UpdateRunStatsText(_gameOverPanel, ref _gameOverRunStatsText, new Vector2(0f, showBonusMoves ? 24f : 10f), highestColor, bestCombo);
            EnsurePeekButton(_gameOverPanel, ref _gameOverPeekButton, new Vector2(0f, showBonusMoves ? -158f : -118f));
        }

        private void SetGameOverDialogLayout(bool showWatchAd)
        {
            if (_gameOverPanel == null) return;
            Transform dialog = _gameOverPanel.transform.Find("Dialog");
            Transform cap = dialog != null ? dialog.Find("Cap") : null;
            Transform lip = dialog != null ? dialog.Find("Lip") : null;
            float dialogH = showWatchAd ? 390f : 330f;
            if (dialog is RectTransform dRect) dRect.sizeDelta = new Vector2(dRect.sizeDelta.x, dialogH);
            if (cap is RectTransform cRect && Mathf.Approximately(cRect.anchorMin.y, cRect.anchorMax.y))
                cRect.sizeDelta = new Vector2(cRect.sizeDelta.x, dialogH);
            if (lip is RectTransform lRect && Mathf.Approximately(lRect.anchorMin.y, lRect.anchorMax.y))
                lRect.sizeDelta = new Vector2(lRect.sizeDelta.x, dialogH);

            Transform root = (dialog != null && dialog.Find("Title") != null) ? dialog : cap;
            if (root == null) return;

            if (root.Find("Title") is RectTransform titleRect)
                titleRect.anchoredPosition = new Vector2(0f, showWatchAd ? 152f : 124f);
            if (root.Find("SummaryCard") is RectTransform summaryRect)
                summaryRect.anchoredPosition = new Vector2(0f, showWatchAd ? 84f : 56f);
            if (_watchAdButton != null && _watchAdButton.transform is RectTransform adRect)
                adRect.anchoredPosition = new Vector2(0f, -22f);

            float rowY = showWatchAd ? -86f : -46f;
            if (_retryButton != null && _retryButton.transform is RectTransform retryRect)
                retryRect.anchoredPosition = new Vector2(retryRect.anchoredPosition.x, rowY);
            if (_gameOverHomeButton != null && _gameOverHomeButton.transform is RectTransform homeRect)
                homeRect.anchoredPosition = new Vector2(homeRect.anchoredPosition.x, rowY);
        }

        public void ShowLevelVictory(
            int level,
            int stars,
            int score,
            ColorType targetColor,
            int movesLeft = 0,
            int starBonus = 0,
            ColorType highestColor = ColorType.None,
            int bestCombo = 0)
        {
            AudioService.Instance?.PlayVictory();
            HapticService.Instance?.PlayVictoryPulse();

            if (_victoryPanel == null) return;

            SetVictoryDialogLayout(isDaily: false, isArchive: false);
            ModalAnimator.Show(this, _victoryPanel);
            if (_victoryShareButton != null) _victoryShareButton.gameObject.SetActive(false);

            GameModeCatalog.GetChapterInfo(level, out int chapterNum, out _);
            if (_victoryEyebrowText != null) _victoryEyebrowText.text = $"CHAPTER {chapterNum} · LEVEL {level} COMPLETE";
            if (_victoryTitleText != null) _victoryTitleText.text = "Radiant Clear!";
            if (_starsText != null)
            {
                string colorName = ColorMixingMatrix.GetDisplayName(targetColor);
                _starsText.text = targetColor != ColorType.None ? $"Make {colorName}" : "Target Cleared";
            }

            ApplyTargetForgedShowcase(targetColor);

            if (_starsContainer != null) _starsContainer.SetActive(true);
            if (_starIcons != null && _starIcons.Length > 0)
            {
                for (int i = 0; i < _starIcons.Length; i++)
                {
                    if (_starIcons[i] != null)
                    {
                        _starIcons[i].color = ColorFusionTheme.GetColor(ThemeRole.OutlineVariant);
                        _starIcons[i].transform.localScale = Vector3.one * 0.72f;
                    }
                }
                if (gameObject.activeInHierarchy) StartCoroutine(AnimateVictoryStarsRoutine(stars));
            }

            if (_victoryScoreText != null) _victoryScoreText.text = $"{score:N0}";
            if (_victoryMovesLeftText != null) _victoryMovesLeftText.text = $"+{movesLeft}";
            if (_victoryMovesContainer != null)
            {
                _victoryMovesContainer.SetActive(true);
                var ml = _victoryMovesContainer.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (ml != null) ml.text = "Moves Left";
            }
            if (_victoryComboText != null) _victoryComboText.text = $"{Mathf.Max(1, bestCombo)}×";
            if (_victoryComboContainer != null) _victoryComboContainer.SetActive(true);
            if (_victoryStarBonusPill != null) _victoryStarBonusPill.SetActive(false);
            if (_victoryRunStatsText != null) _victoryRunStatsText.gameObject.SetActive(false);

            bool hasNext = level < LevelManager.TotalLevels;
            if (_nextLevelButton != null) _nextLevelButton.gameObject.SetActive(hasNext);
            if (_nextLevelButtonText != null) _nextLevelButtonText.text = hasNext ? "Next Level" : "All Levels Complete";
            if (_victoryReplayButton != null) _victoryReplayButton.gameObject.SetActive(true);
            if (_victoryStagesButton != null) _victoryStagesButton.gameObject.SetActive(true);
            if (_victoryHomeButton != null) _victoryHomeButton.gameObject.SetActive(false);

            EnsurePeekButton(_victoryPanel, ref _victoryPeekButton, new Vector2(0f, -214f));
        }

        private void ApplyTargetForgedShowcase(ColorType targetColor)
        {
            _lastTargetColor = targetColor;
            if (_victoryTargetShowcase != null) _victoryTargetShowcase.SetActive(targetColor != ColorType.None);
            if (targetColor == ColorType.None) return;

            TileVisualStyle style = ColorPalette.GetStyle(targetColor);
            if (_victoryTargetBadgeBg != null) _victoryTargetBadgeBg.color = style.FillColor;
            if (_victoryTargetBadgeLip != null) _victoryTargetBadgeLip.color = style.BorderColor;
            if (_victoryTargetIcon != null)
            {
                Sprite geo = Resources.Load<Sprite>(style.IconResourcePath);
                _victoryTargetIcon.sprite = geo;
                _victoryTargetIcon.color = style.IconColor;
                _victoryTargetIcon.enabled = geo != null;
            }
            if (_victoryTargetCornerSymbolText != null)
            {
                _victoryTargetCornerSymbolText.text = style.Symbol;
                _victoryTargetCornerSymbolText.color = style.TextColor;
                _victoryTargetCornerSymbolText.gameObject.SetActive(ColorFusionTheme.TileSymbolsEnabled && !string.IsNullOrEmpty(style.Symbol));
            }
            if (_victoryTargetSymbolText != null)
            {
                _victoryTargetSymbolText.text = style.Label;
                _victoryTargetSymbolText.color = style.TextColor;
            }
            if (_victoryTargetNameText != null)
            {
                _victoryTargetNameText.text = $"Make {ColorMixingMatrix.GetDisplayName(targetColor)}";
            }
        }

        private IEnumerator AnimateVictoryStarsRoutine(int earnedStars)
        {
            if (_starIcons == null) yield break;
            yield return new WaitForSecondsRealtime(0.16f);

            Color starGold = ColorPalette.GetStyle(ColorType.Yellow).FillColor;
            for (int i = 0; i < _starIcons.Length && i < earnedStars; i++)
            {
                Image star = _starIcons[i];
                if (star == null) continue;

                star.color = starGold;
                HapticService.Instance?.PlayLightTick();

                float elapsed = 0f;
                const float popDur = 0.22f;
                while (elapsed < popDur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / popDur);
                    float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.30f;
                    star.transform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                star.transform.localScale = Vector3.one;
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        public void ShowDailyVictory(
            int score,
            int streak,
            bool isArchive = false,
            ColorType highestColor = ColorType.None,
            int bestCombo = 0,
            string activeDateString = null,
            ColorType targetColor = ColorType.Gold)
        {
            AudioService.Instance?.PlayVictory();
            HapticService.Instance?.PlayVictoryPulse();

            if (_victoryPanel == null) return;

            EnsureDailyShareButton(_victoryPanel);
            SetVictoryDialogLayout(isDaily: true, isArchive: isArchive);
            ModalAnimator.Show(this, _victoryPanel);

            if (_victoryEyebrowText != null)
            {
                _victoryEyebrowText.text = isArchive ? "DAILY ARCHIVE COMPLETE" : $"DAILY CHALLENGE · {streak}D STREAK";
            }
            if (_victoryTitleText != null) _victoryTitleText.text = isArchive ? "Archive Solved!" : "Daily Clear!";
            if (_starsContainer != null) _starsContainer.SetActive(true);
            if (_starIcons != null)
            {
                Color starGold = ColorPalette.GetStyle(ColorType.Yellow).FillColor;
                for (int i = 0; i < _starIcons.Length; i++)
                {
                    if (_starIcons[i] != null)
                    {
                        _starIcons[i].color = starGold;
                        _starIcons[i].transform.localScale = Vector3.one;
                    }
                }
            }
            if (_starsText != null)
            {
                string targetName = ColorMixingMatrix.GetDisplayName(targetColor);
                _starsText.text = isArchive ? $"Archive {targetName} · Solved" : $"Created {targetName} · {streak}-day streak";
            }

            ApplyTargetForgedShowcase(targetColor);
            if (_victoryScoreText != null) _victoryScoreText.text = $"{score:N0}";
            if (_victoryMovesLeftText != null) _victoryMovesLeftText.text = $"{streak}d";
            if (_victoryMovesContainer != null)
            {
                _victoryMovesContainer.SetActive(_victoryComboContainer != null);
                var ml = _victoryMovesContainer.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (ml != null) ml.text = "Streak";
            }
            if (_victoryComboText != null) _victoryComboText.text = $"{Mathf.Max(1, bestCombo)}×";
            if (_victoryComboContainer != null) _victoryComboContainer.SetActive(true);
            if (_victoryStarBonusPill != null) _victoryStarBonusPill.SetActive(false);

            if (_nextLevelButton != null) _nextLevelButton.gameObject.SetActive(false);
            if (_victoryReplayButton != null) _victoryReplayButton.gameObject.SetActive(isArchive);
            if (_victoryStagesButton != null) _victoryStagesButton.gameObject.SetActive(false);
            if (_victoryHomeButton != null) _victoryHomeButton.gameObject.SetActive(true);
            if (_victoryShareButton != null) _victoryShareButton.gameObject.SetActive(true);

            string dateLabel = string.IsNullOrEmpty(activeDateString) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : activeDateString;
            string bestColorLabel = highestColor != ColorType.None ? ColorMixingMatrix.GetDisplayName(highestColor) : "";
            _pendingDailyShareText =
                $"Color Fusion Daily ({dateLabel})\n" +
                $"Score: {score:N0}" +
                (!string.IsNullOrEmpty(bestColorLabel) ? $" · Best Color: {bestColorLabel}" : "") +
                (bestCombo > 1 ? $" · Best Combo: ×{bestCombo}" : "") +
                (!isArchive ? $" · Streak: {streak}d" : " · Archive");

            UpdateRunStatsText(_victoryPanel, ref _victoryRunStatsText, new Vector2(0f, -61f), highestColor, bestCombo);
            EnsurePeekButton(_victoryPanel, ref _victoryPeekButton, new Vector2(0f, -214f));
        }

        private void SetVictoryDialogLayout(bool isDaily, bool isArchive)
        {
            if (_victoryPanel == null) return;
            Transform dialog = _victoryPanel.transform.Find("Dialog");
            Transform cap = dialog != null ? dialog.Find("Cap") : null;
            Transform lip = dialog != null ? dialog.Find("Lip") : null;
            if (dialog is RectTransform dRect && dRect.sizeDelta.y > 0)
            {
                float h = dRect.sizeDelta.y;
                if (cap is RectTransform cRect && Mathf.Approximately(cRect.anchorMin.y, cRect.anchorMax.y))
                    cRect.sizeDelta = new Vector2(cRect.sizeDelta.x, h);
                if (lip is RectTransform lRect && Mathf.Approximately(lRect.anchorMin.y, lRect.anchorMax.y))
                    lRect.sizeDelta = new Vector2(lRect.sizeDelta.x, h);
            }

            if (isDaily)
            {
                if (_victoryShareButton != null && _victoryShareButton.transform is RectTransform shareRt)
                {
                    shareRt.anchoredPosition = new Vector2(0f, -104f);
                    shareRt.sizeDelta = new Vector2(302f, 50f);
                }
                if (isArchive)
                {
                    SetStitchButtonRect(_victoryReplayButton, -77f, -172f, 146f);
                    SetStitchButtonRect(_victoryHomeButton, 77f, -172f, 146f);
                }
                else
                {
                    SetStitchButtonRect(_victoryHomeButton, 0f, -172f, 302f);
                }
            }
            else
            {
                SetStitchButtonRect(_victoryReplayButton, -77f, -172f, 146f);
                SetStitchButtonRect(_victoryStagesButton, 77f, -172f, 146f);
            }
        }

        private void UpdateRunStatsText(GameObject panel, ref TextMeshProUGUI label, Vector2 anchoredPos, ColorType highestColor, int bestCombo)
        {
            if (panel == null) return;
            Transform dialog = panel.transform.Find("Dialog");
            Transform root = (dialog != null && dialog.Find("SummaryCard") != null) ? dialog : (panel.transform.Find("Dialog/Cap") ?? dialog);
            if (root == null) return;

            if (label == null)
            {
                var go = new GameObject("RunStatsText");
                go.transform.SetParent(root, false);
                var rect = go.AddComponent<RectTransform>();
                rect.sizeDelta = new Vector2(300f, 20f);
                label = go.AddComponent<TextMeshProUGUI>();
                label.fontSize = 12f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                var font = GetSecondaryLabelFont();
                if (font != null) label.font = font;
            }

            label.rectTransform.anchoredPosition = anchoredPos;
            label.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);

            bool hasStats = highestColor != ColorType.None || bestCombo > 1;
            label.gameObject.SetActive(hasStats);
            if (hasStats)
            {
                string colorPart = highestColor != ColorType.None ? $"Best Color: {ColorMixingMatrix.GetDisplayName(highestColor)}" : "";
                string comboPart = bestCombo > 1 ? $"Best Combo: ×{bestCombo}" : "";
                label.text = !string.IsNullOrEmpty(colorPart) && !string.IsNullOrEmpty(comboPart)
                    ? $"{colorPart}  ·  {comboPart}"
                    : (!string.IsNullOrEmpty(colorPart) ? colorPart : comboPart);
            }
        }

        private void EnsurePeekButton(GameObject panel, ref Button peekBtn, Vector2 anchoredPos)
        {
            if (panel == null) return;
            Transform dialog = panel.transform.Find("Dialog");
            Transform root = (dialog != null && dialog.Find("SummaryCard") != null) ? dialog : (panel.transform.Find("Dialog/Cap") ?? dialog);
            if (root == null) return;

            if (peekBtn == null)
            {
                var go = new GameObject("PeekBoardButton");
                go.transform.SetParent(root, false);
                var rect = go.AddComponent<RectTransform>();
                rect.sizeDelta = new Vector2(156f, 26f);
                var img = go.AddComponent<Image>();
                img.sprite = _victoryReplayButton?.transform.Find("Cap")?.GetComponent<Image>()?.sprite
                    ?? Resources.Load<Sprite>("UI/Sprites/RoundedRect64");
                img.type = Image.Type.Sliced;
                img.color = ColorFusionTheme.GetColor(ThemeRole.SurfaceContainerLow);
                peekBtn = go.AddComponent<Button>();
                peekBtn.targetGraphic = img;

                var lblGo = new GameObject("Label");
                lblGo.transform.SetParent(go.transform, false);
                var lblRect = lblGo.AddComponent<RectTransform>();
                lblRect.anchorMin = Vector2.zero;
                lblRect.anchorMax = Vector2.one;
                lblRect.offsetMin = Vector2.zero;
                lblRect.offsetMax = Vector2.zero;
                var lbl = lblGo.AddComponent<TextMeshProUGUI>();
                lbl.text = "Hold to View Board";
                lbl.fontSize = 11f;
                lbl.fontStyle = FontStyles.Bold;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
                lbl.raycastTarget = false;
                var peekFont = GetSecondaryLabelFont();
                if (peekFont != null) lbl.font = peekFont;

                var hold = go.AddComponent<ModalPeekHoldHandler>();
                hold.Initialize(panel);
            }

            peekBtn.GetComponent<RectTransform>().anchoredPosition = anchoredPos;
            var bg = peekBtn.GetComponent<Image>();
            if (bg != null) bg.color = ColorFusionTheme.GetColor(ThemeRole.SurfaceContainerLow);
            var txt = peekBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
        }

        private TMP_FontAsset GetSecondaryLabelFont()
        {
            if (_starsText != null && _starsText.font != null) return _starsText.font;
            if (_gameOverBestScoreText != null && _gameOverBestScoreText.font != null) return _gameOverBestScoreText.font;
            return _victoryScoreText != null ? _victoryScoreText.font : null;
        }

        private void EnsureDailyShareButton(GameObject victoryPanel)
        {
            if (victoryPanel == null || _victoryShareButton != null) return;
            Transform dialog = victoryPanel.transform.Find("Dialog");
            Transform root = (dialog != null && dialog.Find("SummaryCard") != null) ? dialog : (victoryPanel.transform.Find("Dialog/Cap") ?? dialog);
            if (root == null) return;

            var go = new GameObject("ShareDailyButton");
            go.transform.SetParent(root, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(302f, 50f);

            var img = go.AddComponent<Image>();
            img.sprite = _nextLevelButton?.transform.Find("Cap")?.GetComponent<Image>()?.sprite
                ?? Resources.Load<Sprite>("UI/Sprites/RoundedRect16")
                ?? Resources.Load<Sprite>("UI/Sprites/RoundedRect64");
            img.type = Image.Type.Sliced;
            img.color = ColorFusionTheme.GetColor(ThemeRole.PrimaryAction);
            _victoryShareButton = go.AddComponent<Button>();
            _victoryShareButton.targetGraphic = img;
            _victoryShareButton.onClick.AddListener(OnShareDailyClicked);

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            var lblRect = lblGo.AddComponent<RectTransform>();
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = Vector2.zero;
            lblRect.offsetMax = Vector2.zero;
            var lbl = lblGo.AddComponent<TextMeshProUGUI>();
            lbl.text = "Share Result";
            lbl.fontSize = 15f;
            lbl.fontStyle = FontStyles.Bold;
            lbl.alignment = TextAlignmentOptions.Center;
            lbl.color = ColorFusionTheme.GetColor(ThemeRole.OnPrimaryAction);
            lbl.raycastTarget = false;
            if (_victoryScoreText != null && _victoryScoreText.font != null) lbl.font = _victoryScoreText.font;
        }

        private void OnShareDailyClicked()
        {
            OnBtnTap();
            if (string.IsNullOrEmpty(_pendingDailyShareText)) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intentObj = new AndroidJavaObject("android.content.Intent"))
                {
                    intentObj.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                    intentObj.Call<AndroidJavaObject>("setType", "text/plain");
                    intentObj.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), _pendingDailyShareText);
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intentObj, "Share Daily Score"))
                    {
                        currentActivity.Call("startActivity", chooser);
                    }
                }
                return;
            }
            catch { }
#endif
            GUIUtility.systemCopyBuffer = _pendingDailyShareText;
            ExitToast.Instance?.Show("Daily result copied to clipboard!", 2.0f);
        }

        private static void SetStitchButtonRect(Button btn, float x, float y, float width)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
            if (rt.Find("Cap") is RectTransform cap)
            {
                if (Mathf.Approximately(cap.anchorMin.x, cap.anchorMax.x))
                    cap.sizeDelta = new Vector2(width, cap.sizeDelta.y);
                if (cap.Find("Label") is RectTransform lblRect)
                {
                    bool hasIcon = cap.Find("Icon") != null;
                    lblRect.sizeDelta = new Vector2(Mathf.Max(32f, width - (hasIcon ? 42f : 16f)), lblRect.sizeDelta.y);
                }
            }
            if (rt.Find("Lip") is RectTransform lip && Mathf.Approximately(lip.anchorMin.x, lip.anchorMax.x))
                lip.sizeDelta = new Vector2(width, lip.sizeDelta.y);
            if (rt.Find("Border") is RectTransform border && Mathf.Approximately(border.anchorMin.x, border.anchorMax.x))
                border.sizeDelta = new Vector2(width + 2f, border.sizeDelta.y);
        }

        private void OnWatchAdMovesClicked()
        {
            OnBtnTap();
            if (AdService.Instance != null)
            {
                AdService.Instance.ShowRewardedAd(
                    () =>
                    {
                        GameManager.Instance?.AddBonusMoves(5);
                    },
                    () =>
                    {
                        ExitToast.Instance?.Show("Ad not ready yet. Try again shortly.", 2.0f);
                    });
            }
        }
    }

    public class ModalPeekHoldHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private GameObject _modalPanel;
        private CanvasGroup _canvasGroup;

        public void Initialize(GameObject modalPanel)
        {
            _modalPanel = modalPanel;
            if (_modalPanel != null)
            {
                _canvasGroup = _modalPanel.GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = _modalPanel.AddComponent<CanvasGroup>();
            }
        }

        public void OnPointerDown(PointerEventData eventData) => SetPeekAlpha(0.05f);
        public void OnPointerUp(PointerEventData eventData) => SetPeekAlpha(1f);
        public void OnPointerExit(PointerEventData eventData) => SetPeekAlpha(1f);
        private void OnDisable() => SetPeekAlpha(1f);

        private void SetPeekAlpha(float alpha)
        {
            if (_canvasGroup != null) _canvasGroup.alpha = alpha;
        }
    }
}

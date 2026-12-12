using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using ColorFusion.Core;
using ColorFusion.Services;
using ColorFusion.UI;

namespace ColorFusion.Gameplay
{
    /// <summary>
    /// Connects pure 4x4 BoardModel logic with Unity UI:
    /// swipe-to-preview with tile dimming & result badge, press-and-release Bleach confirmation
    /// with shatter VFX, Shuffle + deadlock recovery, interactive first-run tutorial, and 5.5s idle hints.
    /// Also preserves standalone Save/Restore methods for PlayMode integration tests.
    /// </summary>
    public class BoardController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public const string BestScoreKeyPrefix = "CF_BestScore_";
        public const string TutorialSeenKey = "CF_TutorialSeen";
        public const string HighestColorRecordKey = "CF_HighestColorRecord";
        public const string SavedGameKey = "CF_SavedGameState";

        [Header("Board Layout & Prefabs")]
        public RectTransform BoardContainer;
        public RectTransform TilesLayer;
        public RectTransform EffectsLayer;
        public GameObject TilePrefab;
        public GameObject CellSlotPrefab;
        public GameObject FloatingPopupPrefab;
        public GameObject ShockwavePrefab;
        public float CellSize = 72f;
        public float CellSpacing = 8f;

        [Header("Top Drag Preview Badge")]
        public GameObject PreviewBadge;
        public Image PreviewBadgeBg;
        public TextMeshProUGUI PreviewBadgeText;

        [Header("Feedback")]
        public CameraShaker BoardShaker;

        public BoardModel Model { get; private set; }
        public bool IsInteractable { get; set; } = false;
        public bool IsBleachModeActive { get; private set; } = false;
        public bool CanUndo => Model != null && Model.CanUndo;

        public event Action<int, int> OnScoreAdded; // pointsEarned, totalScore
        public event Action<ColorType, int> OnMoveCompleted; // highestMergedColor, pointsEarned
        public event Action OnUndoMoveConsumed;
        public event Action<ColorType> OnNextTileUpdated;
        public event Action<bool> OnBleachModeToggled;
        public event Action OnGameOverTriggered;
        public event Action<string, string, Color, Color> OnLiveCalloutChanged;

        private readonly Dictionary<int, TileView> _tileViews = new Dictionary<int, TileView>();
        private readonly HashSet<int> _previewMergingIds = new HashSet<int>();
        private readonly List<GameObject> _spawnedSlots = new List<GameObject>();
        private readonly List<TileView> _activeHintTiles = new List<TileView>();

        private bool _isAnimating;
        private float _animLockStartTime = -1f;
        private bool _pointerDown;
        private Vector2 _pointerStartPos;
        private TileView _bleachTargetTile;
        private bool _bleachOverTarget;
        private Canvas _rootCanvas;

        private float _idleTimer;
        private bool _isShowingHint;
        private string _lastPreviewKey;
        private GameObject _tutorialOverlay;
        private Coroutine _tutorialCoroutine;
        private bool _isTutorialActive;

        private const float PreviewThresholdPx = 12f;
        private const float SwipeThresholdPx = 24f;
        private const float IdleHintDelaySeconds = 5.5f;

        private void Awake()
        {
            IsInteractable = false;
            if (BoardContainer == null) BoardContainer = GetComponent<RectTransform>();
            if (TilesLayer == null) TilesLayer = BoardContainer;
            _rootCanvas = GetComponentInParent<Canvas>();
            ConfigurePreviewBadgeText();
            if (PreviewBadge != null) PreviewBadge.SetActive(false);
        }

        private void Start()
        {
            if (BoardShaker != null && BoardContainer != null)
            {
                BoardShaker.SetTarget(BoardContainer);
            }

            if (Model == null)
            {
                Model = new BoardModel(4, 4);
                Model.OnBoardRestored += RebuildAllTileViews;
                Model.OnNextTileChanged += HandleModelNextTileChanged;
                Model.OnGameOver += HandleModelGameOver;
            }
        }

        private void ConfigurePreviewBadgeText()
        {
            if (PreviewBadgeText == null) return;
            PreviewBadgeText.enableAutoSizing = true;
            PreviewBadgeText.fontSizeMin = 11f;
            PreviewBadgeText.fontSizeMax = 15f;
            PreviewBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            PreviewBadgeText.overflowMode = TextOverflowModes.Truncate;
            RectTransform pbRect = PreviewBadgeText.rectTransform;
            pbRect.offsetMin = new Vector2(8f, 2f);
            pbRect.offsetMax = new Vector2(-8f, -2f);
        }

        private void SetAnimationLock(bool locked)
        {
            _isAnimating = locked;
            _animLockStartTime = locked ? Time.unscaledTime : -1f;
            if (locked) IsInteractable = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                _pointerDown = false;
                _bleachTargetTile = null;
                ClearSwipePreview();
            }
        }

        private void Update()
        {
            if (_isAnimating)
            {
                if (_animLockStartTime < 0f) _animLockStartTime = Time.unscaledTime;
                else if (Time.unscaledTime - _animLockStartTime > 0.70f)
                {
                    SetAnimationLock(false);
                    _pointerDown = false;
                    if (Model != null && !Model.IsGameOver) IsInteractable = true;
                }
            }
            else
            {
                _animLockStartTime = -1f;
                if (Model != null && !Model.IsGameOver && !IsInteractable &&
                    GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                {
                    IsInteractable = true;
                }
            }

            if (_bleachTargetTile != null)
            {
                HandleBleachTargetUpdate();
                return;
            }

            if (IsInteractable && !_isAnimating && !IsBleachModeActive && Model != null && !Model.IsGameOver)
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) ExecuteSwipe(SwipeDirection.Left);
                    else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) ExecuteSwipe(SwipeDirection.Right);
                    else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) ExecuteSwipe(SwipeDirection.Up);
                    else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) ExecuteSwipe(SwipeDirection.Down);
                }
#endif

                if (!_pointerDown && !_isTutorialActive)
                {
                    _idleTimer += Time.deltaTime;
                    if (_idleTimer >= IdleHintDelaySeconds && !_isShowingHint)
                    {
                        ShowIdleHint();
                    }
                }
            }
        }

        private void HandleBleachTargetUpdate()
        {
            TryGetPointerState(out bool released, out Vector2 screenPos);
            if (!released && _bleachTargetTile != null && TryScreenToBoardLocal(screenPos, out Vector2 localPos))
            {
                Vector2 tileCenter = GridToAnchoredPos(_bleachTargetTile.GridPos);
                float hitRadius = CellSize * 0.65f;
                _bleachOverTarget = (localPos - tileCenter).sqrMagnitude <= hitRadius * hitRadius;
                _bleachTargetTile.SetBleachTarget(_bleachOverTarget);
            }

            if (released)
            {
                TileView target = _bleachTargetTile;
                bool confirm = _bleachOverTarget;
                _bleachTargetTile = null;
                _bleachOverTarget = false;
                if (target != null)
                {
                    target.SetBleachTarget(false);
                    if (confirm)
                    {
                        ConfirmBleachErase(target);
                    }
                    else
                    {
                        BoosterManager.Instance?.TriggerMessage("Bleach cancelled — tap a tile to erase");
                    }
                }
            }
        }

        private bool TryScreenToBoardLocal(Vector2 screenPos, out Vector2 localPos)
        {
            Camera uiCam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? _rootCanvas.worldCamera : null;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(BoardContainer, screenPos, uiCam, out localPos);
        }

        private static void TryGetPointerState(out bool released, out Vector2 screenPos)
        {
            released = false;
            screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            var touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.primaryTouch.press.isPressed)
            {
                screenPos = touchscreen.primaryTouch.position.ReadValue();
                return;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                screenPos = mouse.position.ReadValue();
                return;
            }
            released = true;
#else
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) released = true;
                screenPos = t.position;
            }
            else if (Input.GetMouseButton(0))
            {
                screenPos = Input.mousePosition;
            }
            else
            {
                released = true;
            }
#endif
        }

        public void StartNewGame(int? seed = null)
        {
            StopAllCoroutines();
            ClearTutorialOverlay();
            ClearBoard();
            _isAnimating = false;
            _pointerDown = false;
            SetBleachMode(false);
            ResetIdleHint();

            if (Model == null)
            {
                Model = new BoardModel(4, 4, seed);
            }
            else
            {
                Model.OnBoardRestored -= RebuildAllTileViews;
                Model.OnNextTileChanged -= HandleModelNextTileChanged;
                Model.OnGameOver -= HandleModelGameOver;
                Model = new BoardModel(4, 4, seed);
            }

            Model.OnBoardRestored += RebuildAllTileViews;
            Model.OnNextTileChanged += HandleModelNextTileChanged;
            Model.OnGameOver += HandleModelGameOver;

            EnsureCellBackgrounds();
            Model.InitializeBoard(seed);
            OnNextTileUpdated?.Invoke(Model.NextTileColor);
            NotifyLiveCallout();
            IsInteractable = true;

            if (PlayerPrefs.GetInt(TutorialSeenKey, 0) == 0 && gameObject.activeInHierarchy)
            {
                ShowFirstMoveTutorial();
            }
        }

        // Backward-compatible helper used by standalone PlayMode tests
        public void StartMode(GameMode mode, int level = 1)
        {
            int? seed = mode == GameMode.DailyChallenge ? GameModeCatalog.GetDailySeed() : (int?)null;
            StartNewGame(seed);
            if (mode == GameMode.Classic)
            {
                SaveActiveGameState();
            }
        }

        public bool RestoreSavedBoard(int width, int height, int[] flatColors, int totalScore, ColorType nextTileColor, int bleachRemaining)
        {
            StopAllCoroutines();
            ClearTutorialOverlay();
            ClearBoard();
            _isAnimating = false;
            _pointerDown = false;
            SetBleachMode(false);
            ResetIdleHint();

            if (Model == null)
            {
                Model = new BoardModel(4, 4);
                Model.OnBoardRestored += RebuildAllTileViews;
                Model.OnNextTileChanged += HandleModelNextTileChanged;
                Model.OnGameOver += HandleModelGameOver;
            }

            EnsureCellBackgrounds();
            if (!Model.TryRestoreState(width, height, flatColors, totalScore, nextTileColor, bleachRemaining) || Model.IsGameOver)
            {
                return false;
            }

            OnNextTileUpdated?.Invoke(Model.NextTileColor);
            NotifyLiveCallout();
            IsInteractable = true;
            return true;
        }

        private void EnsureCellBackgrounds()
        {
            if (_spawnedSlots.Count > 0 || CellSlotPrefab == null || BoardContainer == null) return;
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    GameObject bg = Instantiate(CellSlotPrefab, BoardContainer);
                    bg.transform.SetAsFirstSibling();
                    var rect = bg.GetComponent<RectTransform>();
                    rect.sizeDelta = new Vector2(CellSize, CellSize);
                    rect.anchoredPosition = GridToAnchoredPos(new GridPosition(x, y));
                    _spawnedSlots.Add(bg);
                }
            }
        }

        private float PreviewThreshold => Screen.dpi > 0f ? Mathf.Max(PreviewThresholdPx, Screen.dpi * 0.04f) : PreviewThresholdPx;
        private float SwipeReleaseThreshold => Screen.dpi > 0f ? Mathf.Max(SwipeThresholdPx, Screen.dpi * 0.11f) : SwipeThresholdPx;
        private float SwipeCommitDragThreshold => Screen.dpi > 0f ? Mathf.Max(90f, Screen.dpi * 0.28f) : 90f;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Model == null || Model.IsGameOver) return;
            if (_isAnimating && _animLockStartTime >= 0f && (Time.unscaledTime - _animLockStartTime) > 0.35f)
            {
                SetAnimationLock(false);
                IsInteractable = true;
            }
            if (!IsInteractable || _isAnimating) return;
            ResetIdleHint();

            if (IsBleachModeActive)
            {
                SetBleachMode(false);
                HapticService.Instance?.PlayLightTick();
                return;
            }

            _pointerDown = true;
            _pointerStartPos = eventData != null ? eventData.position : Vector2.zero;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_pointerDown && IsInteractable && !_isAnimating && !IsBleachModeActive && Model != null && !Model.IsGameOver)
            {
                _pointerDown = true;
                _pointerStartPos = eventData != null ? eventData.pressPosition : Vector2.zero;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_pointerDown || !IsInteractable || _isAnimating || IsBleachModeActive || Model == null) return;
            if (eventData == null) return;

            Vector2 delta = eventData.position - _pointerStartPos;
            if (delta.magnitude >= SwipeCommitDragThreshold)
            {
                _pointerDown = false;
                ClearSwipePreview();
                ExecuteSwipe(ResolveDirection(delta));
                return;
            }

            if (delta.magnitude >= PreviewThreshold)
            {
                ShowSwipePreview(ResolveDirection(delta));
            }
            else
            {
                ClearSwipePreview();
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            OnPointerUp(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pointerDown) return;
            _pointerDown = false;
            ClearSwipePreview();

            if (!IsInteractable || _isAnimating || IsBleachModeActive || Model == null || eventData == null) return;

            Vector2 delta = eventData.position - _pointerStartPos;
            if (delta.magnitude >= SwipeReleaseThreshold)
            {
                ExecuteSwipe(ResolveDirection(delta));
            }
        }

        private void ShowSwipePreview(SwipeDirection dir)
        {
            bool valid = Model.PreviewSwipe(dir, _previewMergingIds, out SwipePreviewInfo info);
            bool hasMerges = valid && info.MergeCount > 0;

            foreach (var kvp in _tileViews)
            {
                if (kvp.Value == null) continue;
                bool isMerging = hasMerges && _previewMergingIds.Contains(kvp.Key);
                kvp.Value.SetSwipePreviewState(isMerging: isMerging, isDimmed: hasMerges && !isMerging);
            }

            if (PreviewBadge == null) return;

            PreviewBadge.SetActive(true);
            PreviewBadge.transform.SetAsLastSibling();

            string arrow = dir == SwipeDirection.Up ? "↑" : dir == SwipeDirection.Down ? "↓" : dir == SwipeDirection.Left ? "←" : "→";
            string previewKey;
            if (!valid)
            {
                previewKey = $"BLOCKED_{arrow}";
                if (PreviewBadgeBg != null) PreviewBadgeBg.color = ColorPalette.Hex("#EF4444");
                if (PreviewBadgeText != null)
                {
                    PreviewBadgeText.text = $"{arrow} BLOCKED";
                    PreviewBadgeText.color = Color.white;
                }
            }
            else if (hasMerges && info.HighestResultColor != ColorType.None)
            {
                TileVisualStyle style = ColorPalette.GetStyle(info.HighestResultColor);
                previewKey = $"{info.HighestResultColor}_{info.MergeCount}";
                if (PreviewBadgeBg != null) PreviewBadgeBg.color = style.FillColor;
                if (PreviewBadgeText != null)
                {
                    PreviewBadgeText.text = info.MergeCount > 1
                        ? $"{arrow} {style.Label} <size=68%>×{info.MergeCount}</size>"
                        : $"{arrow} {style.Label}";
                    PreviewBadgeText.color = style.TextColor;
                }
            }
            else
            {
                previewKey = $"SLIDE_{arrow}";
                if (PreviewBadgeBg != null) PreviewBadgeBg.color = ColorPalette.Hex("#475569");
                if (PreviewBadgeText != null)
                {
                    PreviewBadgeText.text = $"{arrow} SLIDE";
                    PreviewBadgeText.color = Color.white;
                }
            }

            UpdatePreviewBadgeSize();
            if (previewKey != _lastPreviewKey)
            {
                _lastPreviewKey = previewKey;
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(PopRectRoutine(PreviewBadge.transform));
                }
            }
        }

        private void ClearSwipePreview()
        {
            _previewMergingIds.Clear();
            _lastPreviewKey = null;
            foreach (var kvp in _tileViews)
            {
                if (kvp.Value != null) kvp.Value.SetSwipePreviewState(false, false);
            }
            if (PreviewBadge != null) PreviewBadge.SetActive(false);
        }

        private void UpdatePreviewBadgeSize()
        {
            if (PreviewBadge == null || PreviewBadgeText == null) return;
            ConfigurePreviewBadgeText();

            float prefWidth = PreviewBadgeText.GetPreferredValues(PreviewBadgeText.text, 400f, 32f).x;
            float targetWidth = Mathf.Clamp(prefWidth + 24f, 84f, 200f);

            if (PreviewBadge.transform is RectTransform badgeRect)
            {
                badgeRect.sizeDelta = new Vector2(targetWidth, badgeRect.sizeDelta.y);
            }
            if (PreviewBadge.transform.Find("ShadowBase") is RectTransform shadowRect)
            {
                shadowRect.sizeDelta = new Vector2(targetWidth, shadowRect.sizeDelta.y);
            }
            if (PreviewBadge.transform.Find("Cap") is RectTransform capRect)
            {
                capRect.sizeDelta = new Vector2(targetWidth, capRect.sizeDelta.y);
                if (capRect.Find("Gloss") is RectTransform glossRect)
                {
                    glossRect.sizeDelta = new Vector2(Mathf.Max(12f, targetWidth - 14f), glossRect.sizeDelta.y);
                }
            }
        }

        private static SwipeDirection ResolveDirection(Vector2 delta)
        {
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return delta.x >= 0f ? SwipeDirection.Right : SwipeDirection.Left;
            else
                return delta.y >= 0f ? SwipeDirection.Up : SwipeDirection.Down;
        }

        private void ExecuteSwipe(SwipeDirection dir)
        {
            if (!IsInteractable || _isAnimating || Model == null || Model.IsGameOver) return;
            if (IsBleachModeActive) SetBleachMode(false);
            ClearSwipePreview();
            ResetIdleHint();

            SwipeResult result = Model.Swipe(dir);
            if (!result.Moved)
            {
                BoardShaker?.Shake(3f, 0.12f);
                AudioService.Instance?.PlayInvalidSwipe();
                HapticService.Instance?.PlayErrorBuzz();
                return;
            }

            if (_isTutorialActive && result.MergeCount > 0)
            {
                PlayerPrefs.SetInt(TutorialSeenKey, 1);
                PlayerPrefs.Save();
                ClearTutorialOverlay();
            }

            StartCoroutine(AnimateSwipeSequence(result));
        }

        private IEnumerator AnimateSwipeSequence(SwipeResult result)
        {
            SetAnimationLock(true);
            const float slideDuration = 0.11f;

            AudioService.Instance?.PlaySlide();
            if (result.MergeCount == 0) HapticService.Instance?.PlayLightTick();

            foreach (var move in result.Moves)
            {
                if (_tileViews.TryGetValue(move.Tile.Id, out TileView view))
                {
                    view.SetGridPosition(move.To);
                    view.AnimateSlideTo(GridToAnchoredPos(move.To), slideDuration);
                }
            }

            var consumedViews = new List<TileView>();
            foreach (var merge in result.Merges)
            {
                if (_tileViews.TryGetValue(merge.ConsumedTile.Id, out TileView consumedView))
                {
                    _tileViews.Remove(merge.ConsumedTile.Id);
                    consumedView.AnimateSlideTo(GridToAnchoredPos(merge.TargetPosition), slideDuration);
                    consumedViews.Add(consumedView);
                }
            }

            yield return new WaitForSecondsRealtime(slideDuration);

            foreach (var cv in consumedViews)
            {
                if (cv != null) Destroy(cv.gameObject);
            }

            ColorType highestMergedColor = ColorType.None;
            ColorTier highestTier = ColorTier.None;
            foreach (var merge in result.Merges)
            {
                if (_tileViews.TryGetValue(merge.TargetTile.Id, out TileView targetView))
                {
                    targetView.SetGridPosition(merge.TargetPosition);
                    targetView.SetColor(merge.ResultColor);
                    targetView.AnimateMergeSplash();
                }

                if (BoardModel.IsHigherColor(merge.ResultColor, highestMergedColor))
                {
                    highestMergedColor = merge.ResultColor;
                }

                ColorTier tier = ColorMixingMatrix.GetTier(merge.ResultColor);
                if (tier > highestTier) highestTier = tier;

                if (merge.ResultColor != ColorType.Supernova)
                {
                    Vector2 mergePos = GridToAnchoredPos(merge.TargetPosition);
                    Color popupColor = ColorPalette.GetStyle(merge.ResultColor).FillColor;
                    SpawnMergeBurst(mergePos, popupColor, 1.65f);
                    SpawnFloatingPopup($"+{merge.BasePoints * result.ComboMultiplier}", popupColor, mergePos, 1.0f);
                }
            }

            if (result.MergeCount > 0)
            {
                AudioService.Instance?.PlayMerge(highestTier, result.ComboMultiplier);
                HapticService.Instance?.PlayMergePulse();
                CheckRecordColorMilestone(highestMergedColor);

                if (result.ComboMultiplier >= 2)
                {
                    AudioService.Instance?.PlayCombo();
                    SpawnFloatingPopup(
                        $"×{result.ComboMultiplier} COMBO!  +{result.PointsEarned}",
                        ColorPalette.Hex("#FFD166"),
                        new Vector2(0f, 40f),
                        1.25f);
                }
            }

            if (result.Supernovas.Count > 0)
            {
                AudioService.Instance?.PlaySupernova();
                HapticService.Instance?.PlaySupernovaBuzz();
                BoardShaker?.Shake(7f, 0.28f);

                foreach (var sn in result.Supernovas)
                {
                    Vector2 snPos = GridToAnchoredPos(sn.Center);
                    SpawnShockwave(snPos, new Color(1f, 0.88f, 0.45f, 0.9f), 3.6f);
                    foreach (var victim in sn.ClearedTiles)
                    {
                        if (_tileViews.TryGetValue(victim.Id, out TileView victimView))
                        {
                            _tileViews.Remove(victim.Id);
                            victimView.AnimateShrinkAndDestroy(0.16f);
                        }
                    }

                    SpawnFloatingPopup($"SUPERNOVA! +{result.PointsEarned}", Color.white, snPos, 1.35f);
                }

                yield return new WaitForSecondsRealtime(0.16f);
            }

            if (result.SpawnedTile != null)
            {
                TileView spawnedView = CreateTileView(result.SpawnedTile);
                if (spawnedView != null) spawnedView.AnimateSpawnPop(0.15f);
            }

            EnsureBoardNotEmpty();

            if (result.PointsEarned > 0)
            {
                OnScoreAdded?.Invoke(result.PointsEarned, result.TotalScore);
            }

            SetAnimationLock(false);
            IsInteractable = !result.IsGameOver;

            NotifyLiveCallout(highestMergedColor, result.PointsEarned);
            OnMoveCompleted?.Invoke(highestMergedColor, result.PointsEarned);
        }

        private void OnTilePointerDown(TileView tile)
        {
            if (!IsInteractable || _isAnimating || Model == null || Model.IsGameOver) return;
            ResetIdleHint();

            if (!IsBleachModeActive || tile == null) return;

            if (BoosterManager.Instance != null && BoosterManager.Instance.GetCount(BoosterType.Bleach) <= 0)
            {
                SetBleachMode(false);
                BoosterManager.Instance.WatchAdForBooster(BoosterType.Bleach, () => SetBleachMode(true));
                return;
            }

            _bleachTargetTile = tile;
            _bleachOverTarget = true;
            tile.SetBleachTarget(true);
            HapticService.Instance?.PlayLightTick();
        }

        private void OnTilePointerUp(TileView tile)
        {
            if (_bleachTargetTile == null) return;
            TileView target = _bleachTargetTile;
            _bleachTargetTile = null;
            _bleachOverTarget = false;
            target.SetBleachTarget(false);

            if (tile == target)
            {
                ConfirmBleachErase(target);
            }
            else
            {
                BoosterManager.Instance?.TriggerMessage("Bleach cancelled — tap a tile to erase");
            }
        }

        private void ConfirmBleachErase(TileView tile)
        {
            SetBleachMode(false);
            if (tile == null || Model == null) return;
            StartCoroutine(ExecuteBleachBreakSequence(tile));
        }

        private IEnumerator ExecuteBleachBreakSequence(TileView tile)
        {
            SetAnimationLock(true);
            ClearSwipePreview();

            if (BoosterManager.Instance != null && !BoosterManager.Instance.TryConsume(BoosterType.Bleach))
            {
                SetAnimationLock(false);
                IsInteractable = true;
                yield break;
            }

            GridPosition pos = tile.GridPos;
            int id = tile.TileId;
            Vector2 center = GridToAnchoredPos(pos);
            Color tileColor = ColorPalette.GetStyle(tile.ColorValue).FillColor;

            bool consumeModelCount = BoosterManager.Instance == null;
            if (!Model.UseBleach(pos, consumeModelCount))
            {
                if (BoosterManager.Instance != null) BoosterManager.Instance.AddCount(BoosterType.Bleach, 1);
                SetAnimationLock(false);
                IsInteractable = true;
                yield break;
            }

            _tileViews.Remove(id);
            AudioService.Instance?.PlayBleach();
            HapticService.Instance?.PlayMergePulse();
            BoardShaker?.Shake(4.5f, 0.14f);
            SpawnMergeBurst(center, tileColor, 2.0f);
            SpawnBleachShards(center, tileColor);
            tile.AnimateBreak();
            SpawnFloatingPopup("ERASED!", ColorPalette.Hex("#E2E8F0"), center, 0.9f);

            yield return new WaitForSecondsRealtime(0.18f);

            EnsureBoardNotEmpty();

            SetAnimationLock(false);
            IsInteractable = true;
            NotifyLiveCallout();
            GameManager.Instance?.SaveActiveClassicState();
        }

        private void EnsureBoardNotEmpty()
        {
            if (Model == null || Model.GetTileCount() > 0) return;
            var spawned = Model.EnsureMinimumTiles(2);
            foreach (var tm in spawned)
            {
                TileView sv = CreateTileView(tm);
                if (sv != null) sv.AnimateSpawnPop(0.15f);
            }
            if (spawned.Count > 0)
            {
                BoosterManager.Instance?.TriggerMessage("Board cleared — fresh pigments spawned!");
            }
        }

        public void PerformUndo()
        {
            if (Model == null) return;
            if (_isAnimating && _animLockStartTime >= 0f && (Time.unscaledTime - _animLockStartTime) > 0.35f)
            {
                SetAnimationLock(false);
                IsInteractable = true;
            }
            if (!IsInteractable || _isAnimating) return;
            if (BoosterManager.Instance != null && BoosterManager.Instance.GetCount(BoosterType.Undo) <= 0)
            {
                BoosterManager.Instance.WatchAdForBooster(BoosterType.Undo, null);
                return;
            }
            if (!Model.CanUndo)
            {
                BoosterManager.Instance?.TriggerMessage("Make a move first before using Undo!");
                return;
            }
            if (BoosterManager.Instance != null && !BoosterManager.Instance.TryConsume(BoosterType.Undo))
            {
                BoosterManager.Instance.WatchAdForBooster(BoosterType.Undo, null);
                return;
            }

            SetBleachMode(false);
            ClearSwipePreview();
            if (Model.Undo(out bool consumedMove))
            {
                AudioService.Instance?.PlayUndo();
                HapticService.Instance?.PlayLightTick();
                if (consumedMove)
                {
                    OnUndoMoveConsumed?.Invoke();
                }
                NotifyLiveCallout();
                BoosterManager.Instance?.TriggerMessage("Last move undone!");
            }
        }

        public void PerformShuffle()
        {
            if (Model == null || Model.IsGameOver) return;
            if (_isAnimating && _animLockStartTime >= 0f && (Time.unscaledTime - _animLockStartTime) > 0.35f)
            {
                SetAnimationLock(false);
                IsInteractable = true;
            }
            if (!IsInteractable || _isAnimating) return;
            if (BoosterManager.Instance != null && BoosterManager.Instance.GetCount(BoosterType.Shuffle) <= 0)
            {
                BoosterManager.Instance.WatchAdForBooster(BoosterType.Shuffle, null);
                return;
            }
            if (BoosterManager.Instance != null && !BoosterManager.Instance.TryConsume(BoosterType.Shuffle))
            {
                BoosterManager.Instance.WatchAdForBooster(BoosterType.Shuffle, null);
                return;
            }

            SetAnimationLock(true);
            SetBleachMode(false);
            ClearSwipePreview();
            ResetIdleHint();

            AudioService.Instance?.PlayShuffle();
            HapticService.Instance?.PlayMergePulse();
            BoardShaker?.Shake(3.5f, 0.10f);

            List<TileModel> tiles = Model.ShuffleBoard();
            ApplyShuffleVisuals(tiles);
            NotifyLiveCallout();

            StartCoroutine(ReenableInteractivityAfter(0.28f));
            BoosterManager.Instance?.TriggerMessage("Board Shuffled!");
            GameManager.Instance?.SaveActiveClassicState();
        }

        public bool RecoverFromDeadlockIfNeeded()
        {
            if (Model == null || !Model.IsGameOver) return false;

            IsInteractable = false;
            _isAnimating = true;
            ClearSwipePreview();

            List<TileModel> tiles = Model.ShuffleBoard();
            if (gameObject.activeInHierarchy)
            {
                ApplyShuffleVisuals(tiles);
                StartCoroutine(ReenableInteractivityAfter(0.28f));
                BoosterManager.Instance?.TriggerMessage("Board Shuffled for +5 Moves!");
                return true;
            }

            _isAnimating = false;
            IsInteractable = true;
            return false;
        }

        private void ApplyShuffleVisuals(List<TileModel> tiles)
        {
            foreach (var tileModel in tiles)
            {
                if (_tileViews.TryGetValue(tileModel.Id, out TileView view))
                {
                    view.SetGridPosition(tileModel.Position);
                    view.AnimateShuffle(GridToAnchoredPos(tileModel.Position), 0.24f);
                }
            }
        }

        private IEnumerator ReenableInteractivityAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            SetAnimationLock(false);
            IsInteractable = (Model == null || !Model.IsGameOver);
        }

        public void ToggleBleachMode()
        {
            if (Model == null || Model.IsGameOver) return;
            if (_isAnimating && _animLockStartTime >= 0f && (Time.unscaledTime - _animLockStartTime) > 0.35f)
            {
                SetAnimationLock(false);
                IsInteractable = true;
            }
            if (!IsInteractable || _isAnimating) return;

            if (!IsBleachModeActive && BoosterManager.Instance != null && BoosterManager.Instance.GetCount(BoosterType.Bleach) <= 0)
            {
                BoosterManager.Instance.WatchAdForBooster(BoosterType.Bleach, () =>
                {
                    if (Model != null && Model.GetTileCount() > 1)
                    {
                        SetBleachMode(true);
                    }
                });
                return;
            }

            if (!IsBleachModeActive && Model.GetTileCount() <= 1)
            {
                BoosterManager.Instance?.TriggerMessage("Keep at least 1 tile on the board!");
                HapticService.Instance?.PlayLightTick();
                return;
            }

            SetBleachMode(!IsBleachModeActive);
        }

        public void SetBleachMode(bool active)
        {
            IsBleachModeActive = active;
            if (!active && _bleachTargetTile != null)
            {
                _bleachTargetTile.SetBleachTarget(false);
                _bleachTargetTile = null;
            }
            if (active) ResetIdleHint();

            foreach (var kvp in _tileViews)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetBleachHighlight(active);
                    kvp.Value.SetIdlePulse(active, speed: 6f, amplitude: 0.03f);
                }
            }

            OnBleachModeToggled?.Invoke(active);
            if (active)
            {
                BoosterManager.Instance?.TriggerMessage("Tap any tile to erase with Bleach!");
                HapticService.Instance?.PlayLightTick();
            }
        }

        private void ResetIdleHint()
        {
            _idleTimer = 0f;
            if (!_isShowingHint) return;
            _isShowingHint = false;
            foreach (var view in _activeHintTiles)
            {
                if (view != null) view.SetIdlePulse(false);
            }
            _activeHintTiles.Clear();
        }

        private void ShowIdleHint()
        {
            if (Model == null || !Model.FindBestHintSwipe(out SwipeDirection bestDir)) return;
            if (!Model.PreviewSwipe(bestDir, _previewMergingIds, out SwipePreviewInfo info) || info.MergeCount == 0) return;

            _isShowingHint = true;
            _activeHintTiles.Clear();
            foreach (int id in _previewMergingIds)
            {
                if (_tileViews.TryGetValue(id, out TileView view) && view != null)
                {
                    view.SetIdlePulse(true, speed: 4.5f, amplitude: 0.06f);
                    _activeHintTiles.Add(view);
                }
            }
            _previewMergingIds.Clear();
        }

        private void ShowFirstMoveTutorial()
        {
            if (Model == null || _isTutorialActive) return;
            if (!Model.FindBestHintSwipe(out SwipeDirection dir)) return;

            _isTutorialActive = true;
            if (Model.PreviewSwipe(dir, _previewMergingIds, out int _))
            {
                foreach (int id in _previewMergingIds)
                {
                    if (_tileViews.TryGetValue(id, out TileView view) && view != null)
                    {
                        view.SetIdlePulse(true, speed: 5.0f, amplitude: 0.07f);
                        _activeHintTiles.Add(view);
                    }
                }
                _previewMergingIds.Clear();
            }

            Transform parent = EffectsLayer != null ? EffectsLayer : BoardContainer;
            _tutorialOverlay = new GameObject("InteractiveTutorialOverlay");
            _tutorialOverlay.transform.SetParent(parent, false);
            _tutorialOverlay.transform.SetAsLastSibling();

            var fingerGo = new GameObject("FingerDot");
            fingerGo.transform.SetParent(_tutorialOverlay.transform, false);
            var fingerRect = fingerGo.AddComponent<RectTransform>();
            fingerRect.sizeDelta = new Vector2(26f, 26f);
            var fingerImg = fingerGo.AddComponent<Image>();
            Sprite rounded = ResolveRoundedSprite();
            if (rounded != null)
            {
                fingerImg.sprite = rounded;
                fingerImg.type = Image.Type.Sliced;
            }
            fingerImg.color = new Color(1f, 1f, 1f, 0.92f);
            fingerImg.raycastTarget = false;

            Vector2 offset = dir == SwipeDirection.Left ? Vector2.left :
                             dir == SwipeDirection.Right ? Vector2.right :
                             dir == SwipeDirection.Up ? Vector2.up : Vector2.down;
            Vector2 p0 = -offset * 48f;
            Vector2 p1 = offset * 48f;
            fingerRect.anchoredPosition = p0;

            BoosterManager.Instance?.TriggerMessage($"Swipe {dir.ToString().ToUpperInvariant()} to mix colors!");
            _tutorialCoroutine = StartCoroutine(AnimateTutorialFingerRoutine(fingerRect, p0, p1));
        }

        private IEnumerator AnimateTutorialFingerRoutine(RectTransform fingerRect, Vector2 start, Vector2 end)
        {
            while (_isTutorialActive && fingerRect != null)
            {
                float elapsed = 0f;
                const float moveDur = 0.75f;
                while (elapsed < moveDur)
                {
                    if (!_isTutorialActive || fingerRect == null) yield break;
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDur);
                    fingerRect.anchoredPosition = Vector2.Lerp(start, end, t);
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }

        private void ClearTutorialOverlay()
        {
            _isTutorialActive = false;
            if (_tutorialCoroutine != null)
            {
                StopCoroutine(_tutorialCoroutine);
                _tutorialCoroutine = null;
            }
            if (_tutorialOverlay != null)
            {
                Destroy(_tutorialOverlay);
                _tutorialOverlay = null;
            }
            foreach (var view in _activeHintTiles)
            {
                if (view != null) view.SetIdlePulse(false);
            }
            _activeHintTiles.Clear();
        }

        private void CheckRecordColorMilestone(ColorType mergedColor)
        {
            ColorTier tier = ColorMixingMatrix.GetTier(mergedColor);
            if (tier < ColorTier.Master) return;

            int prevRecord = PlayerPrefs.GetInt(HighestColorRecordKey, (int)ColorType.Violet);
            if ((int)mergedColor <= prevRecord) return;

            PlayerPrefs.SetInt(HighestColorRecordKey, (int)mergedColor);
            PlayerPrefs.Save();
            ConfettiCelebration.Instance?.PlayCelebration(32);
            BoosterManager.Instance?.TriggerMessage($"NEW RECORD COLOR: {ColorMixingMatrix.GetDisplayName(mergedColor).ToUpperInvariant()}!");
        }

        private void SpawnMergeBurst(Vector2 pos, Color color, float maxScale = 1.80f)
        {
            if (!gameObject.activeInHierarchy) return;
            Transform parent = EffectsLayer != null ? EffectsLayer : BoardContainer;
            var burstGo = new GameObject("MergeBurst");
            burstGo.transform.SetParent(parent, false);
            burstGo.transform.SetAsLastSibling();

            var rect = burstGo.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(CellSize, CellSize);

            var img = burstGo.AddComponent<Image>();
            Sprite rounded = ResolveRoundedSprite();
            if (rounded != null)
            {
                img.sprite = rounded;
                img.type = Image.Type.Sliced;
            }
            img.color = Color.Lerp(color, Color.white, 0.35f);
            img.raycastTarget = false;

            StartCoroutine(AnimateBurstRoutine(rect, img, maxScale));
        }

        private IEnumerator AnimateBurstRoutine(RectTransform rect, Image img, float maxScale)
        {
            const float duration = 0.26f;
            float elapsed = 0f;
            Color startColor = img.color;
            startColor.a = 0.72f;

            while (elapsed < duration)
            {
                if (rect == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);
                float scale = Mathf.Lerp(0.65f, maxScale, ease);
                rect.localScale = new Vector3(scale, scale, 1f);
                Color c = startColor;
                c.a = Mathf.Lerp(0.72f, 0f, t);
                img.color = c;
                yield return null;
            }

            if (rect != null) Destroy(rect.gameObject);
        }

        private void SpawnBleachShards(Vector2 center, Color tileColor)
        {
            if (!gameObject.activeInHierarchy) return;
            Transform parent = EffectsLayer != null ? EffectsLayer : BoardContainer;
            Sprite rounded = ResolveRoundedSprite();

            const int shardCount = 10;
            for (int i = 0; i < shardCount; i++)
            {
                var shardGo = new GameObject($"BleachShard_{i}");
                shardGo.transform.SetParent(parent, false);
                shardGo.transform.SetAsLastSibling();

                var rect = shardGo.AddComponent<RectTransform>();
                float size = UnityEngine.Random.Range(CellSize * 0.14f, CellSize * 0.24f);
                rect.sizeDelta = new Vector2(size, size);
                float spread = CellSize * 0.18f;
                rect.anchoredPosition = center + new Vector2(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread));

                var img = shardGo.AddComponent<Image>();
                if (rounded != null)
                {
                    img.sprite = rounded;
                    img.type = Image.Type.Sliced;
                }
                img.color = (i % 3 == 0) ? Color.Lerp(tileColor, Color.white, 0.45f) : tileColor;
                img.raycastTarget = false;

                float angle = (i / (float)shardCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f);
                float speed = UnityEngine.Random.Range(95f, 185f);
                Vector2 velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 70f);
                float spin = UnityEngine.Random.Range(-540f, 540f);
                StartCoroutine(AnimateShardRoutine(rect, img, velocity, spin));
            }
        }

        private static IEnumerator AnimateShardRoutine(RectTransform rect, Image img, Vector2 velocity, float spinSpeed)
        {
            const float duration = 0.36f;
            const float gravity = -520f;
            float elapsed = 0f;
            Vector2 pos = rect.anchoredPosition;
            Color startColor = img.color;

            while (elapsed < duration)
            {
                if (rect == null) yield break;
                float dt = Time.deltaTime;
                elapsed += dt;
                velocity.y += gravity * dt;
                pos += velocity * dt;
                rect.anchoredPosition = pos;
                rect.localRotation = Quaternion.Euler(0f, 0f, elapsed * spinSpeed);

                float t = Mathf.Clamp01(elapsed / duration);
                float s = Mathf.Lerp(1f, 0.35f, t);
                rect.localScale = new Vector3(s, s, 1f);
                if (t > 0.55f && img != null)
                {
                    Color c = startColor;
                    c.a = Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
                    img.color = c;
                }
                yield return null;
            }

            if (rect != null) Destroy(rect.gameObject);
        }

        private static IEnumerator PopRectRoutine(Transform target)
        {
            if (target == null) yield break;
            const float duration = 0.14f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        private Sprite ResolveRoundedSprite()
        {
            if (PreviewBadgeBg != null && PreviewBadgeBg.sprite != null) return PreviewBadgeBg.sprite;
            return Resources.Load<Sprite>("UI/Sprites/RoundedRect64");
        }

        private void RebuildAllTileViews()
        {
            foreach (var kvp in _tileViews)
            {
                if (kvp.Value != null) Destroy(kvp.Value.gameObject);
            }
            _tileViews.Clear();

            Transform container = TilesLayer != null ? TilesLayer : BoardContainer;
            if (container != null)
            {
                for (int i = container.childCount - 1; i >= 0; i--)
                {
                    Transform child = container.GetChild(i);
                    if (child != null && child.GetComponent<TileView>() != null)
                    {
                        Destroy(child.gameObject);
                    }
                }
            }

            if (Model == null) return;
            for (int x = 0; x < Model.Width; x++)
            {
                for (int y = 0; y < Model.Height; y++)
                {
                    var tile = Model.GetTile(x, y);
                    if (tile != null)
                    {
                        CreateTileView(tile);
                    }
                }
            }
        }

        private TileView CreateTileView(TileModel model)
        {
            Transform container = TilesLayer != null ? TilesLayer : BoardContainer;
            if (TilePrefab == null || container == null) return null;

            GameObject go = Instantiate(TilePrefab, container);
            var view = go.GetComponent<TileView>();
            if (view != null)
            {
                view.Initialize(model, GridToAnchoredPos(model.Position), null, OnTilePointerDown, OnTilePointerUp);
                _tileViews[model.Id] = view;
            }
            return view;
        }

        private void SpawnFloatingPopup(string text, Color color, Vector2 pos, float scale)
        {
            if (FloatingPopupPrefab == null || EffectsLayer == null) return;
            GameObject go = Instantiate(FloatingPopupPrefab, EffectsLayer);
            var popup = go.GetComponent<FloatingPopup>();
            if (popup != null) popup.Show(text, color, pos, scale);
        }

        private void SpawnShockwave(Vector2 pos, Color color, float maxScale)
        {
            if (ShockwavePrefab == null || EffectsLayer == null) return;
            GameObject go = Instantiate(ShockwavePrefab, EffectsLayer);
            var fx = go.GetComponent<ShockwaveEffect>();
            if (fx != null) fx.Play(pos, color, maxScale);
        }

        public Vector2 GridToAnchoredPos(GridPosition pos)
        {
            float step = CellSize + CellSpacing;
            float halfSpan = (4 - 1) * step * 0.5f;
            return new Vector2(pos.X * step - halfSpan, pos.Y * step - halfSpan);
        }

        private void HandleModelNextTileChanged(ColorType nextColor) => OnNextTileUpdated?.Invoke(nextColor);
        private void HandleModelGameOver() => OnGameOverTriggered?.Invoke();

        public void NotifyLiveCallout(ColorType mergedColor = ColorType.None, int pointsEarned = 0)
        {
            if (Model == null) return;

            SwipeDirection[] dirs = { SwipeDirection.Down, SwipeDirection.Up, SwipeDirection.Left, SwipeDirection.Right };
            var tempIds = new HashSet<int>();
            foreach (SwipeDirection d in dirs)
            {
                if (Model.PreviewSwipe(d, tempIds, out SwipePreviewInfo snInfo) && snInfo.HighestResultColor == ColorType.Supernova)
                {
                    Color pillBg = ColorFusionTheme.IsDarkActive ? ColorFusionTheme.Dark.Tertiary : ColorFusionTheme.Light.TertiaryContainer;
                    Color pillTxt = ColorFusionTheme.IsDarkActive ? ColorFusionTheme.Dark.OnTertiary : ColorFusionTheme.Light.OnTertiaryContainer;
                    OnLiveCalloutChanged?.Invoke("Supernova Ready", $"Swipe {d.ToString().ToLowerInvariant()} to merge 2 Prisms!", pillBg, pillTxt);
                    return;
                }
            }

            if (mergedColor != ColorType.None && pointsEarned > 0)
            {
                string colorName = ColorMixingMatrix.GetDisplayName(mergedColor);
                string desc = Model.HighestColorReached >= ColorType.Gold
                    ? "Keep fusing toward Prism & Supernova!"
                    : "Match colors to climb the pigment tiers!";
                OnLiveCalloutChanged?.Invoke($"+{pointsEarned} {colorName}", desc, ColorFusionTheme.StudioTeal, ColorFusionTheme.Light.OnPrimary);
                return;
            }

            if (Model.FindBestHintSwipe(out SwipeDirection hintDir) && Model.PreviewSwipe(hintDir, tempIds, out SwipePreviewInfo hintInfo) && hintInfo.HighestResultColor != ColorType.None)
            {
                string target = ColorMixingMatrix.GetDisplayName(hintInfo.HighestResultColor);
                OnLiveCalloutChanged?.Invoke(
                    "Mix Ready",
                    $"Swipe {hintDir.ToString().ToLowerInvariant()} to fuse {target}!",
                    ColorFusionTheme.StudioTeal,
                    ColorFusionTheme.Light.OnPrimary);
                return;
            }

            OnLiveCalloutChanged?.Invoke("Studio Ready", "Swipe the board to mix matching colors!", ColorFusionTheme.StudioTeal, ColorFusionTheme.Light.OnPrimary);
        }

        private void ClearBoard()
        {
            ClearSwipePreview();
            _bleachTargetTile = null;
            ResetIdleHint();
            foreach (var kvp in _tileViews)
            {
                if (kvp.Value != null) Destroy(kvp.Value.gameObject);
            }
            _tileViews.Clear();
        }

        private void OnDestroy()
        {
            if (Model != null)
            {
                Model.OnBoardRestored -= RebuildAllTileViews;
                Model.OnNextTileChanged -= HandleModelNextTileChanged;
                Model.OnGameOver -= HandleModelGameOver;
            }
        }

        // --- Standalone Save/Restore compatibility for PlayMode tests ---
        public void SaveActiveGameState()
        {
            if (Model == null || Model.IsGameOver) return;
            var data = new BoardSaveData
            {
                Width = Model.Width,
                Height = Model.Height,
                FlatColors = Model.ExportFlatGridColors(),
                TotalScore = Model.TotalScore,
                NextTileColor = (int)Model.NextTileColor,
                BleachRemaining = Model.BleachRemaining
            };
            PlayerPrefs.SetString(SavedGameKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public bool TryRestoreSavedGame()
        {
            string json = PlayerPrefs.GetString(SavedGameKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return false;

            try
            {
                var data = JsonUtility.FromJson<BoardSaveData>(json);
                if (data == null || data.FlatColors == null)
                {
                    ClearSavedGameState();
                    return false;
                }

                return RestoreSavedBoard(
                    data.Width,
                    data.Height,
                    data.FlatColors,
                    data.TotalScore,
                    (ColorType)data.NextTileColor,
                    data.BleachRemaining);
            }
            catch
            {
                ClearSavedGameState();
                return false;
            }
        }

        public static void ClearSavedGameState()
        {
            PlayerPrefs.DeleteKey(SavedGameKey);
            PlayerPrefs.Save();
        }

        [Serializable]
        private class BoardSaveData
        {
            public int Width;
            public int Height;
            public int[] FlatColors;
            public int TotalScore;
            public int NextTileColor;
            public int BleachRemaining;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using ColorFusion.Gameplay;
using ColorFusion.UI;
using ColorFusion.Services;

namespace ColorFusion.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Managers & Services")]
        [SerializeField] private BoardController _boardController;
        [SerializeField] private ScoreManager _scoreManager;
        [SerializeField] private LevelManager _levelManager;
        [SerializeField] private DailyChallengeManager _dailyManager;
        [SerializeField] private MainMenuController _menuController;
        [SerializeField] private GameUIController _uiController;
        [SerializeField] private HapticService _hapticService;
        [SerializeField] private AudioService _audioService;
        [SerializeField] private AdService _adService;
        [SerializeField] private BoosterManager _boosterManager;
        [SerializeField] private LeaderboardService _leaderboardService;

        public const string SavedClassicKey = "CF_SavedGameState";

        public GameMode CurrentMode { get; private set; } = GameMode.Classic;
        public GameState CurrentState { get; private set; } = GameState.Initializing;

#if ENABLE_INPUT_SYSTEM
        private InputAction _backAction;
#endif

        private float _lastBackPressTime = -10f;
        private float _lastGameplayBackPressTime = -10f;
        private bool _halfwayStageTipShown = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            Application.targetFrameRate = 120;
            if (EventSystem.current != null)
            {
                int dragPx = Mathf.Clamp(Mathf.RoundToInt(Screen.dpi > 0f ? Screen.dpi * 0.06f : 24f), 20, 32);
                EventSystem.current.pixelDragThreshold = dragPx;
            }

            if (_boardController == null) _boardController = FindAnyObjectByType<BoardController>(FindObjectsInactive.Include);
            if (_scoreManager == null) _scoreManager = FindAnyObjectByType<ScoreManager>();
            if (_levelManager == null) _levelManager = FindAnyObjectByType<LevelManager>();
            if (_dailyManager == null) _dailyManager = FindAnyObjectByType<DailyChallengeManager>();
            if (_menuController == null) _menuController = FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (_uiController == null) _uiController = FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
            if (_hapticService == null) _hapticService = FindAnyObjectByType<HapticService>();
            if (_audioService == null) _audioService = FindAnyObjectByType<AudioService>();
            if (_adService == null) _adService = FindAnyObjectByType<AdService>();
            if (_boosterManager == null) _boosterManager = FindAnyObjectByType<BoosterManager>();
            if (_leaderboardService == null) _leaderboardService = FindAnyObjectByType<LeaderboardService>();
            NotificationService.EnsureInstance();
        }

        private void Start()
        {
            if (_boardController != null)
            {
                _boardController.OnScoreAdded += HandleScoreAdded;
                _boardController.OnMoveCompleted += HandleMoveCompleted;
                _boardController.OnUndoMoveConsumed += HandleUndoMoveConsumed;
                _boardController.OnNextTileUpdated += HandleNextTileUpdated;
                _boardController.OnGameOverTriggered += HandleGameOver;
            }

            if (_scoreManager != null)
            {
                _scoreManager.OnScoreUpdated += HandleScoreUpdated;
            }

            if (_menuController != null)
            {
                _menuController.OnModeSelected += StartGameWithMode;
                _menuController.OnStageSelected += StartStageLevel;
                _menuController.OnArchiveDailySelected += StartArchiveDailyChallenge;
            }

            if (_uiController != null)
            {
                _uiController.OnRestartClicked += RestartCurrentMode;
                _uiController.OnHomeClicked += ReturnToMainMenu;
                _uiController.OnNextLevelClicked += AdvanceToNextLevel;
                _uiController.OnStagesClicked += OpenStagesFromGameplay;
            }

            if (_levelManager != null)
            {
                _levelManager.OnLevelLoaded += HandleLevelLoaded;
                _levelManager.OnMovesRemainingChanged += HandleLevelMovesChanged;
                _levelManager.OnLevelWon += HandleLevelWon;
                _levelManager.OnLevelFailed += HandleLevelFailed;
            }

            if (_dailyManager != null)
            {
                _dailyManager.OnDailyChallengeStarted += HandleDailyStarted;
                _dailyManager.OnDailyMovesChanged += HandleDailyMovesChanged;
                _dailyManager.OnDailyCompleted += HandleDailyCompleted;
                _dailyManager.OnDailyFailed += HandleDailyFailed;
                _dailyManager.OnMonthlyMilestoneUnlocked += HandleMonthlyMilestoneUnlocked;
            }

            if (_boardController != null) _boardController.IsInteractable = false;
            if (_uiController != null) _uiController.HideInGameLayer();

            int classicBest = _scoreManager != null ? _scoreManager.BestScore : 0;
            int unlockedLevel = _levelManager != null ? _levelManager.MaxUnlockedLevel : 1;
            int dailyStreak = _dailyManager != null ? _dailyManager.CurrentStreak : 0;

            if (_menuController != null)
            {
                _menuController.ShowModeSelection(classicBest, unlockedLevel, dailyStreak);
            }
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (_backAction == null)
            {
                _backAction = new InputAction(name: "AndroidBack", type: InputActionType.Button);
                _backAction.AddBinding("<Keyboard>/escape");
                _backAction.AddBinding("*/{Back}");
                _backAction.performed += ctx => HandleBackNavigation();
            }
            _backAction.Enable();
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (_backAction != null)
            {
                _backAction.Disable();
            }
#endif
        }

        private void HandleBackNavigation()
        {
            if (_uiController != null && _uiController.IsResetConfirmOpen)
            {
                _uiController.CloseResetConfirm();
                return;
            }

            if (_uiController != null && _uiController.IsModalActive())
            {
                _uiController.HideAllModals();
                ReturnToMainMenu();
                return;
            }

            if (_menuController != null && _menuController.HandleBackPressed())
            {
                return;
            }

            if (_boardController != null && _boardController.IsBleachModeActive)
            {
                _boardController.SetBleachMode(false);
                return;
            }

            if (CurrentState == GameState.Playing)
            {
                float timeSinceGameplayBack = Time.unscaledTime - _lastGameplayBackPressTime;
                if (timeSinceGameplayBack < 2.0f)
                {
                    _lastGameplayBackPressTime = -10f;
                    ReturnToMainMenu();
                }
                else
                {
                    _lastGameplayBackPressTime = Time.unscaledTime;
                    ExitToast.Instance?.Show("Press BACK again to return to menu", 2.0f);
                    HapticService.Instance?.PlayLightTick();
                }
                return;
            }

            float timeSinceLast = Time.unscaledTime - _lastBackPressTime;
            if (timeSinceLast < 2.0f)
            {
                ExitGame();
            }
            else
            {
                _lastBackPressTime = Time.unscaledTime;
                ExitToast.Instance?.Show("Press BACK again to exit", 2.0f);
                HapticService.Instance?.PlayLightTick();
            }
        }

        public static void ExitGame()
        {
            Application.Quit();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call<bool>("moveTaskToBack", true);
                    activity.Call("finishAffinity");
                }
            }
            catch { }
#endif
        }

        public void ReturnToMainMenu()
        {
            if (CurrentMode == GameMode.Classic && CurrentState == GameState.Playing)
            {
                SaveActiveClassicState();
            }
            CurrentState = GameState.Initializing;
            if (_boardController != null)
            {
                _boardController.SetBleachMode(false);
                _boardController.IsInteractable = false;
            }
            if (_uiController != null)
            {
                _uiController.HideInGameLayer();
                _uiController.HideAllModals();
            }

            int classicBest = _scoreManager != null ? _scoreManager.BestScore : 0;
            int unlockedLevel = _levelManager != null ? _levelManager.MaxUnlockedLevel : 1;
            int dailyStreak = _dailyManager != null ? _dailyManager.CurrentStreak : 0;

            if (_menuController != null)
            {
                _menuController.ShowModeSelection(classicBest, unlockedLevel, dailyStreak);
            }
        }

        public void StartGameWithMode(GameMode mode)
        {
            if (mode == GameMode.DailyChallenge && _dailyManager != null)
            {
                _dailyManager.UpdateTodayInfo();
                if (_dailyManager.HasCompletedToday)
                {
                    string resetTime = LeaderboardService.Instance != null ? LeaderboardService.Instance.GetDailyResetTimeRemaining() : "tomorrow";
                    ExitToast.Instance?.Show($"Daily Puzzle completed! Next puzzle in {resetTime}", 2.5f);
                    ReturnToMainMenu();
                    return;
                }
            }

            CurrentMode = mode;
            CurrentState = GameState.Playing;
            _halfwayStageTipShown = false;

            if (_menuController != null)
            {
                _menuController.HideAll();
            }

            if (_uiController != null)
            {
                _uiController.ConfigureForMode(mode, allowRestart: mode != GameMode.DailyChallenge);
            }

            if (_scoreManager != null)
            {
                _scoreManager.ResetScore();
            }

            switch (mode)
            {
                case GameMode.Classic:
                    if (!TryRestoreClassicState())
                    {
                        if (_boardController != null) _boardController.StartNewGame();
                    }
                    break;

                case GameMode.LevelChallenge:
                    if (_levelManager != null)
                    {
                        _levelManager.StartLevel(_levelManager.CurrentLevelNumber);
                    }
                    if (_boardController != null && _levelManager != null)
                    {
                        _boardController.StartNewGame(_levelManager.CurrentLevelNumber * 777);
                    }
                    break;

                case GameMode.DailyChallenge:
                    if (_dailyManager != null)
                    {
                        _dailyManager.StartDailyChallenge();
                    }
                    if (_boardController != null && _dailyManager != null)
                    {
                        _boardController.StartNewGame(_dailyManager.TodaySeed);
                    }
                    break;
            }
        }

        public void StartArchiveDailyChallenge(DateTime date)
        {
            CurrentMode = GameMode.DailyChallenge;
            CurrentState = GameState.Playing;
            _halfwayStageTipShown = false;

            if (_menuController != null)
            {
                _menuController.HideAll();
            }

            if (_uiController != null)
            {
                _uiController.ConfigureForMode(GameMode.DailyChallenge, allowRestart: true);
            }

            if (_scoreManager != null)
            {
                _scoreManager.ResetScore();
            }

            if (_dailyManager != null)
            {
                _dailyManager.StartArchiveChallenge(date);
            }

            if (_boardController != null && _dailyManager != null)
            {
                _boardController.StartNewGame(_dailyManager.TodaySeed);
            }
        }

        public void RestartCurrentMode()
        {
            if (CurrentMode == GameMode.Classic)
            {
                ClearSavedClassicState();
            }
            else if (CurrentMode == GameMode.DailyChallenge && _dailyManager != null)
            {
                if (!_dailyManager.IsArchiveMode)
                {
                    return;
                }

                if (DateTime.TryParseExact(_dailyManager.ActiveDateKey, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime archiveDate))
                {
                    StartArchiveDailyChallenge(archiveDate);
                    return;
                }
            }
            StartGameWithMode(CurrentMode);
        }

        public void StartStageLevel(int levelNumber)
        {
            if (_levelManager != null)
            {
                int clamped = Mathf.Clamp(levelNumber, 1, _levelManager.MaxUnlockedLevel);
                _levelManager.StartLevel(clamped);
            }
            StartGameWithMode(GameMode.LevelChallenge);
        }

        public void OpenStagesFromGameplay()
        {
            ReturnToMainMenu();
            if (_menuController != null)
            {
                _menuController.OpenStageMap();
            }
        }

        public void AdvanceToNextLevel()
        {
            if (_levelManager != null)
            {
                int nextLevel = Mathf.Min(_levelManager.CurrentLevelNumber + 1, LevelManager.TotalLevels);
                _levelManager.StartLevel(nextLevel);
                StartGameWithMode(GameMode.LevelChallenge);
            }
        }

        private void HandleMoveCompleted(ColorType highestMergedColor, int pointsEarned)
        {
            if (CurrentMode == GameMode.Classic)
            {
                SaveActiveClassicState();
            }
            else if (CurrentMode == GameMode.LevelChallenge && _levelManager != null)
            {
                if (!_halfwayStageTipShown &&
                    highestMergedColor != ColorType.None &&
                    !GameModeCatalog.IsGoalSatisfied(highestMergedColor, _levelManager.CurrentGoal.TargetColor) &&
                    (int)ColorMixingMatrix.GetTier(highestMergedColor) >= Mathf.Max(2, (int)ColorMixingMatrix.GetTier(_levelManager.CurrentGoal.TargetColor) - 1))
                {
                    _halfwayStageTipShown = true;
                    string targetName = ColorMixingMatrix.GetDisplayName(_levelManager.CurrentGoal.TargetColor);
                    _uiController?.ShowPromptToast($"Almost there! Fuse up to {targetName}");
                }
                _levelManager.OnMoveMade(highestMergedColor);
            }
            else if (CurrentMode == GameMode.DailyChallenge && _dailyManager != null)
            {
                int currentScore = _scoreManager != null ? _scoreManager.CurrentScore : 0;
                _dailyManager.OnMoveMade(highestMergedColor, currentScore);
            }
        }

        private void HandleUndoMoveConsumed()
        {
            if (CurrentMode == GameMode.Classic)
            {
                SaveActiveClassicState();
            }
            else if (CurrentMode == GameMode.LevelChallenge && _levelManager != null)
            {
                _levelManager.SyncMovesOnUndo();
            }
            else if (CurrentMode == GameMode.DailyChallenge && _dailyManager != null)
            {
                _dailyManager.SyncMovesOnUndo();
            }
        }

        private void HandleScoreAdded(int points, int currentTotal)
        {
            if (_scoreManager != null)
            {
                _scoreManager.AddScore(points);
            }
        }

        private void HandleScoreUpdated(int currentScore, int bestScore)
        {
            if (_uiController != null && CurrentMode == GameMode.Classic)
            {
                _uiController.UpdateClassicScores(currentScore, bestScore);
            }
        }

        private void HandleNextTileUpdated(ColorType nextColor)
        {
            if (_uiController != null)
            {
                _uiController.UpdateNextTilePreview(nextColor);
            }
        }

        private void HandleGameOver()
        {
            CurrentState = GameState.GameOver;
            if (CurrentMode == GameMode.Classic)
            {
                ClearSavedClassicState();
            }
            if (_boardController != null) _boardController.IsInteractable = false;

            int score = _scoreManager != null ? _scoreManager.CurrentScore : 0;
            int best = _scoreManager != null ? _scoreManager.BestScore : 0;
            string subLabelOverride = null;

            bool isArchiveDaily = CurrentMode == GameMode.DailyChallenge && _dailyManager != null && _dailyManager.IsArchiveMode;
            if (!isArchiveDaily)
            {
                LeaderboardService.Instance?.SubmitScore(CurrentMode, score);
            }

            if (CurrentMode == GameMode.DailyChallenge && _dailyManager != null)
            {
                best = score;
                if (DateTime.TryParseExact(_dailyManager.ActiveDateKey, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime activeDate))
                {
                    best = Mathf.Max(score, DailyChallengeManager.GetBestScoreForDate(activeDate));
                }
                subLabelOverride = $"Daily Target · {ColorMixingMatrix.GetDisplayName(_dailyManager.ActiveGoal.TargetColor)}";
            }
            else if (CurrentMode == GameMode.LevelChallenge && _levelManager != null)
            {
                subLabelOverride = $"Level {_levelManager.CurrentLevelNumber} · Target {ColorMixingMatrix.GetDisplayName(_levelManager.CurrentGoal.TargetColor)}";
            }

            ShowEndGameOverModal("No Moves Left", score, best, subLabelOverride);
        }

        private void ShowEndGameOverModal(string title, int score, int best, string subLabelOverride)
        {
            ColorType highestColor = _boardController != null && _boardController.Model != null ? _boardController.Model.HighestColorReached : ColorType.None;
            int bestCombo = _boardController != null && _boardController.Model != null ? _boardController.Model.BestComboInRun : 0;

            void Present()
            {
                AudioService.Instance?.PlayGameOver();
                if (_uiController != null)
                {
                    _uiController.ShowGameOver(score, best, subLabelOverride, highestColor, bestCombo, title);
                }
            }

            if (AdService.Instance != null)
            {
                AdService.Instance.OnGameOverTriggered(Present);
            }
            else
            {
                Present();
            }
        }

        public void AddBonusMoves(int bonusMoves)
        {
            if (CurrentMode == GameMode.LevelChallenge && _levelManager != null)
            {
                _levelManager.AddBonusMoves(bonusMoves);
            }
            else if (CurrentMode == GameMode.DailyChallenge && _dailyManager != null)
            {
                _dailyManager.AddBonusMoves(bonusMoves);
            }
            else
            {
                return;
            }

            CurrentState = GameState.Playing;
            bool shuffling = _boardController != null && _boardController.RecoverFromDeadlockIfNeeded();
            if (_boardController != null && !shuffling) _boardController.IsInteractable = true;
            if (_uiController != null) _uiController.HideAllModals();
        }

        private void HandleLevelLoaded(int level, ColorType targetColor)
        {
            if (_uiController != null && _levelManager != null)
            {
                _uiController.UpdateLevelObjective(level, targetColor, _levelManager.MovesRemaining);
            }
        }

        private void HandleLevelMovesChanged(int movesRemaining, int maxMoves)
        {
            if (_uiController != null && _levelManager != null)
            {
                _uiController.UpdateLevelObjective(_levelManager.CurrentLevelNumber, _levelManager.CurrentGoal.TargetColor, movesRemaining);
            }
        }

        private void HandleLevelWon(int level, int stars)
        {
            CurrentState = GameState.GameOver;
            if (_boardController != null) _boardController.IsInteractable = false;

            ConfettiCelebration.Instance?.PlayCelebration(50);
            int totalStars = _levelManager != null ? _levelManager.GetTotalStarsEarned() : level;
            LeaderboardService.Instance?.SubmitScore(GameMode.LevelChallenge, totalStars);

            if (_uiController != null)
            {
                int score = _scoreManager != null ? _scoreManager.CurrentScore : 0;
                ColorType targetColor = _levelManager != null ? _levelManager.CurrentGoal.TargetColor : ColorType.Orange;
                int movesLeft = _levelManager != null ? _levelManager.MovesRemaining : 0;
                int starBonus = stars * 50;
                ColorType highestColor = _boardController != null && _boardController.Model != null ? _boardController.Model.HighestColorReached : ColorType.None;
                int bestCombo = _boardController != null && _boardController.Model != null ? _boardController.Model.BestComboInRun : 0;
                _uiController.ShowLevelVictory(level, stars, score, targetColor, movesLeft, starBonus, highestColor, bestCombo);
            }
        }

        private void HandleLevelFailed(int level)
        {
            CurrentState = GameState.GameOver;
            if (_boardController != null) _boardController.IsInteractable = false;

            int score = _scoreManager != null ? _scoreManager.CurrentScore : 0;
            int best = _scoreManager != null ? _scoreManager.BestScore : 0;
            string subLabel = _levelManager != null
                ? $"Level {level} · Target {ColorMixingMatrix.GetDisplayName(_levelManager.CurrentGoal.TargetColor)}"
                : $"Level {level}";

            ShowEndGameOverModal("Out of Moves", score, best, subLabel);
        }

        private void HandleDailyStarted(string dateStr, ColorType targetColor, int maxMoves)
        {
            if (_uiController != null && _dailyManager != null)
            {
                _uiController.UpdateDailyObjective(dateStr, targetColor, maxMoves, _dailyManager.CurrentStreak);
            }
        }

        private void HandleDailyMovesChanged(int movesRemaining)
        {
            if (_uiController != null && _dailyManager != null)
            {
                string dateLabel = !string.IsNullOrEmpty(_dailyManager.ActiveDateString) ? _dailyManager.ActiveDateString : _dailyManager.TodayDateString;
                _uiController.UpdateDailyObjective(dateLabel, _dailyManager.ActiveGoal.TargetColor, movesRemaining, _dailyManager.CurrentStreak);
            }
        }

        private void HandleDailyCompleted(int finalScore, int streak)
        {
            CurrentState = GameState.GameOver;
            if (_boardController != null) _boardController.IsInteractable = false;

            ConfettiCelebration.Instance?.PlayCelebration(50);
            bool isArchive = _dailyManager != null && _dailyManager.IsArchiveMode;
            if (!isArchive)
            {
                LeaderboardService.Instance?.SubmitScore(GameMode.DailyChallenge, finalScore);
            }

            if (_uiController != null)
            {
                ColorType highestColor = _boardController != null && _boardController.Model != null ? _boardController.Model.HighestColorReached : ColorType.None;
                int bestCombo = _boardController != null && _boardController.Model != null ? _boardController.Model.BestComboInRun : 0;
                string dateLabel = _dailyManager != null ? _dailyManager.ActiveDateString : null;
                ColorType targetColor = _dailyManager != null ? _dailyManager.ActiveGoal.TargetColor : ColorType.Gold;
                _uiController.ShowDailyVictory(finalScore, streak, isArchive, highestColor, bestCombo, dateLabel, targetColor);
            }
        }

        private void HandleDailyFailed()
        {
            CurrentState = GameState.GameOver;
            if (_boardController != null) _boardController.IsInteractable = false;

            int score = _scoreManager != null ? _scoreManager.CurrentScore : 0;
            int best = score;
            if (_dailyManager != null && DateTime.TryParseExact(_dailyManager.ActiveDateKey, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime activeDate))
            {
                best = Mathf.Max(score, DailyChallengeManager.GetBestScoreForDate(activeDate));
            }
            string subLabel = _dailyManager != null
                ? $"Daily Target · {ColorMixingMatrix.GetDisplayName(_dailyManager.ActiveGoal.TargetColor)}"
                : "Daily Challenge";

            ShowEndGameOverModal("Out of Moves", score, best, subLabel);
        }

        private void HandleMonthlyMilestoneUnlocked(DateTime monthDate, int bleachBonus)
        {
            ConfettiCelebration.Instance?.PlayCelebration(45);
            ExitToast.Instance?.Show($"{monthDate:MMMM} Milestone unlocked! +{bleachBonus} Bleach", 3.0f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
#if ENABLE_INPUT_SYSTEM
            if (_backAction != null)
            {
                _backAction.Disable();
                _backAction.Dispose();
                _backAction = null;
            }
#endif
            if (_boardController != null)
            {
                _boardController.OnScoreAdded -= HandleScoreAdded;
                _boardController.OnMoveCompleted -= HandleMoveCompleted;
                _boardController.OnUndoMoveConsumed -= HandleUndoMoveConsumed;
                _boardController.OnNextTileUpdated -= HandleNextTileUpdated;
                _boardController.OnGameOverTriggered -= HandleGameOver;
            }
            if (_scoreManager != null) _scoreManager.OnScoreUpdated -= HandleScoreUpdated;
            if (_menuController != null)
            {
                _menuController.OnModeSelected -= StartGameWithMode;
                _menuController.OnStageSelected -= StartStageLevel;
                _menuController.OnArchiveDailySelected -= StartArchiveDailyChallenge;
            }
            if (_uiController != null)
            {
                _uiController.OnRestartClicked -= RestartCurrentMode;
                _uiController.OnHomeClicked -= ReturnToMainMenu;
                _uiController.OnNextLevelClicked -= AdvanceToNextLevel;
                _uiController.OnStagesClicked -= OpenStagesFromGameplay;
            }
            if (_levelManager != null)
            {
                _levelManager.OnLevelLoaded -= HandleLevelLoaded;
                _levelManager.OnMovesRemainingChanged -= HandleLevelMovesChanged;
                _levelManager.OnLevelWon -= HandleLevelWon;
                _levelManager.OnLevelFailed -= HandleLevelFailed;
            }
            if (_dailyManager != null)
            {
                _dailyManager.OnDailyChallengeStarted -= HandleDailyStarted;
                _dailyManager.OnDailyMovesChanged -= HandleDailyMovesChanged;
                _dailyManager.OnDailyCompleted -= HandleDailyCompleted;
                _dailyManager.OnDailyFailed -= HandleDailyFailed;
                _dailyManager.OnMonthlyMilestoneUnlocked -= HandleMonthlyMilestoneUnlocked;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && CurrentMode == GameMode.Classic && CurrentState == GameState.Playing)
            {
                SaveActiveClassicState();
            }
        }

        private void OnApplicationQuit()
        {
            if (CurrentMode == GameMode.Classic && CurrentState == GameState.Playing)
            {
                SaveActiveClassicState();
            }
        }

        public void SaveActiveClassicState()
        {
            if (_boardController == null || _boardController.Model == null || _boardController.Model.IsGameOver) return;

            var model = _boardController.Model;
            var data = new ClassicSaveData
            {
                Width = model.Width,
                Height = model.Height,
                FlatColors = model.ExportFlatGridColors(),
                TotalScore = _scoreManager != null ? _scoreManager.CurrentScore : model.TotalScore,
                NextTileColor = (int)model.NextTileColor,
                BleachRemaining = model.BleachRemaining
            };

            PlayerPrefs.SetString(SavedClassicKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private bool TryRestoreClassicState()
        {
            if (_boardController == null) return false;
            string json = PlayerPrefs.GetString(SavedClassicKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return false;

            try
            {
                var data = JsonUtility.FromJson<ClassicSaveData>(json);
                if (data == null || data.FlatColors == null)
                {
                    ClearSavedClassicState();
                    return false;
                }

                if (!_boardController.RestoreSavedBoard(
                    data.Width,
                    data.Height,
                    data.FlatColors,
                    data.TotalScore,
                    (ColorType)data.NextTileColor,
                    data.BleachRemaining))
                {
                    ClearSavedClassicState();
                    return false;
                }

                if (_scoreManager != null)
                {
                    _scoreManager.SetScore(data.TotalScore);
                }

                return true;
            }
            catch
            {
                ClearSavedClassicState();
                return false;
            }
        }

        public static void ClearSavedClassicState()
        {
            PlayerPrefs.DeleteKey(SavedClassicKey);
            PlayerPrefs.Save();
        }

        [Serializable]
        private class ClassicSaveData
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

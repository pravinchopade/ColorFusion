using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColorFusion.Core;
using ColorFusion.Gameplay;
using ColorFusion.Services;

namespace ColorFusion.UI
{
    public enum StudioTab
    {
        Play = 0,
        Stages = 1,
        MixGuide = 2,
        Rankings = 3
    }

    public class MainMenuController : MonoBehaviour
    {
        [Header("Home Screen (4-Tab Tactile Studio Shell)")]
        [SerializeField] private GameObject _mainHubPanel;
        [SerializeField] private CanvasGroup _mainHubCanvasGroup;
        [SerializeField] private GameObject _playTabView;
        [SerializeField] private GameObject _stagesTabView;
        [SerializeField] private GameObject _mixGuideTabView;
        [SerializeField] private GameObject _rankingsTabView;

        [Header("Shared Top Studio Bar")]
        [SerializeField] private TextMeshProUGUI _topBarTitleText;
        [SerializeField] private TextMeshProUGUI _profileNameText;
        [SerializeField] private TextMeshProUGUI _profileLevelText;
        [SerializeField] private TextMeshProUGUI _topBestScoreText; // Star pill counter on Top Bar
        [SerializeField] private Button _profileButton;
        [SerializeField] private Button _settingsButton;

        [Header("Bottom 4-Tab Studio Dock")]
        [SerializeField] private Button _navPlayBtn;
        [SerializeField] private Button _navStagesBtn;
        [SerializeField] private Button _navGuideBtn;
        [SerializeField] private Button _navRankingsBtn;
        [SerializeField] private Image _navPlayBg;
        [SerializeField] private Image _navStagesBg;
        [SerializeField] private Image _navGuideBg;
        [SerializeField] private Image _navRankingsBg;
        [SerializeField] private Image _navPlayIcon;
        [SerializeField] private Image _navStagesIcon;
        [SerializeField] private Image _navGuideIcon;
        [SerializeField] private Image _navRankingsIcon;
        [SerializeField] private TextMeshProUGUI _navPlayTxt;
        [SerializeField] private TextMeshProUGUI _navStagesTxt;
        [SerializeField] private TextMeshProUGUI _navGuideTxt;
        [SerializeField] private TextMeshProUGUI _navRankingsTxt;

        [Header("Studio Home — Stage Adventure Hero Card")]
        [SerializeField] private Button _levelAdventurePlayButton;
        [SerializeField] private Button _openStageMapButton;
        [SerializeField] private TextMeshProUGUI _heroChapterEyebrowText;
        [SerializeField] private TextMeshProUGUI _levelAdventureTitleText;
        [SerializeField] private TextMeshProUGUI _heroLevelPillText;
        [SerializeField] private TextMeshProUGUI _levelAdventureSubText;
        [SerializeField] private TextMeshProUGUI _levelPlayButtonText;
        [SerializeField] private Image _heroMixIngABg;
        [SerializeField] private Image _heroMixIngALip;
        [SerializeField] private TextMeshProUGUI _heroMixIngAText;
        [SerializeField] private Image _heroMixIngBBg;
        [SerializeField] private Image _heroMixIngBLip;
        [SerializeField] private TextMeshProUGUI _heroMixIngBText;
        [SerializeField] private Image _heroMixResultBg;
        [SerializeField] private Image _heroMixResultLip;
        [SerializeField] private TextMeshProUGUI _heroMixResultText;

        [Header("Studio Home — Mode Bento & Daily Gift")]
        [SerializeField] private Button _classicPlayButton;
        [SerializeField] private TextMeshProUGUI _classicTitleText;
        [SerializeField] private TextMeshProUGUI _classicSubText;

        [SerializeField] private Button _dailyChallengePlayButton;
        [SerializeField] private TextMeshProUGUI _dailyTitleText;
        [SerializeField] private TextMeshProUGUI _dailySubText;
        [SerializeField] private GameObject _dailyCompletedBadge;

        [SerializeField] private Button _rankingsDockButton; // Legacy optional alias
        [SerializeField] private Button _dailyGiftDockButton;
        [SerializeField] private TextMeshProUGUI _dailyGiftTitleText;
        [SerializeField] private TextMeshProUGUI _dailyGiftBtnLabel;
        [SerializeField] private GameObject _dailyGiftDot;
        [SerializeField] private TextMeshProUGUI _dailyGiftToastText;

        [Header("Leaderboard / Rankings")]
        [SerializeField] private GameObject _leaderboardModal;
        [SerializeField] private Button _closeLeaderboardButton;
        [SerializeField] private Button _tabAllTimeBtn;
        [SerializeField] private Button _tabDailyBtn;
        [SerializeField] private Button _tabLevelBtn;
        [SerializeField] private Image _tabAllTimeBg;
        [SerializeField] private Image _tabDailyBg;
        [SerializeField] private Image _tabLevelBg;
        [SerializeField] private TextMeshProUGUI _tabAllTimeTxt;
        [SerializeField] private TextMeshProUGUI _tabDailyTxt;
        [SerializeField] private TextMeshProUGUI _tabLevelTxt;

        [Header("Leaderboard List & Pinned User Standing")]
        [SerializeField] private TextMeshProUGUI _leaderboardSubtitleText;
        [SerializeField] private Transform _leaderboardListContainer;
        [SerializeField] private GameObject _leaderboardRowPrefab;
        [SerializeField] private GameObject _leaderboardEmptyState;
        [SerializeField] private Button _leaderboardEmptyConnectBtn;
        [SerializeField] private TextMeshProUGUI _userRankText;
        [SerializeField] private TextMeshProUGUI _userNameText;
        [SerializeField] private TextMeshProUGUI _userScoreText;
        [SerializeField] private TextMeshProUGUI _userAuthStatusText;
        [SerializeField] private Button _googlePlaySignInButton;

        [Header("Studio Settings & Profile (Task Flow)")]
        [SerializeField] private GameObject _settingsModal;
        [SerializeField] private Button _closeSettingsButton;
        [SerializeField] private Button _privacyPolicyButton;
        [SerializeField] private Button _contactUsButton;

        [Header("Toggle Switches")]
        [SerializeField] private ToggleSwitch _musicToggle;
        [SerializeField] private ToggleSwitch _soundToggle;
        [SerializeField] private ToggleSwitch _hapticsToggle;
        [SerializeField] private ToggleSwitch _tileSymbolsToggle;
        [SerializeField] private ToggleSwitch _remindersToggle;

        [Header("Theme Selector (System / Light / Dark)")]
        [SerializeField] private Button _themeSystemBtn;
        [SerializeField] private Button _themeLightBtn;
        [SerializeField] private Button _themeDarkBtn;
        [SerializeField] private Image _themeSystemBg;
        [SerializeField] private Image _themeLightBg;
        [SerializeField] private Image _themeDarkBg;
        [SerializeField] private TextMeshProUGUI _themeSystemTxt;
        [SerializeField] private TextMeshProUGUI _themeLightTxt;
        [SerializeField] private TextMeshProUGUI _themeDarkTxt;

        [Header("Player Profile Summary")]
        [SerializeField] private GameObject _profileModal;
        [SerializeField] private Button _closeProfileButton;
        [SerializeField] private TextMeshProUGUI _profileModalNameText;
        [SerializeField] private TextMeshProUGUI _profileModalLevelText;
        [SerializeField] private TextMeshProUGUI _profileModalBestText;
        [SerializeField] private TextMeshProUGUI _profileModalStreakText;
        [SerializeField] private Button _profilePlayGamesButton;
        [SerializeField] private TextMeshProUGUI _profilePlayGamesStatusText;
        [SerializeField] private Button _profileStageMapButton;
        [SerializeField] private TextMeshProUGUI _profileStageMapSubText;

        [Header("Daily Hub / Archive (Task Flow)")]
        [SerializeField] private Button _dailyArchiveButton;
        [SerializeField] private GameObject _dailyCalendarModal;
        [SerializeField] private Button _closeDailyCalendarButton;
        [SerializeField] private Button _calendarPrevMonthButton;
        [SerializeField] private Button _calendarNextMonthButton;
        [SerializeField] private TextMeshProUGUI _calendarMonthTitleText;
        [SerializeField] private Transform _calendarGridContainer;
        [SerializeField] private TextMeshProUGUI _dailyHubStreakText;
        [SerializeField] private TextMeshProUGUI _dailyHubMilestoneTitleText;
        [SerializeField] private TextMeshProUGUI _dailyHubMilestoneCountText;
        [SerializeField] private Transform _dailyHubMilestoneOrbs;
        [SerializeField] private RectTransform _dailyHubMilestoneFill;
        [SerializeField] private TextMeshProUGUI _dailyHubMilestoneSubText;
        [SerializeField] private TextMeshProUGUI _dailyHubTodayEyebrowText;
        [SerializeField] private TextMeshProUGUI _dailyHubTodayTitleText;
        [SerializeField] private GameObject _dailyHubTodaySolvedBadge;
        [SerializeField] private TextMeshProUGUI _dailyHubTodaySubText;
        [SerializeField] private Button _dailyHubTodayPlayButton;
        [SerializeField] private TextMeshProUGUI _dailyHubTodayPlayLabel;
        [SerializeField] private Image _dailyHubTodayPlayIcon;
        [SerializeField] private Sprite _playIconSprite;
        [SerializeField] private Sprite _replayIconSprite;

        [Header("Stage Map (1-50 Levels & 3-Star Filter)")]
        [SerializeField] private GameObject _stageMapModal;
        [SerializeField] private Button _closeStageMapButton;
        [SerializeField] private TextMeshProUGUI _stageMapTotalStarsText;
        [SerializeField] private Button _stageFilterAllBtn;
        [SerializeField] private Button _stageFilterReplayBtn;
        [SerializeField] private Image _stageFilterAllBg;
        [SerializeField] private Image _stageFilterReplayBg;
        [SerializeField] private TextMeshProUGUI _stageFilterAllTxt;
        [SerializeField] private TextMeshProUGUI _stageFilterReplayTxt;
        [SerializeField] private Transform _stageMapContentContainer;
        [SerializeField] private GameObject _stageEmptyState;

        public event Action<GameMode> OnModeSelected;
        public event Action<int> OnStageSelected;
        public event Action<DateTime> OnArchiveDailySelected;

        public bool IsSettingsOpen => _settingsModal != null && _settingsModal.activeSelf;
        public bool IsLeaderboardOpen =>
            (_leaderboardModal != null && _leaderboardModal.activeSelf) ||
            (IsMainHubOpen && _activeStudioTab == StudioTab.Rankings && _rankingsTabView != null && _rankingsTabView.activeSelf);
        public bool IsProfileOpen =>
            (_profileModal != null && _profileModal.activeSelf) ||
            (_profileModal == null && IsSettingsOpen);
        public bool IsDailyCalendarOpen => _dailyCalendarModal != null && _dailyCalendarModal.activeSelf;
        public bool IsStageMapOpen =>
            (_stageMapModal != null && _stageMapModal.activeSelf) ||
            (IsMainHubOpen && _activeStudioTab == StudioTab.Stages && _stagesTabView != null && _stagesTabView.activeSelf);
        public bool IsMainHubOpen => _mainHubPanel != null && _mainHubPanel.activeSelf;

        public const string PrivacyPolicyUrl = "https://colorfusion-game.web.app/privacy";
        public const string SupportEmail = "contact.agastyasolutions@gmail.com";
        private const string DailyGiftDateKey = "CF_DailyGiftLastDate";

        public const string HowToPlayBodyText =
            "1. Swipe to mix primaries: Red+Yellow=Orange, Yellow+Blue=Green, Red+Blue=Purple.\n" +
            "2. Match Secondaries for Radiant Gold/Emerald/Violet, then add its complement for Prism & Supernova!\n" +
            "3. Stuck? Use Undo, Shuffle, or Bleach (press a tile and release to erase).";

        private StudioTab _activeStudioTab = StudioTab.Play;
        private LeaderboardTab _currentLeaderboardTab = LeaderboardTab.AllTime;
        private Coroutine _transitionCoroutine;
        private int _cachedClassicBest;
        private int _cachedUnlockedLevel = 1;
        private int _cachedDailyStreak;
        private int _dailyHubPageIndex;
        private bool _stageFilterNeedsThreeStars;
        private LevelManager _levelManager;
        private DailyChallengeManager _dailyManager;
        private int _leaderboardRequestId;
        private ScrollRect _leaderboardScrollRect;
        private TextMeshProUGUI _leaderboardEmptyMessageText;

        private void Awake()
        {
            if (_mainHubPanel != null && _mainHubCanvasGroup == null)
            {
                _mainHubCanvasGroup = _mainHubPanel.GetComponent<CanvasGroup>();
                if (_mainHubCanvasGroup == null) _mainHubCanvasGroup = _mainHubPanel.AddComponent<CanvasGroup>();
            }

            if (_navPlayBtn != null) _navPlayBtn.onClick.AddListener(() => SwitchStudioTab(StudioTab.Play));
            if (_navStagesBtn != null) _navStagesBtn.onClick.AddListener(() => SwitchStudioTab(StudioTab.Stages));
            if (_navGuideBtn != null) _navGuideBtn.onClick.AddListener(() => SwitchStudioTab(StudioTab.MixGuide));
            if (_navRankingsBtn != null) _navRankingsBtn.onClick.AddListener(() => SwitchStudioTab(StudioTab.Rankings));

            if (_levelAdventurePlayButton != null) _levelAdventurePlayButton.onClick.AddListener(() => LaunchStageLevel(_cachedUnlockedLevel));
            if (_openStageMapButton != null) _openStageMapButton.onClick.AddListener(OpenStageMap);
            if (_classicPlayButton != null) _classicPlayButton.onClick.AddListener(() => SelectMode(GameMode.Classic));
            if (_dailyChallengePlayButton != null) _dailyChallengePlayButton.onClick.AddListener(() => SelectMode(GameMode.DailyChallenge));

            if (_profileButton != null) _profileButton.onClick.AddListener(OpenProfile);
            if (_settingsButton != null) _settingsButton.onClick.AddListener(OpenSettings);
            if (_closeSettingsButton != null) _closeSettingsButton.onClick.AddListener(CloseSettings);

            if (_privacyPolicyButton != null) _privacyPolicyButton.onClick.AddListener(OnPrivacyPolicyClicked);
            if (_contactUsButton != null) _contactUsButton.onClick.AddListener(OnContactUsClicked);

            if (_closeProfileButton != null) _closeProfileButton.onClick.AddListener(CloseProfile);
            if (_profilePlayGamesButton != null) _profilePlayGamesButton.onClick.AddListener(OnGooglePlaySignInClicked);
            if (_profileStageMapButton != null) _profileStageMapButton.onClick.AddListener(() => { CloseProfile(); OpenStageMap(); });

            if (_rankingsDockButton != null) _rankingsDockButton.onClick.AddListener(OpenLeaderboard);
            if (_dailyGiftDockButton != null) _dailyGiftDockButton.onClick.AddListener(OnDailyGiftClicked);

            if (_closeLeaderboardButton != null) _closeLeaderboardButton.onClick.AddListener(CloseLeaderboard);
            if (_tabAllTimeBtn != null) _tabAllTimeBtn.onClick.AddListener(() => SwitchLeaderboardTab(LeaderboardTab.AllTime));
            if (_tabDailyBtn != null) _tabDailyBtn.onClick.AddListener(() => SwitchLeaderboardTab(LeaderboardTab.DailyChallenge));
            if (_tabLevelBtn != null) _tabLevelBtn.onClick.AddListener(() => SwitchLeaderboardTab(LeaderboardTab.LevelChallenge));
            if (_googlePlaySignInButton != null) _googlePlaySignInButton.onClick.AddListener(OnGooglePlaySignInClicked);
            if (_leaderboardEmptyConnectBtn != null) _leaderboardEmptyConnectBtn.onClick.AddListener(OnGooglePlaySignInClicked);

            NotificationService.EnsureInstance();

            if (_musicToggle != null) _musicToggle.OnValueChanged += OnMusicToggleChanged;
            if (_soundToggle != null) _soundToggle.OnValueChanged += OnSoundToggleChanged;
            if (_hapticsToggle != null) _hapticsToggle.OnValueChanged += OnHapticsToggleChanged;
            if (_tileSymbolsToggle != null) _tileSymbolsToggle.OnValueChanged += OnTileSymbolsToggleChanged;
            if (_remindersToggle != null) _remindersToggle.OnValueChanged += OnRemindersToggleChanged;

            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_leaderboardModal != null) _leaderboardModal.SetActive(false);
            if (_profileModal != null) _profileModal.SetActive(false);
            if (_dailyCalendarModal != null) _dailyCalendarModal.SetActive(false);
            if (_stageMapModal != null) _stageMapModal.SetActive(false);

            if (_closeStageMapButton != null) _closeStageMapButton.onClick.AddListener(CloseStageMap);
            if (_stageFilterAllBtn != null) _stageFilterAllBtn.onClick.AddListener(() => SetStageFilter(false));
            if (_stageFilterReplayBtn != null) _stageFilterReplayBtn.onClick.AddListener(() => SetStageFilter(true));

            if (_dailyArchiveButton != null) _dailyArchiveButton.onClick.AddListener(OpenDailyCalendar);
            if (_closeDailyCalendarButton != null) _closeDailyCalendarButton.onClick.AddListener(CloseDailyCalendar);
            if (_calendarPrevMonthButton != null) _calendarPrevMonthButton.onClick.AddListener(() => ShiftCalendarMonth(-1));
            if (_calendarNextMonthButton != null) _calendarNextMonthButton.onClick.AddListener(() => ShiftCalendarMonth(1));

            if (_themeSystemBtn != null) _themeSystemBtn.onClick.AddListener(() => SelectThemeMode(ThemeMode.System));
            if (_themeLightBtn != null) _themeLightBtn.onClick.AddListener(() => SelectThemeMode(ThemeMode.Light));
            if (_themeDarkBtn != null) _themeDarkBtn.onClick.AddListener(() => SelectThemeMode(ThemeMode.Dark));
            ColorFusionTheme.OnThemeChanged += HandleThemeChanged;
            ColorFusionTheme.OnTileSymbolsChanged += HandleTileSymbolsChanged;

            if (_leaderboardListContainer != null && _leaderboardListContainer.parent != null)
            {
                _leaderboardScrollRect = _leaderboardListContainer.parent.GetComponent<ScrollRect>();
            }
            if (_leaderboardEmptyState != null)
            {
                _leaderboardEmptyMessageText = _leaderboardEmptyState.transform.Find("Message")?.GetComponent<TextMeshProUGUI>();
            }
        }

        private void Start()
        {
            if (LeaderboardService.Instance != null)
            {
                LeaderboardService.Instance.OnPlayGamesAuthChanged += HandlePlayGamesAuthChanged;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) return;
            if (ColorFusionTheme.CurrentMode == ThemeMode.System)
            {
                ColorFusionTheme.NotifyThemeRefresh();
            }
            RefreshDailyRolloverState();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                RefreshDailyRolloverState();
            }
        }

        public void RefreshDailyRolloverState()
        {
            if (_dailyManager == null) _dailyManager = FindAnyObjectByType<DailyChallengeManager>();
            if (_dailyManager != null)
            {
                _dailyManager.UpdateTodayInfo();
                _cachedDailyStreak = _dailyManager.CurrentStreak;
            }

            if (IsMainHubOpen) UpdateHubUI();
            if (IsSettingsOpen || IsProfileOpen) UpdateProfileUI();
            if (IsDailyCalendarOpen) RefreshCalendarGrid();
        }

        private void HandleThemeChanged()
        {
            UpdateThemeButtons();
            UpdateStudioDockVisuals();
            UpdateTopBarHeader();
            UpdateDailyGiftButtonState();
            SetTabStyle(_tabAllTimeBg, _tabAllTimeTxt, _currentLeaderboardTab == LeaderboardTab.AllTime);
            SetTabStyle(_tabDailyBg, _tabDailyTxt, _currentLeaderboardTab == LeaderboardTab.DailyChallenge);
            SetTabStyle(_tabLevelBtn != null ? _tabLevelBg : null, _tabLevelTxt, _currentLeaderboardTab == LeaderboardTab.LevelChallenge);
            SetTabStyle(_stageFilterAllBg, _stageFilterAllTxt, !_stageFilterNeedsThreeStars);
            SetTabStyle(_stageFilterReplayBg, _stageFilterReplayTxt, _stageFilterNeedsThreeStars);
            if (IsDailyCalendarOpen) RefreshCalendarGrid();
            if (IsLeaderboardOpen) RefreshLeaderboardView();
            if (IsStageMapOpen) RefreshStageMap();
            if (IsSettingsOpen || IsProfileOpen) UpdateProfileUI();
        }

        private void HandleTileSymbolsChanged()
        {
            if (_tileSymbolsToggle != null)
            {
                _tileSymbolsToggle.SetState(ColorFusionTheme.TileSymbolsEnabled, false);
            }
            UpdateHubUI();
            RefreshMixGuideTileSymbols();
        }

        private void RefreshMixGuideTileSymbols()
        {
            if (_mixGuideTabView == null) return;
            bool showSymbols = ColorFusionTheme.TileSymbolsEnabled;
            foreach (Transform tr in _mixGuideTabView.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "Corner") tr.gameObject.SetActive(showSymbols);
            }
        }

        private void SelectThemeMode(ThemeMode mode)
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            ColorFusionTheme.SetThemeMode(mode);
        }

        private void UpdateThemeButtons()
        {
            ThemeMode mode = ColorFusionTheme.CurrentMode;
            SetTabStyle(_themeSystemBg, _themeSystemTxt, mode == ThemeMode.System);
            SetTabStyle(_themeLightBg, _themeLightTxt, mode == ThemeMode.Light);
            SetTabStyle(_themeDarkBg, _themeDarkTxt, mode == ThemeMode.Dark);
        }

        private void HandlePlayGamesAuthChanged(bool isSignedIn)
        {
            UpdateHubUI();
            UpdateProfileUI();
            if (IsLeaderboardOpen) RefreshLeaderboardView();
        }

        public void SwitchStudioTab(StudioTab tab)
        {
            SwitchStudioTab(tab, playAudio: true);
        }

        private void SwitchStudioTab(StudioTab tab, bool playAudio)
        {
            if (playAudio && _activeStudioTab != tab)
            {
                AudioService.Instance?.PlayButtonClick();
                HapticService.Instance?.PlayLightTick();
            }

            _activeStudioTab = tab;
            if (_playTabView != null) _playTabView.SetActive(tab == StudioTab.Play);
            if (_stagesTabView != null) _stagesTabView.SetActive(tab == StudioTab.Stages);
            if (_mixGuideTabView != null) _mixGuideTabView.SetActive(tab == StudioTab.MixGuide);
            if (_rankingsTabView != null) _rankingsTabView.SetActive(tab == StudioTab.Rankings);

            UpdateStudioDockVisuals();
            UpdateTopBarHeader();

            if (tab == StudioTab.Play) UpdateHubUI();
            else if (tab == StudioTab.Stages) RefreshStageMap();
            else if (tab == StudioTab.MixGuide) RefreshMixGuideTileSymbols();
            else if (tab == StudioTab.Rankings)
            {
                SetTabStyle(_tabAllTimeBg, _tabAllTimeTxt, _currentLeaderboardTab == LeaderboardTab.AllTime);
                SetTabStyle(_tabDailyBg, _tabDailyTxt, _currentLeaderboardTab == LeaderboardTab.DailyChallenge);
                SetTabStyle(_tabLevelBtn != null ? _tabLevelBg : null, _tabLevelTxt, _currentLeaderboardTab == LeaderboardTab.LevelChallenge);
                ResetLeaderboardScroll();
                RefreshLeaderboardView();
                LeaderboardService.Instance?.PrefetchAllLeaderboards();
            }
        }

        private void UpdateTopBarHeader()
        {
            string accentHex = ColorFusionTheme.IsDarkActive ? "#FFB4AC" : "#BB0015";
            if (_topBarTitleText != null)
            {
                _topBarTitleText.text = _activeStudioTab switch
                {
                    StudioTab.Stages => $"Stage <color={accentHex}>Map</color>",
                    StudioTab.MixGuide => $"Mix <color={accentHex}>Guide</color>",
                    StudioTab.Rankings => "Rankings",
                    _ => $"Color <color={accentHex}>Fusion</color>"
                };
            }

            if (_levelManager == null) _levelManager = FindAnyObjectByType<LevelManager>();
            int totalStars = _levelManager != null ? _levelManager.GetTotalStarsEarned() : 0;
            if (_topBestScoreText != null)
            {
                _topBestScoreText.text = _activeStudioTab == StudioTab.Stages
                    ? $"{totalStars} / {LevelManager.TotalLevels * 3}"
                    : $"{totalStars}";
            }
        }

        private void UpdateStudioDockVisuals()
        {
            ApplyDockTabStyle(_navPlayBg, _navPlayIcon, _navPlayTxt, _activeStudioTab == StudioTab.Play);
            ApplyDockTabStyle(_navStagesBg, _navStagesIcon, _navStagesTxt, _activeStudioTab == StudioTab.Stages);
            ApplyDockTabStyle(_navGuideBg, _navGuideIcon, _navGuideTxt, _activeStudioTab == StudioTab.MixGuide);
            ApplyDockTabStyle(_navRankingsBg, _navRankingsIcon, _navRankingsTxt, _activeStudioTab == StudioTab.Rankings);
        }

        private static void ApplyDockTabStyle(Image bg, Image icon, TextMeshProUGUI label, bool active)
        {
            if (bg != null)
            {
                bg.color = active
                    ? ColorFusionTheme.GetColor(ThemeRole.SurfaceContainer)
                    : new Color(0f, 0f, 0f, 0f);
            }
            Color fg = active
                ? ColorFusionTheme.GetColor(ThemeRole.Primary)
                : ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
            if (icon != null) icon.color = fg;
            if (label != null) label.color = fg;
        }

        public void ShowModeSelection(int classicBest, int unlockedLevel, int dailyStreak)
        {
            _cachedClassicBest = classicBest;
            _cachedUnlockedLevel = unlockedLevel;
            _cachedDailyStreak = dailyStreak;

            if (_mainHubPanel != null) _mainHubPanel.SetActive(true);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_leaderboardModal != null) _leaderboardModal.SetActive(false);
            if (_profileModal != null) _profileModal.SetActive(false);
            if (_dailyCalendarModal != null) _dailyCalendarModal.SetActive(false);
            if (_stageMapModal != null) _stageMapModal.SetActive(false);

            SwitchStudioTab(StudioTab.Play, playAudio: false);
            UpdateHubUI();
            UpdateSettingsUI();

            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
            if (gameObject.activeInHierarchy)
            {
                _transitionCoroutine = StartCoroutine(FadeCanvasGroup(_mainHubCanvasGroup, true, 0.22f));
            }
        }

        public void HideAll()
        {
            if (_mainHubPanel != null) _mainHubPanel.SetActive(false);
            if (_settingsModal != null) _settingsModal.SetActive(false);
            if (_leaderboardModal != null) _leaderboardModal.SetActive(false);
            if (_profileModal != null) _profileModal.SetActive(false);
            if (_dailyCalendarModal != null) _dailyCalendarModal.SetActive(false);
            if (_stageMapModal != null) _stageMapModal.SetActive(false);
        }

        public bool HandleBackPressed()
        {
            if (_stageMapModal != null && _stageMapModal.activeSelf) { CloseStageMap(); return true; }
            if (IsDailyCalendarOpen) { CloseDailyCalendar(); return true; }
            if (_profileModal != null && _profileModal.activeSelf) { CloseProfile(); return true; }
            if (_leaderboardModal != null && _leaderboardModal.activeSelf) { CloseLeaderboard(); return true; }
            if (IsSettingsOpen) { CloseSettings(); return true; }
            if (IsMainHubOpen && _activeStudioTab != StudioTab.Play)
            {
                SwitchStudioTab(StudioTab.Play);
                return true;
            }
            return false;
        }

        private void UpdateHubUI()
        {
            string gamerTag = LeaderboardService.Instance != null ? LeaderboardService.Instance.PlayerGamerTag : "Player";
            if (_profileNameText != null) _profileNameText.text = gamerTag;
            if (_profileLevelText != null) _profileLevelText.text = $"Lv {_cachedUnlockedLevel}";

            UpdateTopBarHeader();
            UpdateDailyGiftButtonState();

            LevelGoal nextGoal = GameModeCatalog.GetLevel(_cachedUnlockedLevel);
            GameModeCatalog.GetChapterInfo(_cachedUnlockedLevel, out int chapterNum, out string chapterTitle);
            GameModeCatalog.GetMixingFormula(nextGoal.TargetColor, out ColorType ingA, out ColorType ingB);
            string targetName = ColorMixingMatrix.GetDisplayName(nextGoal.TargetColor);

            if (_heroChapterEyebrowText != null) _heroChapterEyebrowText.text = $"CHAPTER {chapterNum} · {chapterTitle.ToUpperInvariant()}";
            if (_levelAdventureTitleText != null) _levelAdventureTitleText.text = "Stage Adventure";
            if (_heroLevelPillText != null) _heroLevelPillText.text = $"Lv {_cachedUnlockedLevel} / {LevelManager.TotalLevels}";
            if (_levelAdventureSubText != null)
            {
                string boldHex = ColorFusionTheme.IsDarkActive ? "#FDDBD7" : "#291715";
                _levelAdventureSubText.text = $"Target: <color={boldHex}><b>Make {targetName}</b></color> in {nextGoal.MoveLimit} moves";
            }
            if (_levelPlayButtonText != null) _levelPlayButtonText.text = $"Play Level {_cachedUnlockedLevel}";

            ApplyMiniTileSwatch(_heroMixIngABg, _heroMixIngALip, _heroMixIngAText, ingA);
            ApplyMiniTileSwatch(_heroMixIngBBg, _heroMixIngBLip, _heroMixIngBText, ingB);
            ApplyMiniTileSwatch(_heroMixResultBg, _heroMixResultLip, _heroMixResultText, nextGoal.TargetColor);

            if (_classicTitleText != null) _classicTitleText.text = "Classic Mode";
            if (_classicSubText != null)
            {
                bool hasSave = PlayerPrefs.HasKey(GameManager.SavedClassicKey);
                _classicSubText.text = hasSave
                    ? $"Resume · Best {_cachedClassicBest:N0}"
                    : $"Best {_cachedClassicBest:N0} · Endless";
            }

            string resetTime = LeaderboardService.Instance != null ? LeaderboardService.Instance.GetDailyResetTimeRemaining() : "03h 15m";
            bool dailyCompleted = DailyChallengeManager.IsCompletedTodaySaved;
            if (_dailyTitleText != null) _dailyTitleText.text = "Daily Puzzle";
            if (_dailyCompletedBadge != null) _dailyCompletedBadge.SetActive(dailyCompleted);
            if (_dailySubText != null)
            {
                _dailySubText.text = dailyCompleted
                    ? $"Done · {resetTime}"
                    : $"{_cachedDailyStreak}d · {resetTime}";
            }
        }

        private static void ApplyMiniTileSwatch(Image bg, Image lip, TextMeshProUGUI txt, ColorType color)
        {
            TileVisualStyle style = ColorPalette.GetStyle(color);
            if (bg != null) bg.color = style.FillColor;
            if (lip != null) lip.color = style.BorderColor;
            if (txt != null)
            {
                txt.text = style.Label;
                txt.color = style.TextColor;
            }
            if (bg != null)
            {
                var iconImg = bg.transform.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null)
                {
                    Sprite geo = Resources.Load<Sprite>(style.IconResourcePath);
                    iconImg.sprite = geo;
                    iconImg.color = style.IconColor;
                    iconImg.enabled = geo != null;
                }
                var cornerTxt = bg.transform.Find("Corner")?.GetComponent<TextMeshProUGUI>();
                if (cornerTxt != null)
                {
                    cornerTxt.text = style.Symbol;
                    cornerTxt.color = style.TextColor;
                    cornerTxt.gameObject.SetActive(ColorFusionTheme.TileSymbolsEnabled && !string.IsNullOrEmpty(style.Symbol));
                }
            }
        }

        private void SelectMode(GameMode mode)
        {
            if (mode == GameMode.DailyChallenge && DailyChallengeManager.IsCompletedTodaySaved && _dailyCalendarModal != null)
            {
                OpenDailyCalendar();
                return;
            }

            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();

            HideAll();
            OnModeSelected?.Invoke(mode);
        }

        #region Leaderboard Logic

        public void OpenLeaderboard()
        {
            if (_rankingsTabView != null)
            {
                SwitchStudioTab(StudioTab.Rankings);
                return;
            }

            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            if (_leaderboardModal != null)
            {
                ModalAnimator.Show(this, _leaderboardModal);
                SetTabStyle(_tabAllTimeBg, _tabAllTimeTxt, _currentLeaderboardTab == LeaderboardTab.AllTime);
                SetTabStyle(_tabDailyBg, _tabDailyTxt, _currentLeaderboardTab == LeaderboardTab.DailyChallenge);
                SetTabStyle(_tabLevelBtn != null ? _tabLevelBg : null, _tabLevelTxt, _currentLeaderboardTab == LeaderboardTab.LevelChallenge);
                ResetLeaderboardScroll();
                RefreshLeaderboardView();
                LeaderboardService.Instance?.PrefetchAllLeaderboards();
            }
        }

        public void CloseLeaderboard()
        {
            AudioService.Instance?.PlayButtonClick();
            if (_leaderboardModal != null) _leaderboardModal.SetActive(false);
            else if (_activeStudioTab == StudioTab.Rankings) SwitchStudioTab(StudioTab.Play, playAudio: false);
        }

        private void SwitchLeaderboardTab(LeaderboardTab tab)
        {
            if (_currentLeaderboardTab == tab) return;
            _currentLeaderboardTab = tab;
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();

            SetTabStyle(_tabAllTimeBg, _tabAllTimeTxt, tab == LeaderboardTab.AllTime);
            SetTabStyle(_tabDailyBg, _tabDailyTxt, tab == LeaderboardTab.DailyChallenge);
            SetTabStyle(_tabLevelBtn != null ? _tabLevelBg : null, _tabLevelTxt, tab == LeaderboardTab.LevelChallenge);

            ResetLeaderboardScroll();
            RefreshLeaderboardView();
        }

        private void ResetLeaderboardScroll()
        {
            if (_leaderboardScrollRect == null && _leaderboardListContainer != null && _leaderboardListContainer.parent != null)
            {
                _leaderboardScrollRect = _leaderboardListContainer.parent.GetComponent<ScrollRect>();
            }
            if (_leaderboardScrollRect != null)
            {
                _leaderboardScrollRect.StopMovement();
                _leaderboardScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void SetTabStyle(Image bg, TextMeshProUGUI txt, bool active)
        {
            if (bg != null)
            {
                bg.color = active
                    ? ColorFusionTheme.GetColor(ThemeRole.SurfaceContainerLowest)
                    : new Color(0f, 0f, 0f, 0f);
            }
            if (txt != null)
            {
                txt.color = active
                    ? ColorFusionTheme.GetColor(ThemeRole.Primary)
                    : ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
            }
        }

        private void RefreshLeaderboardView()
        {
            if (LeaderboardService.Instance == null) return;

            LeaderboardTab requestedTab = _currentLeaderboardTab;
            int requestId = ++_leaderboardRequestId;

            bool isSignedIn = LeaderboardService.Instance.IsPlayGamesSignedIn;
            bool hasFetched = LeaderboardService.Instance.HasFetchedTab(requestedTab);

            var cachedEntries = LeaderboardService.Instance.GetLeaderboard(requestedTab, out LeaderboardEntry cachedUser);
            bool showLoading = isSignedIn && !hasFetched;
            PopulateLeaderboardUI(showLoading ? null : cachedEntries, cachedUser, showLoading);

            LeaderboardService.Instance.FetchLeaderboard(requestedTab, (entries, userEntry) =>
            {
                if (this == null || !IsLeaderboardOpen) return;
                if (requestId != _leaderboardRequestId || requestedTab != _currentLeaderboardTab) return;
                PopulateLeaderboardUI(entries, userEntry, isLoading: false);
            });
        }

        private void PopulateLeaderboardUI(List<LeaderboardEntry> entries, LeaderboardEntry userEntry, bool isLoading = false)
        {
            if (LeaderboardService.Instance == null) return;

            if (_leaderboardSubtitleText != null)
            {
                _leaderboardSubtitleText.text = _currentLeaderboardTab switch
                {
                    LeaderboardTab.DailyChallenge => "Top players · Daily Puzzle",
                    LeaderboardTab.LevelChallenge => "Top players · Stage Stars",
                    _ => "Top players · Classic Mode"
                };
            }

            int entryCount = entries != null ? entries.Count : 0;
            bool isSignedIn = LeaderboardService.Instance.IsPlayGamesSignedIn;
            bool showEmpty = isLoading || entries == null || entryCount == 0;

            if (_leaderboardEmptyState != null)
            {
                _leaderboardEmptyState.SetActive(showEmpty);
                if (showEmpty)
                {
                    if (_leaderboardEmptyMessageText == null)
                    {
                        _leaderboardEmptyMessageText = _leaderboardEmptyState.transform.Find("Message")?.GetComponent<TextMeshProUGUI>();
                    }
                    if (_leaderboardEmptyMessageText != null)
                    {
                        if (isLoading) _leaderboardEmptyMessageText.text = "Loading rankings...";
                        else if (!isSignedIn) _leaderboardEmptyMessageText.text = "Connect Google Play Games to view global rankings, or set a local score to claim #1!";
                        else _leaderboardEmptyMessageText.text = "No scores recorded yet for this mode.\nPlay a game to claim #1!";
                    }
                    if (_leaderboardEmptyConnectBtn != null) _leaderboardEmptyConnectBtn.gameObject.SetActive(!isSignedIn);
                }
            }

            if (_leaderboardListContainer != null)
            {
                if (_leaderboardListContainer.parent != null && _leaderboardListContainer.parent.GetComponent<ScrollRect>() != null)
                {
                    _leaderboardListContainer.parent.gameObject.SetActive(!showEmpty);
                }
                else
                {
                    _leaderboardListContainer.gameObject.SetActive(!showEmpty);
                }

                int childIndex = 0;
                if (!showEmpty && entries != null)
                {
                    for (int i = 0; i < entryCount && i < 15; i++)
                    {
                        Transform rowTransform = null;
                        if (childIndex < _leaderboardListContainer.childCount)
                        {
                            rowTransform = _leaderboardListContainer.GetChild(childIndex);
                            rowTransform.gameObject.SetActive(true);
                        }
                        else if (_leaderboardRowPrefab != null)
                        {
                            rowTransform = Instantiate(_leaderboardRowPrefab, _leaderboardListContainer).transform;
                        }

                        if (rowTransform != null)
                        {
                            var rankTxt = (rowTransform.Find("Avatar/Rank") ?? rowTransform.Find("Rank"))?.GetComponent<TextMeshProUGUI>();
                            var nameTxt = rowTransform.Find("Name")?.GetComponent<TextMeshProUGUI>();
                            var scoreTxt = rowTransform.Find("Score")?.GetComponent<TextMeshProUGUI>();

                            bool isFirst = entries[i].Rank == 1;
                            if (rankTxt != null)
                            {
                                rankTxt.text = $"{entries[i].Rank}";
                                rankTxt.color = isFirst
                                    ? ColorFusionTheme.Light.OnSurface
                                    : ColorFusionTheme.GetColor(ThemeRole.OnSurface);
                            }
                            if (nameTxt != null)
                            {
                                nameTxt.text = entries[i].IsUser ? $"{entries[i].PlayerName} (You)" : entries[i].PlayerName;
                                nameTxt.color = ColorFusionTheme.GetColor(ThemeRole.OnSurface);
                            }
                            if (scoreTxt != null)
                            {
                                scoreTxt.text = FormatScore(entries[i].Score);
                                scoreTxt.color = isFirst
                                    ? ColorFusionTheme.GetColor(ThemeRole.Primary)
                                    : ColorFusionTheme.GetColor(ThemeRole.OnSurface);
                            }

                            var avatarImg = rowTransform.Find("Avatar")?.GetComponent<Image>();
                            if (avatarImg != null)
                            {
                                avatarImg.color = isFirst
                                    ? ColorPalette.GetStyle(ColorType.Yellow).FillColor
                                    : ColorFusionTheme.GetColor(ThemeRole.SurfaceContainer);
                            }

                            var rowBg = (rowTransform.Find("CardFace") ?? rowTransform).GetComponent<Image>();
                            if (rowBg != null)
                            {
                                rowBg.color = new Color(0f, 0f, 0f, 0f);
                            }

                            var divider = rowTransform.Find("Divider")?.GetComponent<Image>();
                            if (divider != null)
                            {
                                divider.gameObject.SetActive(i < entryCount - 1 && i < 14);
                                divider.color = ColorFusionTheme.GetColor(ThemeRole.OutlineVariant);
                            }
                        }
                        childIndex++;
                    }
                }

                for (int k = childIndex; k < _leaderboardListContainer.childCount; k++)
                {
                    _leaderboardListContainer.GetChild(k).gameObject.SetActive(false);
                }

                if (_leaderboardListContainer is RectTransform listRect && _leaderboardListContainer.gameObject.activeInHierarchy)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);
                }
            }

            int resolvedRank = userEntry != null ? userEntry.Rank : 0;
            int resolvedScore = userEntry != null ? userEntry.Score : 0;

            if (_userRankText != null)
            {
                _userRankText.text = (!isLoading && resolvedRank > 0)
                    ? $"Your Rank: #{resolvedRank} ({FormatScore(resolvedScore)})"
                    : "Your Rank: Unranked";
            }
            if (_userNameText != null)
            {
                string gamer = LeaderboardService.Instance.PlayerGamerTag;
                _userNameText.text = isSignedIn ? $"{gamer} (Connected)" : "Local Guest";
            }
            if (_userScoreText != null)
            {
                _userScoreText.text = FormatScore(resolvedScore);
            }
            if (_userAuthStatusText != null)
            {
                _userAuthStatusText.text = isSignedIn
                    ? "Synced with Google Play Games"
                    : "Connect Google Play Games to compete";
                _userAuthStatusText.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
            }
            if (_googlePlaySignInButton != null)
            {
                _googlePlaySignInButton.gameObject.SetActive(!isSignedIn);
            }
        }

        private string FormatScore(int score)
        {
            return _currentLeaderboardTab == LeaderboardTab.LevelChallenge ? $"{score} Stars" : $"{score:N0}";
        }

        private void OnGooglePlaySignInClicked()
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();

            LeaderboardService.Instance?.SignInWithPlayGames((success, _) =>
            {
                UpdateHubUI();
                RefreshLeaderboardView();
                UpdateProfileUI();

                if (!success && LeaderboardService.Instance != null && !string.IsNullOrEmpty(LeaderboardService.Instance.LastAuthStatusMessage))
                {
                    string statusMsg = LeaderboardService.Instance.LastAuthStatusMessage;
                    if (_userAuthStatusText != null)
                    {
                        _userAuthStatusText.text = statusMsg;
                        _userAuthStatusText.color = ColorFusionTheme.GetColor(ThemeRole.Error);
                    }
                    ExitToast.Instance?.Show(statusMsg, 3f);
                }
            });
        }

        #endregion

        #region Profile & Studio Settings Logic

        public void OpenProfile()
        {
            if (_profileModal == null)
            {
                OpenSettings();
                return;
            }
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            ModalAnimator.Show(this, _profileModal, "ProfileCard");
            UpdateProfileUI();
        }

        public void CloseProfile()
        {
            AudioService.Instance?.PlayButtonClick();
            if (_profileModal != null) _profileModal.SetActive(false);
        }

        public void OpenSettings()
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            UpdateSettingsUI();
            UpdateProfileUI();
            if (_settingsModal != null) ModalAnimator.Show(this, _settingsModal, "SettingsContent");
        }

        public void CloseSettings()
        {
            AudioService.Instance?.PlayButtonClick();
            if (_settingsModal != null) _settingsModal.SetActive(false);
        }

        private void UpdateProfileUI()
        {
            string gamerTag = LeaderboardService.Instance != null ? LeaderboardService.Instance.PlayerGamerTag : "Player";
            bool isSignedIn = LeaderboardService.Instance != null && LeaderboardService.Instance.IsPlayGamesSignedIn;

            if (_profileModalNameText != null) _profileModalNameText.text = gamerTag == "Guest" ? "Player" : gamerTag;
            if (_profileModalLevelText != null) _profileModalLevelText.text = $"Lv {_cachedUnlockedLevel}";
            if (_profileModalBestText != null)
            {
                _profileModalBestText.text = isSignedIn
                    ? $"Google Play · Lv {_cachedUnlockedLevel} · {_cachedDailyStreak}d Streak"
                    : $"Local Guest · Lv {_cachedUnlockedLevel} · {_cachedDailyStreak}d Streak";
            }
            if (_profileModalStreakText != null) _profileModalStreakText.text = $"{_cachedDailyStreak} Days";

            if (_profilePlayGamesStatusText != null)
            {
                _profilePlayGamesStatusText.text = isSignedIn ? "Connected" : "Google Play";
            }
            if (_profilePlayGamesButton != null)
            {
                _profilePlayGamesButton.interactable = !isSignedIn;
            }
        }

        private void UpdateSettingsUI()
        {
            if (_musicToggle != null && AudioService.Instance != null)
                _musicToggle.SetState(AudioService.Instance.IsMusicEnabled, false);
            if (_soundToggle != null && AudioService.Instance != null)
                _soundToggle.SetState(AudioService.Instance.IsSoundEnabled, false);
            if (_hapticsToggle != null && HapticService.Instance != null)
                _hapticsToggle.SetState(HapticService.Instance.IsHapticsEnabled, false);
            if (_tileSymbolsToggle != null)
                _tileSymbolsToggle.SetState(ColorFusionTheme.TileSymbolsEnabled, false);
            if (_remindersToggle != null)
                _remindersToggle.SetState(NotificationService.EnsureInstance().IsRemindersEnabled(), false);

            UpdateThemeButtons();
        }

        private void OnMusicToggleChanged(bool value) => AudioService.Instance?.SetMusicEnabled(value);
        private void OnSoundToggleChanged(bool value) => AudioService.Instance?.SetSoundEnabled(value);
        private void OnHapticsToggleChanged(bool value) => HapticService.Instance?.SetHapticsEnabled(value);
        private void OnTileSymbolsToggleChanged(bool value) => ColorFusionTheme.SetTileSymbolsEnabled(value);
        private void OnRemindersToggleChanged(bool value) => NotificationService.EnsureInstance().SetRemindersEnabled(value);

        private void OnPrivacyPolicyClicked()
        {
            AudioService.Instance?.PlayButtonClick();
            Application.OpenURL(PrivacyPolicyUrl);
        }

        private void OnContactUsClicked()
        {
            AudioService.Instance?.PlayButtonClick();
            string subject = Uri.EscapeDataString($"Color Fusion Support (v{Application.version})");
            Application.OpenURL($"mailto:{SupportEmail}?subject={subject}");
        }

        private void UpdateDailyGiftButtonState()
        {
            if (_dailyGiftDockButton == null) return;
            string today = DateTime.UtcNow.ToString("yyyyMMdd");
            bool claimedToday = PlayerPrefs.GetString(DailyGiftDateKey, "") == today;
            _dailyGiftDockButton.interactable = !claimedToday;

            var capImg = (_dailyGiftDockButton.transform.Find("Cap") ?? _dailyGiftDockButton.transform)?.GetComponent<Image>();
            if (capImg != null)
            {
                capImg.color = claimedToday
                    ? ColorFusionTheme.GetColor(ThemeRole.SurfaceContainer)
                    : ColorFusionTheme.StudioTeal;
            }

            if (_dailyGiftDot != null) _dailyGiftDot.SetActive(!claimedToday);

            if (_dailyGiftBtnLabel != null)
            {
                _dailyGiftBtnLabel.text = claimedToday ? "Claimed" : "Claim";
                _dailyGiftBtnLabel.color = claimedToday
                    ? ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant)
                    : ColorFusionTheme.Light.OnSurface;
            }
            if (_dailyGiftTitleText != null)
            {
                _dailyGiftTitleText.text = claimedToday ? "Daily Gift Claimed" : "Daily Gift Ready";
            }
            if (_dailyGiftToastText != null)
            {
                _dailyGiftToastText.text = claimedToday
                    ? "Come back tomorrow for +3 Boosters"
                    : "+1 Undo · +1 Shuffle · +1 Bleach";
            }
        }

        private void OnDailyGiftClicked()
        {
            string today = DateTime.UtcNow.ToString("yyyyMMdd");
            if (PlayerPrefs.GetString(DailyGiftDateKey, "") == today)
            {
                UpdateDailyGiftButtonState();
                return;
            }

            AudioService.Instance?.PlayVictory();
            HapticService.Instance?.PlayVictoryPulse();
            ConfettiCelebration.Instance?.PlayCelebration(35);

            BoosterManager.Instance?.AddCount(BoosterType.Undo, 1);
            BoosterManager.Instance?.AddCount(BoosterType.Shuffle, 1);
            BoosterManager.Instance?.AddCount(BoosterType.Bleach, 1);

            PlayerPrefs.SetString(DailyGiftDateKey, today);
            PlayerPrefs.Save();
            UpdateDailyGiftButtonState();
            NotificationService.Instance?.RefreshSchedules();
            ExitToast.Instance?.Show("Daily Gift: +1 Undo, +1 Shuffle, +1 Bleach!", 2.5f);
        }

        #endregion

        #region Daily Hub / Archive Logic

        public void OpenDailyCalendar()
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            _dailyHubPageIndex = 0;

            if (_dailyCalendarModal != null)
            {
                ModalAnimator.Show(this, _dailyCalendarModal, "DailyHubContent");
                RefreshCalendarGrid();
            }
        }

        public void CloseDailyCalendar()
        {
            AudioService.Instance?.PlayButtonClick();
            if (_dailyCalendarModal != null) _dailyCalendarModal.SetActive(false);
        }

        private void ShiftCalendarMonth(int delta)
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();

            int nextPage = Mathf.Clamp(_dailyHubPageIndex - delta, 0, 11);
            if (nextPage == _dailyHubPageIndex) return;
            _dailyHubPageIndex = nextPage;
            RefreshCalendarGrid();
        }

        public static DateTime GetMilestoneMonthForWindow(int pageIndex, DateTime todayUtc)
        {
            DateTime todayDate = todayUtc.Date;
            DateTime newestDay = todayDate.AddDays(-pageIndex * 12);
            DateTime oldestDay = newestDay.AddDays(-11);

            DateTime milestoneDate;
            if (pageIndex <= 0 || oldestDay.Month == newestDay.Month)
            {
                milestoneDate = newestDay;
            }
            else
            {
                int daysInNewestMonth = newestDay.Day;
                int daysInOldestMonth = 12 - daysInNewestMonth;
                milestoneDate = daysInNewestMonth >= daysInOldestMonth ? newestDay : oldestDay;
            }

            return new DateTime(milestoneDate.Year, milestoneDate.Month, 1);
        }

        private void RefreshCalendarGrid()
        {
            DateTime todayUtc = DateTime.UtcNow.Date;
            DateTime firstOfMonth = GetMilestoneMonthForWindow(_dailyHubPageIndex, todayUtc);

            // Show 12-day window (oldest -> today, 3 rows x 4 columns: Dec 1 - Dec 12 style)
            DateTime newestDay = todayUtc.AddDays(-_dailyHubPageIndex * 12);
            DateTime oldestDay = newestDay.AddDays(-11);

            if (_calendarMonthTitleText != null)
            {
                _calendarMonthTitleText.text = $"{oldestDay:MMM d} – {newestDay:MMM d}";
            }

            if (_calendarPrevMonthButton != null)
            {
                bool canPrev = (_dailyHubPageIndex < 11);
                _calendarPrevMonthButton.interactable = canPrev;
                var cg = _calendarPrevMonthButton.GetComponent<CanvasGroup>();
                if (cg == null) cg = _calendarPrevMonthButton.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = canPrev ? 1f : 0.40f;
            }

            if (_calendarNextMonthButton != null)
            {
                bool canNext = (_dailyHubPageIndex > 0);
                _calendarNextMonthButton.interactable = canNext;
                var cg = _calendarNextMonthButton.GetComponent<CanvasGroup>();
                if (cg == null) cg = _calendarNextMonthButton.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = canNext ? 1f : 0.40f;
            }

            if (_dailyHubStreakText != null) _dailyHubStreakText.text = $"{_cachedDailyStreak}d";

            int solvedInMonth = DailyChallengeManager.GetSolvedDaysInMonth(firstOfMonth, todayUtc);
            const int milestoneTarget = DailyChallengeManager.MonthlyMilestoneTarget;
            if (_dailyHubMilestoneTitleText != null) _dailyHubMilestoneTitleText.text = $"{firstOfMonth:MMMM} Milestone";
            if (_dailyHubMilestoneCountText != null) _dailyHubMilestoneCountText.text = $"{Mathf.Min(solvedInMonth, milestoneTarget)} / {milestoneTarget} Solved";

            if (_dailyHubMilestoneOrbs != null)
            {
                for (int i = 0; i < _dailyHubMilestoneOrbs.childCount && i < milestoneTarget; i++)
                {
                    Transform orb = _dailyHubMilestoneOrbs.GetChild(i);
                    Image orbImg = orb.GetComponent<Image>();
                    TextMeshProUGUI orbTxt = orb.Find("Text")?.GetComponent<TextMeshProUGUI>();
                    bool isRewardOrb = (i == milestoneTarget - 1);
                    bool filled = solvedInMonth >= (i + 1);

                    if (isRewardOrb)
                    {
                        if (orbImg != null) orbImg.color = ColorFusionTheme.StudioTeal;
                        if (orbTxt != null) { orbTxt.text = "+3"; orbTxt.color = ColorFusionTheme.Light.OnSurface; }
                    }
                    else if (filled)
                    {
                        if (orbImg != null) orbImg.color = ColorFusionTheme.GetColor(ThemeRole.PrimaryAction);
                        if (orbTxt != null) { orbTxt.text = $"{i + 1}"; orbTxt.color = ColorFusionTheme.GetColor(ThemeRole.OnPrimaryAction); }
                    }
                    else
                    {
                        if (orbImg != null) orbImg.color = ColorFusionTheme.GetColor(ThemeRole.SurfaceContainer);
                        if (orbTxt != null) { orbTxt.text = $"{i + 1}"; orbTxt.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant); }
                    }
                }
            }

            if (_dailyHubMilestoneFill != null)
            {
                float ratio = Mathf.Clamp01((float)solvedInMonth / milestoneTarget);
                _dailyHubMilestoneFill.sizeDelta = new Vector2(310f * ratio, _dailyHubMilestoneFill.sizeDelta.y);
            }

            if (_dailyHubMilestoneSubText != null)
            {
                if (solvedInMonth >= milestoneTarget)
                {
                    DailyChallengeManager.TryGrantMonthlyMilestone(firstOfMonth, todayUtc);
                    _dailyHubMilestoneSubText.text = "Milestone reached! +3 Bleach boosters unlocked.";
                }
                else
                {
                    _dailyHubMilestoneSubText.text = "Solve 7 days this month to unlock +3 Bleach boosters.";
                }
            }

            bool isTodayCompleted = DailyChallengeManager.IsCompletedTodaySaved;
            LevelGoal todayGoal = GameModeCatalog.GetDailyGoal(todayUtc);
            string todayTargetName = ColorMixingMatrix.GetDisplayName(todayGoal.TargetColor);

            if (_dailyHubTodayEyebrowText != null)
            {
                _dailyHubTodayEyebrowText.text = $"{todayUtc.ToString("MMM d").ToUpperInvariant()} · SEEDED PUZZLE";
            }
            if (_dailyHubTodayTitleText != null)
            {
                _dailyHubTodayTitleText.text = isTodayCompleted
                    ? $"Solved ({todayTargetName})"
                    : "Today's Challenge";
            }
            if (_dailyHubTodaySolvedBadge != null) _dailyHubTodaySolvedBadge.SetActive(isTodayCompleted);
            if (_dailyHubTodaySubText != null)
            {
                _dailyHubTodaySubText.text = $"{todayGoal.MoveLimit} Moves";
            }
            if (_dailyHubTodayPlayLabel != null) _dailyHubTodayPlayLabel.text = isTodayCompleted ? "Replay Today" : "Play Today";
            if (_dailyHubTodayPlayIcon != null)
            {
                Sprite targetIcon = isTodayCompleted ? _replayIconSprite : _playIconSprite;
                if (targetIcon != null) _dailyHubTodayPlayIcon.sprite = targetIcon;
            }
            if (_dailyHubTodayPlayButton != null)
            {
                _dailyHubTodayPlayButton.onClick.RemoveAllListeners();
                if (isTodayCompleted) _dailyHubTodayPlayButton.onClick.AddListener(() => LaunchArchiveDate(todayUtc));
                else _dailyHubTodayPlayButton.onClick.AddListener(() => SelectMode(GameMode.DailyChallenge));
            }

            if (_calendarGridContainer == null) return;

            for (int i = 0; i < _calendarGridContainer.childCount; i++)
            {
                Transform cell = _calendarGridContainer.GetChild(i);
                if (i >= 12)
                {
                    cell.gameObject.SetActive(false);
                    continue;
                }

                cell.gameObject.SetActive(true);
                DateTime cellDate = oldestDay.AddDays(i);
                int bestScore = DailyChallengeManager.GetBestScoreForDate(cellDate);
                bool isToday = (cellDate == todayUtc);
                bool isCompleted = DailyChallengeManager.IsDateCompleted(cellDate);

                Button btn = cell.GetComponent<Button>();
                Image capImg = (cell.Find("Cap") ?? cell).GetComponent<Image>();
                Transform contentRoot = cell.Find("Cap") ?? cell;
                TextMeshProUGUI dayTxt = contentRoot.Find("DayNum")?.GetComponent<TextMeshProUGUI>();
                TextMeshProUGUI subTxt = contentRoot.Find("ScoreTxt")?.GetComponent<TextMeshProUGUI>();

                if (dayTxt != null) dayTxt.text = $"{cellDate:MMM d}";
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.interactable = true;
                }

                if (isToday)
                {
                    if (capImg != null) capImg.color = ColorPalette.GetStyle(ColorType.Blue).FillColor;
                    if (dayTxt != null) dayTxt.color = Color.white;
                    if (subTxt != null)
                    {
                        subTxt.text = isCompleted ? (bestScore > 0 ? bestScore.ToString("N0") : "Done") : "Today";
                        subTxt.color = Color.white;
                    }
                    if (btn != null)
                    {
                        if (isCompleted) btn.onClick.AddListener(() => LaunchArchiveDate(todayUtc));
                        else btn.onClick.AddListener(() => SelectMode(GameMode.DailyChallenge));
                    }
                }
                else if (isCompleted)
                {
                    if (capImg != null) capImg.color = ColorFusionTheme.GetColor(ThemeRole.SurfaceContainer);
                    if (dayTxt != null) dayTxt.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
                    if (subTxt != null)
                    {
                        subTxt.text = bestScore > 0 ? bestScore.ToString("N0") : "Done";
                        subTxt.color = ColorFusionTheme.StudioTeal;
                    }
                    if (btn != null)
                    {
                        DateTime captured = cellDate;
                        btn.onClick.AddListener(() => LaunchArchiveDate(captured));
                    }
                }
                else
                {
                    if (capImg != null) capImg.color = ColorFusionTheme.GetColor(ThemeRole.SurfaceContainerLow);
                    if (dayTxt != null) dayTxt.color = ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
                    if (subTxt != null)
                    {
                        subTxt.text = "Play";
                        subTxt.color = ColorFusionTheme.GetColor(ThemeRole.Secondary);
                    }
                    if (btn != null)
                    {
                        DateTime captured = cellDate;
                        btn.onClick.AddListener(() => LaunchArchiveDate(captured));
                    }
                }
            }
        }

        private void LaunchArchiveDate(DateTime date)
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            HideAll();
            OnArchiveDailySelected?.Invoke(date);
        }

        #endregion

        #region Stage Map Logic

        public void OpenStageMap()
        {
            _stageFilterNeedsThreeStars = false;
            if (_stagesTabView != null)
            {
                SwitchStudioTab(StudioTab.Stages);
                return;
            }

            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            if (_stageMapModal != null)
            {
                ModalAnimator.Show(this, _stageMapModal);
                RefreshStageMap();
            }
        }

        public void CloseStageMap()
        {
            AudioService.Instance?.PlayButtonClick();
            if (_stageMapModal != null) _stageMapModal.SetActive(false);
            else if (_activeStudioTab == StudioTab.Stages) SwitchStudioTab(StudioTab.Play, playAudio: false);
        }

        private void SetStageFilter(bool needsThreeStars)
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            _stageFilterNeedsThreeStars = needsThreeStars;
            RefreshStageMap();
        }

        private void LaunchStageLevel(int level)
        {
            AudioService.Instance?.PlayButtonClick();
            HapticService.Instance?.PlayLightTick();
            HideAll();
            OnStageSelected?.Invoke(level);
        }

        private void RefreshStageMap()
        {
            if (_levelManager == null) _levelManager = FindAnyObjectByType<LevelManager>();
            int maxUnlocked = _levelManager != null ? _levelManager.MaxUnlockedLevel : _cachedUnlockedLevel;
            int totalEarned = _levelManager != null ? _levelManager.GetTotalStarsEarned() : 0;

            if (_stageMapTotalStarsText != null) _stageMapTotalStarsText.text = $"{totalEarned} / {LevelManager.TotalLevels * 3}";
            UpdateTopBarHeader();

            SetTabStyle(_stageFilterAllBg, _stageFilterAllTxt, !_stageFilterNeedsThreeStars);
            SetTabStyle(_stageFilterReplayBg, _stageFilterReplayTxt, _stageFilterNeedsThreeStars);

            if (_stageMapContentContainer == null) return;

            int[] chapterStarts = { 1, 8, 16, 26, 36, 46 };
            int[] chapterEnds = { 7, 15, 25, 35, 45, 50 };
            string[] chapterTitles =
            {
                "Primary Mixing",
                "Radiant Evolution",
                "Prismatic Flow",
                "Radiant Mastery",
                "Expert Spectrum",
                "Grandmaster Fusion"
            };

            int totalVisibleCells = 0;

            for (int c = 0; c < chapterStarts.Length; c++)
            {
                Transform chapterCard = _stageMapContentContainer.Find($"ChapterCard_{c}");
                if (chapterCard == null) continue;

                int startLvl = chapterStarts[c];
                int endLvl = chapterEnds[c];
                bool chapterUnlocked = maxUnlocked >= startLvl;

                Transform cap = chapterCard;
                Transform header = cap.Find("Header");
                Transform lockedRow = cap.Find("LockedSummary");
                Transform grid = cap.Find("Grid");

                int chEarned = _levelManager != null ? _levelManager.GetChapterStars(startLvl, endLvl) : 0;
                int chMax = (endLvl - startLvl + 1) * 3;

                if (lockedRow != null) lockedRow.gameObject.SetActive(!chapterUnlocked && !_stageFilterNeedsThreeStars);
                if (header != null) header.gameObject.SetActive(chapterUnlocked || _stageFilterNeedsThreeStars);
                if (grid != null) grid.gameObject.SetActive(chapterUnlocked);

                if (header != null)
                {
                    var eyebrowTxt = header.Find("Eyebrow")?.GetComponent<TextMeshProUGUI>();
                    if (eyebrowTxt != null) eyebrowTxt.text = $"CHAPTER {c + 1}";

                    var titleTxt = header.Find("Title")?.GetComponent<TextMeshProUGUI>();
                    if (titleTxt != null) titleTxt.text = chapterTitles[c];

                    var pillTxt = header.Find("StarPill/Text")?.GetComponent<TextMeshProUGUI>();
                    if (pillTxt != null) pillTxt.text = $"{chEarned} / {chMax}";
                }

                if (lockedRow != null)
                {
                    var lockEyebrow = lockedRow.Find("TextGroup/Eyebrow")?.GetComponent<TextMeshProUGUI>();
                    if (lockEyebrow != null) lockEyebrow.text = $"CHAPTER {c + 1} · LEVELS {startLvl}–{endLvl}";
                    var lockTitle = lockedRow.Find("TextGroup/Title")?.GetComponent<TextMeshProUGUI>();
                    if (lockTitle != null) lockTitle.text = chapterTitles[c];
                    var lockStars = lockedRow.Find("Stars")?.GetComponent<TextMeshProUGUI>();
                    if (lockStars != null) lockStars.text = $"{chEarned} / {chMax}";
                }

                int visibleInChapter = 0;
                if (grid != null && chapterUnlocked)
                {
                    for (int lvl = startLvl; lvl <= endLvl; lvl++)
                    {
                        Transform cell = grid.Find($"StageCell_{lvl}");
                        if (cell == null) continue;

                        int stars = _levelManager != null ? _levelManager.GetStarsForLevel(lvl) : 0;
                        bool unlocked = lvl <= maxUnlocked;
                        bool isFrontier = lvl == maxUnlocked && stars == 0;
                        bool isReplayable = unlocked && stars > 0 && stars < 3;

                        bool visible = !_stageFilterNeedsThreeStars || isReplayable;
                        cell.gameObject.SetActive(visible);
                        if (!visible) continue;

                        visibleInChapter++;
                        totalVisibleCells++;

                        LevelGoal cfg = GameModeCatalog.GetLevel(lvl);
                        TileVisualStyle targetStyle = ColorPalette.GetStyle(cfg.TargetColor);
                        string targetLabel = ColorMixingMatrix.GetDisplayName(cfg.TargetColor);

                        var cellCap = (cell.Find("Cap") ?? cell).GetComponent<Image>();
                        var borderImg = cell.Find("Border")?.GetComponent<Image>();
                        var btn = cell.GetComponent<Button>();
                        Transform cellRoot = cell;
                        var lvlNumTxt = cellRoot.Find("TopRow/LevelNum")?.GetComponent<TextMeshProUGUI>();
                        var badgeBg = cellRoot.Find("TopRow/TargetBadge")?.GetComponent<Image>();
                        var badgeTxt = cellRoot.Find("TopRow/TargetBadge/Symbol")?.GetComponent<TextMeshProUGUI>();
                        var subLabelTxt = cellRoot.Find("SubLabel")?.GetComponent<TextMeshProUGUI>();
                        var starsRow = cellRoot.Find("StarsRow");

                        if (lvlNumTxt != null)
                        {
                            lvlNumTxt.text = lvl.ToString();
                            lvlNumTxt.color = unlocked
                                ? ColorFusionTheme.GetColor(ThemeRole.OnSurface)
                                : ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
                        }
                        if (badgeBg != null) badgeBg.color = targetStyle.FillColor;
                        if (badgeTxt != null)
                        {
                            badgeTxt.text = targetStyle.Symbol;
                            badgeTxt.color = targetStyle.TextColor;
                        }
                        if (subLabelTxt != null)
                        {
                            subLabelTxt.text = targetLabel;
                            subLabelTxt.color = isFrontier
                                ? ColorFusionTheme.GetColor(ThemeRole.OnSurface)
                                : ColorFusionTheme.GetColor(ThemeRole.OnSurfaceVariant);
                        }

                        if (cellCap != null)
                        {
                            cellCap.color = unlocked
                                ? ColorFusionTheme.GetColor(ThemeRole.SurfaceContainerLowest)
                                : ColorFusionTheme.GetColor(ThemeRole.SurfaceContainer);
                        }
                        if (borderImg != null)
                        {
                            borderImg.color = isFrontier
                                ? ColorFusionTheme.GetColor(ThemeRole.Primary)
                                : ColorFusionTheme.GetColor(ThemeRole.OutlineVariant);
                        }

                        if (starsRow != null)
                        {
                            starsRow.gameObject.SetActive(true);
                            for (int s = 1; s <= 3; s++)
                            {
                                var starImg = starsRow.Find($"Star_{s}")?.GetComponent<Image>();
                                if (starImg != null)
                                {
                                    starImg.color = s <= stars
                                        ? ColorPalette.GetStyle(ColorType.Yellow).FillColor
                                        : ColorFusionTheme.GetColor(ThemeRole.OutlineVariant);
                                }
                            }
                        }

                        if (btn != null)
                        {
                            btn.onClick.RemoveAllListeners();
                            btn.interactable = unlocked;
                            if (unlocked)
                            {
                                int capturedLevel = lvl;
                                btn.onClick.AddListener(() => LaunchStageLevel(capturedLevel));
                            }
                        }
                    }
                }

                bool showCard = !_stageFilterNeedsThreeStars || (chapterUnlocked && visibleInChapter > 0);
                chapterCard.gameObject.SetActive(showCard);

                if (showCard)
                {
                    bool showGrid = chapterUnlocked && visibleInChapter > 0;
                    int rows = showGrid ? Mathf.CeilToInt(visibleInChapter / 3f) : 0;
                    float gridH = showGrid ? (rows * 84f + Mathf.Max(0, rows - 1) * 8f) : 0f;

                    if (grid is RectTransform gridRect)
                    {
                        gridRect.sizeDelta = new Vector2(gridRect.sizeDelta.x, gridH);
                        var gridLe = grid.GetComponent<LayoutElement>();
                        if (gridLe != null) gridLe.preferredHeight = gridH;
                        if (showGrid) LayoutRebuilder.ForceRebuildLayoutImmediate(gridRect);
                    }

                    float cardH = showGrid ? (28f + 42f + 10f + gridH) : (28f + 44f);
                    if (chapterCard is RectTransform cardRect)
                    {
                        cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, cardH);
                        var cardLe = chapterCard.GetComponent<LayoutElement>();
                        if (cardLe != null) cardLe.preferredHeight = cardH;
                        LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
                    }
                }
            }

            if (_stageEmptyState != null)
            {
                _stageEmptyState.SetActive(_stageFilterNeedsThreeStars && totalVisibleCells == 0);
            }

            if (_stageMapContentContainer is RectTransform contentRect && _stageMapContentContainer.gameObject.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
                var scroll = _stagesTabView != null ? _stagesTabView.GetComponentInChildren<ScrollRect>(true) : null;
                if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            }
        }

        #endregion

        private void OnDestroy()
        {
            if (LeaderboardService.Instance != null)
                LeaderboardService.Instance.OnPlayGamesAuthChanged -= HandlePlayGamesAuthChanged;
            if (_musicToggle != null) _musicToggle.OnValueChanged -= OnMusicToggleChanged;
            if (_soundToggle != null) _soundToggle.OnValueChanged -= OnSoundToggleChanged;
            if (_hapticsToggle != null) _hapticsToggle.OnValueChanged -= OnHapticsToggleChanged;
            if (_tileSymbolsToggle != null) _tileSymbolsToggle.OnValueChanged -= OnTileSymbolsToggleChanged;
            if (_remindersToggle != null) _remindersToggle.OnValueChanged -= OnRemindersToggleChanged;
            ColorFusionTheme.OnThemeChanged -= HandleThemeChanged;
            ColorFusionTheme.OnTileSymbolsChanged -= HandleTileSymbolsChanged;
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup cg, bool fadeIn, float duration)
        {
            if (cg == null) yield break;
            float start = fadeIn ? 0f : 1f;
            float end = fadeIn ? 1f : 0f;
            float elapsed = 0f;
            cg.alpha = start;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(start, end, elapsed / duration);
                yield return null;
            }
            cg.alpha = end;
        }
    }
}

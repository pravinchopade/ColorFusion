using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using ColorFusion.Core;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

namespace ColorFusion.Services
{
    public enum LeaderboardTab
    {
        AllTime,
        DailyChallenge,
        LevelChallenge
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public int Rank;
        public string PlayerName;
        public int Score;
        public bool IsUser;
        public string AvatarId;
        public string CountryCode;

        public LeaderboardEntry(int rank, string name, int score, bool isUser = false, string avatarId = "avatar_default", string country = "")
        {
            Rank = rank;
            PlayerName = name;
            Score = score;
            IsUser = isUser;
            AvatarId = avatarId;
            CountryCode = country;
        }
    }

    /// <summary>
    /// Google Play Games Services leaderboard integration + local fallback cache for Color Fusion.
    /// </summary>
    public class LeaderboardService : MonoBehaviour
    {
        public static LeaderboardService Instance { get; private set; }

        [Header("Google Play Leaderboard IDs (From Play Console)")]
        public string ClassicLeaderboardId = "";
        public string DailyLeaderboardId = "";
        public string LevelLeaderboardId = "";

        private const string PrefAllTimeScore = "CF_Leaderboard_AllTime";
        private const string PrefDailyScore = "CF_Leaderboard_Daily";
        private const string PrefDailyDate = "CF_Leaderboard_DailyDate";
        private const string PrefMaxLevel = "CF_Leaderboard_MaxLevel";

        public string PlayerGamerTag { get; private set; } = "Guest";
        public bool IsSignedIn { get; private set; }
        public bool IsPlayGamesSignedIn => IsSignedIn;
        public string LastAuthStatusMessage { get; private set; } = string.Empty;

        public event Action<bool> OnPlayGamesAuthChanged;
        public event Action OnLeaderboardUpdated;

        private readonly List<LeaderboardEntry> _allTimeEntries = new List<LeaderboardEntry>();
        private readonly List<LeaderboardEntry> _dailyEntries = new List<LeaderboardEntry>();
        private readonly List<LeaderboardEntry> _levelEntries = new List<LeaderboardEntry>();

        private const float CacheTtlSeconds = 30f;
        private readonly Dictionary<LeaderboardTab, bool> _hasFetchedTab = new Dictionary<LeaderboardTab, bool>();
        private readonly Dictionary<LeaderboardTab, float> _lastFetchTime = new Dictionary<LeaderboardTab, float>();
        private readonly Dictionary<LeaderboardTab, bool> _isFetchingTab = new Dictionary<LeaderboardTab, bool>();
        private readonly Dictionary<LeaderboardTab, List<Action<List<LeaderboardEntry>, LeaderboardEntry>>> _pendingCallbacks =
            new Dictionary<LeaderboardTab, List<Action<List<LeaderboardEntry>, LeaderboardEntry>>>();
        private readonly Dictionary<LeaderboardTab, LeaderboardEntry> _cachedUserEntries = new Dictionary<LeaderboardTab, LeaderboardEntry>();
        private readonly Dictionary<string, string> _cachedPlayerNames = new Dictionary<string, string>();

        public bool HasFetchedTab(LeaderboardTab tab) => _hasFetchedTab.TryGetValue(tab, out bool fetched) && fetched;
        public bool IsFetchingTab(LeaderboardTab tab) => _isFetchingTab.TryGetValue(tab, out bool fetching) && fetching;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializePlayGames();
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializePlayGames()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PlayGamesPlatform.DebugLogEnabled = Debug.isDebugBuild;
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(HandleAuthResult);
#else
            IsSignedIn = false;
            PlayerGamerTag = "Guest";
#endif
        }

#if UNITY_ANDROID
        private void HandleAuthResult(SignInStatus status)
        {
            IsSignedIn = (status == SignInStatus.Success);
            if (IsSignedIn)
            {
                string displayName = PlayGamesPlatform.Instance.GetUserDisplayName();
                if (string.IsNullOrEmpty(displayName) && Social.localUser != null)
                {
                    displayName = Social.localUser.userName;
                }
                PlayerGamerTag = string.IsNullOrEmpty(displayName) ? "Play Games Player" : displayName;
                LastAuthStatusMessage = string.Empty;
                SyncLocalBestScores();
                PrefetchAllLeaderboards();
            }
            else
            {
                PlayerGamerTag = "Guest";
                LastAuthStatusMessage = status == SignInStatus.Canceled
                    ? "Google Play sign-in canceled"
                    : $"Google Play sign-in failed ({status})";
                ClearCachedLeaderboards();
            }

            OnPlayGamesAuthChanged?.Invoke(IsSignedIn);
            OnLeaderboardUpdated?.Invoke();
        }

        private void SyncLocalBestScores()
        {
            int classicBest = GetLocalScore(LeaderboardTab.AllTime);
            if (classicBest > 0 && !string.IsNullOrEmpty(ClassicLeaderboardId))
            {
                PlayGamesPlatform.Instance.ReportScore(classicBest, ClassicLeaderboardId, _ => { });
            }

            int dailyBest = GetLocalScore(LeaderboardTab.DailyChallenge);
            if (dailyBest > 0 && !string.IsNullOrEmpty(DailyLeaderboardId))
            {
                PlayGamesPlatform.Instance.ReportScore(dailyBest, DailyLeaderboardId, _ => { });
            }

            int maxLevel = GetLocalScore(LeaderboardTab.LevelChallenge);
            if (maxLevel > 1 && !string.IsNullOrEmpty(LevelLeaderboardId))
            {
                PlayGamesPlatform.Instance.ReportScore(maxLevel, LevelLeaderboardId, _ => { });
            }
        }
#endif

        public void PrefetchAllLeaderboards()
        {
            if (!IsSignedIn) return;
            FetchLeaderboard(LeaderboardTab.AllTime, null);
            FetchLeaderboard(LeaderboardTab.DailyChallenge, null);
            FetchLeaderboard(LeaderboardTab.LevelChallenge, null);
        }

        private void ClearCachedLeaderboards()
        {
            _allTimeEntries.Clear();
            _dailyEntries.Clear();
            _levelEntries.Clear();
            _hasFetchedTab.Clear();
            _lastFetchTime.Clear();
            _cachedUserEntries.Clear();
        }

        public void SignInWithPlayGames(Action<bool, string> onComplete = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsSignedIn)
            {
                onComplete?.Invoke(true, PlayerGamerTag);
                return;
            }

            PlayGamesPlatform.Instance.ManuallyAuthenticate((SignInStatus status) =>
            {
                HandleAuthResult(status);
                onComplete?.Invoke(IsSignedIn, PlayerGamerTag);
            });
#else
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[LeaderboardService] Google Play Games sign-in is only available on Android devices.");
#endif
            LastAuthStatusMessage = "Google Play Games is only available on Android devices.";
            onComplete?.Invoke(false, PlayerGamerTag);
#endif
        }

        public void SubmitScore(int score)
        {
            SubmitScore(GameMode.Classic, score);
        }

        public void SubmitScore(GameMode mode, int score)
        {
            if (score <= 0) return;

            string leaderboardId = GetLeaderboardId(mode);
            LeaderboardTab tab = GetTabForMode(mode);

            if (mode == GameMode.DailyChallenge)
            {
                int currentDaily = PlayerPrefs.GetInt(PrefDailyScore, 0);
                string today = DateTime.UtcNow.ToString("yyyyMMdd");
                string savedDate = PlayerPrefs.GetString(PrefDailyDate, "");

                if (today != savedDate || score > currentDaily)
                {
                    PlayerPrefs.SetInt(PrefDailyScore, score);
                    PlayerPrefs.SetString(PrefDailyDate, today);
                    PlayerPrefs.Save();
                }
            }
            else if (mode == GameMode.LevelChallenge)
            {
                int currentLvl = PlayerPrefs.GetInt(PrefMaxLevel, 1);
                if (score > currentLvl)
                {
                    PlayerPrefs.SetInt(PrefMaxLevel, score);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                int currentBest = PlayerPrefs.GetInt(PrefAllTimeScore, 0);
                if (score > currentBest)
                {
                    PlayerPrefs.SetInt(PrefAllTimeScore, score);
                    PlayerPrefs.Save();
                }
            }

            _hasFetchedTab[tab] = false;
            _lastFetchTime.Remove(tab);

#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsSignedIn && !string.IsNullOrEmpty(leaderboardId))
            {
                PlayGamesPlatform.Instance.ReportScore(score, leaderboardId, (bool success) =>
                {
                    if (success)
                    {
                        FetchLeaderboard(tab, null, forceRefresh: true);
                    }
                    OnLeaderboardUpdated?.Invoke();
                });
                return;
            }
#endif

            OnLeaderboardUpdated?.Invoke();
        }

        public void FetchLeaderboard(LeaderboardTab tab, Action<List<LeaderboardEntry>, LeaderboardEntry> onLoaded, bool forceRefresh = false)
        {
            var cached = GetLeaderboard(tab, out LeaderboardEntry localUserEntry);

#if UNITY_ANDROID && !UNITY_EDITOR
            string leaderboardId = GetLeaderboardId(tab);
            if (!IsSignedIn || string.IsNullOrEmpty(leaderboardId))
            {
                onLoaded?.Invoke(cached, localUserEntry);
                return;
            }

            if (!forceRefresh && HasFetchedTab(tab) &&
                _lastFetchTime.TryGetValue(tab, out float lastFetch) &&
                (Time.realtimeSinceStartup - lastFetch) < CacheTtlSeconds)
            {
                onLoaded?.Invoke(cached, localUserEntry);
                return;
            }

            if (!_pendingCallbacks.TryGetValue(tab, out var callbacks))
            {
                callbacks = new List<Action<List<LeaderboardEntry>, LeaderboardEntry>>();
                _pendingCallbacks[tab] = callbacks;
            }
            if (onLoaded != null) callbacks.Add(onLoaded);

            if (_isFetchingTab.TryGetValue(tab, out bool alreadyFetching) && alreadyFetching)
            {
                return;
            }
            _isFetchingTab[tab] = true;

            LeaderboardTimeSpan timeSpan = (tab == LeaderboardTab.DailyChallenge)
                ? LeaderboardTimeSpan.Daily
                : LeaderboardTimeSpan.AllTime;

            bool loadScoresHandled = false;
            PlayGamesPlatform.Instance.LoadScores(
                leaderboardId,
                LeaderboardStart.TopScores,
                15,
                LeaderboardCollection.Public,
                timeSpan,
                (LeaderboardScoreData data) =>
                {
                    if (loadScoresHandled) return;
                    loadScoresHandled = true;

                    if (data == null || !data.Valid)
                    {
                        if (HasFetchedTab(tab))
                        {
                            var existing = GetLeaderboard(tab, out LeaderboardEntry existingUser);
                            CompleteFetch(tab, existing, existingUser);
                        }
                        else
                        {
                            var fallback = BuildLocalFallbackEntries(tab, out LeaderboardEntry fallbackUser);
                            CompleteFetch(tab, fallback, fallbackUser);
                        }
                        return;
                    }

                    if (data.Scores == null || data.Scores.Length == 0)
                    {
                        var fallback = BuildLocalFallbackEntries(tab, out LeaderboardEntry fallbackUser);
                        var targetList = GetBackingList(tab);
                        targetList.Clear();
                        targetList.AddRange(fallback);
                        _cachedUserEntries[tab] = fallbackUser;
                        _hasFetchedTab[tab] = true;
                        _lastFetchTime[tab] = Time.realtimeSinceStartup;
                        CompleteFetch(tab, fallback, fallbackUser);
                        return;
                    }

                    string localUserId = PlayGamesPlatform.Instance.GetUserId();
                    if (!string.IsNullOrEmpty(localUserId) && !string.IsNullOrEmpty(PlayerGamerTag))
                    {
                        _cachedPlayerNames[localUserId] = PlayerGamerTag;
                    }

                    var missingUserIds = new List<string>();
                    foreach (var s in data.Scores)
                    {
                        if (!string.IsNullOrEmpty(s.userID) &&
                            s.userID != localUserId &&
                            !_cachedPlayerNames.ContainsKey(s.userID) &&
                            !missingUserIds.Contains(s.userID))
                        {
                            missingUserIds.Add(s.userID);
                        }
                    }

                    if (missingUserIds.Count == 0)
                    {
                        var entries = BuildAndCacheEntriesFromScores(tab, data.Scores, data.PlayerScore, localUserId, out LeaderboardEntry resolvedUser);
                        CompleteFetch(tab, entries, resolvedUser);
                        return;
                    }

                    PlayGamesPlatform.Instance.LoadUsers(missingUserIds.ToArray(), (IUserProfile[] profiles) =>
                    {
                        if (profiles != null)
                        {
                            foreach (var p in profiles)
                            {
                                if (p != null && !string.IsNullOrEmpty(p.id) && !string.IsNullOrEmpty(p.userName))
                                {
                                    _cachedPlayerNames[p.id] = p.userName;
                                }
                            }
                        }

                        var entries = BuildAndCacheEntriesFromScores(tab, data.Scores, data.PlayerScore, localUserId, out LeaderboardEntry resolvedUser);
                        CompleteFetch(tab, entries, resolvedUser);
                    });
                });
#else
            onLoaded?.Invoke(cached, localUserEntry);
#endif
        }

#if UNITY_ANDROID
        private List<LeaderboardEntry> BuildAndCacheEntriesFromScores(
            LeaderboardTab tab,
            IScore[] scores,
            IScore playerScore,
            string localUserId,
            out LeaderboardEntry resolvedUser)
        {
            var targetList = GetBackingList(tab);
            targetList.Clear();

            resolvedUser = null;
            foreach (var s in scores)
            {
                bool isMe = s.userID == localUserId;
                string playerName = _cachedPlayerNames.TryGetValue(s.userID, out string resolvedName) && !string.IsNullOrEmpty(resolvedName)
                    ? resolvedName
                    : (isMe ? PlayerGamerTag : "Player");

                var entry = new LeaderboardEntry(s.rank, playerName, (int)s.value, isMe);
                targetList.Add(entry);
                if (isMe) resolvedUser = entry;
            }

            if (playerScore != null && playerScore.value > 0)
            {
                resolvedUser = new LeaderboardEntry(playerScore.rank, PlayerGamerTag, (int)playerScore.value, true);
            }
            else if (resolvedUser == null)
            {
                int localScore = GetLocalScore(tab);
                resolvedUser = new LeaderboardEntry(localScore > 0 ? 1 : 0, PlayerGamerTag, localScore, true);
            }

            _cachedUserEntries[tab] = resolvedUser;
            _hasFetchedTab[tab] = true;
            _lastFetchTime[tab] = Time.realtimeSinceStartup;
            return new List<LeaderboardEntry>(targetList);
        }

        private void CompleteFetch(LeaderboardTab tab, List<LeaderboardEntry> entries, LeaderboardEntry userEntry)
        {
            _isFetchingTab[tab] = false;
            if (!_pendingCallbacks.TryGetValue(tab, out var callbacks) || callbacks.Count == 0)
            {
                return;
            }

            var snapshot = new List<Action<List<LeaderboardEntry>, LeaderboardEntry>>(callbacks);
            callbacks.Clear();
            foreach (var cb in snapshot)
            {
                cb?.Invoke(new List<LeaderboardEntry>(entries), userEntry);
            }
        }
#endif

        public List<LeaderboardEntry> GetLeaderboard(LeaderboardTab tab, out LeaderboardEntry userEntry)
        {
            List<LeaderboardEntry> baseList = GetBackingList(tab);
            if (baseList.Count == 0)
            {
                return BuildLocalFallbackEntries(tab, out userEntry);
            }

            if (_cachedUserEntries.TryGetValue(tab, out var cachedUser) && cachedUser != null)
            {
                int localScore = GetLocalScore(tab);
                userEntry = localScore > cachedUser.Score
                    ? new LeaderboardEntry(cachedUser.Rank, PlayerGamerTag, localScore, true)
                    : cachedUser;
                return new List<LeaderboardEntry>(baseList);
            }

            int userScore = GetLocalScore(tab);
            userEntry = new LeaderboardEntry(userScore > 0 ? baseList.Count + 1 : 0, PlayerGamerTag, userScore, true);
            foreach (var entry in baseList)
            {
                if (entry.IsUser)
                {
                    userEntry = entry;
                    break;
                }
            }
            return new List<LeaderboardEntry>(baseList);
        }

        private List<LeaderboardEntry> BuildLocalFallbackEntries(LeaderboardTab tab, out LeaderboardEntry userEntry)
        {
            int userScore = GetLocalScore(tab);
            string userName = string.IsNullOrEmpty(PlayerGamerTag) ? "Player" : PlayerGamerTag;

            userEntry = new LeaderboardEntry(userScore > 0 ? 1 : 0, userName, userScore, true);
            var entries = new List<LeaderboardEntry>();
            if (userScore > 0)
            {
                entries.Add(userEntry);
            }
            return entries;
        }

        public void ShowRankings(Action<string> onError = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                onError?.Invoke("Offline: connect to view rankings");
                return;
            }

            if (!IsSignedIn)
            {
                SignInWithPlayGames((signedIn, _) =>
                {
                    if (signedIn) ShowLeaderboardUIInternal();
                    else onError?.Invoke("Sign in to Google Play Games to view rankings");
                });
                return;
            }
            ShowLeaderboardUIInternal();
#else
            onError?.Invoke("Google Play Rankings available on Android");
#endif
        }

        private void ShowLeaderboardUIInternal()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!string.IsNullOrEmpty(ClassicLeaderboardId))
                PlayGamesPlatform.Instance.ShowLeaderboardUI(ClassicLeaderboardId);
            else
                PlayGamesPlatform.Instance.ShowLeaderboardUI();
#endif
        }

        private static LeaderboardTab GetTabForMode(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.DailyChallenge: return LeaderboardTab.DailyChallenge;
                case GameMode.LevelChallenge: return LeaderboardTab.LevelChallenge;
                default: return LeaderboardTab.AllTime;
            }
        }

        private int GetLocalScore(LeaderboardTab tab)
        {
            switch (tab)
            {
                case LeaderboardTab.DailyChallenge:
                    string today = DateTime.UtcNow.ToString("yyyyMMdd");
                    string savedDate = PlayerPrefs.GetString(PrefDailyDate, "");
                    return (today == savedDate) ? PlayerPrefs.GetInt(PrefDailyScore, 0) : 0;
                case LeaderboardTab.LevelChallenge:
                    return PlayerPrefs.GetInt(PrefMaxLevel, PlayerPrefs.GetInt("CF_UnlockedLevel", 1));
                case LeaderboardTab.AllTime:
                default:
                    return PlayerPrefs.GetInt(PrefAllTimeScore, PlayerPrefs.GetInt("CF_BestScore_Classic", 0));
            }
        }

        private List<LeaderboardEntry> GetBackingList(LeaderboardTab tab)
        {
            switch (tab)
            {
                case LeaderboardTab.DailyChallenge: return _dailyEntries;
                case LeaderboardTab.LevelChallenge: return _levelEntries;
                case LeaderboardTab.AllTime:
                default: return _allTimeEntries;
            }
        }

        private string GetLeaderboardId(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.DailyChallenge: return DailyLeaderboardId;
                case GameMode.LevelChallenge: return LevelLeaderboardId;
                default: return ClassicLeaderboardId;
            }
        }

        private string GetLeaderboardId(LeaderboardTab tab)
        {
            switch (tab)
            {
                case LeaderboardTab.DailyChallenge: return DailyLeaderboardId;
                case LeaderboardTab.LevelChallenge: return LevelLeaderboardId;
                default: return ClassicLeaderboardId;
            }
        }

        public string GetDailyResetTimeRemaining()
        {
            DateTime now = DateTime.UtcNow;
            DateTime tomorrow = now.Date.AddDays(1);
            TimeSpan diff = tomorrow - now;
            return $"{diff.Hours:D2}h {diff.Minutes:D2}m";
        }
    }
}

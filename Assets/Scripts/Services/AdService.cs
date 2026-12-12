using System;
using System.Collections;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;

namespace ColorFusion.Services
{
    /// <summary>
    /// Real Google Mobile Ads (AdMob) + UMP Consent integration for Color Fusion.
    /// Includes UMP consent retry backoff, session grace period, and release-safe logging.
    /// </summary>
    public class AdService : MonoBehaviour
    {
        private const string TotalGamesPlayedKey = "CF_TotalGamesPlayed";
        private const float InterstitialCooldownSeconds = 180f;
        private const int MinGamesBeforeInterstitial = 3;
        private const int MaxRetryExponent = 6; // Max 64s backoff

        public static AdService Instance { get; private set; }

        [Header("AdMob Unit IDs (Production Android IDs)")]
        public string AndroidBannerId = "";
        public string AndroidInterstitialId = "ca-app-pub-9469852348454678/4921336259";
        public string AndroidRewardedId = "ca-app-pub-9469852348454678/5839987059";

        [Header("Behavior Settings")]
        public bool EnableBannerAds = false;

        [Header("UI Containers")]
        public GameObject BannerContainer;

        public bool IsInitialized => _isMobileAdsInitialized;

        private BannerView _bannerView;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private Action _pendingInterstitialComplete;
        private Action _pendingRewardEarned;
        private bool _rewardEarnedInCurrentAd;
        private int _totalGamesCompleted;
        private float _lastInterstitialShowTime;

        private bool _isRequestingConsent;
        private bool _isMobileAdsInitialized;
        private int _consentRetryAttempt;
        private int _interstitialRetryAttempt;
        private int _rewardedRetryAttempt;
        private Coroutine _consentRetryRoutine;
        private Coroutine _interstitialRetryRoutine;
        private Coroutine _rewardedRetryRoutine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            if (BannerContainer != null) BannerContainer.SetActive(false);

            _lastInterstitialShowTime = Time.realtimeSinceStartup;
            _totalGamesCompleted = PlayerPrefs.GetInt(TotalGamesPlayedKey, 0);

            try
            {
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdService] RaiseAdEventsOnUnityMainThread skipped: {ex.Message}");
            }
            RequestConsentAndInitialize();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                EnsureInitializedOrRetryConsent();
            }
        }

        private bool TryCanRequestAds(out bool canRequest)
        {
            try
            {
                canRequest = ConsentInformation.CanRequestAds();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdService] UMP CanRequestAds unavailable, falling back to direct MobileAds init: {ex.Message}");
                canRequest = true;
                return false;
            }
        }

        private void EnsureInitializedOrRetryConsent()
        {
            if (_isMobileAdsInitialized) return;

            if (!TryCanRequestAds(out bool canRequest) || canRequest)
            {
                InitializeMobileAds();
            }
            else
            {
                RequestConsentAndInitialize();
            }
        }

        private void RequestConsentAndInitialize()
        {
            if ((!TryCanRequestAds(out bool canRequest) || canRequest) && !_isMobileAdsInitialized)
            {
                InitializeMobileAds();
                return;
            }

            if (_isRequestingConsent || _isMobileAdsInitialized) return;
            _isRequestingConsent = true;

            if (_consentRetryRoutine != null)
            {
                StopCoroutine(_consentRetryRoutine);
                _consentRetryRoutine = null;
            }

            try
            {
                var requestParameters = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
                ConsentInformation.Update(requestParameters, (FormError consentError) =>
                {
                    if (consentError != null)
                    {
                        _isRequestingConsent = false;
                        Debug.LogWarning($"[AdService] UMP error: {consentError.Message}");
                        if (!TryCanRequestAds(out bool canAfterErr) || canAfterErr)
                        {
                            _consentRetryAttempt = 0;
                            InitializeMobileAds();
                        }
                        else
                        {
                            ScheduleConsentRetry();
                        }
                        return;
                    }

                    try
                    {
                        ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
                        {
                            _isRequestingConsent = false;
                            if (formError != null)
                            {
                                Debug.LogWarning($"[AdService] UMP form error: {formError.Message}");
                            }
                            if (!TryCanRequestAds(out bool canAfterForm) || canAfterForm)
                            {
                                _consentRetryAttempt = 0;
                                InitializeMobileAds();
                            }
                            else
                            {
                                ScheduleConsentRetry();
                            }
                        });
                    }
                    catch (Exception formEx)
                    {
                        _isRequestingConsent = false;
                        Debug.LogWarning($"[AdService] UMP form exception, initializing MobileAds directly: {formEx.Message}");
                        InitializeMobileAds();
                    }
                });
            }
            catch (Exception ex)
            {
                _isRequestingConsent = false;
                Debug.LogWarning($"[AdService] UMP update exception, initializing MobileAds directly: {ex.Message}");
                InitializeMobileAds();
            }
        }

        private void ScheduleConsentRetry()
        {
            if (this == null || !gameObject.activeInHierarchy) return;
            _consentRetryAttempt = Mathf.Min(_consentRetryAttempt + 1, MaxRetryExponent);
            float delay = Mathf.Pow(2f, _consentRetryAttempt);
            if (_consentRetryRoutine != null) StopCoroutine(_consentRetryRoutine);
            _consentRetryRoutine = StartCoroutine(RetryAfterDelay(delay, () =>
            {
                _consentRetryRoutine = null;
                RequestConsentAndInitialize();
            }));
        }

        private void InitializeMobileAds()
        {
            if (_isMobileAdsInitialized) return;
            _isMobileAdsInitialized = true;

            try
            {
                MobileAds.Initialize((InitializationStatus status) =>
                {
                    Debug.Log("[AdService] MobileAds initialized; loading ads.");
                    if (EnableBannerAds && !string.IsNullOrEmpty(AndroidBannerId))
                    {
                        LoadBanner();
                    }
                    LoadInterstitial();
                    LoadRewarded();
                });
            }
            catch (Exception ex)
            {
                _isMobileAdsInitialized = false;
                Debug.LogWarning($"[AdService] MobileAds.Initialize failed: {ex.Message}");
            }
        }

        private void LoadBanner()
        {
            _bannerView?.Destroy();
            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _bannerView = new BannerView(AndroidBannerId, adaptiveSize, AdPosition.Bottom);
            _bannerView.OnBannerAdLoaded += () =>
            {
                if (BannerContainer != null) BannerContainer.SetActive(false);

                float safeBottomPx = Screen.safeArea.yMin;
                if (safeBottomPx > 0f && _bannerView != null)
                {
                    float bannerHeightPx = _bannerView.GetHeightInPixels();
                    float bannerWidthPx = _bannerView.GetWidthInPixels();
                    if (bannerHeightPx > 0f)
                    {
                        float dpScale = Screen.dpi > 0f ? Screen.dpi / 160f : 1f;
                        int xDp = Mathf.Max(0, Mathf.RoundToInt(((Screen.width - bannerWidthPx) * 0.5f) / dpScale));
                        int yDp = Mathf.Max(0, Mathf.RoundToInt((Screen.height - safeBottomPx - bannerHeightPx) / dpScale));
                        _bannerView.SetPosition(xDp, yDp);
                    }
                }
            };
            _bannerView.LoadAd(new AdRequest());
        }

        private void LoadInterstitial()
        {
            if (_interstitialRetryRoutine != null)
            {
                StopCoroutine(_interstitialRetryRoutine);
                _interstitialRetryRoutine = null;
            }

            _interstitialAd?.Destroy();
            _interstitialAd = null;
            InterstitialAd.Load(AndroidInterstitialId, new AdRequest(), (InterstitialAd ad, LoadAdError err) =>
            {
                if (err != null || ad == null)
                {
                    ScheduleInterstitialRetry();
                    return;
                }

                _interstitialRetryAttempt = 0;
                _interstitialAd = ad;
                _interstitialAd.OnAdFullScreenContentClosed += () =>
                {
                    AudioService.Instance?.SetMusicPausedForAd(false);
                    var cb = _pendingInterstitialComplete;
                    _pendingInterstitialComplete = null;
                    LoadInterstitial();
                    cb?.Invoke();
                };
                _interstitialAd.OnAdFullScreenContentFailed += (AdError adErr) =>
                {
                    AudioService.Instance?.SetMusicPausedForAd(false);
                    var cb = _pendingInterstitialComplete;
                    _pendingInterstitialComplete = null;
                    LoadInterstitial();
                    cb?.Invoke();
                };
            });
        }

        private void ScheduleInterstitialRetry()
        {
            if (this == null || !gameObject.activeInHierarchy) return;
            _interstitialRetryAttempt = Mathf.Min(_interstitialRetryAttempt + 1, MaxRetryExponent);
            float delay = Mathf.Pow(2f, _interstitialRetryAttempt);
            if (_interstitialRetryRoutine != null) StopCoroutine(_interstitialRetryRoutine);
            _interstitialRetryRoutine = StartCoroutine(RetryAfterDelay(delay, () =>
            {
                _interstitialRetryRoutine = null;
                LoadInterstitial();
            }));
        }

        private void LoadRewarded()
        {
            if (_rewardedRetryRoutine != null)
            {
                StopCoroutine(_rewardedRetryRoutine);
                _rewardedRetryRoutine = null;
            }

            _rewardedAd?.Destroy();
            _rewardedAd = null;
            RewardedAd.Load(AndroidRewardedId, new AdRequest(), (RewardedAd ad, LoadAdError err) =>
            {
                if (err != null || ad == null)
                {
                    Debug.LogWarning($"[AdService] Rewarded ad failed to load: {err?.GetMessage() ?? "null ad"}");
                    ScheduleRewardedRetry();
                    return;
                }

                Debug.Log("[AdService] Rewarded ad loaded and ready.");
                _rewardedRetryAttempt = 0;
                _rewardedAd = ad;
                _rewardedAd.OnAdFullScreenContentClosed += () =>
                {
                    AudioService.Instance?.SetMusicPausedForAd(false);
                    if (_rewardEarnedInCurrentAd)
                    {
                        var cb = _pendingRewardEarned;
                        _pendingRewardEarned = null;
                        _rewardEarnedInCurrentAd = false;
                        cb?.Invoke();
                    }
                    else
                    {
                        _pendingRewardEarned = null;
                    }
                    LoadRewarded();
                };
                _rewardedAd.OnAdFullScreenContentFailed += (AdError adErr) =>
                {
                    AudioService.Instance?.SetMusicPausedForAd(false);
                    _pendingRewardEarned = null;
                    _rewardEarnedInCurrentAd = false;
                    LoadRewarded();
                };
            });
        }

        private void ScheduleRewardedRetry()
        {
            if (this == null || !gameObject.activeInHierarchy) return;
            _rewardedRetryAttempt = Mathf.Min(_rewardedRetryAttempt + 1, MaxRetryExponent);
            float delay = Mathf.Pow(2f, _rewardedRetryAttempt);
            if (_rewardedRetryRoutine != null) StopCoroutine(_rewardedRetryRoutine);
            _rewardedRetryRoutine = StartCoroutine(RetryAfterDelay(delay, () =>
            {
                _rewardedRetryRoutine = null;
                LoadRewarded();
            }));
        }

        private static IEnumerator RetryAfterDelay(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action?.Invoke();
        }

        public void OnGameOverTriggered(Action onComplete)
        {
            EnsureInitializedOrRetryConsent();

            _totalGamesCompleted++;
            PlayerPrefs.SetInt(TotalGamesPlayedKey, _totalGamesCompleted);
            PlayerPrefs.Save();

            bool gracePassed = _totalGamesCompleted >= MinGamesBeforeInterstitial;
            bool cooldownElapsed = (Time.realtimeSinceStartup - _lastInterstitialShowTime) >= InterstitialCooldownSeconds;
            if (gracePassed && (_totalGamesCompleted % 2 == 0) && cooldownElapsed && _interstitialAd != null && _interstitialAd.CanShowAd())
            {
                _lastInterstitialShowTime = Time.realtimeSinceStartup;
                _pendingInterstitialComplete = onComplete;
                AudioService.Instance?.SetMusicPausedForAd(true);
                _interstitialAd.Show();
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        public bool ShowRewardedForBleach(Action onRewardEarned, Action onAdNotReady = null)
        {
            return ShowRewardedAd(onRewardEarned, onAdNotReady);
        }

        public bool ShowRewardedAd(Action onRewardEarned, Action onAdNotReady = null)
        {
            EnsureInitializedOrRetryConsent();

            if (_rewardedAd != null && _rewardedAd.CanShowAd())
            {
                _rewardEarnedInCurrentAd = false;
                _pendingRewardEarned = onRewardEarned;
                AudioService.Instance?.SetMusicPausedForAd(true);
                _rewardedAd.Show((Reward reward) =>
                {
                    _rewardEarnedInCurrentAd = true;
                });
                return true;
            }
            else
            {
                if (_isMobileAdsInitialized && _rewardedRetryRoutine == null)
                {
                    LoadRewarded();
                }
                onAdNotReady?.Invoke();
                return false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            StopAllCoroutines();
            _bannerView?.Destroy();
            _interstitialAd?.Destroy();
            _rewardedAd?.Destroy();
        }
    }
}

using System;
using UnityEngine;

namespace ColorFusion.Services
{
    public class HapticService : MonoBehaviour
    {
        public static HapticService Instance { get; private set; }

        private const string HapticsKey = "CF_HapticsEnabled";
        public bool IsHapticsEnabled { get; private set; } = true;

        public event Action<bool> OnHapticsToggled;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _currentActivity;
        private AndroidJavaObject _vibrator;
        private AndroidJavaObject _decorView;
        private AndroidJavaClass _vibrationEffectClass;
        private int _sdkInt;
        private bool _supportsVibrationEffect;
        private bool _supportsAmplitudeControl;
#endif

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                IsHapticsEnabled = PlayerPrefs.GetInt(HapticsKey, 1) == 1;
                InitializeAndroidVibrator();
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

        private void InitializeAndroidVibrator()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    _sdkInt = versionClass.GetStatic<int>("SDK_INT");
                    if (_sdkInt >= 26)
                    {
                        _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                        _supportsVibrationEffect = true;
                    }

                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    {
                        _currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                        if (_currentActivity != null)
                        {
                            using (var window = _currentActivity.Call<AndroidJavaObject>("getWindow"))
                            {
                                _decorView = window.Call<AndroidJavaObject>("getDecorView");
                            }

                            if (_sdkInt >= 31)
                            {
                                using (var vm = _currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                                {
                                    if (vm != null)
                                        _vibrator = vm.Call<AndroidJavaObject>("getDefaultVibrator");
                                }
                            }

                            if (_vibrator == null)
                            {
                                _vibrator = _currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                            }

                            if (_vibrator != null && _sdkInt >= 26)
                            {
                                _supportsAmplitudeControl = _vibrator.Call<bool>("hasAmplitudeControl");
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("[HapticService] Failed to initialize Android vibrator: " + e.Message);
#endif
            }
#endif
        }

        public void SetHapticsEnabled(bool enabled)
        {
            IsHapticsEnabled = enabled;
            PlayerPrefs.SetInt(HapticsKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            OnHapticsToggled?.Invoke(enabled);
        }

        public void PlayLightTick()
        {
            if (!IsHapticsEnabled) return;
            // CLOCK_TICK (4) for crisp UI/slide tick
            TriggerViewHapticOrFallback(4, 15, 110);
        }

        public void PlayMergePulse()
        {
            if (!IsHapticsEnabled) return;
            // CONFIRM (16) on API 30+, CONTEXT_CLICK (6) on older
            int constant =
#if UNITY_ANDROID && !UNITY_EDITOR
                _sdkInt >= 30 ? 16 : 6;
#else
                6;
#endif
            TriggerViewHapticOrFallback(constant, 32, 190);
        }

        public void PlayErrorBuzz()
        {
            if (!IsHapticsEnabled) return;
            // REJECT (17) on API 30+, double-tap waveform fallback on older
            int constant =
#if UNITY_ANDROID && !UNITY_EDITOR
                _sdkInt >= 30 ? 17 : -1;
#else
                -1;
#endif
            if (constant >= 0)
            {
                TriggerViewHapticOrFallback(constant, 40, 180);
            }
            else
            {
                TriggerWaveform(new long[] { 0, 22, 35, 28 }, new int[] { 0, 160, 0, 190 });
            }
        }

        public void PlaySupernovaBuzz()
        {
            if (!IsHapticsEnabled) return;
            TriggerWaveform(new long[] { 0, 30, 25, 85 }, new int[] { 0, 180, 0, 255 });
        }

        public void PlayVictoryPulse()
        {
            if (!IsHapticsEnabled) return;
            TriggerWaveform(new long[] { 0, 28, 50, 45 }, new int[] { 0, 170, 0, 235 });
        }

        public void PlayVictoryBuzz() => PlayVictoryPulse();

        private void TriggerViewHapticOrFallback(int hapticConstant, long fallbackMs, int fallbackAmplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_currentActivity != null && _decorView != null)
            {
                _currentActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        // FLAG_IGNORE_VIEW_SETTING (1) | FLAG_IGNORE_GLOBAL_SETTING (2)
                        _decorView.Call<bool>("performHapticFeedback", hapticConstant, 3);
                    }
                    catch { }
                }));
                return;
            }

            TriggerOneShot(fallbackMs, fallbackAmplitude);
#endif
        }

        private void TriggerOneShot(long milliseconds, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_vibrator != null && _vibrator.Call<bool>("hasVibrator"))
                {
                    if (_supportsVibrationEffect && _vibrationEffectClass != null)
                    {
                        int amp = _supportsAmplitudeControl ? amplitude : -1;
                        using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amp))
                        {
                            _vibrator.Call("vibrate", effect);
                        }
                    }
                    else
                    {
                        _vibrator.Call("vibrate", milliseconds);
                    }
                }
            }
            catch (Exception e)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("[HapticService] Vibrate failed: " + e.Message);
#endif
            }
#endif
        }

        private void TriggerWaveform(long[] timings, int[] amplitudes)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_vibrator != null && _vibrator.Call<bool>("hasVibrator"))
                {
                    if (_supportsVibrationEffect && _vibrationEffectClass != null && _supportsAmplitudeControl)
                    {
                        using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1))
                        {
                            _vibrator.Call("vibrate", effect);
                        }
                    }
                    else if (_supportsVibrationEffect && _vibrationEffectClass != null)
                    {
                        using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                        {
                            _vibrator.Call("vibrate", effect);
                        }
                    }
                    else
                    {
                        _vibrator.Call("vibrate", timings, -1);
                    }
                }
            }
            catch (Exception e)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("[HapticService] Waveform vibrate failed: " + e.Message);
#endif
            }
#endif
        }
    }
}

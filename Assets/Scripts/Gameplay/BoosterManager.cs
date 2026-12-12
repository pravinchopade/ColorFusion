using System;
using UnityEngine;
using ColorFusion.Services;

namespace ColorFusion.Gameplay
{
    public enum BoosterType
    {
        Undo,
        Shuffle,
        Bleach
    }

    public class BoosterManager : MonoBehaviour
    {
        public static BoosterManager Instance { get; private set; }

        private const string KeyUndo = "CF_Booster_Undo";
        private const string KeyShuffle = "CF_Booster_Shuffle";
        private const string KeyBleach = "CF_Booster_Bleach";
        private const int DefaultInitialBoosters = 3;

        public event Action<BoosterType, int> OnBoosterCountChanged;
        public event Action<string> OnBoosterMessage;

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

            InitializeDefaults();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializeDefaults()
        {
            if (!PlayerPrefs.HasKey(KeyUndo)) PlayerPrefs.SetInt(KeyUndo, DefaultInitialBoosters);
            if (!PlayerPrefs.HasKey(KeyShuffle)) PlayerPrefs.SetInt(KeyShuffle, DefaultInitialBoosters);
            if (!PlayerPrefs.HasKey(KeyBleach)) PlayerPrefs.SetInt(KeyBleach, DefaultInitialBoosters);
            PlayerPrefs.Save();
        }

        public int GetCount(BoosterType type)
        {
            return PlayerPrefs.GetInt(GetKey(type), DefaultInitialBoosters);
        }

        public void AddCount(BoosterType type, int amount)
        {
            string key = GetKey(type);
            int current = PlayerPrefs.GetInt(key, DefaultInitialBoosters);
            int updated = Mathf.Max(0, current + amount);
            PlayerPrefs.SetInt(key, updated);
            PlayerPrefs.Save();

            OnBoosterCountChanged?.Invoke(type, updated);
        }

        public bool TryConsume(BoosterType type)
        {
            int current = GetCount(type);
            if (current > 0)
            {
                AddCount(type, -1);
                return true;
            }
            return false;
        }

        public void WatchAdForBooster(BoosterType type, Action onSuccess)
        {
            string label = type.ToString().ToUpperInvariant();
            if (AdService.Instance != null)
            {
                AdService.Instance.ShowRewardedAd(
                    () =>
                    {
                        AddCount(type, 2);
                        OnBoosterMessage?.Invoke($"+2 {label} Boosters Added!");
                        onSuccess?.Invoke();
                    },
                    () =>
                    {
                        OnBoosterMessage?.Invoke("Ad not ready yet. Try again shortly.");
                    });
            }
            else
            {
                OnBoosterMessage?.Invoke("Ads are currently unavailable.");
            }
        }

        public void TriggerMessage(string msg)
        {
            OnBoosterMessage?.Invoke(msg);
        }

        private static string GetKey(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.Undo: return KeyUndo;
                case BoosterType.Shuffle: return KeyShuffle;
                case BoosterType.Bleach: return KeyBleach;
                default: return KeyUndo;
            }
        }
    }
}

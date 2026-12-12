using System;
using UnityEngine;
using ColorFusion.Core;

namespace ColorFusion.Gameplay
{
    public class LevelManager : MonoBehaviour
    {
        public static int TotalLevels => GameModeCatalog.Levels.Length;
        public const string UnlockedLevelKey = "CF_UnlockedLevel";
        public const string CurrentLevelKey = "CF_CurrentLevel";
        public const string LevelStarsKeyPrefix = "CF_LevelStars_";

        public int CurrentLevelNumber { get; private set; } = 1;
        public int MaxUnlockedLevel { get; private set; } = 1;
        public int MovesRemaining { get; private set; }
        public LevelGoal CurrentGoal { get; private set; }

        public event Action<int, ColorType> OnLevelLoaded; // levelNumber, targetColor
        public event Action<int, int> OnMovesRemainingChanged; // remainingMoves, maxMoves
        public event Action<int, int> OnLevelWon; // levelNumber, starsEarned
        public event Action<int> OnLevelFailed; // levelNumber

        private void Awake()
        {
            LoadProgress();
        }

        public void LoadProgress()
        {
            MaxUnlockedLevel = Mathf.Clamp(PlayerPrefs.GetInt(UnlockedLevelKey, 1), 1, TotalLevels);
            CurrentLevelNumber = Mathf.Clamp(PlayerPrefs.GetInt(CurrentLevelKey, 1), 1, TotalLevels);
        }

        public LevelGoal GetConfigForLevel(int level) => GameModeCatalog.GetLevel(level);

        public void StartLevel(int levelNumber)
        {
            CurrentLevelNumber = Mathf.Clamp(levelNumber, 1, TotalLevels);
            PlayerPrefs.SetInt(CurrentLevelKey, CurrentLevelNumber);
            PlayerPrefs.Save();

            CurrentGoal = GetConfigForLevel(CurrentLevelNumber);
            MovesRemaining = CurrentGoal.MoveLimit;

            OnLevelLoaded?.Invoke(CurrentGoal.LevelNumber, CurrentGoal.TargetColor);
            OnMovesRemainingChanged?.Invoke(MovesRemaining, CurrentGoal.MoveLimit);
        }

        public void OnMoveMade(ColorType highestMergedColorOnBoard)
        {
            MovesRemaining = Mathf.Max(0, MovesRemaining - 1);
            OnMovesRemainingChanged?.Invoke(MovesRemaining, CurrentGoal.MoveLimit);

            if (highestMergedColorOnBoard != ColorType.None &&
                GameModeCatalog.IsGoalSatisfied(highestMergedColorOnBoard, CurrentGoal.TargetColor))
            {
                int stars = GameModeCatalog.CalculateStars(MovesRemaining, CurrentGoal.MoveLimit);
                SaveLevelStars(CurrentLevelNumber, stars);

                if (CurrentLevelNumber >= MaxUnlockedLevel && MaxUnlockedLevel < TotalLevels)
                {
                    MaxUnlockedLevel = CurrentLevelNumber + 1;
                    PlayerPrefs.SetInt(UnlockedLevelKey, MaxUnlockedLevel);
                    PlayerPrefs.Save();
                }

                OnLevelWon?.Invoke(CurrentLevelNumber, stars);
                return;
            }

            if (MovesRemaining <= 0)
            {
                OnLevelFailed?.Invoke(CurrentLevelNumber);
            }
        }

        public void SyncMovesOnUndo()
        {
            MovesRemaining++;
            OnMovesRemainingChanged?.Invoke(MovesRemaining, CurrentGoal.MoveLimit);
        }

        public void AddBonusMoves(int bonusMoves)
        {
            if (bonusMoves <= 0) return;
            MovesRemaining += bonusMoves;
            OnMovesRemainingChanged?.Invoke(MovesRemaining, CurrentGoal.MoveLimit);
        }

        public int GetStarsForLevel(int level)
        {
            return PlayerPrefs.GetInt(LevelStarsKeyPrefix + level, 0);
        }

        public int GetTotalStarsEarned()
        {
            int total = 0;
            for (int i = 1; i <= TotalLevels; i++)
            {
                total += GetStarsForLevel(i);
            }
            return total;
        }

        public int GetChapterStars(int startLevel, int endLevel)
        {
            int total = 0;
            for (int i = startLevel; i <= endLevel; i++)
            {
                total += GetStarsForLevel(i);
            }
            return total;
        }

        private void SaveLevelStars(int level, int stars)
        {
            int existing = GetStarsForLevel(level);
            if (stars > existing)
            {
                PlayerPrefs.SetInt(LevelStarsKeyPrefix + level, stars);
                PlayerPrefs.Save();
            }
        }
    }
}

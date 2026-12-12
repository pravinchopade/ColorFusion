using System;
using UnityEngine;
using ColorFusion.Core;
using ColorFusion.Services;

namespace ColorFusion.Gameplay
{
    public class DailyChallengeManager : MonoBehaviour
    {
        public const string LastCompletedDateKey = "CF_DailyCompletedDate";
        public const string StreakKey = "CF_DailyStreak";
        public const string DailyBestScoreKey = "CF_DailyBest_";
        public const int MonthlyMilestoneTarget = 7;
        public const int MonthlyMilestoneBleachBonus = 3;

        public int CurrentStreak { get; private set; }
        public bool HasCompletedToday { get; private set; }
        public bool IsArchiveMode { get; private set; }
        public int TodaySeed { get; private set; }
        public string TodayDateString { get; private set; }
        public string ActiveDateString { get; private set; }
        public string ActiveDateKey { get; private set; }
        public int MovesRemaining { get; private set; }
        public LevelGoal ActiveGoal { get; private set; }

        public int TodayBestScore => PlayerPrefs.GetInt(DailyBestScoreKey + DateTime.UtcNow.ToString("yyyyMMdd"), 0);
        public static bool IsCompletedTodaySaved => PlayerPrefs.GetString(LastCompletedDateKey, "") == DateTime.UtcNow.ToString("yyyyMMdd");
        public static int TodayBestScoreSaved => PlayerPrefs.GetInt(DailyBestScoreKey + DateTime.UtcNow.ToString("yyyyMMdd"), 0);

        public static int GetBestScoreForDate(DateTime date)
        {
            return PlayerPrefs.GetInt(DailyBestScoreKey + date.ToString("yyyyMMdd"), 0);
        }

        public static bool IsDateCompleted(DateTime date)
        {
            string key = date.ToString("yyyyMMdd");
            return PlayerPrefs.GetInt(DailyBestScoreKey + key, 0) > 0 ||
                   PlayerPrefs.GetString(LastCompletedDateKey, "") == key;
        }

        public static int GetSolvedDaysInMonth(DateTime monthDate, DateTime todayUtc)
        {
            int daysInMonth = DateTime.DaysInMonth(monthDate.Year, monthDate.Month);
            int solved = 0;
            for (int d = 1; d <= daysInMonth; d++)
            {
                DateTime dt = new DateTime(monthDate.Year, monthDate.Month, d);
                if (dt <= todayUtc.Date && IsDateCompleted(dt))
                {
                    solved++;
                }
            }
            return solved;
        }

        public static bool TryGrantMonthlyMilestone(DateTime monthDate, DateTime todayUtc)
        {
            int solved = GetSolvedDaysInMonth(monthDate, todayUtc);
            if (solved < MonthlyMilestoneTarget) return false;

            string milestoneKey = $"CF_DailyMilestone_{monthDate.Year}{monthDate.Month:D2}";
            if (PlayerPrefs.GetInt(milestoneKey, 0) != 0) return false;

            PlayerPrefs.SetInt(milestoneKey, 1);
            PlayerPrefs.Save();
            BoosterManager.Instance?.AddCount(BoosterType.Bleach, MonthlyMilestoneBleachBonus);
            return true;
        }

        public event Action<string, ColorType, int> OnDailyChallengeStarted; // dateStr, targetColor, maxMoves
        public event Action<int> OnDailyMovesChanged; // movesLeft
        public event Action<int, int> OnDailyCompleted; // finalScore, streak
        public event Action OnDailyFailed;
        public event Action<DateTime, int> OnMonthlyMilestoneUnlocked; // monthDate, bleachBonus

        private void Awake()
        {
            UpdateTodayInfo();
        }

        public void UpdateTodayInfo()
        {
            DateTime now = DateTime.UtcNow;
            TodayDateString = now.ToString("yyyy-MM-dd");
            string seedStr = now.ToString("yyyyMMdd");
            TodaySeed = int.Parse(seedStr);

            string lastDate = PlayerPrefs.GetString(LastCompletedDateKey, "");
            HasCompletedToday = (lastDate == seedStr);
            CurrentStreak = PlayerPrefs.GetInt(StreakKey, 0);

            if (!string.IsNullOrEmpty(lastDate) && !HasCompletedToday)
            {
                if (DateTime.TryParseExact(lastDate, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime lastDateTime))
                {
                    if ((now.Date - lastDateTime.Date).TotalDays > 1.5)
                    {
                        CurrentStreak = 0;
                        PlayerPrefs.SetInt(StreakKey, 0);
                        PlayerPrefs.Save();
                    }
                }
            }
        }

        public void StartDailyChallenge()
        {
            UpdateTodayInfo();
            IsArchiveMode = false;
            DateTime utcNow = DateTime.UtcNow;
            ActiveDateKey = utcNow.ToString("yyyyMMdd");
            ActiveDateString = TodayDateString;
            ActiveGoal = GameModeCatalog.GetDailyGoal(utcNow);
            TodaySeed = GameModeCatalog.GetDailySeed(utcNow);
            MovesRemaining = ActiveGoal.MoveLimit;

            OnDailyChallengeStarted?.Invoke(ActiveDateString, ActiveGoal.TargetColor, ActiveGoal.MoveLimit);
            OnDailyMovesChanged?.Invoke(MovesRemaining);
        }

        public void StartArchiveChallenge(DateTime date)
        {
            UpdateTodayInfo();
            IsArchiveMode = true;
            ActiveDateKey = date.ToString("yyyyMMdd");
            ActiveDateString = date.ToString("yyyy-MM-dd");
            ActiveGoal = GameModeCatalog.GetDailyGoal(date);
            TodaySeed = GameModeCatalog.GetDailySeed(date);
            MovesRemaining = ActiveGoal.MoveLimit;

            OnDailyChallengeStarted?.Invoke(ActiveDateString, ActiveGoal.TargetColor, ActiveGoal.MoveLimit);
            OnDailyMovesChanged?.Invoke(MovesRemaining);
        }

        public void OnMoveMade(ColorType highestMergedColorOnBoard, int currentScore)
        {
            MovesRemaining = Mathf.Max(0, MovesRemaining - 1);
            OnDailyMovesChanged?.Invoke(MovesRemaining);

            if (highestMergedColorOnBoard != ColorType.None &&
                GameModeCatalog.IsGoalSatisfied(highestMergedColorOnBoard, ActiveGoal.TargetColor))
            {
                CompleteDailyChallenge(Mathf.Max(1, currentScore));
                return;
            }

            if (MovesRemaining <= 0)
            {
                OnDailyFailed?.Invoke();
            }
        }

        public void SyncMovesOnUndo()
        {
            MovesRemaining++;
            OnDailyMovesChanged?.Invoke(MovesRemaining);
        }

        public void AddBonusMoves(int amount)
        {
            if (amount <= 0) return;
            MovesRemaining += amount;
            OnDailyMovesChanged?.Invoke(MovesRemaining);
        }

        private void CompleteDailyChallenge(int finalScore)
        {
            string seedStr = !string.IsNullOrEmpty(ActiveDateKey) ? ActiveDateKey : DateTime.UtcNow.ToString("yyyyMMdd");

            if (!IsArchiveMode && !HasCompletedToday)
            {
                HasCompletedToday = true;
                string yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd");
                string lastDate = PlayerPrefs.GetString(LastCompletedDateKey, "");

                if (lastDate == yesterday)
                    CurrentStreak++;
                else
                    CurrentStreak = 1;

                PlayerPrefs.SetString(LastCompletedDateKey, seedStr);
                PlayerPrefs.SetInt(StreakKey, CurrentStreak);
            }

            int prevBest = PlayerPrefs.GetInt(DailyBestScoreKey + seedStr, 0);
            if (finalScore > prevBest)
            {
                PlayerPrefs.SetInt(DailyBestScoreKey + seedStr, finalScore);
            }
            PlayerPrefs.Save();

            if (DateTime.TryParseExact(seedStr, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime completedDate))
            {
                if (TryGrantMonthlyMilestone(completedDate, DateTime.UtcNow.Date))
                {
                    OnMonthlyMilestoneUnlocked?.Invoke(completedDate, MonthlyMilestoneBleachBonus);
                }
            }

            NotificationService.Instance?.RefreshSchedules();
            OnDailyCompleted?.Invoke(finalScore, CurrentStreak);
        }
    }
}

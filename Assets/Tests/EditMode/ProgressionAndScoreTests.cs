using System;
using NUnit.Framework;
using UnityEngine;
using ColorFusion.Core;
using ColorFusion.Gameplay;
using ColorFusion.Services;
using ColorFusion.UI;

namespace ColorFusion.Tests.EditMode
{
    public class ProgressionAndScoreTests
    {
        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        [Test]
        public void LevelManager_StartAndWin_UnlocksNextAndSavesStars()
        {
            var go = new GameObject("LevelManagerTest");
            var lm = go.AddComponent<LevelManager>();
            lm.LoadProgress();

            lm.StartLevel(1);
            Assert.AreEqual(1, lm.CurrentLevelNumber);
            Assert.AreEqual(ColorType.Orange, lm.CurrentGoal.TargetColor);

            lm.OnMoveMade(ColorType.Orange);
            Assert.AreEqual(2, lm.MaxUnlockedLevel);
            Assert.AreEqual(3, lm.GetStarsForLevel(1));

            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void DailyChallengeManager_GetSolvedDaysInMonth_CountsUpToTodayUtc()
        {
            var dec10 = new DateTime(2026, 12, 10);
            for (int d = 1; d <= 7; d++)
            {
                PlayerPrefs.SetInt($"CF_DailyBest_202612{d:D2}", 150);
            }
            PlayerPrefs.SetInt("CF_DailyBest_20261225", 150);

            Assert.AreEqual(7, DailyChallengeManager.GetSolvedDaysInMonth(dec10, dec10));
        }

        [Test]
        public void MainMenuController_DailyChallengeAfterCompletion_OpensCalendarInsteadOfRestarting()
        {
            var menuGo = new GameObject("MainMenuControllerTest");
            var calendarModalGo = new GameObject("DailyCalendarModal");
            calendarModalGo.SetActive(false);

            var menu = menuGo.AddComponent<MainMenuController>();
            typeof(MainMenuController).GetField("_dailyCalendarModal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(menu, calendarModalGo);

            var selectModeMethod = typeof(MainMenuController).GetMethod("SelectMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            GameMode? selectedMode = null;
            menu.OnModeSelected += m => selectedMode = m;

            selectModeMethod.Invoke(menu, new object[] { GameMode.DailyChallenge });
            Assert.AreEqual(GameMode.DailyChallenge, selectedMode);
            Assert.IsFalse(menu.IsDailyCalendarOpen);

            selectedMode = null;
            PlayerPrefs.SetString(DailyChallengeManager.LastCompletedDateKey, DateTime.UtcNow.ToString("yyyyMMdd"));
            selectModeMethod.Invoke(menu, new object[] { GameMode.DailyChallenge });
            Assert.IsNull(selectedMode);
            Assert.IsTrue(menu.IsDailyCalendarOpen);

            UnityEngine.Object.DestroyImmediate(calendarModalGo);
            UnityEngine.Object.DestroyImmediate(menuGo);
        }

        [Test]
        public void LeaderboardService_SubmitScore_PopulatesLocalFallback()
        {
            var go = new GameObject("LeaderboardServiceTest");
            var lb = go.AddComponent<LeaderboardService>();

            lb.SubmitScore(GameMode.Classic, 2400);
            var list = lb.GetLeaderboard(LeaderboardTab.AllTime, out LeaderboardEntry user);

            Assert.IsNotNull(user);
            Assert.AreEqual(2400, user.Score);
            Assert.AreEqual(1, list.Count);

            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void ColorFusionTheme_SwitchesModesCleanly()
        {
            ColorFusionTheme.SetThemeMode(ThemeMode.Dark);
            Assert.IsTrue(ColorFusionTheme.IsDarkActive);
            ColorFusionTheme.SetThemeMode(ThemeMode.Light);
            Assert.IsFalse(ColorFusionTheme.IsDarkActive);
        }
    }
}

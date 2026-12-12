using System;

namespace ColorFusion.Core
{
    public enum GameMode
    {
        Classic,
        LevelChallenge,
        DailyChallenge
    }

    public readonly struct LevelGoal
    {
        public int LevelNumber { get; }
        public ColorType TargetColor { get; }
        public int MoveLimit { get; }

        public LevelGoal(int levelNumber, ColorType targetColor, int moveLimit)
        {
            LevelNumber = levelNumber;
            TargetColor = targetColor;
            MoveLimit = moveLimit;
        }
    }

    public static class GameModeCatalog
    {
        public static readonly LevelGoal[] Levels =
        {
            new LevelGoal(1, ColorType.Orange, 12),
            new LevelGoal(2, ColorType.Green, 12),
            new LevelGoal(3, ColorType.Purple, 14),
            new LevelGoal(4, ColorType.Gold, 22),
            new LevelGoal(5, ColorType.Emerald, 22),
            new LevelGoal(6, ColorType.Violet, 24),
            new LevelGoal(7, ColorType.Prism, 32),
            new LevelGoal(8, ColorType.Gold, 18),
            new LevelGoal(9, ColorType.Prism, 28),
            new LevelGoal(10, ColorType.Supernova, 48),
            new LevelGoal(11, ColorType.Orange, 9),
            new LevelGoal(12, ColorType.Emerald, 18),
            new LevelGoal(13, ColorType.Violet, 18),
            new LevelGoal(14, ColorType.Prism, 26),
            new LevelGoal(15, ColorType.Supernova, 44),
            new LevelGoal(16, ColorType.Green, 8),
            new LevelGoal(17, ColorType.Gold, 16),
            new LevelGoal(18, ColorType.Emerald, 16),
            new LevelGoal(19, ColorType.Prism, 24),
            new LevelGoal(20, ColorType.Supernova, 42),
            new LevelGoal(21, ColorType.Purple, 8),
            new LevelGoal(22, ColorType.Violet, 15),
            new LevelGoal(23, ColorType.Gold, 15),
            new LevelGoal(24, ColorType.Prism, 22),
            new LevelGoal(25, ColorType.Supernova, 40),
            new LevelGoal(26, ColorType.Emerald, 14),
            new LevelGoal(27, ColorType.Violet, 14),
            new LevelGoal(28, ColorType.Prism, 20),
            new LevelGoal(29, ColorType.Supernova, 38),
            new LevelGoal(30, ColorType.Supernova, 35),

            // Chapter 4: Radiant Mastery (31-35)
            new LevelGoal(31, ColorType.Gold, 13),
            new LevelGoal(32, ColorType.Emerald, 13),
            new LevelGoal(33, ColorType.Violet, 13),
            new LevelGoal(34, ColorType.Prism, 19),
            new LevelGoal(35, ColorType.Supernova, 34),

            // Chapter 5: Expert Spectrum (36-45)
            new LevelGoal(36, ColorType.Orange, 7),
            new LevelGoal(37, ColorType.Green, 7),
            new LevelGoal(38, ColorType.Purple, 7),
            new LevelGoal(39, ColorType.Gold, 12),
            new LevelGoal(40, ColorType.Prism, 18),
            new LevelGoal(41, ColorType.Emerald, 12),
            new LevelGoal(42, ColorType.Violet, 12),
            new LevelGoal(43, ColorType.Prism, 17),
            new LevelGoal(44, ColorType.Supernova, 32),
            new LevelGoal(45, ColorType.Supernova, 30),

            // Chapter 6: Grandmaster Fusion (46-50)
            new LevelGoal(46, ColorType.Prism, 16),
            new LevelGoal(47, ColorType.Prism, 15),
            new LevelGoal(48, ColorType.Supernova, 28),
            new LevelGoal(49, ColorType.Supernova, 27),
            new LevelGoal(50, ColorType.Supernova, 25)
        };

        public static bool IsGoalSatisfied(ColorType created, ColorType target)
        {
            return created != ColorType.None && created == target;
        }

        public static int CalculateStars(int movesLeft, int maxMoves)
        {
            if (maxMoves <= 0) return 1;
            float ratio = (float)movesLeft / maxMoves;
            if (ratio >= 0.35f) return 3;
            if (ratio >= 0.10f) return 2;
            return 1;
        }

        public static LevelGoal GetLevel(int levelNumber)
        {
            int idx = Math.Clamp(levelNumber - 1, 0, Levels.Length - 1);
            return Levels[idx];
        }

        public static int GetDailySeed() => GetDailySeed(DateTime.UtcNow);

        public static int GetDailySeed(DateTime dateUtc)
        {
            return dateUtc.Year * 10000 + dateUtc.Month * 100 + dateUtc.Day;
        }

        public static LevelGoal GetDailyGoal() => GetDailyGoal(DateTime.UtcNow);

        public static LevelGoal GetDailyGoal(DateTime dateUtc)
        {
            int seed = GetDailySeed(dateUtc);
            ColorType[] targets = { ColorType.Gold, ColorType.Emerald, ColorType.Violet, ColorType.Supernova };
            ColorType target = targets[Math.Abs(seed) % targets.Length];
            int moves = target == ColorType.Supernova ? 34 : 22;
            return new LevelGoal(0, target, moves);
        }

        public static void GetChapterInfo(int levelNumber, out int chapterNumber, out string chapterTitle)
        {
            if (levelNumber <= 7) { chapterNumber = 1; chapterTitle = "Primary Mixing"; return; }
            if (levelNumber <= 15) { chapterNumber = 2; chapterTitle = "Radiant Evolution"; return; }
            if (levelNumber <= 25) { chapterNumber = 3; chapterTitle = "Prismatic Flow"; return; }
            if (levelNumber <= 35) { chapterNumber = 4; chapterTitle = "Radiant Mastery"; return; }
            if (levelNumber <= 45) { chapterNumber = 5; chapterTitle = "Expert Spectrum"; return; }
            chapterNumber = 6;
            chapterTitle = "Grandmaster Fusion";
        }

        public static void GetMixingFormula(ColorType target, out ColorType ingredientA, out ColorType ingredientB)
        {
            switch (target)
            {
                case ColorType.Orange:    ingredientA = ColorType.Red;    ingredientB = ColorType.Yellow; break;
                case ColorType.Green:     ingredientA = ColorType.Yellow; ingredientB = ColorType.Blue;   break;
                case ColorType.Purple:    ingredientA = ColorType.Red;    ingredientB = ColorType.Blue;   break;
                case ColorType.Gold:      ingredientA = ColorType.Orange; ingredientB = ColorType.Orange; break;
                case ColorType.Emerald:   ingredientA = ColorType.Green;  ingredientB = ColorType.Green;  break;
                case ColorType.Violet:    ingredientA = ColorType.Purple; ingredientB = ColorType.Purple; break;
                case ColorType.Prism:     ingredientA = ColorType.Blue;   ingredientB = ColorType.Orange; break;
                case ColorType.Supernova: ingredientA = ColorType.Prism;  ingredientB = ColorType.Prism;  break;
                default:                  ingredientA = ColorType.Red;    ingredientB = ColorType.Yellow; break;
            }
        }
    }
}

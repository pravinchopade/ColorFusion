using NUnit.Framework;
using ColorFusion.Core;
using ColorFusion.Gameplay;

namespace ColorFusion.Tests.EditMode
{
    public class BoardModelTests
    {
        // =====================================================================
        // 1. Color Mixing Matrix Tests
        // =====================================================================

        [TestCase(ColorType.Red, ColorType.Yellow, ColorType.Orange)]
        [TestCase(ColorType.Yellow, ColorType.Red, ColorType.Orange)]
        [TestCase(ColorType.Yellow, ColorType.Blue, ColorType.Green)]
        [TestCase(ColorType.Blue, ColorType.Yellow, ColorType.Green)]
        [TestCase(ColorType.Blue, ColorType.Red, ColorType.Purple)]
        [TestCase(ColorType.Red, ColorType.Blue, ColorType.Purple)]
        public void Matrix_PrimaryPairs_ProduceExpectedSecondaries(ColorType a, ColorType b, ColorType expected)
        {
            Assert.IsTrue(ColorMixingMatrix.TryMix(a, b, out ColorType result));
            Assert.AreEqual(expected, result);
            Assert.AreEqual(ColorTier.Secondary, ColorMixingMatrix.GetTier(result));
        }

        [TestCase(ColorType.Orange, ColorType.Orange, ColorType.Gold)]
        [TestCase(ColorType.Green, ColorType.Green, ColorType.Emerald)]
        [TestCase(ColorType.Purple, ColorType.Purple, ColorType.Violet)]
        public void Matrix_SameSecondaryPairs_ProduceRadiant(ColorType a, ColorType b, ColorType expected)
        {
            Assert.IsTrue(ColorMixingMatrix.TryMix(a, b, out ColorType result));
            Assert.AreEqual(expected, result);
            Assert.AreEqual(ColorTier.Radiant, ColorMixingMatrix.GetTier(result));
        }

        [TestCase(ColorType.Orange, ColorType.Blue)]
        [TestCase(ColorType.Blue, ColorType.Orange)]
        [TestCase(ColorType.Green, ColorType.Red)]
        [TestCase(ColorType.Red, ColorType.Green)]
        [TestCase(ColorType.Purple, ColorType.Yellow)]
        [TestCase(ColorType.Yellow, ColorType.Purple)]
        public void Matrix_ComplementaryPairs_ProducePrism(ColorType a, ColorType b)
        {
            Assert.IsTrue(ColorMixingMatrix.TryMix(a, b, out ColorType result));
            Assert.AreEqual(ColorType.Prism, result);
            Assert.AreEqual(ColorTier.Master, ColorMixingMatrix.GetTier(result));
        }

        [Test]
        public void Matrix_PrismPlusPrism_ProducesSupernova()
        {
            Assert.IsTrue(ColorMixingMatrix.TryMix(ColorType.Prism, ColorType.Prism, out ColorType result));
            Assert.AreEqual(ColorType.Supernova, result);
            Assert.AreEqual(ColorTier.Supernova, ColorMixingMatrix.GetTier(result));
        }

        [TestCase(ColorType.Red, ColorType.Red)]
        [TestCase(ColorType.Yellow, ColorType.Yellow)]
        [TestCase(ColorType.Blue, ColorType.Blue)]
        [TestCase(ColorType.Orange, ColorType.Green)]
        [TestCase(ColorType.Orange, ColorType.Red)]
        [TestCase(ColorType.Gold, ColorType.Gold)]
        [TestCase(ColorType.Gold, ColorType.Prism)]
        [TestCase(ColorType.Prism, ColorType.Red)]
        public void Matrix_IncompatibleColors_DoNotMerge(ColorType a, ColorType b)
        {
            Assert.IsFalse(ColorMixingMatrix.TryMix(a, b, out ColorType result));
            Assert.AreEqual(ColorType.None, result);
        }

        // =====================================================================
        // 2. Initialization & Spawning Tests
        // =====================================================================

        [Test]
        public void InitializeBoard_SpawnsTwoPrimaryTilesAndSetsNextPreview()
        {
            var board = new BoardModel(4, 4, seed: 42);
            board.InitializeBoard();

            Assert.AreEqual(2, board.GetTileCount());
            Assert.AreEqual(0, board.TotalScore);
            Assert.IsFalse(board.IsGameOver);
            Assert.AreEqual(BoardModel.DefaultBleachUses, board.BleachRemaining);
            Assert.Contains(board.NextTileColor, ColorMixingMatrix.PrimaryColors);
        }

        [Test]
        public void Swipe_InvalidMove_DoesNotSpawnOrModifyBoard()
        {
            var board = new BoardModel(4, 4, seed: 1);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(0, 1, ColorType.Red);
            board.SetNextTileColorForTesting(ColorType.Blue);

            var res = board.Swipe(SwipeDirection.Left);

            Assert.IsFalse(res.Moved);
            Assert.IsNull(res.SpawnedTile);
            Assert.AreEqual(2, board.GetTileCount());
            Assert.AreEqual(ColorType.Blue, board.NextTileColor);
            Assert.IsFalse(board.CanUndo);
        }

        // =====================================================================
        // 3. Swipe, Merge & Edge Case Tests
        // =====================================================================

        [Test]
        public void Swipe_Left_MergesPrimaryIntoSecondaryAndSpawnsNextTile()
        {
            var board = new BoardModel(4, 4, seed: 10);
            board.ClearBoardForTesting();
            board.SetTileForTesting(1, 2, ColorType.Red);
            board.SetTileForTesting(3, 2, ColorType.Yellow);
            board.SetNextTileColorForTesting(ColorType.Blue);

            var res = board.Swipe(SwipeDirection.Left);

            Assert.IsTrue(res.Moved);
            Assert.AreEqual(1, res.MergeCount);
            Assert.AreEqual(ColorType.Orange, board.GetTile(0, 2).Color);
            Assert.AreEqual(20, res.PointsEarned);
            Assert.AreEqual(20, board.TotalScore);
            Assert.IsNotNull(res.SpawnedTile);
            Assert.AreEqual(ColorType.Blue, res.SpawnedTile.Color);
            Assert.AreEqual(2, board.GetTileCount()); // 1 merged + 1 spawned
        }

        [Test]
        public void Swipe_SingleMergePerTilePerSwipe_BlocksChainMergeInOneSwipe()
        {
            // Row y=0: [Red, Yellow, Blue, None] -> Swipe Left
            // Red + Yellow = Orange (at x=0, already merged this turn)
            // Blue slides to x=1 and MUST NOT merge with Orange into Prism in the same swipe!
            var board = new BoardModel(4, 4, seed: 5);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(1, 0, ColorType.Yellow);
            board.SetTileForTesting(2, 0, ColorType.Blue);

            var res = board.Swipe(SwipeDirection.Left);

            Assert.IsTrue(res.Moved);
            Assert.AreEqual(1, res.MergeCount);
            Assert.AreEqual(ColorType.Orange, board.GetTile(0, 0).Color);
            Assert.AreEqual(ColorType.Blue, board.GetTile(1, 0).Color);
        }

        [Test]
        public void Swipe_FourSameSecondaries_ProducesTwoRadiants()
        {
            // Row y=1: [Orange, Orange, Orange, Orange] -> Swipe Right
            // Rightmost pair -> Gold at x=3, leftmost pair -> Gold at x=2
            var board = new BoardModel(4, 4, seed: 7);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 1, ColorType.Orange);
            board.SetTileForTesting(1, 1, ColorType.Orange);
            board.SetTileForTesting(2, 1, ColorType.Orange);
            board.SetTileForTesting(3, 1, ColorType.Orange);

            var res = board.Swipe(SwipeDirection.Right);

            Assert.IsTrue(res.Moved);
            Assert.AreEqual(2, res.MergeCount);
            Assert.AreEqual(2, res.ComboMultiplier);
            Assert.AreEqual(ColorType.Gold, board.GetTile(3, 1).Color);
            Assert.AreEqual(ColorType.Gold, board.GetTile(2, 1).Color);
            // 60 + 60 = 120 base * 2x combo = 240
            Assert.AreEqual(240, res.PointsEarned);
        }

        [Test]
        public void Swipe_IncompatibleColors_BlockEachOther()
        {
            var board = new BoardModel(4, 4, seed: 9);
            board.ClearBoardForTesting();
            board.SetTileForTesting(2, 3, ColorType.Red);
            board.SetTileForTesting(3, 3, ColorType.Red);

            var res = board.Swipe(SwipeDirection.Left);

            Assert.IsTrue(res.Moved);
            Assert.AreEqual(0, res.MergeCount);
            Assert.AreEqual(ColorType.Red, board.GetTile(0, 3).Color);
            Assert.AreEqual(ColorType.Red, board.GetTile(1, 3).Color);
        }

        // =====================================================================
        // 4. Supernova (Prism + Prism) Tests
        // =====================================================================

        [Test]
        public void Swipe_PrismPlusPrism_TriggersSupernovaAndClears3x3()
        {
            var board = new BoardModel(4, 4, seed: 11);
            board.ClearBoardForTesting();

            // Place Prisms at (1, 1) and (1, 3); swipe Down -> merges at (1, 0)?
            // Better: place Prisms at (1, 1) and (2, 1) with an anchor at (0, 1) (Gold) so they merge at (1, 1)!
            board.SetTileForTesting(0, 1, ColorType.Gold);
            board.SetTileForTesting(1, 1, ColorType.Prism);
            board.SetTileForTesting(2, 1, ColorType.Prism);

            // Surrounding tiles inside 3x3 around (1, 1): (0,0), (1,2), (2,2) (incompatible so no extra merge)
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(1, 2, ColorType.Yellow);
            board.SetTileForTesting(2, 2, ColorType.Yellow);

            // Tile outside 3x3: (3, 3)
            board.SetTileForTesting(3, 3, ColorType.Emerald);

            // Swipe Left -> (0,1)=Gold stays, (1,1)+ (2,1) -> Supernova at (1,1)!
            // Note: (0,0), (1,2), (2,2) also slide Left to (0,0), (0,2), (1,2) - all still inside 3x3 of (1,1)!
            var res = board.Swipe(SwipeDirection.Left);

            Assert.IsTrue(res.Moved);
            Assert.AreEqual(1, res.Supernovas.Count);
            Assert.AreEqual(new GridPosition(1, 1), res.Supernovas[0].Center);

            // All cells in 3x3 around (1,1) should be empty; Emerald at (3,3) slid Left to (0,3) + 1 spawned tile = 2 tiles!
            Assert.AreEqual(2, board.GetTileCount());
            Assert.AreEqual(ColorType.Emerald, board.GetTile(0, 3).Color);
            // Score: 500 base + 4 neighbors * 40 (Gold at (0,1), Red at (0,0), Yellow at (0,2), Blue at (1,2)) = 660
            Assert.AreEqual(660, res.PointsEarned);
        }

        // =====================================================================
        // 5. Undo & Bleach Power-Up Tests
        // =====================================================================

        [Test]
        public void Undo_RestoresPreviousBoardStateAndScore()
        {
            var board = new BoardModel(4, 4, seed: 3);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(1, 0, ColorType.Yellow);
            board.SetNextTileColorForTesting(ColorType.Blue);

            board.Swipe(SwipeDirection.Left);
            Assert.AreEqual(20, board.TotalScore);
            Assert.IsTrue(board.CanUndo);

            bool undone = board.Undo();
            Assert.IsTrue(undone);
            Assert.AreEqual(0, board.TotalScore);
            Assert.AreEqual(ColorType.Red, board.GetTile(0, 0).Color);
            Assert.AreEqual(ColorType.Yellow, board.GetTile(1, 0).Color);
            Assert.AreEqual(ColorType.Blue, board.NextTileColor);
            Assert.AreEqual(2, board.GetTileCount());
        }

        [Test]
        public void UseBleach_RemovesTileAndDecrementsUses()
        {
            var board = new BoardModel(4, 4, seed: 4);
            board.ClearBoardForTesting();
            board.SetTileForTesting(2, 2, ColorType.Gold);

            bool used = board.UseBleach(new GridPosition(2, 2));

            Assert.IsTrue(used);
            Assert.IsNull(board.GetTile(2, 2));
            Assert.AreEqual(BoardModel.DefaultBleachUses - 1, board.BleachRemaining);
        }

        // =====================================================================
        // 6. Game Over Detection Tests
        // =====================================================================

        [Test]
        public void HasAnyValidMoves_ReturnsFalse_WhenFullAndNoAdjacentMixes()
        {
            var board = new BoardModel(4, 4, seed: 1);
            board.ClearBoardForTesting();

            // Fill 4x4 with a checkerboard of Red and Gold (Red + Gold cannot mix, Red + Red cannot mix, Gold + Gold cannot mix)
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    ColorType c = ((x + y) % 2 == 0) ? ColorType.Red : ColorType.Gold;
                    board.SetTileForTesting(x, y, c);
                }
            }

            board.ReevaluateGameOverForTesting();
            Assert.IsFalse(board.HasAnyValidMoves());
            Assert.IsTrue(board.IsGameOver);
        }

        [Test]
        public void HasAnyValidMoves_ReturnsTrue_WhenFullButAdjacentMergeExists()
        {
            var board = new BoardModel(4, 4, seed: 1);
            board.ClearBoardForTesting();

            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    ColorType c = ((x + y) % 2 == 0) ? ColorType.Red : ColorType.Gold;
                    board.SetTileForTesting(x, y, c);
                }
            }

            // Replace (1, 0) (which was Gold) with Yellow -> now adjacent to Red at (1, 1)!
            board.SetTileForTesting(1, 0, ColorType.Yellow);

            board.ReevaluateGameOverForTesting();
            Assert.IsTrue(board.HasAnyValidMoves());
            Assert.IsFalse(board.IsGameOver);
        }

        // =====================================================================
        // 7. Additional Edge Cases: PreviewSwipe, Corner Supernova, Undo, Save/Restore
        // =====================================================================

        [Test]
        public void PreviewSwipe_MatchesSwipeMergeCountAndDoesNotMutateBoard()
        {
            var board = new BoardModel(4, 4, seed: 12);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(1, 0, ColorType.Yellow);
            board.SetTileForTesting(2, 0, ColorType.Blue);
            board.SetTileForTesting(0, 1, ColorType.Green);
            board.SetTileForTesting(1, 1, ColorType.Green);

            var mergingIds = new System.Collections.Generic.HashSet<int>();
            bool valid = board.PreviewSwipe(SwipeDirection.Left, mergingIds, out int mergeCount);

            Assert.IsTrue(valid);
            Assert.AreEqual(2, mergeCount);
            Assert.AreEqual(4, mergingIds.Count);
            Assert.AreEqual(5, board.GetTileCount());
            Assert.AreEqual(ColorType.Red, board.GetTile(0, 0).Color);
        }

        [Test]
        public void Swipe_CornerSupernova_ClearsInBoundsAndAwardsAccurateNeighborBonus()
        {
            var board = new BoardModel(4, 4, seed: 15);
            board.ClearBoardForTesting();

            board.SetTileForTesting(0, 0, ColorType.Prism);
            board.SetTileForTesting(1, 0, ColorType.Prism);
            board.SetTileForTesting(0, 1, ColorType.Gold);
            board.SetTileForTesting(1, 1, ColorType.Emerald);
            board.SetTileForTesting(3, 3, ColorType.Violet);

            var res = board.Swipe(SwipeDirection.Left);

            Assert.IsTrue(res.Moved);
            Assert.AreEqual(1, res.Supernovas.Count);
            Assert.AreEqual(new GridPosition(0, 0), res.Supernovas[0].Center);
            // Gold at (0,1) and Emerald at (1,1) are inside 3x3 of (0,0) -> 2 neighbors = 80 bonus + 500 base = 580
            Assert.AreEqual(580, res.PointsEarned);
            Assert.IsNull(board.GetTile(0, 0));
            Assert.IsNull(board.GetTile(0, 1));
            Assert.IsNull(board.GetTile(1, 1));
            Assert.AreEqual(ColorType.Violet, board.GetTile(0, 3).Color);
        }

        [Test]
        public void Undo_AfterBleach_ReportsConsumedMoveFalseAndRestoresTile()
        {
            var board = new BoardModel(4, 4, seed: 20);
            board.ClearBoardForTesting();
            board.SetTileForTesting(2, 2, ColorType.Gold);

            Assert.IsTrue(board.UseBleach(new GridPosition(2, 2)));
            Assert.AreEqual(BoardModel.DefaultBleachUses - 1, board.BleachRemaining);
            Assert.IsNull(board.GetTile(2, 2));

            bool undone = board.Undo(out bool consumedMove);
            Assert.IsTrue(undone);
            Assert.IsFalse(consumedMove);
            Assert.AreEqual(BoardModel.DefaultBleachUses, board.BleachRemaining);
            Assert.AreEqual(ColorType.Gold, board.GetTile(2, 2).Color);
        }

        [Test]
        public void Undo_AfterSwipe_ReportsConsumedMoveTrue()
        {
            var board = new BoardModel(4, 4, seed: 21);
            board.ClearBoardForTesting();
            board.SetTileForTesting(1, 0, ColorType.Red);

            board.Swipe(SwipeDirection.Left);
            bool undone = board.Undo(out bool consumedMove);

            Assert.IsTrue(undone);
            Assert.IsTrue(consumedMove);
            Assert.AreEqual(ColorType.Red, board.GetTile(1, 0).Color);
        }

        [Test]
        public void TryRestoreState_RoundTripsValidDataAndRejectsCorruptedData()
        {
            var board = new BoardModel(4, 4, seed: 30);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Orange);
            board.SetTileForTesting(3, 2, ColorType.Prism);
            board.SetNextTileColorForTesting(ColorType.Yellow);

            int[] exported = board.ExportFlatGridColors();

            var restored = new BoardModel(4, 4);
            Assert.IsTrue(restored.TryRestoreState(4, 4, exported, 120, ColorType.Yellow, 2));
            Assert.AreEqual(ColorType.Orange, restored.GetTile(0, 0).Color);
            Assert.AreEqual(ColorType.Prism, restored.GetTile(3, 2).Color);
            Assert.AreEqual(120, restored.TotalScore);
            Assert.AreEqual(ColorType.Yellow, restored.NextTileColor);
            Assert.AreEqual(2, restored.BleachRemaining);

            // Corrupted length / negative score / invalid enum
            Assert.IsFalse(restored.TryRestoreState(4, 4, new int[3], 10, ColorType.Red, 1));
            Assert.IsFalse(restored.TryRestoreState(4, 4, exported, -5, ColorType.Red, 1));
            Assert.IsFalse(restored.TryRestoreState(4, 4, exported, 10, (ColorType)999, 1));
        }

        [Test]
        public void GameModeCatalog_ClampsLevelAndProducesDeterministicDailyGoal()
        {
            Assert.AreEqual(1, GameModeCatalog.GetLevel(0).LevelNumber);
            Assert.AreEqual(GameModeCatalog.Levels.Length, GameModeCatalog.GetLevel(999).LevelNumber);

            var daily = GameModeCatalog.GetDailyGoal();
            Assert.Greater(daily.MoveLimit, 0);
            Assert.AreNotEqual(ColorType.None, daily.TargetColor);
        }

        [Test]
        public void GameModeCatalog_Has50LevelsAndCalculatesStars()
        {
            Assert.AreEqual(50, GameModeCatalog.Levels.Length);
            Assert.AreEqual(3, GameModeCatalog.CalculateStars(8, 20));
            Assert.AreEqual(2, GameModeCatalog.CalculateStars(3, 20));
            Assert.AreEqual(1, GameModeCatalog.CalculateStars(1, 20));
        }

        [Test]
        public void ShuffleBoard_ClearsDeadlockAndGuaranteesValidMoves()
        {
            var board = new BoardModel(4, 4, seed: 7);
            board.ClearBoardForTesting();

            // Fill 4x4 with inert Gold tiles (Gold does not mix with Gold/Yellow/Blue) so no moves exist
            board.ClearBoardForTesting();
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    board.SetTileForTesting(x, y, ColorType.Gold);
            board.ReevaluateGameOverForTesting();
            Assert.IsTrue(board.IsGameOver);

            // Replace two distant tiles with mixable Yellow+Blue (neither mixes with Gold) and shuffle
            board.SetTileForTesting(0, 0, ColorType.Yellow);
            board.SetTileForTesting(3, 3, ColorType.Blue);
            board.ReevaluateGameOverForTesting();
            Assert.IsTrue(board.IsGameOver);

            board.ShuffleBoard();
            Assert.IsFalse(board.IsGameOver);
            Assert.IsTrue(board.HasAnyValidMoves());
        }

        [Test]
        public void Swipe_TracksHighestColorAndBestComboAcrossUndo()
        {
            var board = new BoardModel(4, 4, seed: 12);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(1, 0, ColorType.Yellow); // -> Orange
            board.SetTileForTesting(0, 1, ColorType.Yellow);
            board.SetTileForTesting(1, 1, ColorType.Blue);   // -> Green (combo x2)

            var res = board.Swipe(SwipeDirection.Left);
            Assert.IsTrue(res.Moved);
            Assert.AreEqual(2, res.ComboMultiplier);
            Assert.AreEqual(2, board.BestComboInRun);
            Assert.IsTrue(board.HighestColorReached == ColorType.Orange || board.HighestColorReached == ColorType.Green);

            Assert.IsTrue(board.Undo());
            Assert.AreEqual(0, board.BestComboInRun);
            Assert.AreEqual(ColorType.Blue, board.HighestColorReached);
        }

        [Test]
        public void FindBestHintSwipe_PrefersMergeDirection()
        {
            var board = new BoardModel(4, 4, seed: 9);
            board.ClearBoardForTesting();
            board.SetTileForTesting(0, 0, ColorType.Red);
            board.SetTileForTesting(2, 0, ColorType.Yellow); // Left or Right merges!

            bool found = board.FindBestHintSwipe(out SwipeDirection bestDir);
            Assert.IsTrue(found);
            Assert.IsTrue(bestDir == SwipeDirection.Left || bestDir == SwipeDirection.Right);
        }
    }
}

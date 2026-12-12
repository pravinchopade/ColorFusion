using System;
using System.Collections.Generic;
using ColorFusion.Core;

namespace ColorFusion.Gameplay
{
    public readonly struct TileMoveRecord
    {
        public TileModel Tile { get; }
        public GridPosition From { get; }
        public GridPosition To { get; }

        public TileMoveRecord(TileModel tile, GridPosition from, GridPosition to)
        {
            Tile = tile;
            From = from;
            To = to;
        }
    }

    public readonly struct MergeRecord
    {
        public TileModel TargetTile { get; }
        public TileModel ConsumedTile { get; }
        public GridPosition ConsumedFrom { get; }
        public GridPosition TargetPosition { get; }
        public ColorType ResultColor { get; }
        public int BasePoints { get; }

        public MergeRecord(
            TileModel targetTile,
            TileModel consumedTile,
            GridPosition consumedFrom,
            GridPosition targetPosition,
            ColorType resultColor,
            int basePoints)
        {
            TargetTile = targetTile;
            ConsumedTile = consumedTile;
            ConsumedFrom = consumedFrom;
            TargetPosition = targetPosition;
            ResultColor = resultColor;
            BasePoints = basePoints;
        }
    }

    public class SupernovaRecord
    {
        public GridPosition Center { get; }
        public List<TileModel> ClearedTiles { get; } = new List<TileModel>();
        public int BonusPoints { get; set; }

        public SupernovaRecord(GridPosition center)
        {
            Center = center;
        }
    }

    public class SwipeResult
    {
        public bool Moved { get; set; }
        public SwipeDirection Direction { get; set; }
        public List<TileMoveRecord> Moves { get; } = new List<TileMoveRecord>();
        public List<MergeRecord> Merges { get; } = new List<MergeRecord>();
        public List<SupernovaRecord> Supernovas { get; } = new List<SupernovaRecord>();
        public TileModel SpawnedTile { get; set; }
        public int MergeCount => Merges.Count;
        public int ComboMultiplier { get; set; } = 1;
        public int PointsEarned { get; set; }
        public int TotalScore { get; set; }
        public bool IsGameOver { get; set; }
    }

    public readonly struct SwipePreviewInfo
    {
        public bool Moved { get; }
        public int MergeCount { get; }
        public int ComboMultiplier { get; }
        public ColorType HighestResultColor { get; }

        public SwipePreviewInfo(bool moved, int mergeCount, ColorType highestResultColor)
        {
            Moved = moved;
            MergeCount = mergeCount;
            ComboMultiplier = mergeCount >= 2 ? mergeCount : 1;
            HighestResultColor = highestResultColor;
        }
    }

    public readonly struct BoardSnapshot
    {
        public ColorType[,] Colors { get; }
        public int TotalScore { get; }
        public ColorType NextTileColor { get; }
        public int BleachRemaining { get; }
        public bool ConsumedMove { get; }
        public ColorType HighestColorReached { get; }
        public int BestComboInRun { get; }

        public BoardSnapshot(
            int width,
            int height,
            TileModel[,] grid,
            int totalScore,
            ColorType nextTileColor,
            int bleachRemaining,
            bool consumedMove,
            ColorType highestColorReached = ColorType.None,
            int bestComboInRun = 0)
        {
            Colors = new ColorType[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Colors[x, y] = grid[x, y] != null ? grid[x, y].Color : ColorType.None;
                }
            }
            TotalScore = totalScore;
            NextTileColor = nextTileColor;
            BleachRemaining = bleachRemaining;
            ConsumedMove = consumedMove;
            HighestColorReached = highestColorReached;
            BestComboInRun = bestComboInRun;
        }
    }

    /// <summary>
    /// Pure C# 4x4 grid engine for Color Fusion.
    /// Completely decoupled from Unity MonoBehaviours for deterministic unit testing.
    /// </summary>
    public class BoardModel
    {
        public const int DefaultSize = 4;
        public const int DefaultBleachUses = 3;
        public const int SupernovaNeighborBonus = 40;

        public int Width { get; }
        public int Height { get; }
        public int TotalScore { get; private set; }
        public ColorType HighestColorReached { get; private set; }
        public int BestComboInRun { get; private set; }
        public bool IsGameOver { get; private set; }
        public ColorType NextTileColor { get; private set; }
        public int BleachRemaining { get; private set; }
        public bool CanUndo => _undoStack.Count > 0;

        /// <summary>
        /// Non-mutating preview of a swipe: returns whether any tile would move/merge
        /// and populates mergingTileIds with the IDs of tiles involved in a merge.
        /// </summary>
        public bool PreviewSwipe(SwipeDirection direction, HashSet<int> mergingTileIds, out int mergeCount)
        {
            bool moved = PreviewSwipe(direction, mergingTileIds, out SwipePreviewInfo info);
            mergeCount = info.MergeCount;
            return moved;
        }

        public bool PreviewSwipe(SwipeDirection direction, HashSet<int> mergingTileIds, out SwipePreviewInfo preview)
        {
            mergingTileIds?.Clear();
            if (IsGameOver)
            {
                preview = default;
                return false;
            }

            bool anyChanged = false;
            int mergeCount = 0;
            ColorType highestResult = ColorType.None;
            int lineCount = GetLineCount(direction);
            int len = GetLineLength(direction);
            var line = new TileModel[len];

            for (int lineIdx = 0; lineIdx < lineCount; lineIdx++)
            {
                for (int i = 0; i < len; i++)
                {
                    var pos = GetLineCoord(direction, lineIdx, i);
                    line[i] = _grid[pos.X, pos.Y];
                }

                int targetIdx = 0;
                bool lastMerged = false;

                for (int i = 0; i < len; i++)
                {
                    TileModel current = line[i];
                    if (current == null) continue;

                    if (targetIdx > 0 &&
                        !lastMerged &&
                        line[targetIdx - 1] != null &&
                        ColorMixingMatrix.TryMix(line[targetIdx - 1].Color, current.Color, out ColorType mergedColor))
                    {
                        mergingTileIds?.Add(line[targetIdx - 1].Id);
                        mergingTileIds?.Add(current.Id);
                        mergeCount++;
                        if (IsHigherColor(mergedColor, highestResult))
                        {
                            highestResult = mergedColor;
                        }
                        line[i] = null;
                        lastMerged = true;
                        anyChanged = true;
                    }
                    else
                    {
                        if (targetIdx != i)
                        {
                            line[targetIdx] = current;
                            line[i] = null;
                            anyChanged = true;
                        }
                        targetIdx++;
                        lastMerged = false;
                    }
                }
            }

            preview = new SwipePreviewInfo(anyChanged, mergeCount, highestResult);
            return anyChanged;
        }

        private readonly TileModel[,] _grid;
        private Random _random;
        private readonly Stack<BoardSnapshot> _undoStack = new Stack<BoardSnapshot>();
        private int _nextTileId = 1;

        public event Action<int> OnScoreChanged;
        public event Action<ColorType> OnNextTileChanged;
        public event Action<int> OnBleachChanged;
        public event Action OnBoardRestored;
        public event Action OnGameOver;

        public BoardModel(int width = DefaultSize, int height = DefaultSize, int? seed = null)
        {
            Width = width;
            Height = height;
            _grid = new TileModel[width, height];
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            NextTileColor = RollPrimaryColor();
            BleachRemaining = DefaultBleachUses;
        }

        public TileModel GetTile(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return null;
            return _grid[x, y];
        }

        public TileModel GetTile(GridPosition pos) => GetTile(pos.X, pos.Y);

        public void InitializeBoard(int? seed = null)
        {
            if (seed.HasValue)
            {
                _random = new Random(seed.Value);
            }
            ClearGridInternal();
            TotalScore = 0;
            IsGameOver = false;
            BleachRemaining = DefaultBleachUses;
            _undoStack.Clear();

            // Spawn 2 initial Primary tiles
            SpawnRandomPrimaryTile(RollPrimaryColor());
            SpawnRandomPrimaryTile(RollPrimaryColor());
            NextTileColor = RollPrimaryColor();
            HighestColorReached = ComputeMaxColor();
            BestComboInRun = 0;

            OnScoreChanged?.Invoke(TotalScore);
            OnNextTileChanged?.Invoke(NextTileColor);
            OnBleachChanged?.Invoke(BleachRemaining);
            OnBoardRestored?.Invoke();
        }

        /// <summary>
        /// Executes a swipe in the given direction.
        /// If at least one tile moved or merged, spawns NextTileColor in a random empty cell,
        /// rolls a new NextTileColor, updates score/combo, and checks Game Over.
        /// </summary>
        public SwipeResult Swipe(SwipeDirection direction)
        {
            var result = new SwipeResult { Direction = direction, TotalScore = TotalScore, IsGameOver = IsGameOver };
            if (IsGameOver) return result;

            var preMoveSnapshot = CaptureSnapshot(consumedMove: true);
            bool anyChanged = false;
            var pendingSupernovas = new List<GridPosition>();

            // Process 4 lines along the swipe axis
            for (int lineIdx = 0; lineIdx < GetLineCount(direction); lineIdx++)
            {
                if (ProcessLine(direction, lineIdx, result, pendingSupernovas))
                {
                    anyChanged = true;
                }
            }

            if (!anyChanged)
            {
                return result;
            }

            // Detonate any Supernovas (Prism + Prism) after all slides settle
            int supernovaExtraBonus = 0;
            foreach (var center in pendingSupernovas)
            {
                var sn = new SupernovaRecord(center);
                int clearedNeighbors = 0;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int nx = center.X + dx;
                        int ny = center.Y + dy;
                        if (nx < 0 || nx >= Width || ny < 0 || ny >= Height) continue;

                        var victim = _grid[nx, ny];
                        if (victim != null)
                        {
                            sn.ClearedTiles.Add(victim);
                            _grid[nx, ny] = null;
                            if (!(nx == center.X && ny == center.Y))
                            {
                                clearedNeighbors++;
                            }
                        }
                    }
                }

                sn.BonusPoints = clearedNeighbors * SupernovaNeighborBonus;
                supernovaExtraBonus += sn.BonusPoints;
                result.Supernovas.Add(sn);
            }

            // Push undo snapshot only for valid moves
            _undoStack.Push(preMoveSnapshot);

            // Compute score with Combo Multiplier (x2, x3, ...)
            int basePointsSum = 0;
            foreach (var merge in result.Merges)
            {
                basePointsSum += merge.BasePoints;
                if (IsHigherColor(merge.ResultColor, HighestColorReached))
                {
                    HighestColorReached = merge.ResultColor;
                }
            }
            basePointsSum += supernovaExtraBonus;

            int comboMultiplier = result.MergeCount >= 2 ? result.MergeCount : 1;
            if (result.MergeCount > 0 && comboMultiplier > BestComboInRun)
            {
                BestComboInRun = comboMultiplier;
            }
            int pointsEarned = basePointsSum * comboMultiplier;

            result.Moved = true;
            result.ComboMultiplier = comboMultiplier;
            result.PointsEarned = pointsEarned;

            if (pointsEarned > 0)
            {
                TotalScore += pointsEarned;
                OnScoreChanged?.Invoke(TotalScore);
            }
            result.TotalScore = TotalScore;

            // Spawn NextTileColor in a random empty cell
            result.SpawnedTile = SpawnRandomPrimaryTile(NextTileColor);
            NextTileColor = RollPrimaryColor();
            OnNextTileChanged?.Invoke(NextTileColor);

            // Check Game Over
            IsGameOver = !HasAnyValidMoves();
            result.IsGameOver = IsGameOver;
            if (IsGameOver)
            {
                OnGameOver?.Invoke();
            }

            return result;
        }

        private int GetLineCount(SwipeDirection direction)
        {
            return (direction == SwipeDirection.Left || direction == SwipeDirection.Right) ? Height : Width;
        }

        private int GetLineLength(SwipeDirection direction)
        {
            return (direction == SwipeDirection.Left || direction == SwipeDirection.Right) ? Width : Height;
        }

        private GridPosition GetLineCoord(SwipeDirection direction, int lineIdx, int step)
        {
            switch (direction)
            {
                case SwipeDirection.Left:
                    return new GridPosition(step, lineIdx);
                case SwipeDirection.Right:
                    return new GridPosition(Width - 1 - step, lineIdx);
                case SwipeDirection.Down:
                    return new GridPosition(lineIdx, step);
                case SwipeDirection.Up:
                    return new GridPosition(lineIdx, Height - 1 - step);
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        private bool ProcessLine(
            SwipeDirection direction,
            int lineIdx,
            SwipeResult result,
            List<GridPosition> pendingSupernovas)
        {
            int len = GetLineLength(direction);
            var line = new TileModel[len];
            for (int i = 0; i < len; i++)
            {
                var pos = GetLineCoord(direction, lineIdx, i);
                line[i] = _grid[pos.X, pos.Y];
            }

            bool changed = false;
            int targetIdx = 0;
            bool lastMerged = false;

            for (int i = 0; i < len; i++)
            {
                TileModel current = line[i];
                if (current == null) continue;

                GridPosition fromPos = current.Position;

                if (targetIdx > 0 &&
                    !lastMerged &&
                    line[targetIdx - 1] != null &&
                    ColorMixingMatrix.TryMix(line[targetIdx - 1].Color, current.Color, out ColorType mergedColor))
                {
                    // Merge current into line[targetIdx - 1]
                    TileModel targetTile = line[targetIdx - 1];
                    GridPosition targetPos = GetLineCoord(direction, lineIdx, targetIdx - 1);

                    line[i] = null;
                    lastMerged = true;
                    changed = true;

                    int basePts = ColorMixingMatrix.GetBasePoints(mergedColor);

                    if (mergedColor == ColorType.Supernova)
                    {
                        // Keep targetTile on grid temporarily until end of swipe so nothing else merges into it,
                        // and mark its position for 3x3 detonation.
                        targetTile.Color = ColorType.Supernova;
                        pendingSupernovas.Add(targetPos);
                    }
                    else
                    {
                        targetTile.Color = mergedColor;
                    }

                    result.Merges.Add(new MergeRecord(
                        targetTile,
                        current,
                        fromPos,
                        targetPos,
                        mergedColor,
                        basePts));
                }
                else
                {
                    GridPosition destPos = GetLineCoord(direction, lineIdx, targetIdx);
                    if (targetIdx != i)
                    {
                        line[targetIdx] = current;
                        line[i] = null;
                        current.Position = destPos;
                        result.Moves.Add(new TileMoveRecord(current, fromPos, destPos));
                        changed = true;
                    }
                    targetIdx++;
                    lastMerged = false;
                }
            }

            // Write line back to grid
            for (int i = 0; i < len; i++)
            {
                var pos = GetLineCoord(direction, lineIdx, i);
                _grid[pos.X, pos.Y] = line[i];
                if (line[i] != null)
                {
                    line[i].Position = pos;
                }
            }

            return changed;
        }

        public bool Undo() => Undo(out _);

        public bool Undo(out bool consumedMove)
        {
            consumedMove = false;
            if (_undoStack.Count == 0) return false;

            var snapshot = _undoStack.Pop();
            consumedMove = snapshot.ConsumedMove;
            ClearGridInternal();

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    ColorType c = snapshot.Colors[x, y];
                    if (c != ColorType.None)
                    {
                        _grid[x, y] = new TileModel(_nextTileId++, c, new GridPosition(x, y));
                    }
                }
            }

            TotalScore = snapshot.TotalScore;
            NextTileColor = snapshot.NextTileColor;
            BleachRemaining = snapshot.BleachRemaining;
            BestComboInRun = snapshot.BestComboInRun;
            ColorType maxOnGrid = ComputeMaxColor();
            HighestColorReached = IsHigherColor(snapshot.HighestColorReached, maxOnGrid)
                ? snapshot.HighestColorReached
                : maxOnGrid;
            IsGameOver = !HasAnyValidMoves();

            OnScoreChanged?.Invoke(TotalScore);
            OnNextTileChanged?.Invoke(NextTileColor);
            OnBleachChanged?.Invoke(BleachRemaining);
            OnBoardRestored?.Invoke();
            return true;
        }

        /// <summary>
        /// Uses the Bleach/Eraser power-up to remove a single tile from the board.
        /// </summary>
        public bool UseBleach(GridPosition pos, bool consumeModelCount = true)
        {
            if (IsGameOver || (consumeModelCount && BleachRemaining <= 0)) return false;
            if (!pos.IsWithinBounds(Width, Height)) return false;
            if (_grid[pos.X, pos.Y] == null) return false;

            _undoStack.Push(CaptureSnapshot(consumedMove: false));
            _grid[pos.X, pos.Y] = null;
            if (consumeModelCount)
            {
                BleachRemaining--;
                OnBleachChanged?.Invoke(BleachRemaining);
            }
            IsGameOver = false;
            return true;
        }

        public int[] ExportFlatGridColors()
        {
            var flat = new int[Width * Height];
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    flat[y * Width + x] = _grid[x, y] != null ? (int)_grid[x, y].Color : (int)ColorType.None;
                }
            }
            return flat;
        }

        public bool TryRestoreState(int width, int height, int[] flatColors, int totalScore, ColorType nextTileColor, int bleachRemaining)
        {
            if (width != Width || height != Height) return false;
            if (flatColors == null || flatColors.Length != Width * Height) return false;
            if (totalScore < 0 || bleachRemaining < 0) return false;
            if (!Enum.IsDefined(typeof(ColorType), nextTileColor) || nextTileColor == ColorType.None) return false;

            for (int i = 0; i < flatColors.Length; i++)
            {
                if (!Enum.IsDefined(typeof(ColorType), flatColors[i])) return false;
            }

            ClearGridInternal();
            _undoStack.Clear();

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var color = (ColorType)flatColors[y * Width + x];
                    if (color != ColorType.None)
                    {
                        _grid[x, y] = new TileModel(_nextTileId++, color, new GridPosition(x, y));
                    }
                }
            }

            TotalScore = totalScore;
            NextTileColor = nextTileColor;
            BleachRemaining = bleachRemaining;
            HighestColorReached = ComputeMaxColor();
            BestComboInRun = 0;
            IsGameOver = !HasAnyValidMoves();

            OnScoreChanged?.Invoke(TotalScore);
            OnNextTileChanged?.Invoke(NextTileColor);
            OnBleachChanged?.Invoke(BleachRemaining);
            OnBoardRestored?.Invoke();
            if (IsGameOver) OnGameOver?.Invoke();
            return true;
        }

        public void GrantBonusBleach(int amount)
        {
            if (amount <= 0) return;
            BleachRemaining += amount;
            OnBleachChanged?.Invoke(BleachRemaining);
        }

        public bool HasAnyValidMoves()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    TileModel tile = _grid[x, y];
                    if (tile == null) return true;

                    if (x + 1 < Width)
                    {
                        TileModel right = _grid[x + 1, y];
                        if (right == null || ColorMixingMatrix.CanMix(tile.Color, right.Color))
                            return true;
                    }

                    if (y + 1 < Height)
                    {
                        TileModel up = _grid[x, y + 1];
                        if (up == null || ColorMixingMatrix.CanMix(tile.Color, up.Color))
                            return true;
                    }
                }
            }

            return false;
        }

        public int GetTileCount()
        {
            int count = 0;
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (_grid[x, y] != null) count++;
                }
            }
            return count;
        }

        public List<GridPosition> GetEmptyCells()
        {
            var empty = new List<GridPosition>();
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (_grid[x, y] == null)
                    {
                        empty.Add(new GridPosition(x, y));
                    }
                }
            }
            return empty;
        }

        private TileModel SpawnRandomPrimaryTile(ColorType color)
        {
            var empty = GetEmptyCells();
            if (empty.Count == 0) return null;

            GridPosition pos = empty[_random.Next(empty.Count)];
            var tile = new TileModel(_nextTileId++, color, pos);
            _grid[pos.X, pos.Y] = tile;
            return tile;
        }

        public List<TileModel> EnsureMinimumTiles(int minCount = 2)
        {
            var spawned = new List<TileModel>();
            while (GetTileCount() < minCount)
            {
                ColorType color = NextTileColor != ColorType.None && spawned.Count == 0
                    ? NextTileColor
                    : RollPrimaryColor();
                TileModel tile = SpawnRandomPrimaryTile(color);
                if (tile == null) break;
                if (spawned.Count == 0)
                {
                    NextTileColor = RollPrimaryColor();
                    OnNextTileChanged?.Invoke(NextTileColor);
                }
                spawned.Add(tile);
            }

            if (spawned.Count > 0) IsGameOver = false;
            return spawned;
        }

        private ColorType RollPrimaryColor()
        {
            var primaries = ColorMixingMatrix.PrimaryColors;
            return primaries[_random.Next(primaries.Length)];
        }

        private BoardSnapshot CaptureSnapshot(bool consumedMove)
        {
            return new BoardSnapshot(Width, Height, _grid, TotalScore, NextTileColor, BleachRemaining, consumedMove, HighestColorReached, BestComboInRun);
        }

        /// <summary>
        /// Shuffles all tiles currently on the board across all cells, guaranteeing at least one valid move
        /// when possible (and preferring a layout with an immediate merge).
        /// </summary>
        public List<TileModel> ShuffleBoard()
        {
            var tiles = new List<TileModel>(Width * Height);
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (_grid[x, y] != null) tiles.Add(_grid[x, y]);
                }
            }

            if (tiles.Count == 0) return tiles;

            _undoStack.Push(CaptureSnapshot(consumedMove: false));

            var slots = new List<GridPosition>(Width * Height);
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    slots.Add(new GridPosition(x, y));
                }
            }

            bool placedWithMerge = false;
            bool placedPlayable = false;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                for (int i = slots.Count - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    (slots[i], slots[j]) = (slots[j], slots[i]);
                }

                ClearGridInternal();
                for (int i = 0; i < tiles.Count; i++)
                {
                    GridPosition pos = slots[i];
                    tiles[i].Position = pos;
                    _grid[pos.X, pos.Y] = tiles[i];
                }

                IsGameOver = false;
                if (FindBestHintSwipe(out SwipeDirection bestDir) && PreviewSwipe(bestDir, null, out SwipePreviewInfo hintInfo) && hintInfo.MergeCount > 0)
                {
                    placedWithMerge = true;
                    placedPlayable = true;
                    break;
                }
                if (HasAnyValidMoves()) placedPlayable = true;
            }

            if (!placedWithMerge && tiles.Count >= 2)
            {
                // Ensure two mixable tiles are adjacent when possible
                bool fixedMerge = false;
                for (int i = 0; i < tiles.Count && !fixedMerge; i++)
                {
                    for (int j = i + 1; j < tiles.Count; j++)
                    {
                        if (ColorMixingMatrix.CanMix(tiles[i].Color, tiles[j].Color))
                        {
                            GridPosition aPos = new GridPosition(0, 0);
                            GridPosition bPos = new GridPosition(1, 0);
                            SwapGridCells(tiles[i].Position, aPos);
                            SwapGridCells(tiles[j].Position, bPos);
                            fixedMerge = true;
                            break;
                        }
                    }
                }
                if (fixedMerge) placedPlayable = true;
            }

            if (!placedPlayable && !HasAnyValidMoves())
            {
                IsGameOver = true;
            }

            IsGameOver = !HasAnyValidMoves();
            OnBoardRestored?.Invoke();
            return tiles;
        }

        private void SwapGridCells(GridPosition a, GridPosition b)
        {
            if (a == b) return;
            TileModel tileA = _grid[a.X, a.Y];
            TileModel tileB = _grid[b.X, b.Y];
            _grid[a.X, a.Y] = tileB;
            _grid[b.X, b.Y] = tileA;
            if (tileA != null) tileA.Position = b;
            if (tileB != null) tileB.Position = a;
        }

        /// <summary>
        /// Evaluates all 4 swipe directions without mutating the board and returns the best hint direction.
        /// Prefers directions with higher resulting color tier, then higher merge count.
        /// </summary>
        public bool FindBestHintSwipe(out SwipeDirection bestDirection)
        {
            bestDirection = SwipeDirection.Left;
            if (IsGameOver) return false;

            bool foundAny = false;
            int bestScore = -1;
            SwipeDirection[] dirs = { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

            foreach (SwipeDirection dir in dirs)
            {
                if (!PreviewSwipe(dir, null, out SwipePreviewInfo info) || !info.Moved) continue;

                int rank = (int)ColorMixingMatrix.GetTier(info.HighestResultColor) * 100 + info.MergeCount * 10 + 1;
                if (!foundAny || rank > bestScore)
                {
                    foundAny = true;
                    bestScore = rank;
                    bestDirection = dir;
                }
            }

            return foundAny;
        }

        private ColorType ComputeMaxColor()
        {
            ColorType max = ColorType.None;
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (_grid[x, y] != null && IsHigherColor(_grid[x, y].Color, max))
                    {
                        max = _grid[x, y].Color;
                    }
                }
            }
            return max;
        }

        public static bool IsHigherColor(ColorType candidate, ColorType current)
        {
            if (candidate == ColorType.None) return false;
            if (current == ColorType.None) return true;
            ColorTier candTier = ColorMixingMatrix.GetTier(candidate);
            ColorTier currTier = ColorMixingMatrix.GetTier(current);
            if (candTier != currTier) return candTier > currTier;
            return (int)candidate > (int)current;
        }

        private void ClearGridInternal()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    _grid[x, y] = null;
                }
            }
        }

        // --- Testing Helpers ---
        public void ClearBoardForTesting()
        {
            ClearGridInternal();
            TotalScore = 0;
            HighestColorReached = ColorType.None;
            BestComboInRun = 0;
            IsGameOver = false;
            BleachRemaining = DefaultBleachUses;
            _undoStack.Clear();
        }

        public TileModel SetTileForTesting(int x, int y, ColorType color)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                throw new ArgumentOutOfRangeException();

            if (color == ColorType.None)
            {
                _grid[x, y] = null;
                return null;
            }

            var tile = new TileModel(_nextTileId++, color, new GridPosition(x, y));
            _grid[x, y] = tile;
            return tile;
        }

        public void SetNextTileColorForTesting(ColorType color)
        {
            NextTileColor = color;
        }

        public void ReevaluateGameOverForTesting()
        {
            IsGameOver = !HasAnyValidMoves();
        }
    }
}

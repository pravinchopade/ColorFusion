using System;

namespace ColorFusion.Core
{
    /// <summary>
    /// Immutable 2D integer coordinate on the Color Fusion board.
    /// (0, 0) is bottom-left; X increases right, Y increases up.
    /// </summary>
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Y { get; }

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool IsWithinBounds(int width, int height)
        {
            return X >= 0 && X < width && Y >= 0 && Y < height;
        }

        public bool Equals(GridPosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);

        public static bool operator ==(GridPosition left, GridPosition right) => left.Equals(right);
        public static bool operator !=(GridPosition left, GridPosition right) => !left.Equals(right);

        public override string ToString() => $"({X}, {Y})";
    }
}

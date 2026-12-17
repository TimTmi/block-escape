using System;

namespace BlockEscape.Core
{
    /// <summary>A tile coordinate on the board. x grows right, y grows up.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Neighbor(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return new Cell(X, Y + 1);
                case Direction.Down: return new Cell(X, Y - 1);
                case Direction.Left: return new Cell(X - 1, Y);
                case Direction.Right: return new Cell(X + 1, Y);
                default: throw new ArgumentOutOfRangeException(nameof(direction), direction, null);
            }
        }

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }
}

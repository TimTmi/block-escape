using System;

namespace BlockEscape.Core
{
    /// <summary>
    /// A point on the board in sub-tile units. Integer units keep collision exact and
    /// tests reproducible; presentation converts to and from world coordinates.
    /// </summary>
    public readonly struct Position : IEquatable<Position>
    {
        public const int UnitsPerTile = 1000;

        public readonly int X;
        public readonly int Y;

        public Position(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static Position FromCell(Cell cell) => new Position(cell.X * UnitsPerTile, cell.Y * UnitsPerTile);

        public bool IsTileAligned => X % UnitsPerTile == 0 && Y % UnitsPerTile == 0;

        /// <summary>The tile at this position. Only defined when the position is tile-aligned.</summary>
        public Cell ToCell()
        {
            if (!IsTileAligned)
                throw new InvalidOperationException($"Position {this} is not tile-aligned.");
            return new Cell(X / UnitsPerTile, Y / UnitsPerTile);
        }

        public bool Equals(Position other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Position other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(Position a, Position b) => a.Equals(b);
        public static bool operator !=(Position a, Position b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }
}

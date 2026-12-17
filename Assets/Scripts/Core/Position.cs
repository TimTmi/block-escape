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

        /// <summary>The nearest tile. Halfway points round up (towards +x and +y).</summary>
        public Cell NearestCell() =>
            new Cell(TileFloor(X + UnitsPerTile / 2), TileFloor(Y + UnitsPerTile / 2));

        /// <summary>The tile index containing this coordinate, rounding down for negatives too.</summary>
        public static int TileFloor(int units)
        {
            int tile = units / UnitsPerTile;
            return units % UnitsPerTile < 0 ? tile - 1 : tile;
        }

        public bool Equals(Position other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Position other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(Position a, Position b) => a.Equals(b);
        public static bool operator !=(Position a, Position b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }
}

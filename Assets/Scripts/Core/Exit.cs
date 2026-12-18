using System;
using System.Collections.Generic;

namespace BlockEscape.Core
{
    /// <summary>
    /// An opening along a straight run of board-edge tile sides. Side is the direction a
    /// block leaves through. The run starts at Start and extends along +x for Up/Down
    /// exits and along +y for Left/Right exits. A locked exit (RequiredUnits above 0) acts as
    /// wall until that many units are freed.
    /// </summary>
    public sealed class Exit
    {
        public Exit(Cell start, Direction side, int length, ColorId color, int requiredUnits = 0)
        {
            if (length < 1)
                throw new ArgumentOutOfRangeException(nameof(length), "Exit length must be at least 1.");
            Start = start;
            Side = side;
            Length = length;
            Color = color;
            RequiredUnits = requiredUnits;
        }

        public Cell Start { get; }
        public Direction Side { get; }
        public int Length { get; }
        public ColorId Color { get; }

        /// <summary>Freed units needed before blocks can leave through it; 0 for an exit that is never locked.</summary>
        public int RequiredUnits { get; }

        /// <summary>The tiles whose Side edge forms the opening.</summary>
        public IEnumerable<Cell> Cells
        {
            get
            {
                bool alongX = Side == Direction.Up || Side == Direction.Down;
                for (int i = 0; i < Length; i++)
                    yield return alongX ? new Cell(Start.X + i, Start.Y) : new Cell(Start.X, Start.Y + i);
            }
        }

        /// <summary>
        /// How many tiles past the opening a tile lies, counted along Side: 0 for the exit's
        /// own row of tiles, 1 for the row just outside it, negative further inside.
        /// </summary>
        public int DistancePast(Cell cell)
        {
            return Side switch
            {
                Direction.Up => cell.Y - Start.Y,
                Direction.Down => Start.Y - cell.Y,
                Direction.Right => cell.X - Start.X,
                Direction.Left => Start.X - cell.X,
                _ => throw new InvalidOperationException($"Unknown side {Side}."),
            };
        }

        /// <summary>Whether a tile lies across the opening's width, at any distance.</summary>
        public bool Spans(Cell cell)
        {
            bool alongX = Side == Direction.Up || Side == Direction.Down;
            int offset = alongX ? cell.X - Start.X : cell.Y - Start.Y;
            return offset >= 0 && offset < Length;
        }
    }
}

using System;
using System.Collections.Generic;

namespace BlockEscape.Core
{
    /// <summary>
    /// An opening along a straight run of board-edge tile sides. Side is the direction a
    /// block leaves through. The run starts at Start and extends along +x for Up/Down
    /// exits and along +y for Left/Right exits.
    /// </summary>
    public sealed class Exit
    {
        public Exit(Cell start, Direction side, int length, ColorId color)
        {
            if (length < 1)
                throw new ArgumentOutOfRangeException(nameof(length), "Exit length must be at least 1.");
            Start = start;
            Side = side;
            Length = length;
            Color = color;
        }

        public Cell Start { get; }
        public Direction Side { get; }
        public int Length { get; }
        public ColorId Color { get; }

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
    }
}

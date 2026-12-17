using System;
using System.Collections.Generic;
using System.Linq;

namespace BlockEscape.Core
{
    /// <summary>
    /// The cells a block covers, relative to its origin. Cells are normalized so the
    /// lowest x and lowest y are both 0.
    /// </summary>
    public sealed class BlockShape
    {
        private readonly Cell[] _cells;

        public BlockShape(IEnumerable<Cell> cells)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            var distinct = cells.Distinct().ToList();
            if (distinct.Count == 0)
                throw new ArgumentException("A block shape needs at least one cell.", nameof(cells));

            var min = new Cell(distinct.Min(c => c.X), distinct.Min(c => c.Y));
            _cells = distinct.Select(c => new Cell(c.X - min.X, c.Y - min.Y)).ToArray();
            Width = _cells.Max(c => c.X) + 1;
            Height = _cells.Max(c => c.Y) + 1;
        }

        public static BlockShape Rectangle(int width, int height)
        {
            if (width < 1 || height < 1)
                throw new ArgumentOutOfRangeException(width < 1 ? nameof(width) : nameof(height), "Rectangle sides must be at least 1.");

            var cells = new List<Cell>(width * height);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    cells.Add(new Cell(x, y));
            return new BlockShape(cells);
        }

        public IReadOnlyList<Cell> Cells => _cells;
        public int Width { get; }
        public int Height { get; }

        public IEnumerable<Cell> CellsAt(Cell origin) => _cells.Select(c => origin + c);
    }
}

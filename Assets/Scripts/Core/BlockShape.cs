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

        /// <summary>
        /// Each side of a block's body sits this far inside its tiles: a 1x1 body is 900 x 900
        /// units of a 1000-unit tile. The wiggle room lets a block slightly off a tile line
        /// still pass a gap; occupancy and snapping stay whole-tile.
        /// </summary>
        public const int BodyInset = Position.UnitsPerTile / 20;

        /// <summary>
        /// Every tile the block body overlaps with its origin at a sub-tile position. Touching
        /// an edge is not overlap. Equals CellsAt when the position is aligned. Each cell's body
        /// is its tile shrunk by inset on every side (BodyInset by default): against
        /// whole-tile obstacles that collides exactly like the whole shape shrunk at its
        /// outline, because no tile fits in the seams between cells. Another block's body is
        /// inset too, so body against body is checked with twice the inset against its tiles.
        /// </summary>
        public IEnumerable<Cell> TilesUnder(Position position, int inset = BodyInset)
        {
            const int u = Position.UnitsPerTile;
            var tiles = new HashSet<Cell>();
            foreach (var cell in _cells)
            {
                int left = position.X + cell.X * u + inset;
                int bottom = position.Y + cell.Y * u + inset;
                int right = left + u - 2 * inset;
                int top = bottom + u - 2 * inset;
                for (int x = Position.TileFloor(left); x <= Position.TileFloor(right - 1); x++)
                    for (int y = Position.TileFloor(bottom); y <= Position.TileFloor(top - 1); y++)
                        tiles.Add(new Cell(x, y));
            }
            return tiles;
        }
    }
}

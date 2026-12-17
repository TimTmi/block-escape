using System;
using System.Collections.Generic;

namespace BlockEscape.Core
{
    /// <summary>
    /// Reads cells from text rows. '#' is solid and '.' is open in both grids: on a board
    /// solid means not playable (wall or outside), in a shape it means a block cell.
    /// A space counts as empty. The first row is the top of the grid: row r of n
    /// becomes y = n - 1 - r, and column c becomes x = c.
    /// </summary>
    public static class GridText
    {
        public const char Solid = '#';
        public const char Open = '.';

        /// <summary>Board layout: open cells are playable tiles.</summary>
        public static Board ParseBoard(IReadOnlyList<string> rows) => new Board(ParseCells(rows, keep: Open, skip: Solid));

        /// <summary>Block shape: solid cells belong to the block.</summary>
        public static BlockShape ParseShape(IReadOnlyList<string> rows) => new BlockShape(ParseCells(rows, keep: Solid, skip: Open));

        private static List<Cell> ParseCells(IReadOnlyList<string> rows, char keep, char skip)
        {
            if (rows == null)
                throw new ArgumentNullException(nameof(rows));

            var cells = new List<Cell>();
            for (int r = 0; r < rows.Count; r++)
            {
                string row = rows[r] ?? "";
                int y = rows.Count - 1 - r;
                for (int x = 0; x < row.Length; x++)
                {
                    char c = row[x];
                    if (c == keep)
                        cells.Add(new Cell(x, y));
                    else if (c != skip && c != ' ')
                        throw new FormatException($"Unexpected character '{c}' at row {r}, column {x}. Expected '{Solid}', '{Open}' or ' '.");
                }
            }
            return cells;
        }
    }
}

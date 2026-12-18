using System;
using System.Collections.Generic;
using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// A level as edited in the Inspector. Grids are text rows read by GridText: the first
    /// row is the top, and tile (0, 0) is the first column of the last row. ToDefinition
    /// converts the asset to the core LevelDefinition; the core validates the rules.
    /// </summary>
    [CreateAssetMenu(menuName = "Block Escape/Level", fileName = "Level")]
    public sealed class LevelAsset : ScriptableObject
    {
        [Serializable]
        private sealed class BlockEntry
        {
            [Tooltip("The block's color; for a layered block, its outer layer's.")]
            [SerializeField] internal BlockColor _color;

            [Tooltip("Leave empty for a single-layer block. Set, the block is layered: its outer layer (Color) comes off through an exit of that color, leaving a block of this color in place.")]
            [SerializeField] internal BlockColor _innerColor;

            [Tooltip("'#' marks the block's cells, '.' or ' ' an empty spot.")]
            [SerializeField, TextArea(1, 8)] internal string _shape = "#";

            [Tooltip("Tile of the bottom-left corner of the shape's bounding box.")]
            [SerializeField] internal Vector2Int _origin;

            [Tooltip("0 for a free block. Above 0, the block is locked, its color hidden, until this many units are freed (blocks or outer layers out).")]
            [SerializeField, Min(0)] internal int _requiredUnits;
        }

        [Serializable]
        private sealed class ExitEntry
        {
            [SerializeField] internal BlockColor _color;

            [Tooltip("The opening's first tile: its leftmost for Up/Down exits, its lowest for Left/Right exits.")]
            [SerializeField] internal Vector2Int _start;

            [Tooltip("The board edge the opening is on; blocks leave in this direction.")]
            [SerializeField] internal Direction _side;

            [SerializeField, Min(1)] internal int _length = 1;

            [Tooltip("0 for an open exit. Above 0, the exit is locked, a wall to every block, until this many units are freed (blocks or outer layers out).")]
            [SerializeField, Min(0)] internal int _requiredUnits;
        }

        [Serializable]
        private sealed class ShutterEntry
        {
            [Tooltip("'#' marks the tiles it covers, '.' or ' ' a tile it leaves open. A block must be wholly under it or wholly outside it.")]
            [SerializeField, TextArea(1, 8)] internal string _cells = "#";

            [Tooltip("Tile of the bottom-left corner of the grid's '#' cells.")]
            [SerializeField] internal Vector2Int _origin;

            [Tooltip("Freed units (blocks or outer layers out) at which it opens, revealing the blocks under it.")]
            [SerializeField, Min(1)] internal int _requiredUnits = 1;
        }

        [Tooltip("'.' is a playable tile, '#' or ' ' is not. The first row is the top.")]
        [SerializeField, TextArea(3, 16)] private string _board = "";

        [SerializeField] private BlockEntry[] _blocks = new BlockEntry[0];
        [SerializeField] private ExitEntry[] _exits = new ExitEntry[0];
        [SerializeField] private ShutterEntry[] _shutters = new ShutterEntry[0];
        [SerializeField, Min(1)] private int _timeLimitSeconds = 90;

        /// <summary>
        /// The level as core data. A missing color converts to an empty id, which the core
        /// validation reports. Throws InvalidLevelException when a grid or exit cannot be read
        /// at all, naming each broken entry.
        /// </summary>
        public LevelDefinition ToDefinition()
        {
            var errors = new List<string>();

            var board = Read("Board", errors, () => GridText.ParseBoard(Rows(_board)));

            var blocks = new List<BlockDefinition>();
            for (int i = 0; i < _blocks.Length; i++)
            {
                var entry = _blocks[i];
                var shape = Read($"Block {i} shape", errors, () => GridText.ParseShape(Rows(entry._shape)));
                if (shape != null)
                    blocks.Add(new BlockDefinition(IdOf(entry._color), shape, ToCell(entry._origin),
                        entry._innerColor != null ? entry._innerColor.Id : (ColorId?)null, entry._requiredUnits));
            }

            var exits = new List<Exit>();
            for (int i = 0; i < _exits.Length; i++)
            {
                var entry = _exits[i];
                var exit = Read($"Exit {i}", errors, () => new Exit(ToCell(entry._start), entry._side, entry._length, IdOf(entry._color), entry._requiredUnits));
                if (exit != null)
                    exits.Add(exit);
            }

            var shutters = new List<Shutter>();
            for (int i = 0; i < _shutters.Length; i++)
            {
                var entry = _shutters[i];
                var grid = Read($"Shutter {i}", errors, () => GridText.ParseShape(Rows(entry._cells)));
                if (grid != null)
                    shutters.Add(new Shutter(grid.CellsAt(ToCell(entry._origin)), entry._requiredUnits));
            }

            if (errors.Count > 0)
                throw new InvalidLevelException(errors);

            return new LevelDefinition(board, blocks, exits, TimeSpan.FromSeconds(_timeLimitSeconds), shutters);
        }

        /// <summary>
        /// The display color of every color the level uses, keyed by the id the core sees.
        /// Entries with no color are skipped; core validation reports them.
        /// </summary>
        public IReadOnlyDictionary<ColorId, Color> DisplayColors()
        {
            var colors = new Dictionary<ColorId, Color>();
            foreach (var entry in _blocks)
            {
                Add(entry._color);
                Add(entry._innerColor);
            }
            foreach (var entry in _exits)
                Add(entry._color);
            return colors;

            void Add(BlockColor color)
            {
                if (color != null)
                    colors[color.Id] = color.Display;
            }
        }

        private static T Read<T>(string what, List<string> errors, Func<T> read) where T : class
        {
            try
            {
                return read();
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                errors.Add($"{what}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Splits a text area into grid rows. Trailing blank lines are dropped: an editor
        /// often leaves one, and it would shift every board row up a tile.
        /// </summary>
        private static List<string> Rows(string text)
        {
            var rows = new List<string>((text ?? "").Split('\n'));
            for (int i = 0; i < rows.Count; i++)
                rows[i] = rows[i].TrimEnd('\r');
            while (rows.Count > 0 && string.IsNullOrWhiteSpace(rows[^1]))
                rows.RemoveAt(rows.Count - 1);
            return rows;
        }

        private static ColorId IdOf(BlockColor color) => color != null ? color.Id : default;

        private static Cell ToCell(Vector2Int v) => new Cell(v.x, v.y);
    }
}

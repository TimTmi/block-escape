using System;
using System.Collections.Generic;
using System.Linq;

namespace BlockEscape.Core
{
    /// <summary>
    /// The live state of one level attempt. Always built from a LevelDefinition, so a
    /// restart is a new Puzzle from the same definition.
    /// </summary>
    public sealed class Puzzle
    {
        private readonly List<Block> _blocks;
        private readonly Dictionary<Cell, Block> _occupancy = new Dictionary<Cell, Block>();

        public Puzzle(LevelDefinition level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));

            var errors = level.Validate();
            if (errors.Count > 0)
                throw new InvalidLevelException(errors);

            _blocks = level.Blocks.Select((definition, id) => new Block(id, definition)).ToList();
            foreach (var block in _blocks)
                foreach (var cell in block.OccupiedCells)
                    _occupancy.Add(cell, block);
        }

        public LevelDefinition Level { get; }
        public Board Board => Level.Board;
        public IReadOnlyList<Block> Blocks => _blocks;
        public IReadOnlyList<Exit> Exits => Level.Exits;

        /// <summary>The block covering a tile, or null.</summary>
        public Block BlockAt(Cell cell) => _occupancy.TryGetValue(cell, out var block) ? block : null;

        /// <summary>
        /// Whether a block may occupy this tile: playable and not covered by another
        /// block. Collision asks here rather than the board, so later obstructions
        /// (closed shutters) are added in one place.
        /// </summary>
        public bool IsFree(Cell cell) => Board.IsPlayable(cell) && BlockAt(cell) == null;
    }
}

using System;
using System.Collections.Generic;

namespace BlockEscape.Core
{
    /// <summary>
    /// The set of playable tiles. Everything else, including inner walls, is
    /// non-playable. The boundary is every edge between a playable and a non-playable
    /// tile, so non-rectangular outlines and inner walls need no special cases.
    /// </summary>
    public sealed class Board
    {
        private readonly HashSet<Cell> _tiles;

        public Board(IEnumerable<Cell> playableTiles)
        {
            if (playableTiles == null)
                throw new ArgumentNullException(nameof(playableTiles));
            _tiles = new HashSet<Cell>(playableTiles);
        }

        public IReadOnlyCollection<Cell> Tiles => _tiles;

        public bool IsPlayable(Cell cell) => _tiles.Contains(cell);

        /// <summary>True when the cell is playable and its neighbour on that side is not.</summary>
        public bool IsBoundaryEdge(Cell cell, Direction side) =>
            IsPlayable(cell) && !IsPlayable(cell.Neighbor(side));
    }
}

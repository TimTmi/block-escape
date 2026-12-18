using System;
using System.Collections.Generic;

namespace BlockEscape.Core
{
    /// <summary>
    /// A cover over a region of board tiles that opens once RequiredUnits units are freed. While
    /// closed, its tiles obstruct blocks like walls and the blocks under it are hidden: they
    /// cannot be picked up.
    /// </summary>
    public sealed class Shutter
    {
        private readonly HashSet<Cell> _cells;

        public Shutter(IEnumerable<Cell> cells, int requiredUnits)
        {
            _cells = new HashSet<Cell>(cells ?? throw new ArgumentNullException(nameof(cells)));
            if (_cells.Count == 0)
                throw new ArgumentException("A shutter needs at least one tile.", nameof(cells));
            RequiredUnits = requiredUnits;
        }

        /// <summary>The board tiles it covers.</summary>
        public IReadOnlyCollection<Cell> Cells => _cells;

        /// <summary>Freed units needed before it opens.</summary>
        public int RequiredUnits { get; }

        public bool Covers(Cell cell) => _cells.Contains(cell);
    }
}

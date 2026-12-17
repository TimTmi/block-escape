using System.Collections.Generic;

namespace BlockEscape.Core
{
    /// <summary>A block in play. Id is its index in the level's block list.</summary>
    public sealed class Block
    {
        internal Block(int id, BlockDefinition definition)
        {
            Id = id;
            Color = definition.Color;
            Shape = definition.Shape;
            Position = Position.FromCell(definition.Origin);
        }

        public int Id { get; }
        public ColorId Color { get; }
        public BlockShape Shape { get; }
        public Position Position { get; }

        /// <summary>The tiles the block covers. Only defined while it is tile-aligned.</summary>
        public IEnumerable<Cell> OccupiedCells => Shape.CellsAt(Position.ToCell());

        public override string ToString() => $"Block {Id} ({Color})";
    }
}

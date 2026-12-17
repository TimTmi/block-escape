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
        public Position Position { get; internal set; }
        public BlockState State { get; internal set; }

        /// <summary>The exit the block is leaving or left through; null while in play.</summary>
        public Exit Exit { get; internal set; }

        /// <summary>The tiles the block overlaps at its current position.</summary>
        public IEnumerable<Cell> CoveredTiles => Shape.TilesUnder(Position);

        public override string ToString() => $"Block {Id} ({Color})";
    }
}

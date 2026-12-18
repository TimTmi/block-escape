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
            InnerColor = definition.InnerColor;
            Shape = definition.Shape;
            RequiredUnits = definition.RequiredUnits;
            Position = Position.FromCell(definition.Origin);
        }

        public int Id { get; }

        /// <summary>The color of its outermost layer: the exits it can leave through.</summary>
        public ColorId Color { get; private set; }

        /// <summary>The color under the outer layer while the block still has two layers, else null.</summary>
        public ColorId? InnerColor { get; private set; }

        /// <summary>Whether the block still has an outer layer to lose: leaving through an exit only removes that layer.</summary>
        public bool IsLayered => InnerColor.HasValue;

        public BlockShape Shape { get; }

        /// <summary>Freed units needed before the block can move; 0 for a block that is never locked.</summary>
        public int RequiredUnits { get; }

        public Position Position { get; internal set; }
        public BlockState State { get; internal set; }

        /// <summary>The exit the block (or its outer layer) is leaving or left through; null while in play.</summary>
        public Exit Exit { get; internal set; }

        /// <summary>The tiles the block overlaps at its current position.</summary>
        public IEnumerable<Cell> CoveredTiles => Shape.TilesUnder(Position);

        /// <summary>Drops the outer layer: the block is now a single-layer block of its inner color.</summary>
        internal void RemoveOuterLayer()
        {
            Color = InnerColor.Value;
            InnerColor = null;
        }

        public override string ToString() => $"Block {Id} ({Color})";
    }
}

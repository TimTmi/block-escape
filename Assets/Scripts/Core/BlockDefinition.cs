using System;

namespace BlockEscape.Core
{
    /// <summary>
    /// A block as the level places it at start. A layered block also has an inner color: its
    /// outer layer (Color) comes off through an exit of that color, leaving a normal block of
    /// the inner color in its place. A locked block (RequiredUnits above 0) cannot move until
    /// that many units are freed.
    /// </summary>
    public sealed class BlockDefinition
    {
        public BlockDefinition(ColorId color, BlockShape shape, Cell origin, ColorId? innerColor = null, int requiredUnits = 0)
        {
            Color = color;
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
            Origin = origin;
            InnerColor = innerColor;
            RequiredUnits = requiredUnits;
        }

        /// <summary>The outer color: the only one for a single-layer block.</summary>
        public ColorId Color { get; }
        public BlockShape Shape { get; }
        public Cell Origin { get; }

        /// <summary>The color under the outer layer, or null for a single-layer block.</summary>
        public ColorId? InnerColor { get; }

        /// <summary>Freed units needed before the block can move; 0 for a block that is never locked.</summary>
        public int RequiredUnits { get; }
    }
}

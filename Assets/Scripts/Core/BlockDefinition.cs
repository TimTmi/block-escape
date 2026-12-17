using System;

namespace BlockEscape.Core
{
    /// <summary>A block as the level places it at start.</summary>
    public sealed class BlockDefinition
    {
        public BlockDefinition(ColorId color, BlockShape shape, Cell origin)
        {
            Color = color;
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
            Origin = origin;
        }

        public ColorId Color { get; }
        public BlockShape Shape { get; }
        public Cell Origin { get; }
    }
}

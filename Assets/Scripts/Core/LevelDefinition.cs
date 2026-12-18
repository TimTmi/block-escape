using System;
using System.Collections.Generic;
using System.Linq;

namespace BlockEscape.Core
{
    /// <summary>
    /// A level's starting data, free of Unity types. The Unity level asset converts to
    /// this, and tests build it directly.
    /// </summary>
    public sealed class LevelDefinition
    {
        public LevelDefinition(Board board, IEnumerable<BlockDefinition> blocks, IEnumerable<Exit> exits, TimeSpan timeLimit)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Blocks = (blocks ?? throw new ArgumentNullException(nameof(blocks))).ToList();
            Exits = (exits ?? throw new ArgumentNullException(nameof(exits))).ToList();
            TimeLimit = timeLimit;
        }

        public Board Board { get; }
        public IReadOnlyList<BlockDefinition> Blocks { get; }
        public IReadOnlyList<Exit> Exits { get; }

        /// <summary>The timer's starting value.</summary>
        public TimeSpan TimeLimit { get; }

        /// <summary>Every rule the level breaks, as readable messages. Empty when the level is valid.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();

            if (Board.Tiles.Count == 0)
                errors.Add("The board has no playable tiles.");

            if (TimeLimit <= TimeSpan.Zero)
                errors.Add($"The time limit is {TimeLimit}; it must be positive.");

            var occupiedBy = new Dictionary<Cell, int>();
            for (int i = 0; i < Blocks.Count; i++)
            {
                if (Blocks[i] == null)
                {
                    errors.Add($"Block {i} is missing.");
                    continue;
                }
                if (Blocks[i].Color.Value == null)
                    errors.Add($"Block {i} has no color.");
                if (Blocks[i].InnerColor is ColorId inner)
                {
                    if (inner.Value == null)
                        errors.Add($"Block {i} has no inner color.");
                    else if (inner == Blocks[i].Color)
                        errors.Add($"Block {i} has the same inner and outer color ({inner}).");
                }
                foreach (var cell in Blocks[i].Shape.CellsAt(Blocks[i].Origin))
                {
                    if (!Board.IsPlayable(cell))
                        errors.Add($"Block {i} covers {cell}, which is not a playable tile.");
                    else if (occupiedBy.TryGetValue(cell, out int other))
                        errors.Add($"Block {i} overlaps block {other} at {cell}.");
                    else
                        occupiedBy.Add(cell, i);
                }
            }

            var openingOf = new Dictionary<(Cell, Direction), int>();
            for (int i = 0; i < Exits.Count; i++)
            {
                var exit = Exits[i];
                if (exit == null)
                {
                    errors.Add($"Exit {i} is missing.");
                    continue;
                }
                if (exit.Color.Value == null)
                    errors.Add($"Exit {i} has no color.");
                foreach (var cell in exit.Cells)
                {
                    if (!Board.IsBoundaryEdge(cell, exit.Side))
                        errors.Add($"Exit {i}: the {exit.Side} side of {cell} is not a board edge.");
                    else if (openingOf.TryGetValue((cell, exit.Side), out int other))
                        errors.Add($"Exit {i} overlaps exit {other} on the {exit.Side} side of {cell}.");
                    else
                        openingOf.Add((cell, exit.Side), i);
                }
            }

            // Not a solvability check: only that every layer's color has somewhere to leave.
            var exitColors = new HashSet<ColorId>(Exits.Where(e => e != null).Select(e => e.Color));
            for (int i = 0; i < Blocks.Count; i++)
            {
                if (Blocks[i] == null)
                    continue;
                var color = Blocks[i].Color;
                if (color.Value != null && !exitColors.Contains(color))
                    errors.Add($"Block {i} is {color}, but no exit is {color}.");
                if (Blocks[i].InnerColor is ColorId inner && inner.Value != null && !exitColors.Contains(inner))
                    errors.Add($"Block {i} is {inner} inside, but no exit is {inner}.");
            }

            // Not a solvability check either: only that every lock can open while it still matters.
            // Blocks unlock in order of their locks, each adding its own units once unlocked; a
            // block whose lock is beyond what the blocks unlocked before it free never moves.
            int total = Blocks.Where(b => b != null).Sum(UnitsFreedBy);
            int freed = 0;
            foreach (int i in Enumerable.Range(0, Blocks.Count)
                .Where(i => Blocks[i] != null)
                .OrderBy(i => Blocks[i].RequiredUnits))
            {
                int required = Blocks[i].RequiredUnits;
                if (required < 0)
                    errors.Add($"Block {i} needs {required} freed units to unlock; it cannot be negative.");
                else if (required > freed)
                    errors.Add($"Block {i} unlocks at {required} freed units, but the blocks that can unlock before it free only {freed}.");
                else
                    freed += UnitsFreedBy(Blocks[i]);
            }
            for (int i = 0; i < Exits.Count; i++)
            {
                if (Exits[i] == null)
                    continue;
                int required = Exits[i].RequiredUnits;
                if (required < 0)
                    errors.Add($"Exit {i} needs {required} freed units to unlock; it cannot be negative.");
                else if (required > 0 && required >= total)
                    errors.Add($"Exit {i} unlocks at {required} freed units, but the level frees only {total}: nothing would be left to leave through it.");
            }

            return errors;
        }

        /// <summary>Freed units a block brings in all: one, plus one for an outer layer.</summary>
        private static int UnitsFreedBy(BlockDefinition block) => block.InnerColor.HasValue ? 2 : 1;
    }
}

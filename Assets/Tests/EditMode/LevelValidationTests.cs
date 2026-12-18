using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class LevelValidationTests
    {
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");

        // 4 x 3 board, y = 0 at the bottom row.
        private static readonly Board Board = GridText.ParseBoard(new[]
        {
            "....",
            "....",
            "....",
        });

        private static readonly TimeSpan TimeLimit = TimeSpan.FromMinutes(1);

        private static LevelDefinition Level(BlockDefinition[] blocks, Exit[] exits = null) =>
            new LevelDefinition(Board, blocks, exits ?? new Exit[0], TimeLimit);

        [Test]
        public void ValidLevel_HasNoErrors()
        {
            var level = Level(
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(2, 1), new Cell(0, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 2), new Cell(3, 1)),
                },
                new[]
                {
                    new Exit(new Cell(0, 2), Direction.Up, 2, Red),
                    new Exit(new Cell(3, 0), Direction.Right, 3, Blue),
                });

            Assert.That(level.Validate(), Is.Empty);
        }

        [Test]
        public void BlockOffBoard_IsRejected()
        {
            var level = Level(new[] { new BlockDefinition(Red, BlockShape.Rectangle(2, 1), new Cell(3, 0)) });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("not a playable tile"));
        }

        [Test]
        public void BlockOnInnerWall_IsRejected()
        {
            var board = GridText.ParseBoard(new[] { ".#." });
            var level = new LevelDefinition(board,
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(3, 1), new Cell(0, 0)) },
                new Exit[0], TimeLimit);

            Assert.That(level.Validate(), Has.Exactly(1).Contains("(1, 0)"));
        }

        [Test]
        public void OverlappingBlocks_AreRejected()
        {
            var level = Level(new[]
            {
                new BlockDefinition(Red, BlockShape.Rectangle(2, 2), new Cell(0, 0)),
                new BlockDefinition(Blue, BlockShape.Rectangle(2, 1), new Cell(1, 1)),
            });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("Block 1 overlaps block 0 at (1, 1)"));
        }

        [Test]
        public void ExitInsideBoard_IsRejected()
        {
            var level = Level(new BlockDefinition[0], new[] { new Exit(new Cell(1, 1), Direction.Up, 1, Red) });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("not a board edge"));
        }

        [Test]
        public void ExitRunPastTheEdge_IsRejected()
        {
            // Bottom edge is 4 tiles; a length-3 exit from x = 2 runs off the board.
            var level = Level(new BlockDefinition[0], new[] { new Exit(new Cell(2, 0), Direction.Down, 3, Red) });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("(4, 0)"));
        }

        [Test]
        public void ExitOnInnerWall_IsAllowedByTheBoardModel()
        {
            // The model treats inner walls as boundary edges too; whether levels use this is a design choice.
            var board = GridText.ParseBoard(new[] { ".#." });
            var level = new LevelDefinition(board, new BlockDefinition[0],
                new[] { new Exit(new Cell(0, 0), Direction.Right, 1, Red) }, TimeLimit);

            Assert.That(level.Validate(), Is.Empty);
        }

        [Test]
        public void OverlappingExits_AreRejected()
        {
            var level = Level(new BlockDefinition[0], new[]
            {
                new Exit(new Cell(0, 2), Direction.Up, 2, Red),
                new Exit(new Cell(1, 2), Direction.Up, 2, Blue),
            });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("Exit 1 overlaps exit 0"));
        }

        [Test]
        public void ExitsOnDifferentSidesOfOneCorner_DoNotOverlap()
        {
            var level = Level(new BlockDefinition[0], new[]
            {
                new Exit(new Cell(0, 0), Direction.Left, 1, Red),
                new Exit(new Cell(0, 0), Direction.Down, 1, Blue),
            });

            Assert.That(level.Validate(), Is.Empty);
        }

        [Test]
        public void BlockColorWithNoExit_IsRejected()
        {
            var level = Level(
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Blue) });

            Assert.That(level.Validate().Single(), Does.Contain("Block 0 is red, but no exit is red"));
        }

        [Test]
        public void DefaultColor_IsRejected()
        {
            var level = Level(
                new[] { new BlockDefinition(default, BlockShape.Rectangle(1, 1), new Cell(0, 0)) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, default) });

            Assert.That(level.Validate(), Is.EquivalentTo(new[] { "Block 0 has no color.", "Exit 0 has no color." }));
        }

        [Test]
        public void LayeredBlock_WithExitsForBothColors_IsValid()
        {
            var level = Level(
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0), Blue) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Red), new Exit(new Cell(0, 0), Direction.Down, 1, Blue) });

            Assert.That(level.Validate(), Is.Empty);
        }

        [Test]
        public void InnerColorWithNoExit_IsRejected()
        {
            var level = Level(
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0), Blue) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Red) });

            Assert.That(level.Validate().Single(), Is.EqualTo("Block 0 is blue inside, but no exit is blue."));
        }

        [Test]
        public void SameInnerAndOuterColor_IsRejected()
        {
            var level = Level(
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0), Red) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Red) });

            Assert.That(level.Validate().Single(), Is.EqualTo("Block 0 has the same inner and outer color (red)."));
        }

        [Test]
        public void DefaultInnerColor_IsRejected()
        {
            var level = Level(
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0), default(ColorId)) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Red) });

            Assert.That(level.Validate().Single(), Is.EqualTo("Block 0 has no inner color."));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void NonPositiveTimeLimit_IsRejected(int seconds)
        {
            var level = new LevelDefinition(Board, new BlockDefinition[0], new Exit[0], TimeSpan.FromSeconds(seconds));

            Assert.That(level.Validate().Single(), Does.Contain("time limit"));
        }

        [Test]
        public void EmptyBoard_IsRejected()
        {
            var level = new LevelDefinition(new Board(new Cell[0]), new BlockDefinition[0], new Exit[0], TimeLimit);

            Assert.That(level.Validate().Single(), Does.Contain("no playable tiles"));
        }
    }
}

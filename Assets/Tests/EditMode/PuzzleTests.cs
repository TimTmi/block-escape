using System;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class PuzzleTests
    {
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");

        private static LevelDefinition TwoBlockLevel() => new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "...",
                ".#.",
                "...",
            }),
            new[]
            {
                new BlockDefinition(Red, BlockShape.Rectangle(2, 1), new Cell(0, 0)),
                new BlockDefinition(Blue, GridText.ParseShape(new[] { "#", "#" }), new Cell(2, 1)),
            },
            new[]
            {
                new Exit(new Cell(0, 2), Direction.Up, 3, Red),
                new Exit(new Cell(2, 0), Direction.Right, 3, Blue),
            },
            TimeSpan.FromMinutes(1));

        [Test]
        public void Blocks_StartTileAlignedAtTheirOrigin()
        {
            var puzzle = new Puzzle(TwoBlockLevel());

            Assert.That(puzzle.Blocks.Count, Is.EqualTo(2));
            Assert.That(puzzle.Blocks[0].Id, Is.EqualTo(0));
            Assert.That(puzzle.Blocks[1].Position, Is.EqualTo(new Position(2 * Position.UnitsPerTile, 1 * Position.UnitsPerTile)));
            Assert.That(puzzle.Blocks[1].Position.IsTileAligned, Is.True);
        }

        [Test]
        public void Occupancy_MapsEveryCoveredTileToItsBlock()
        {
            var puzzle = new Puzzle(TwoBlockLevel());
            var red = puzzle.Blocks[0];
            var blue = puzzle.Blocks[1];

            Assert.That(puzzle.BlockAt(new Cell(0, 0)), Is.SameAs(red));
            Assert.That(puzzle.BlockAt(new Cell(1, 0)), Is.SameAs(red));
            Assert.That(puzzle.BlockAt(new Cell(2, 1)), Is.SameAs(blue));
            Assert.That(puzzle.BlockAt(new Cell(2, 2)), Is.SameAs(blue));
            Assert.That(puzzle.BlockAt(new Cell(2, 0)), Is.Null);
        }

        [Test]
        public void IsFree_OnlyForPlayableUnoccupiedTiles()
        {
            var puzzle = new Puzzle(TwoBlockLevel());

            Assert.That(puzzle.IsFree(new Cell(2, 0)), Is.True);
            Assert.That(puzzle.IsFree(new Cell(0, 0)), Is.False, "occupied");
            Assert.That(puzzle.IsFree(new Cell(1, 1)), Is.False, "inner wall");
            Assert.That(puzzle.IsFree(new Cell(-1, 0)), Is.False, "off board");
        }

        [Test]
        public void InvalidLevel_ThrowsWithAllErrors()
        {
            var level = new LevelDefinition(
                GridText.ParseBoard(new[] { ".." }),
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(3, 1), new Cell(0, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                },
                new[]
                {
                    new Exit(new Cell(0, 0), Direction.Left, 1, Red),
                    new Exit(new Cell(1, 0), Direction.Right, 1, Blue),
                },
                TimeSpan.FromMinutes(1));

            var exception = Assert.Throws<InvalidLevelException>(() => new Puzzle(level));
            Assert.That(exception.Errors.Count, Is.EqualTo(2));
        }

        [Test]
        public void NewPuzzleFromSameLevel_StartsFromTheSameState()
        {
            var level = TwoBlockLevel();
            var first = new Puzzle(level);
            var second = new Puzzle(level);

            Assert.That(second.Blocks, Is.Not.SameAs(first.Blocks));
            for (int i = 0; i < first.Blocks.Count; i++)
                Assert.That(second.Blocks[i].Position, Is.EqualTo(first.Blocks[i].Position));
        }
    }
}

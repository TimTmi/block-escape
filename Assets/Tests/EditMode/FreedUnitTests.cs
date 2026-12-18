using System;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class FreedUnitTests
    {
        private const int U = Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");
        private static readonly ColorId Green = new ColorId("green");

        /// <summary>
        /// A 3x3 board: a red-over-blue block at the centre with a red exit at the top middle and
        /// a blue one at the bottom middle, and a green block in the bottom-left corner with a
        /// green exit on its left.
        /// </summary>
        private static Puzzle NewPuzzle() => new Puzzle(new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "...",
                "...",
                "...",
            }),
            new[]
            {
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 1), Blue),
                new BlockDefinition(Green, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
            },
            new[]
            {
                new Exit(new Cell(1, 2), Direction.Up, 1, Red),
                new Exit(new Cell(1, 0), Direction.Down, 1, Blue),
                new Exit(new Cell(0, 0), Direction.Left, 1, Green),
            },
            TimeSpan.FromSeconds(60)));

        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static Block Layered(Puzzle puzzle) => puzzle.Blocks[0];
        private static Block GreenBlock(Puzzle puzzle) => puzzle.Blocks[1];

        private static void DragInto(Puzzle puzzle, Block block, Position finger)
        {
            Assert.That(puzzle.BeginDrag(block), Is.True);
            puzzle.DragTo(finger);
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
        }

        [Test]
        public void NewPuzzle_HasFreedNothing()
        {
            Assert.That(NewPuzzle().FreedUnits, Is.Zero);
        }

        [Test]
        public void RemovingABlock_FreesOneUnit_OnlyOnceItsExitCompletes()
        {
            var puzzle = NewPuzzle();
            DragInto(puzzle, GreenBlock(puzzle), At(-5, 0));
            Assert.That(puzzle.FreedUnits, Is.Zero);

            puzzle.CompleteExit(GreenBlock(puzzle));

            Assert.That(puzzle.FreedUnits, Is.EqualTo(1));
        }

        [Test]
        public void RemovingAnOuterLayer_FreesOneUnit()
        {
            var puzzle = NewPuzzle();
            DragInto(puzzle, Layered(puzzle), At(1, 5));
            Assert.That(puzzle.FreedUnits, Is.Zero);

            puzzle.CompleteExit(Layered(puzzle));

            Assert.That(puzzle.FreedUnits, Is.EqualTo(1));
            Assert.That(Layered(puzzle).State, Is.EqualTo(BlockState.InPlay));
        }

        [Test]
        public void ALayeredBlock_FreesTwoUnits_OneForItsLayerAndOneForTheBlockLeft()
        {
            var puzzle = NewPuzzle();
            DragInto(puzzle, Layered(puzzle), At(1, 5));
            puzzle.CompleteExit(Layered(puzzle));

            DragInto(puzzle, Layered(puzzle), At(1, -5));
            puzzle.CompleteExit(Layered(puzzle));

            Assert.That(puzzle.FreedUnits, Is.EqualTo(2));
        }

        [Test]
        public void EveryBlockAndLayerOut_CountsAllOfThem()
        {
            var puzzle = NewPuzzle();
            DragInto(puzzle, GreenBlock(puzzle), At(-5, 0));
            puzzle.CompleteExit(GreenBlock(puzzle));
            DragInto(puzzle, Layered(puzzle), At(1, 5));
            puzzle.CompleteExit(Layered(puzzle));
            DragInto(puzzle, Layered(puzzle), At(1, -5));
            puzzle.CompleteExit(Layered(puzzle));

            Assert.That(puzzle.FreedUnits, Is.EqualTo(3));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
        }

        [Test]
        public void AFailedCompleteExit_FreesNothing()
        {
            var puzzle = NewPuzzle();

            Assert.Throws<InvalidOperationException>(() => puzzle.CompleteExit(GreenBlock(puzzle)));
            Assert.That(puzzle.FreedUnits, Is.Zero);
        }

        [Test]
        public void Restart_StartsTheCountOver()
        {
            var puzzle = NewPuzzle();
            DragInto(puzzle, GreenBlock(puzzle), At(-5, 0));
            puzzle.CompleteExit(GreenBlock(puzzle));

            var restarted = new Puzzle(puzzle.Level);

            Assert.That(restarted.FreedUnits, Is.Zero);
        }
    }
}

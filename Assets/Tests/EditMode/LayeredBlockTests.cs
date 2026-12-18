using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class LayeredBlockTests
    {
        private const int U = Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

        /// <summary>
        /// A 3x3 board with a red-over-blue block at the centre, a red exit at the top middle and
        /// a blue one at the bottom middle.
        /// </summary>
        private static LevelDefinition Level(params BlockDefinition[] more) => new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "...",
                "...",
                "...",
            }),
            new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 1), Blue) }.Concat(more),
            new[]
            {
                new Exit(new Cell(1, 2), Direction.Up, 1, Red),
                new Exit(new Cell(1, 0), Direction.Down, 1, Blue),
            },
            Limit);

        /// <summary>A position in tiles.</summary>
        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static Block Layered(Puzzle puzzle) => puzzle.Blocks[0];

        private static void DragInto(Puzzle puzzle, Block block, Position finger)
        {
            Assert.That(puzzle.BeginDrag(block), Is.True);
            puzzle.DragTo(finger);
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
        }

        /// <summary>Sends the layered block's red layer out through the top exit.</summary>
        private static void PeelRed(Puzzle puzzle)
        {
            DragInto(puzzle, Layered(puzzle), At(1, 5));
            puzzle.CompleteExit(Layered(puzzle));
        }

        [Test]
        public void NewLayeredBlock_ShowsItsOuterColor_WithTheInnerUnder()
        {
            var block = Layered(new Puzzle(Level()));

            Assert.That(block.Color, Is.EqualTo(Red));
            Assert.That(block.InnerColor, Is.EqualTo(Blue));
            Assert.That(block.IsLayered, Is.True);
        }

        [Test]
        public void ExitOfTheInnerColor_ActsAsAWall_WhileTheOuterLayerIsOn()
        {
            var puzzle = new Puzzle(Level());
            var block = Layered(puzzle);
            puzzle.BeginDrag(block);

            puzzle.DragTo(At(1, -3));

            Assert.That(block.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.DraggedBlock, Is.SameAs(block));
        }

        [Test]
        public void EnteringAnExitOfTheOuterColor_EndsTheDrag_AndStartsTheLayerLeaving()
        {
            var puzzle = new Puzzle(Level());
            var block = Layered(puzzle);

            DragInto(puzzle, block, At(1, 5));

            Assert.That(block.Exit, Is.SameAs(puzzle.Exits[0]));
            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(block.IsLayered, Is.True, "the layer comes off when its animation finishes");
            Assert.That(puzzle.BeginDrag(block), Is.False, "the layer's animation cannot be interrupted");
        }

        [Test]
        public void CompletingTheLayersExit_LeavesASingleLayerBlockOfTheInnerColor_WhereItWas()
        {
            var puzzle = new Puzzle(Level());
            var block = Layered(puzzle);

            PeelRed(puzzle);

            Assert.That(block.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(block.Color, Is.EqualTo(Blue));
            Assert.That(block.InnerColor, Is.Null);
            Assert.That(block.IsLayered, Is.False);
            Assert.That(block.Exit, Is.Null);
            Assert.That(block.Position, Is.EqualTo(At(1, 2)), "stays flush against the exit it entered");
            Assert.That(puzzle.BlockAt(new Cell(1, 2)), Is.SameAs(block), "still covers its tile");
            Assert.That(puzzle.DraggedBlock, Is.Null, "the player picks it up again");
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing), "losing a layer does not win");
        }

        [Test]
        public void AfterLosingItsLayer_TheBlockLeavesThroughAnExitOfTheInnerColor_AndWins()
        {
            var puzzle = new Puzzle(Level());
            var block = Layered(puzzle);
            PeelRed(puzzle);

            DragInto(puzzle, block, At(1, -3));
            Assert.That(block.Exit, Is.SameAs(puzzle.Exits[1]));
            puzzle.CompleteExit(block);

            Assert.That(block.State, Is.EqualTo(BlockState.Removed));
            Assert.That(puzzle.BlockAt(new Cell(1, 0)), Is.Null);
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
        }

        [Test]
        public void AfterLosingItsLayer_TheExitOfTheOuterColor_ActsAsAWall()
        {
            var puzzle = new Puzzle(Level());
            var block = Layered(puzzle);
            PeelRed(puzzle);
            puzzle.BeginDrag(block);

            puzzle.DragTo(At(1, 5));

            Assert.That(block.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.DraggedBlock, Is.SameAs(block));
        }

        [Test]
        public void WhileTheLastBlocksLayerLeaves_TimeKeepsPassing()
        {
            var puzzle = new Puzzle(Level());
            DragInto(puzzle, Layered(puzzle), At(1, 5));

            puzzle.Advance(TimeSpan.FromSeconds(5));

            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(TimeSpan.FromSeconds(55)), "the block will stay on the board");
        }

        [Test]
        public void TimeRunningOutWhileTheLastBlocksLayerLeaves_Loses_AndTheBlockLeftCannotBePickedUp()
        {
            var puzzle = new Puzzle(Level());
            var block = Layered(puzzle);
            DragInto(puzzle, block, At(1, 5));

            puzzle.Advance(Limit);
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost), "the timer only stops for blocks leaving for good");

            puzzle.CompleteExit(block);

            Assert.That(block.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(block.Color, Is.EqualTo(Blue));
            Assert.That(puzzle.CanMove(block), Is.False);
            Assert.That(puzzle.BeginDrag(block), Is.False);
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
        }

        [Test]
        public void Restart_PutsTheOuterLayerBackOn()
        {
            var level = Level();
            PeelRed(new Puzzle(level));

            var block = Layered(new Puzzle(level));

            Assert.That(block.Color, Is.EqualTo(Red));
            Assert.That(block.InnerColor, Is.EqualTo(Blue));
        }
    }
}

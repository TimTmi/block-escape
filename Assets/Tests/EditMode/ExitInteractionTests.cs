using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class ExitInteractionTests
    {
        private const int U = Position.UnitsPerTile;
        private const double Inset = (double)BlockShape.BodyInset / Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");

        private static readonly string[] Board3x3 =
        {
            "...",
            "...",
            "...",
        };

        /// <summary>A position in tiles.</summary>
        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static BlockDefinition Block(ColorId color, BlockShape shape, int x, int y) =>
            new BlockDefinition(color, shape, new Cell(x, y));

        private static BlockDefinition Square(ColorId color, int x, int y) =>
            Block(color, BlockShape.Rectangle(1, 1), x, y);

        private static Puzzle Build(string[] board, BlockDefinition[] blocks, params Exit[] exits) =>
            new Puzzle(new LevelDefinition(GridText.ParseBoard(board), blocks, exits, TimeSpan.FromMinutes(1)));

        /// <summary>A red exit at the top middle of the 3x3 board and a blue one at the bottom middle.</summary>
        private static Puzzle TopRedExit(params BlockDefinition[] blocks) => Build(Board3x3, blocks,
            new Exit(new Cell(1, 2), Direction.Up, 1, Red),
            new Exit(new Cell(1, 0), Direction.Down, 1, Blue));

        [TestCase(Direction.Up, 1, 2, 1, 5)]
        [TestCase(Direction.Down, 1, 0, 1, -3)]
        [TestCase(Direction.Left, 0, 1, -3, 1)]
        [TestCase(Direction.Right, 2, 1, 5, 1)]
        public void DragIntoAMatchingExit_StartsExitingFlushAgainstIt(Direction side, int exitX, int exitY, double fingerX, double fingerY)
        {
            var exit = new Exit(new Cell(exitX, exitY), side, 1, Red);
            var puzzle = Build(Board3x3, new[] { Square(Red, 1, 1) }, exit);
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            Assert.That(puzzle.DragTo(At(fingerX, fingerY)), Is.EqualTo(At(exitX, exitY)));
            Assert.That(red.State, Is.EqualTo(BlockState.Exiting));
            Assert.That(red.Exit, Is.SameAs(exit));
            Assert.That(puzzle.DraggedBlock, Is.Null, "entering an exit ends the drag");
            Assert.That(puzzle.BlockAt(new Cell(exitX, exitY)), Is.SameAs(red), "covers its tiles until removed");
        }

        [Test]
        public void AfterEnteringAnExit_DragToAndEndDrag_ThrowAndChangeNothing()
        {
            var puzzle = TopRedExit(Square(Red, 1, 1));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);
            puzzle.DragTo(At(1, 5));

            Assert.Throws<InvalidOperationException>(() => puzzle.DragTo(At(0, 0)));
            Assert.Throws<InvalidOperationException>(() => puzzle.EndDrag());
            Assert.That(red.State, Is.EqualTo(BlockState.Exiting));
            Assert.That(red.Position, Is.EqualTo(At(1, 2)));
        }

        [Test]
        public void ExitOfAnotherColor_ActsAsAWall()
        {
            var puzzle = TopRedExit(Square(Blue, 1, 1));
            var blue = puzzle.Blocks[0];
            puzzle.BeginDrag(blue);

            Assert.That(puzzle.DragTo(At(1, 5)), Is.EqualTo(At(1, 2 + Inset)));
            Assert.That(blue.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.DraggedBlock, Is.SameAs(blue));
        }

        [Test]
        public void BlockWiderThanTheOpening_CannotPass()
        {
            var puzzle = Build(Board3x3, new[] { Block(Red, BlockShape.Rectangle(2, 1), 0, 0) },
                new Exit(new Cell(0, 2), Direction.Up, 1, Red));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            Assert.That(puzzle.DragTo(At(0, 5)), Is.EqualTo(At(0, 2 + Inset)));
            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));
        }

        [Test]
        public void OpeningAsWideAsTheBlock_LetsItPass()
        {
            var puzzle = Build(Board3x3, new[] { Block(Red, BlockShape.Rectangle(2, 1), 0, 0) },
                new Exit(new Cell(0, 2), Direction.Up, 3, Red));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(0, 5)), Is.EqualTo(At(0, 2)));
            Assert.That(puzzle.Blocks[0].State, Is.EqualTo(BlockState.Exiting));
        }

        [TestCase(1.0, true, TestName = "Lined up with the opening: exits")]
        [TestCase(1.04, true, TestName = "Off by less than the wiggle room: exits")]
        [TestCase(0.96, true, TestName = "Off the other way by less than the wiggle room: exits")]
        [TestCase(1.06, true, TestName = "Body still over the wall, pushed in: snaps onto the opening and exits")]
        [TestCase(1.45, true, TestName = "Less than half a tile off, pushed in: snaps onto the opening and exits")]
        [TestCase(0.55, true, TestName = "Less than half a tile off the other way, pushed in: snaps onto the opening and exits")]
        [TestCase(1.55, false, TestName = "More than half a tile off: waits against the wall")]
        [TestCase(0.45, false, TestName = "More than half a tile off the other way: waits against the wall")]
        public void OffTheOpeningsLine_ExitsWithinHalfATile(double fingerX, bool exits)
        {
            var puzzle = TopRedExit(Square(Red, 1, 0));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            var end = puzzle.DragTo(At(fingerX, 5));

            Assert.That(red.State, Is.EqualTo(exits ? BlockState.Exiting : BlockState.InPlay));
            Assert.That(end, Is.EqualTo(exits ? At(1, 2) : At(fingerX, 2 + Inset)));
        }

        [Test]
        public void SlidingAlongTheEdge_TurnsIntoTheExit()
        {
            var puzzle = Build(Board3x3, new[] { Square(Red, 0, 2) },
                new Exit(new Cell(2, 2), Direction.Up, 1, Red));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            Assert.That(puzzle.DragTo(At(4, 4)), Is.EqualTo(At(2, 2)));
            Assert.That(red.State, Is.EqualTo(BlockState.Exiting));
        }

        [Test]
        public void BesideTheExitWithoutPushingIn_DoesNotSnap_PushingInDoes()
        {
            var puzzle = TopRedExit(Square(Red, 1, 0));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            Assert.That(puzzle.DragTo(At(1.3, 2)), Is.EqualTo(At(1.3, 2)));
            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));

            Assert.That(puzzle.DragTo(At(1.3, 2.2)), Is.EqualTo(At(1, 2)));
            Assert.That(red.State, Is.EqualTo(BlockState.Exiting));
            Assert.That(puzzle.DraggedBlock, Is.Null);
        }

        [Test]
        public void PushedAgainstABlockBelowTheExit_DoesNotSnap()
        {
            // The blue block in the exit row stops it a row short: only a block flush against
            // the opening snaps onto it.
            var puzzle = TopRedExit(Square(Red, 1, 0), Square(Blue, 1, 2));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            puzzle.DragTo(At(1.3, 5));

            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.DraggedBlock, Is.SameAs(red));
        }

        [Test]
        public void PushedAgainstABlockTowardsAFarTarget_DoesNotSnapIntoTheExitBehind()
        {
            // Dragged far left against the blue block: a far-off target must not read as
            // pushing right into the red exit at its back.
            var puzzle = Build(Board3x3, new[] { Square(Red, 2, 1), Square(Blue, 1, 1) },
                new Exit(new Cell(2, 1), Direction.Right, 1, Red),
                new Exit(new Cell(0, 0), Direction.Left, 1, Blue));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            puzzle.DragTo(new Position(int.MinValue, U));

            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.DraggedBlock, Is.SameAs(red));
        }

        [Test]
        public void ReachingTheExitWithoutPushingIn_DoesNotExit()
        {
            var puzzle = TopRedExit(Square(Red, 1, 0));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            puzzle.DragTo(At(1, 2));
            puzzle.EndDrag();

            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(red.Position, Is.EqualTo(At(1, 2)));
        }

        [TestCase(1, false, TestName = "Lane in front of the recessed foot blocked: cannot pass")]
        [TestCase(2, true, TestName = "Lane clear: exits")]
        public void RecessedCell_NeedsAClearLaneToTheOpening(int blueX, bool exits)
        {
            // A tall left column with a foot at the bottom right. Its top pokes into the
            // opening first; the foot still has to slide up through (1, 1) and (1, 2).
            var shape = GridText.ParseShape(new[]
            {
                "#.",
                "#.",
                "##",
            });
            var puzzle = Build(Board3x3, new[] { Block(Red, shape, 0, 0), Square(Blue, blueX, 2) },
                new Exit(new Cell(0, 2), Direction.Up, 2, Red),
                new Exit(new Cell(2, 0), Direction.Right, 1, Blue));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            var end = puzzle.DragTo(At(0, 5));

            Assert.That(red.State, Is.EqualTo(exits ? BlockState.Exiting : BlockState.InPlay));
            Assert.That(end, Is.EqualTo(exits ? At(0, 0) : At(0, Inset)));
        }

        [TestCase(1, 1, false, TestName = "Opening under the stem only: the arms stop it like a wall")]
        [TestCase(0, 3, true, TestName = "Opening as wide as the arms: exits")]
        public void ShapedBlock_PassesOnlyWhenEveryCellCrossesWithinTheOpening(int exitX, int length, bool exits)
        {
            // A T pointing down: its stem pokes into the opening first, the arms must follow.
            var shape = GridText.ParseShape(new[]
            {
                "###",
                ".#.",
            });
            var puzzle = Build(Board3x3, new[] { Block(Red, shape, 0, 0) },
                new Exit(new Cell(exitX, 0), Direction.Down, length, Red));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            var end = puzzle.DragTo(At(0, -3));

            Assert.That(red.State, Is.EqualTo(exits ? BlockState.Exiting : BlockState.InPlay));
            Assert.That(end, Is.EqualTo(exits ? At(0, 0) : At(0, -Inset)));
        }

        [Test]
        public void ExitOntoAnInnerWall_LeadsOut_EvenWithABlockPastTheWall()
        {
            // The opening is the top of (1, 0), onto the inner wall at (1, 1). Past the opening
            // the way is open: blue standing beyond the wall does not stop red.
            var board = new[]
            {
                "...",
                ".#.",
                "...",
            };
            var puzzle = Build(board, new[] { Square(Red, 1, 0), Square(Blue, 1, 2) },
                new Exit(new Cell(1, 0), Direction.Up, 1, Red),
                new Exit(new Cell(0, 0), Direction.Left, 1, Blue));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            puzzle.DragTo(At(1, 2));

            Assert.That(red.State, Is.EqualTo(BlockState.Exiting));
            Assert.That(red.Exit, Is.EqualTo(puzzle.Exits[0]));
        }

        [Test]
        public void ExitingBlock_CannotBePickedUpAndStillObstructs()
        {
            var puzzle = TopRedExit(Square(Red, 1, 1), Square(Blue, 0, 2));
            var red = puzzle.Blocks[0];
            var blue = puzzle.Blocks[1];
            puzzle.BeginDrag(red);
            puzzle.DragTo(At(1, 5));

            Assert.That(puzzle.CanMove(red), Is.False);
            Assert.That(puzzle.BeginDrag(red), Is.False);

            puzzle.BeginDrag(blue);
            Assert.That(puzzle.DragTo(At(2, 2)), Is.EqualTo(At(2 * Inset, 2)), "stops touching the exiting block");
        }

        [Test]
        public void CompleteExit_RemovesTheBlockAndFreesItsTiles()
        {
            var puzzle = TopRedExit(Square(Red, 1, 1), Square(Blue, 0, 2));
            var red = puzzle.Blocks[0];
            var blue = puzzle.Blocks[1];
            puzzle.BeginDrag(red);
            puzzle.DragTo(At(1, 5));

            puzzle.CompleteExit(red);

            Assert.That(red.State, Is.EqualTo(BlockState.Removed));
            Assert.That(puzzle.BlockAt(new Cell(1, 2)), Is.Null);
            Assert.That(puzzle.CanMove(red), Is.False);
            puzzle.BeginDrag(blue);
            Assert.That(puzzle.DragTo(At(2, 2)), Is.EqualTo(At(2, 2)), "slides through where red was");
        }

        [Test]
        public void CompleteExit_OnABlockThatIsNotExiting_ThrowsAndChangesNothing()
        {
            var level = new LevelDefinition(GridText.ParseBoard(Board3x3), new[] { Square(Red, 1, 1) },
                new[] { new Exit(new Cell(1, 2), Direction.Up, 1, Red) }, TimeSpan.FromMinutes(1));
            var puzzle = new Puzzle(level);
            var red = puzzle.Blocks[0];

            Assert.Throws<InvalidOperationException>(() => puzzle.CompleteExit(red), "in play");
            Assert.Throws<InvalidOperationException>(() => puzzle.CompleteExit(null));
            Assert.Throws<InvalidOperationException>(() => puzzle.CompleteExit(new Puzzle(level).Blocks[0]), "another puzzle's block");
            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.BlockAt(new Cell(1, 1)), Is.SameAs(red));

            puzzle.BeginDrag(red);
            puzzle.DragTo(At(1, 5));
            puzzle.CompleteExit(red);
            Assert.Throws<InvalidOperationException>(() => puzzle.CompleteExit(red), "already removed");
            Assert.That(red.State, Is.EqualTo(BlockState.Removed));
        }

        [Test]
        public void SameExitDrags_GiveTheSameResult()
        {
            var results = Enumerable.Range(0, 2).Select(_ =>
            {
                var puzzle = TopRedExit(Square(Red, 0, 0), Square(Blue, 2, 0));
                puzzle.BeginDrag(puzzle.Blocks[0]);
                puzzle.DragTo(At(0.7, 1.3));
                var end = puzzle.DragTo(At(1.02, 4));
                return (end, puzzle.Blocks[0].State);
            }).ToList();

            Assert.That(results[1], Is.EqualTo(results[0]));
            Assert.That(results[0].State, Is.EqualTo(BlockState.Exiting));
        }
    }
}

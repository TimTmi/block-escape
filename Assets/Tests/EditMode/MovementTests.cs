using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class MovementTests
    {
        private const int U = Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");

        private static readonly string[] OpenBoard =
        {
            "....",
            "....",
            "....",
        };

        /// <summary>How far past a tile line a block stops when its body touches an obstacle, in tiles.</summary>
        private const double Inset = (double)BlockShape.BodyInset / Position.UnitsPerTile;

        /// <summary>A position in tiles.</summary>
        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static BlockDefinition Block(ColorId color, BlockShape shape, int x, int y) =>
            new BlockDefinition(color, shape, new Cell(x, y));

        private static BlockDefinition Square(ColorId color, int x, int y) =>
            Block(color, BlockShape.Rectangle(1, 1), x, y);

        /// <summary>Each block color gets an exit under tile (i, 0), so row 0 must start with playable tiles.</summary>
        private static LevelDefinition Level(string[] board, params BlockDefinition[] blocks)
        {
            var exits = blocks.Select(b => b.Color).Distinct()
                .Select((color, i) => new Exit(new Cell(i, 0), Direction.Down, 1, color));
            return new LevelDefinition(GridText.ParseBoard(board), blocks, exits, TimeSpan.FromMinutes(1));
        }

        private static Puzzle Build(string[] board, params BlockDefinition[] blocks) => new Puzzle(Level(board, blocks));

        [Test]
        public void BeginDrag_PicksUpOneBlockAtATime()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0), Square(Blue, 3, 0));
            var red = puzzle.Blocks[0];
            var blue = puzzle.Blocks[1];

            Assert.That(puzzle.BeginDrag(red), Is.True);
            Assert.That(puzzle.DraggedBlock, Is.SameAs(red));

            Assert.That(puzzle.BeginDrag(blue), Is.False);
            Assert.That(puzzle.DraggedBlock, Is.SameAs(red));
            Assert.That(puzzle.BlockAt(new Cell(3, 0)), Is.SameAs(blue), "a refused pick-up changes nothing");
        }

        [Test]
        public void BeginDrag_RejectsNullAndBlocksOfAnotherPuzzle()
        {
            var level = Level(OpenBoard, Square(Red, 0, 0));
            var puzzle = new Puzzle(level);
            var other = new Puzzle(level);

            Assert.That(puzzle.BeginDrag(null), Is.False);
            Assert.That(puzzle.BeginDrag(other.Blocks[0]), Is.False);
            Assert.That(puzzle.DraggedBlock, Is.Null);
        }

        [Test]
        public void DragTo_InFreeSpace_ReachesSubTileTarget()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(1.5, 1.25)), Is.EqualTo(At(1.5, 1.25)));
            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(At(1.5, 1.25)));
        }

        [Test]
        public void DragTo_StopsWithItsBodyTouchingAnotherBlocksBody()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0), Square(Blue, 3, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            // Both bodies are inset, so red's tile reaches two insets into blue's.
            Assert.That(puzzle.DragTo(At(3.5, 0)), Is.EqualTo(At(2 + 2 * Inset, 0)), "body touching blue's body");
        }

        [Test]
        public void DragTo_StopsAtTheBoardEdge()
        {
            var puzzle = Build(OpenBoard, Square(Red, 1, 1));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(-2, 5)), Is.EqualTo(At(-Inset, 2 + Inset)));
        }

        [Test]
        public void DragTo_LongJumpCannotPassAWall()
        {
            var puzzle = Build(new[] { "..#.." }, Square(Red, 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(4, 0)), Is.EqualTo(At(1 + Inset, 0)));
        }

        [Test]
        public void DragTo_DiagonalIntoAnEdge_SlidesAlongIt()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 1));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(3, -2)), Is.EqualTo(At(3, -Inset)));
        }

        [Test]
        public void DragTo_Diagonal_SlidesUpABlockAndRoundsItsCorner()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0), Block(Blue, BlockShape.Rectangle(1, 2), 1, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(2, 2)), Is.EqualTo(At(2, 2)));
        }

        [Test]
        public void DragTo_OneLongDrag_EndsWhereShortDragsAlongTheSamePathEnd()
        {
            var level = Level(OpenBoard, Square(Red, 0, 0), Block(Blue, BlockShape.Rectangle(1, 2), 1, 0));
            var oneDrag = new Puzzle(level);
            var shortDrags = new Puzzle(level);
            oneDrag.BeginDrag(oneDrag.Blocks[0]);
            shortDrags.BeginDrag(shortDrags.Blocks[0]);

            oneDrag.DragTo(At(2, 2));
            for (int i = 1; i <= 20; i++)
                shortDrags.DragTo(At(0.1 * i, 0.1 * i));

            Assert.That(shortDrags.Blocks[0].Position, Is.EqualTo(oneDrag.Blocks[0].Position));
        }

        /// <summary>A horizontal wall with a gap at x = 1. Blocks start above it, left of the gap.</summary>
        private static readonly string[] WallWithGap =
        {
            "....",
            "#.##",
            "....",
        };

        [TestCase(0.5, false, TestName = "Finger left of the gap: waits against the wall")]
        [TestCase(0.94, false, TestName = "Body still over the wall: waits against the wall")]
        [TestCase(0.95, true, TestName = "Body just clear of the wall: goes through (wiggle room)")]
        [TestCase(1.0, true, TestName = "Finger lined up with the gap: goes through")]
        [TestCase(1.3, true, TestName = "Finger over the gap: goes through")]
        [TestCase(3.0, true, TestName = "Finger right of the gap: turns into it on the way")]
        public void DragTo_FingerBelowAWallWithAGap(double fingerX, bool goesThrough)
        {
            var puzzle = Build(WallWithGap, Square(Red, 0, 2));
            puzzle.BeginDrag(puzzle.Blocks[0]);
            var expected = At(fingerX, goesThrough ? 0 : 2 - Inset);

            Assert.That(puzzle.DragTo(At(fingerX, 0)), Is.EqualTo(expected));
            Assert.That(puzzle.DragTo(At(fingerX, 0)), Is.EqualTo(expected), "a still finger changes nothing more");
        }

        [TestCase(1.5, 0.0, 1.5, 0.0, TestName = "Already at the gap, finger steeply below: drops in")]
        [TestCase(3.5, 1.6, 3 + Inset, 2 - Inset, TestName = "Already at the gap, finger mostly sideways: slides on")]
        public void DragTo_AlreadyAtAGap_TakesTheAxisNearerTheDragDirection(double fingerX, double fingerY, double endX, double endY)
        {
            var puzzle = Build(WallWithGap, Square(Red, 1, 2));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(fingerX, fingerY)), Is.EqualTo(At(endX, endY)));
        }

        [Test]
        public void DragTo_FrameByFrame_SlidesAlongTheWallThenDropsThroughTheGap()
        {
            var puzzle = Build(WallWithGap, Square(Red, 0, 2));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            for (int i = 1; i <= 30; i++)
                Assert.That(puzzle.DragTo(At(0.1 * i, 0)), Is.EqualTo(At(0.1 * i, i < 10 ? 2 - Inset : 0)), $"frame {i}");
        }

        [Test]
        public void DragTo_WithMaxTravel_TurnsIntoTheGapAtThatSpeedInsteadOfJumping()
        {
            const int maxTravel = 250;
            var puzzle = Build(WallWithGap, Square(Red, 0, 2));
            var red = puzzle.Blocks[0];
            puzzle.BeginDrag(red);

            for (int frame = 1; frame <= 40; frame++)
            {
                var before = red.Position;
                puzzle.DragTo(At(3, 0), maxTravel);
                double moved = Math.Sqrt(Math.Pow(red.Position.X - before.X, 2) + Math.Pow(red.Position.Y - before.Y, 2));
                Assert.That(moved, Is.LessThanOrEqualTo(maxTravel + Puzzle.StepLength), $"frame {frame}");
            }
            Assert.That(red.Position, Is.EqualTo(At(3, 0)), "arrives in the end");
        }

        [Test]
        public void DragTo_WithMaxTravel_InOpenSpace_HeadsAlongTheStraightLine()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            var end = puzzle.DragTo(At(3, 2), 1000);

            // Distance from the line through (0, 0) and (3, 2), and along it.
            double across = Math.Abs(2.0 * end.X - 3.0 * end.Y) / Math.Sqrt(13);
            double along = (3.0 * end.X + 2.0 * end.Y) / Math.Sqrt(13);
            Assert.That(across, Is.LessThanOrEqualTo(Puzzle.StepLength));
            Assert.That(along, Is.EqualTo(1000).Within(Puzzle.StepLength));
        }

        [Test]
        public void DragTo_NegativeMaxTravel_ThrowsAndZeroChangesNothing()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.Throws<ArgumentOutOfRangeException>(() => puzzle.DragTo(At(2, 0), -1));
            Assert.That(puzzle.DragTo(At(2, 0), 0), Is.EqualTo(At(0, 0)));
        }

        [TestCase(0.9, true, TestName = "Body touching both bodies: goes through")]
        [TestCase(0.89, false, TestName = "Body over the left block's body: waits on it")]
        public void DragTo_GapBetweenTwoBlocks_HasTheWiggleOfBothInsets(double fingerX, bool goesThrough)
        {
            var puzzle = Build(new[] { "...", "...", "..." }, Square(Red, 0, 2), Square(Blue, 0, 1), Square(Blue, 2, 1));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(fingerX, 0)), Is.EqualTo(At(fingerX, goesThrough ? 0 : 2 - 2 * Inset)));
        }

        [Test]
        public void DragTo_SlidingAlongAWall_TurnsIntoTheFirstGap()
        {
            // Column x = 1 has gaps at rows 1 and 3. The first leads into a pocket, so taking
            // it ends under the wall at (2, 2) even though the finger is at (2, 3).
            var puzzle = Build(new[]
            {
                "...",
                ".##",
                "...",
                ".#.",
            }, Square(Red, 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(2, 3)), Is.EqualTo(At(2, 1 + Inset)));
        }

        [Test]
        public void DragTo_FrameByFrame_FingerBarelyPastAWall_TurnsIntoItsGap()
        {
            var puzzle = Build(new[]
            {
                "..#",
                "...",
                "..#",
                "..#",
            }, Square(Red, 1, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            for (int i = 1; i <= 30; i++)
                puzzle.DragTo(At(1.2, 0.1 * i));

            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(At(1.2, 2 + Inset)), "held in the gap by the wall above");
        }

        [Test]
        public void DragTo_AgainstAFlatEdge_KeepsFollowingThePointer()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(6, 1.3)), Is.EqualTo(At(3 + Inset, 1.3)), "slides along the edge at the finger's height");
        }

        [Test]
        public void DragTo_NonRectangularBlock_CollidesByItsCellsNotItsBounds()
        {
            // L-shape with its empty corner at the top right. Bounds-based collision would stop
            // near x = 0, where that corner meets blue; the arm stops it just past x = 1.
            var lShape = GridText.ParseShape(new[]
            {
                "#.",
                "##",
            });
            var puzzle = Build(OpenBoard, Block(Red, lShape, 0, 0), Square(Blue, 2, 1));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.DragTo(At(3, 0)), Is.EqualTo(At(1 + 2 * Inset, 0)));
        }

        [Test]
        public void DraggedBlock_IsNotParked_SoItCanMoveOverItsOwnStartTiles()
        {
            var puzzle = Build(OpenBoard, Block(Red, BlockShape.Rectangle(2, 1), 0, 0));
            puzzle.BeginDrag(puzzle.Blocks[0]);

            Assert.That(puzzle.BlockAt(new Cell(0, 0)), Is.Null);
            Assert.That(puzzle.DragTo(At(1, 0)), Is.EqualTo(At(1, 0)));
        }

        [Test]
        public void EndDrag_SnapsToTheNearestTile()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0));
            var red = puzzle.Blocks[0];

            puzzle.BeginDrag(red);
            puzzle.DragTo(At(1.4, 0.6));
            puzzle.EndDrag();
            Assert.That(red.Position, Is.EqualTo(At(1, 1)));

            puzzle.BeginDrag(red);
            puzzle.DragTo(At(2.5, 1));
            puzzle.EndDrag();
            Assert.That(red.Position, Is.EqualTo(At(3, 1)), "halfway rounds up");
        }

        [Test]
        public void EndDrag_ParksTheBlockWhereOthersCollideWithIt()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0), Square(Blue, 3, 0));
            var red = puzzle.Blocks[0];
            var blue = puzzle.Blocks[1];

            puzzle.BeginDrag(red);
            puzzle.DragTo(At(1.4, 0.6));
            puzzle.EndDrag();

            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(puzzle.BlockAt(new Cell(0, 0)), Is.Null);
            Assert.That(puzzle.BlockAt(new Cell(1, 1)), Is.SameAs(red));

            puzzle.BeginDrag(blue);
            puzzle.DragTo(At(3, 1));
            Assert.That(puzzle.DragTo(At(0, 1)), Is.EqualTo(At(2 - 2 * Inset, 1)));
        }

        [Test]
        public void DragToAndEndDrag_WithoutADrag_ThrowAndChangeNothing()
        {
            var puzzle = Build(OpenBoard, Square(Red, 0, 0));

            Assert.Throws<InvalidOperationException>(() => puzzle.DragTo(At(2, 2)));
            Assert.Throws<InvalidOperationException>(() => puzzle.EndDrag());
            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(At(0, 0)));
            Assert.That(puzzle.BlockAt(new Cell(0, 0)), Is.SameAs(puzzle.Blocks[0]));
        }

        [Test]
        public void SameDrags_GiveTheSameResult()
        {
            var level = Level(OpenBoard, Square(Red, 0, 0), Block(Blue, BlockShape.Rectangle(1, 2), 2, 0));
            var first = new Puzzle(level);
            var second = new Puzzle(level);

            foreach (var puzzle in new[] { first, second })
            {
                puzzle.BeginDrag(puzzle.Blocks[0]);
                puzzle.DragTo(At(3.3, 0.7));
                puzzle.DragTo(At(2.6, 2.9));
                puzzle.EndDrag();
                puzzle.BeginDrag(puzzle.Blocks[1]);
                puzzle.DragTo(At(-1, 3)); // up-left: away from the exits under row 0
                puzzle.EndDrag();
            }

            for (int i = 0; i < first.Blocks.Count; i++)
                Assert.That(second.Blocks[i].Position, Is.EqualTo(first.Blocks[i].Position));
        }
    }
}

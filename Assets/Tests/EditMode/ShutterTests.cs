using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class ShutterTests
    {
        private const int U = Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");
        private static readonly ColorId Green = new ColorId("green");

        /// <summary>The 2x2 top-right corner of the board, over the red block.</summary>
        private static readonly Cell[] Corner = { new Cell(2, 1), new Cell(3, 1), new Cell(2, 2), new Cell(3, 2) };

        /// <summary>
        /// A 4x3 board: a green block in the bottom-left corner with a green exit on its left
        /// (and, when layered, red inside), a blue block at the top of the second column with a
        /// blue exit above it, and a red block in the top-right corner with a red exit above it,
        /// hidden by a shutter over the 2x2 top-right corner (or cells) opening at opensAt.
        /// redLock locks the red block too.
        /// </summary>
        private static LevelDefinition NewLevel(int opensAt = 1, Cell[] cells = null, int redLock = 0, bool layered = false) => new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "....",
                "....",
                "....",
            }),
            new[]
            {
                new BlockDefinition(Green, BlockShape.Rectangle(1, 1), new Cell(0, 0), layered ? Red : (ColorId?)null),
                new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(1, 2)),
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(3, 2), requiredUnits: redLock),
            },
            new[]
            {
                new Exit(new Cell(0, 0), Direction.Left, 1, Green),
                new Exit(new Cell(1, 2), Direction.Up, 1, Blue),
                new Exit(new Cell(3, 2), Direction.Up, 1, Red),
            },
            TimeSpan.FromSeconds(60),
            new[] { new Shutter(cells ?? Corner, opensAt) });

        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static Block GreenBlock(Puzzle puzzle) => puzzle.Blocks[0];
        private static Block BlueBlock(Puzzle puzzle) => puzzle.Blocks[1];
        private static Block RedBlock(Puzzle puzzle) => puzzle.Blocks[2];

        /// <summary>Sends the green block (or its outer layer) out through the left exit and completes it.</summary>
        private static void FreeGreen(Puzzle puzzle)
        {
            Assert.That(puzzle.BeginDrag(GreenBlock(puzzle)), Is.True);
            puzzle.DragTo(At(-5, 0));
            puzzle.CompleteExit(GreenBlock(puzzle));
        }

        /// <summary>Drags the blue block as far right as it goes and drops it.</summary>
        private static Position PushBlueRight(Puzzle puzzle)
        {
            Assert.That(puzzle.BeginDrag(BlueBlock(puzzle)), Is.True);
            puzzle.DragTo(At(5, 2));
            puzzle.EndDrag();
            return BlueBlock(puzzle).Position;
        }

        [Test]
        public void HiddenBlock_CannotBePickedUp_NorStartsTheTimer()
        {
            var puzzle = new Puzzle(NewLevel());

            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.True);
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.Timer.IsStarted, Is.False);
            Assert.That(puzzle.IsHidden(BlueBlock(puzzle)), Is.False);
        }

        [Test]
        public void ClosedShutter_ObstructsBlocks_LikeAWall()
        {
            var puzzle = new Puzzle(NewLevel());

            Assert.That(puzzle.IsCovered(new Cell(2, 2)), Is.True);
            Assert.That(puzzle.IsFree(new Cell(2, 2)), Is.False);
            Assert.That(PushBlueRight(puzzle), Is.EqualTo(At(1, 2)));
        }

        [Test]
        public void Shutter_StaysClosed_WhileTheFreedBlockIsStillLeaving()
        {
            var puzzle = new Puzzle(NewLevel());
            puzzle.BeginDrag(GreenBlock(puzzle));
            puzzle.DragTo(At(-5, 0));
            Assert.That(GreenBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));

            Assert.That(puzzle.UnitsToOpen(puzzle.Shutters[0]), Is.EqualTo(1));
            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.True);
        }

        [Test]
        public void Shutter_OpensOnceEnoughUnitsAreFreed_RevealingItsTilesAndBlocks()
        {
            var puzzle = new Puzzle(NewLevel());

            FreeGreen(puzzle);

            Assert.That(puzzle.UnitsToOpen(puzzle.Shutters[0]), Is.Zero);
            Assert.That(Corner.Any(puzzle.IsCovered), Is.False);
            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.False);
            Assert.That(PushBlueRight(puzzle), Is.EqualTo(At(2, 2)), "stops against the red block");

            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.True);
            puzzle.DragTo(At(3, 5));
            Assert.That(RedBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));
        }

        [Test]
        public void UnitsToOpen_CountsDown_AndAnOuterLayerCounts()
        {
            var puzzle = new Puzzle(NewLevel(opensAt: 2, layered: true));
            Assert.That(puzzle.UnitsToOpen(puzzle.Shutters[0]), Is.EqualTo(2));

            FreeGreen(puzzle); // Its outer layer.
            Assert.That(puzzle.UnitsToOpen(puzzle.Shutters[0]), Is.EqualTo(1));
            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.True);

            Assert.That(puzzle.BeginDrag(BlueBlock(puzzle)), Is.True);
            puzzle.DragTo(At(1, 5));
            puzzle.CompleteExit(BlueBlock(puzzle));
            Assert.That(puzzle.UnitsToOpen(puzzle.Shutters[0]), Is.Zero);
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.True);
        }

        [Test]
        public void LockedBlockUnderAShutter_NeedsBoth()
        {
            var puzzle = new Puzzle(NewLevel(opensAt: 1, redLock: 2));

            FreeGreen(puzzle);
            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.False, "still locked");

            Assert.That(puzzle.BeginDrag(BlueBlock(puzzle)), Is.True);
            puzzle.DragTo(At(1, 5));
            puzzle.CompleteExit(BlueBlock(puzzle));
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.True);
        }

        [Test]
        public void Restart_ClosesTheShutterAgain()
        {
            var level = NewLevel();
            var puzzle = new Puzzle(level);
            FreeGreen(puzzle);

            var restarted = new Puzzle(level);

            Assert.That(restarted.UnitsToOpen(restarted.Shutters[0]), Is.EqualTo(1));
            Assert.That(restarted.IsHidden(RedBlock(restarted)), Is.True);
        }

        [Test]
        public void Shutter_OpeningBeforeTheLevelsTotal_IsValid()
        {
            Assert.That(NewLevel(opensAt: 1).Validate(), Is.Empty);
            Assert.That(NewLevel(opensAt: 2).Validate(), Is.Empty);
            Assert.That(NewLevel(opensAt: 3, layered: true).Validate(), Is.Empty);
        }

        [Test]
        public void Shutter_OpeningAtZero_IsRejected()
        {
            Assert.That(NewLevel(opensAt: 0).Validate(), Has.Exactly(1).Contains("Shutter 0 opens at 0 freed units; it must be at least 1"));
        }

        [Test]
        public void Shutter_OpeningAtTheLevelsTotal_IsRejected()
        {
            // Three units in all, and the red block's own unit is freed only after it moves.
            var errors = NewLevel(opensAt: 3).Validate();

            Assert.That(errors, Has.Exactly(1).Contains("Block 2 is under shutter 0, which opens at 3 freed units, but the blocks that can move before it free only 2"));
            Assert.That(errors, Has.Exactly(1).Contains("Shutter 0 opens at 3 freed units, but the level frees only 3"));
        }

        [Test]
        public void Shutter_OverAnUnplayableTile_IsRejected()
        {
            var cells = Corner.Append(new Cell(4, 2)).ToArray();

            Assert.That(NewLevel(cells: cells).Validate(), Has.Exactly(1).Contains("Shutter 0 covers (4, 2), which is not a playable tile"));
        }

        [Test]
        public void BlockPartlyUnderAShutter_IsRejected()
        {
            var level = new LevelDefinition(
                GridText.ParseBoard(new[] { "...", "..." }),
                new[]
                {
                    new BlockDefinition(Green, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Red, BlockShape.Rectangle(2, 1), new Cell(1, 1)),
                },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Green), new Exit(new Cell(1, 1), Direction.Up, 2, Red) },
                TimeSpan.FromSeconds(60),
                new[] { new Shutter(new[] { new Cell(2, 1), new Cell(2, 0) }, 1) });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("Block 1 lies partly under a shutter"));
        }

        [Test]
        public void OverlappingShutters_AreRejected()
        {
            var level = new LevelDefinition(
                GridText.ParseBoard(new[] { "...." }),
                new[] { new BlockDefinition(Green, BlockShape.Rectangle(1, 1), new Cell(0, 0)), new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(1, 0)) },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Green), new Exit(new Cell(1, 0), Direction.Up, 1, Blue) },
                TimeSpan.FromSeconds(60),
                new[] { new Shutter(new[] { new Cell(2, 0), new Cell(3, 0) }, 1), new Shutter(new[] { new Cell(3, 0) }, 1) });

            Assert.That(level.Validate(), Has.Exactly(1).Contains("Shutter 1 overlaps shutter 0 at (3, 0)"));
        }

        [Test]
        public void Shutter_WithNoTiles_CannotBeMade()
        {
            Assert.That(() => new Shutter(new Cell[0], 1), Throws.ArgumentException);
        }
    }
}

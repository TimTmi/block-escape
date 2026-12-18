using System;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    /// <summary>
    /// Locks and shutters together on the one freed-unit count (SPECS §3.6, §3.7, §3.11):
    /// several opening on the same unit, one opening the way to the next, progression
    /// changing while a block is held, and restart resetting all of it.
    /// </summary>
    public class ProgressionInteractionTests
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
        /// blue exit above it, locked at blueLock, and a red block in the top-right corner with
        /// a red exit above it, locked at redExitLock, hidden by a shutter over the 2x2
        /// top-right corner opening at opensAt.
        /// </summary>
        private static LevelDefinition NewLevel(int opensAt = 1, int blueLock = 0, int redExitLock = 0, bool layered = false) => new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "....",
                "....",
                "....",
            }),
            new[]
            {
                new BlockDefinition(Green, BlockShape.Rectangle(1, 1), new Cell(0, 0), layered ? Red : (ColorId?)null),
                new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(1, 2), requiredUnits: blueLock),
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(3, 2)),
            },
            new[]
            {
                new Exit(new Cell(0, 0), Direction.Left, 1, Green),
                new Exit(new Cell(1, 2), Direction.Up, 1, Blue),
                new Exit(new Cell(3, 2), Direction.Up, 1, Red, requiredUnits: redExitLock),
            },
            TimeSpan.FromSeconds(60),
            new[] { new Shutter(Corner, opensAt) });

        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static Block GreenBlock(Puzzle puzzle) => puzzle.Blocks[0];
        private static Block BlueBlock(Puzzle puzzle) => puzzle.Blocks[1];
        private static Block RedBlock(Puzzle puzzle) => puzzle.Blocks[2];
        private static Exit RedExit(Puzzle puzzle) => puzzle.Exits[2];
        private static Shutter TheShutter(Puzzle puzzle) => puzzle.Shutters[0];

        /// <summary>Drags the block out to target, through its exit, and drops it there: it is left Exiting.</summary>
        private static void StartLeaving(Puzzle puzzle, Block block, Position target)
        {
            Assert.That(puzzle.BeginDrag(block), Is.True);
            puzzle.DragTo(target);
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
        }

        private static void Free(Puzzle puzzle, Block block, Position target)
        {
            StartLeaving(puzzle, block, target);
            puzzle.CompleteExit(block);
        }

        private static void FreeGreen(Puzzle puzzle) => Free(puzzle, GreenBlock(puzzle), At(-5, 0));
        private static void FreeBlue(Puzzle puzzle) => Free(puzzle, BlueBlock(puzzle), At(1, 5));
        private static void FreeRed(Puzzle puzzle) => Free(puzzle, RedBlock(puzzle), At(3, 5));

        [Test]
        public void OneFreedUnit_OpensAShutterAndALockSharingItsCount_Together()
        {
            var puzzle = new Puzzle(NewLevel(opensAt: 1, blueLock: 1, redExitLock: 1));

            FreeGreen(puzzle);

            Assert.That(puzzle.UnitsToOpen(TheShutter(puzzle)), Is.Zero);
            Assert.That(puzzle.UnitsToUnlock(BlueBlock(puzzle)), Is.Zero);
            Assert.That(puzzle.UnitsToUnlock(RedExit(puzzle)), Is.Zero);
            StartLeaving(puzzle, RedBlock(puzzle), At(3, 5));
        }

        [Test]
        public void EachUnitFreed_OpensTheWayToTheNext_UntilTheLevelIsWon()
        {
            // Green opens the shutter; the red block it hid frees the unit that unlocks blue.
            var puzzle = new Puzzle(NewLevel(opensAt: 1, blueLock: 2));
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.CanMove(BlueBlock(puzzle)), Is.False);

            FreeGreen(puzzle);
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.True);
            Assert.That(puzzle.CanMove(BlueBlock(puzzle)), Is.False, "blue needs the red block's unit too");

            FreeRed(puzzle);
            Assert.That(puzzle.CanMove(BlueBlock(puzzle)), Is.True);
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing));

            FreeBlue(puzzle);
            Assert.That(puzzle.FreedUnits, Is.EqualTo(3));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
        }

        [Test]
        public void ARevealedBlock_WaitsForItsLockedExit()
        {
            var puzzle = new Puzzle(NewLevel(opensAt: 1, redExitLock: 2));
            FreeGreen(puzzle);
            var red = RedBlock(puzzle);

            Assert.That(puzzle.BeginDrag(red), Is.True);
            puzzle.DragTo(At(3, 5));
            puzzle.EndDrag();
            Assert.That(red.State, Is.EqualTo(BlockState.InPlay), "the exit is still a wall");
            Assert.That(red.Position, Is.EqualTo(At(3, 2)));

            FreeBlue(puzzle);
            StartLeaving(puzzle, red, At(3, 5));
        }

        [Test]
        public void AShutterOpeningWhileABlockIsHeldAgainstIt_LetsTheHeldBlockOn()
        {
            // Green's exit animation ends while blue is held against the fog.
            var puzzle = new Puzzle(NewLevel(opensAt: 1));
            var green = GreenBlock(puzzle);
            var blue = BlueBlock(puzzle);
            StartLeaving(puzzle, green, At(-5, 0));

            Assert.That(puzzle.BeginDrag(blue), Is.True);
            puzzle.DragTo(At(5, 2));
            Assert.That(blue.Position.NearestCell(), Is.EqualTo(new Cell(1, 2)), "stopped by the closed shutter");

            puzzle.CompleteExit(green);
            puzzle.DragTo(At(5, 2));
            puzzle.EndDrag();

            Assert.That(blue.Position, Is.EqualTo(At(2, 2)), "stops against the red block it revealed");
        }

        [Test]
        public void AnExitUnlockingWhileABlockIsHeldAgainstIt_TakesTheHeldBlockIn()
        {
            // Blue's exit animation ends while red is held against its locked exit.
            var puzzle = new Puzzle(NewLevel(opensAt: 1, redExitLock: 2));
            var blue = BlueBlock(puzzle);
            var red = RedBlock(puzzle);
            FreeGreen(puzzle);
            StartLeaving(puzzle, blue, At(1, 5));

            Assert.That(puzzle.BeginDrag(red), Is.True);
            puzzle.DragTo(At(3, 5));
            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));

            puzzle.CompleteExit(blue);
            puzzle.DragTo(At(3, 5));

            Assert.That(red.State, Is.EqualTo(BlockState.Exiting));
            Assert.That(red.Exit, Is.SameAs(RedExit(puzzle)));
        }

        [Test]
        public void PeelingALayer_OpensWhatItCounts_WhileTheBlockItLeftStaysOnTheBoard()
        {
            var puzzle = new Puzzle(NewLevel(opensAt: 1, blueLock: 1, layered: true));
            var green = GreenBlock(puzzle);

            FreeGreen(puzzle);

            Assert.That(puzzle.FreedUnits, Is.EqualTo(1));
            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.CanMove(BlueBlock(puzzle)), Is.True);
            Assert.That(green.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(green.Color, Is.EqualTo(Red));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing));
        }

        [Test]
        public void Restart_ClosesAndLocksEverythingAgain()
        {
            var level = NewLevel(opensAt: 1, blueLock: 2, redExitLock: 1);
            var puzzle = new Puzzle(level);
            FreeGreen(puzzle);
            FreeRed(puzzle);

            var restarted = new Puzzle(level);

            Assert.That(restarted.FreedUnits, Is.Zero);
            Assert.That(restarted.UnitsToOpen(TheShutter(restarted)), Is.EqualTo(1));
            Assert.That(restarted.IsHidden(RedBlock(restarted)), Is.True);
            Assert.That(restarted.UnitsToUnlock(BlueBlock(restarted)), Is.EqualTo(2));
            Assert.That(restarted.UnitsToUnlock(RedExit(restarted)), Is.EqualTo(1));
        }

        [Test]
        public void AUnitFreedAfterLosing_OpensTheShutterAndLock_ButNothingCanBePickedUp()
        {
            // SPECS §3.13: an exit animation may finish after the loss, and its unit still counts.
            var puzzle = new Puzzle(NewLevel(opensAt: 1, blueLock: 1));
            StartLeaving(puzzle, GreenBlock(puzzle), At(-5, 0));
            puzzle.Advance(TimeSpan.FromSeconds(60));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));

            puzzle.CompleteExit(GreenBlock(puzzle));

            Assert.That(puzzle.UnitsToOpen(TheShutter(puzzle)), Is.Zero);
            Assert.That(puzzle.IsHidden(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.UnitsToUnlock(BlueBlock(puzzle)), Is.Zero);
            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.BeginDrag(BlueBlock(puzzle)), Is.False);
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(TimeSpan.Zero));
        }

        [Test]
        public void ALockOnlyAHiddenBlockCouldOpen_UnderAShutterWaitingOnIt_IsRejected()
        {
            // Without the shutter, green and red free the two units blue needs; with it, red
            // waits for blue's unit while blue waits for red's.
            Assert.That(NewLevel(opensAt: 1, blueLock: 2).Validate(), Is.Empty);

            var errors = NewLevel(opensAt: 2, blueLock: 2).Validate();

            Assert.That(errors, Has.Exactly(1).Contains("Block 1 unlocks at 2 freed units, but the blocks that can unlock before it free only 1"));
            Assert.That(errors, Has.Exactly(1).Contains("Block 2 is under shutter 0, which opens at 2 freed units, but the blocks that can move before it free only 1"));
        }
    }
}

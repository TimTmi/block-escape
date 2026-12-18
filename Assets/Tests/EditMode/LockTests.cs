using System;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class LockTests
    {
        private const int U = Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");
        private static readonly ColorId Green = new ColorId("green");

        /// <summary>
        /// A 3x3 board: a green block in the bottom-left corner with a green exit on its left
        /// (and, when layered, blue inside with a blue exit below it), and a red block at the
        /// centre with a red exit at the top middle. blockLock locks the red block, exitLock the
        /// red exit, greenLock the green block.
        /// </summary>
        private static LevelDefinition NewLevel(int blockLock = 0, int exitLock = 0, bool layered = false, int greenLock = 0) => new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "...",
                "...",
                "...",
            }),
            new[]
            {
                new BlockDefinition(Green, BlockShape.Rectangle(1, 1), new Cell(0, 0), layered ? Blue : (ColorId?)null, greenLock),
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 1), requiredUnits: blockLock),
            },
            new[]
            {
                new Exit(new Cell(0, 0), Direction.Left, 1, Green),
                new Exit(new Cell(0, 0), Direction.Down, 1, Blue),
                new Exit(new Cell(1, 2), Direction.Up, 1, Red, exitLock),
            },
            TimeSpan.FromSeconds(60));

        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static Block GreenBlock(Puzzle puzzle) => puzzle.Blocks[0];
        private static Block RedBlock(Puzzle puzzle) => puzzle.Blocks[1];
        private static Exit RedExit(Puzzle puzzle) => puzzle.Exits[2];

        /// <summary>Sends the green block (or its outer layer) out through the left exit and completes it.</summary>
        private static void FreeGreen(Puzzle puzzle)
        {
            Assert.That(puzzle.BeginDrag(GreenBlock(puzzle)), Is.True);
            puzzle.DragTo(At(-5, 0));
            puzzle.CompleteExit(GreenBlock(puzzle));
        }

        [Test]
        public void LockedBlock_CannotBePickedUp_NorStartsTheTimer()
        {
            var puzzle = new Puzzle(NewLevel(blockLock: 1));

            Assert.That(puzzle.UnitsToUnlock(RedBlock(puzzle)), Is.EqualTo(1));
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(puzzle.Timer.IsStarted, Is.False);
        }

        [Test]
        public void BlocksAndExitsWithNoLock_NeedNothing()
        {
            var puzzle = new Puzzle(NewLevel());

            Assert.That(puzzle.UnitsToUnlock(RedBlock(puzzle)), Is.Zero);
            Assert.That(puzzle.UnitsToUnlock(RedExit(puzzle)), Is.Zero);
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.True);
        }

        [Test]
        public void LockedBlock_StaysLocked_WhileTheFreedBlockIsStillLeaving()
        {
            var puzzle = new Puzzle(NewLevel(blockLock: 1));
            puzzle.BeginDrag(GreenBlock(puzzle));
            puzzle.DragTo(At(-5, 0));
            Assert.That(GreenBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));

            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.False);
        }

        [Test]
        public void LockedBlock_UnlocksOnceEnoughUnitsAreFreed_ForGood()
        {
            var puzzle = new Puzzle(NewLevel(blockLock: 1));

            FreeGreen(puzzle);

            Assert.That(puzzle.UnitsToUnlock(RedBlock(puzzle)), Is.Zero);
            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.True);
            puzzle.DragTo(At(1, 5));
            Assert.That(RedBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));
        }

        [Test]
        public void AnOuterLayerLeaving_CountsTowardsUnlocking()
        {
            var puzzle = new Puzzle(NewLevel(blockLock: 1, layered: true));

            FreeGreen(puzzle);

            Assert.That(GreenBlock(puzzle).State, Is.EqualTo(BlockState.InPlay), "only its layer left");
            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.True);
        }

        [Test]
        public void UnitsToUnlock_CountsDown_AsUnitsAreFreed()
        {
            var puzzle = new Puzzle(NewLevel(blockLock: 2, layered: true));
            Assert.That(puzzle.UnitsToUnlock(RedBlock(puzzle)), Is.EqualTo(2));

            FreeGreen(puzzle); // The outer layer.
            Assert.That(puzzle.UnitsToUnlock(RedBlock(puzzle)), Is.EqualTo(1));

            Assert.That(puzzle.BeginDrag(GreenBlock(puzzle)), Is.True);
            puzzle.DragTo(At(0, -5));
            puzzle.CompleteExit(GreenBlock(puzzle));
            Assert.That(puzzle.UnitsToUnlock(RedBlock(puzzle)), Is.Zero);
        }

        [Test]
        public void LockedExit_IsWallToItsColor()
        {
            var puzzle = new Puzzle(NewLevel(exitLock: 1));
            var red = RedBlock(puzzle);
            Assert.That(puzzle.UnitsToUnlock(RedExit(puzzle)), Is.EqualTo(1));
            Assert.That(puzzle.CanExitThrough(red, RedExit(puzzle)), Is.False);

            Assert.That(puzzle.BeginDrag(red), Is.True);
            puzzle.DragTo(At(1, 5));

            Assert.That(red.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.DraggedBlock, Is.SameAs(red));
            Assert.That(red.Position.NearestCell(), Is.EqualTo(new Cell(1, 2)));
            Assert.That(red.Position.Y, Is.LessThanOrEqualTo(2 * U + BlockShape.BodyInset), "stopped against the wall, not poking into the opening");
        }

        [TestCase(0, BlockState.Exiting)]
        [TestCase(1, BlockState.InPlay)]
        public void PushedTowardsAnExitItIsBeside_SnapsInOnlyWhenTheExitIsUnlocked(int exitLock, BlockState expected)
        {
            // A third of a tile off the opening is too far to enter it; only the exit snap could take it.
            var puzzle = new Puzzle(NewLevel(exitLock: exitLock));
            var red = RedBlock(puzzle);

            Assert.That(puzzle.BeginDrag(red), Is.True);
            puzzle.DragTo(At(1.3, 5));

            Assert.That(red.State, Is.EqualTo(expected));
        }

        [Test]
        public void LockedExit_OpensOnceEnoughUnitsAreFreed()
        {
            var puzzle = new Puzzle(NewLevel(exitLock: 1));

            FreeGreen(puzzle);
            Assert.That(puzzle.UnitsToUnlock(RedExit(puzzle)), Is.Zero);
            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.True);
            puzzle.DragTo(At(1, 5));

            Assert.That(RedBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));
            Assert.That(RedBlock(puzzle).Exit, Is.SameAs(RedExit(puzzle)));
        }

        [Test]
        public void Restart_LocksEverythingAgain()
        {
            var puzzle = new Puzzle(NewLevel(blockLock: 1, exitLock: 1));
            FreeGreen(puzzle);

            var restarted = new Puzzle(puzzle.Level);

            Assert.That(restarted.UnitsToUnlock(RedBlock(restarted)), Is.EqualTo(1));
            Assert.That(restarted.UnitsToUnlock(RedExit(restarted)), Is.EqualTo(1));
        }

        [Test]
        public void NegativeLocks_AreRejected()
        {
            Assert.That(NewLevel(blockLock: -1).Validate(), Has.Exactly(1).Contains("Block 1 needs -1 freed units"));
            Assert.That(NewLevel(exitLock: -1).Validate(), Has.Exactly(1).Contains("Exit 2 needs -1 freed units"));
        }

        [Test]
        public void BlockLock_UpToWhatTheOtherBlocksFree_IsValid()
        {
            Assert.That(NewLevel(blockLock: 1).Validate(), Is.Empty);
            Assert.That(NewLevel(blockLock: 2, layered: true).Validate(), Is.Empty);
        }

        [Test]
        public void BlockLock_BeyondWhatTheOtherBlocksFree_IsRejected()
        {
            // The red block's own unit cannot count: it is freed only after it moves.
            Assert.That(NewLevel(blockLock: 2).Validate(), Has.Exactly(1).Contains("Block 1 unlocks at 2 freed units, but the blocks that can unlock before it free only 1"));
        }

        [Test]
        public void BlocksThatOnlyEachOtherCouldUnlock_AreRejected()
        {
            // Each would open once the other leaves, but neither can move first.
            Assert.That(NewLevel(blockLock: 1, greenLock: 1).Validate(), Has.Exactly(2).Contains("but the blocks that can unlock before it free only 0"));
        }

        [Test]
        public void ExitLock_BelowTheLevelsTotal_IsValid()
        {
            Assert.That(NewLevel(exitLock: 1).Validate(), Is.Empty);
            Assert.That(NewLevel(exitLock: 2, layered: true).Validate(), Is.Empty);
        }

        [Test]
        public void ExitLock_AtTheLevelsTotal_IsRejected()
        {
            // Two units in all: once both are freed, no block is left to use the exit.
            Assert.That(NewLevel(exitLock: 2).Validate(), Has.Exactly(1).Contains("Exit 2 unlocks at 2 freed units, but the level frees only 2"));
        }
    }
}

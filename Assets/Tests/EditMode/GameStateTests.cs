using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class GameStateTests
    {
        private const int U = Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("red");
        private static readonly ColorId Blue = new ColorId("blue");
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

        /// <summary>
        /// A 3x3 board: red at the centre leaves through the top middle, blue at the bottom
        /// right leaves through the right side of its tile.
        /// </summary>
        private static LevelDefinition Level() => new LevelDefinition(
            GridText.ParseBoard(new[]
            {
                "...",
                "...",
                "...",
            }),
            new[]
            {
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 1)),
                new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(2, 0)),
            },
            new[]
            {
                new Exit(new Cell(1, 2), Direction.Up, 1, Red),
                new Exit(new Cell(2, 0), Direction.Right, 1, Blue),
            },
            Limit);

        /// <summary>A position in tiles.</summary>
        private static Position At(double x, double y) =>
            new Position((int)Math.Round(x * U), (int)Math.Round(y * U));

        private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

        private static Block RedBlock(Puzzle puzzle) => puzzle.Blocks[0];
        private static Block BlueBlock(Puzzle puzzle) => puzzle.Blocks[1];

        /// <summary>Picks a block up and drops it again, which starts the timer.</summary>
        private static void Touch(Puzzle puzzle, Block block)
        {
            Assert.That(puzzle.BeginDrag(block), Is.True);
            puzzle.EndDrag();
        }

        private static void DragRedIntoItsExit(Puzzle puzzle)
        {
            puzzle.BeginDrag(RedBlock(puzzle));
            puzzle.DragTo(At(1, 5));
            Assert.That(RedBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));
        }

        private static void DragBlueIntoItsExit(Puzzle puzzle)
        {
            puzzle.BeginDrag(BlueBlock(puzzle));
            puzzle.DragTo(At(5, 0));
            Assert.That(BlueBlock(puzzle).State, Is.EqualTo(BlockState.Exiting));
        }

        [Test]
        public void NewPuzzle_IsPlayingWithAFullTimerThatHasNotStarted()
        {
            var puzzle = new Puzzle(Level());

            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing));
            Assert.That(puzzle.Timer.Duration, Is.EqualTo(Limit));
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Limit));
            Assert.That(puzzle.Timer.IsStarted, Is.False);
        }

        [Test]
        public void BeforeTheFirstPickUp_NoTimePasses()
        {
            var puzzle = new Puzzle(Level());

            puzzle.Advance(Seconds(90));

            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Limit));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing));
        }

        [Test]
        public void FirstPickUp_StartsTheTimer_EvenWithoutMoving()
        {
            var puzzle = new Puzzle(Level());

            Touch(puzzle, RedBlock(puzzle));
            puzzle.Advance(Seconds(5));

            Assert.That(puzzle.Timer.IsStarted, Is.True);
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Seconds(55)));
        }

        [Test]
        public void RefusedPickUp_DoesNotStartTheTimer()
        {
            var puzzle = new Puzzle(Level());

            Assert.That(puzzle.BeginDrag(null), Is.False);
            Assert.That(puzzle.BeginDrag(new Puzzle(Level()).Blocks[0]), Is.False, "another puzzle's block");
            puzzle.Advance(Seconds(5));

            Assert.That(puzzle.Timer.IsStarted, Is.False);
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Limit));
        }

        [Test]
        public void Advance_AddsUpSmallSteps()
        {
            var puzzle = new Puzzle(Level());
            Touch(puzzle, RedBlock(puzzle));

            for (int frame = 0; frame < 60; frame++)
                puzzle.Advance(TimeSpan.FromMilliseconds(50));

            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Seconds(57)));
        }

        [Test]
        public void WhilePaused_NoTimePasses_ThenItContinues()
        {
            var puzzle = new Puzzle(Level());
            Touch(puzzle, RedBlock(puzzle));

            puzzle.Timer.IsPaused = true;
            puzzle.Advance(Seconds(10));
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Limit));

            puzzle.Timer.IsPaused = false;
            puzzle.Advance(Seconds(10));
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Seconds(50)));
        }

        [Test]
        public void PausedBeforeTheFirstMove_StaysPausedOnceStarted()
        {
            var puzzle = new Puzzle(Level());
            puzzle.Timer.IsPaused = true;

            Touch(puzzle, RedBlock(puzzle));
            puzzle.Advance(Seconds(10));

            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Limit));
        }

        [Test]
        public void DuringAnExitAnimation_TimeKeepsPassing()
        {
            var puzzle = new Puzzle(Level());
            DragRedIntoItsExit(puzzle);

            puzzle.Advance(Seconds(5));

            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Seconds(55)), "blue is still in play");
        }

        [Test]
        public void NegativeTime_ThrowsAndChangesNothing()
        {
            var puzzle = new Puzzle(Level());
            Touch(puzzle, RedBlock(puzzle));

            Assert.Throws<ArgumentOutOfRangeException>(() => puzzle.Advance(Seconds(-1)));
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Limit));
        }

        [Test]
        public void TimeRunningOut_LosesTheLevel_AndStopsAtZero()
        {
            var puzzle = new Puzzle(Level());
            Touch(puzzle, RedBlock(puzzle));

            puzzle.Advance(Seconds(59));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing));

            puzzle.Advance(Seconds(5));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
            Assert.That(puzzle.Timer.HasExpired, Is.True);
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(TimeSpan.Zero));
        }

        [Test]
        public void AfterLosing_NoBlockCanBePickedUp()
        {
            var puzzle = new Puzzle(Level());
            Touch(puzzle, RedBlock(puzzle));
            puzzle.Advance(Limit);

            Assert.That(puzzle.CanMove(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.BeginDrag(RedBlock(puzzle)), Is.False);
            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(puzzle.BlockAt(new Cell(1, 1)), Is.SameAs(RedBlock(puzzle)));
        }

        [Test]
        public void TimeRunningOutMidDrag_DropsTheBlockSnapped_AndEndsTheDrag()
        {
            var puzzle = new Puzzle(Level());
            var red = RedBlock(puzzle);
            puzzle.BeginDrag(red);
            puzzle.DragTo(At(0.3, 1.2));

            puzzle.Advance(Limit);

            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(red.Position, Is.EqualTo(At(0, 1)));
            Assert.That(puzzle.BlockAt(new Cell(0, 1)), Is.SameAs(red));
            Assert.Throws<InvalidOperationException>(() => puzzle.DragTo(At(2, 2)));
            Assert.Throws<InvalidOperationException>(() => puzzle.EndDrag());
            Assert.That(red.Position, Is.EqualTo(At(0, 1)));
        }

        [Test]
        public void AnExitAnimationPlayingWhenTimeRunsOut_MayStillFinish_AndTheLevelStaysLost()
        {
            var puzzle = new Puzzle(Level());
            DragRedIntoItsExit(puzzle);
            puzzle.Advance(Limit);

            puzzle.CompleteExit(RedBlock(puzzle));

            Assert.That(RedBlock(puzzle).State, Is.EqualTo(BlockState.Removed));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
        }

        [Test]
        public void RemovingSomeBlocks_KeepsPlaying()
        {
            var puzzle = new Puzzle(Level());
            DragRedIntoItsExit(puzzle);
            puzzle.CompleteExit(RedBlock(puzzle));

            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing));
        }

        [Test]
        public void RemovingTheLastBlock_WinsTheLevel_AndNothingMoreHappens()
        {
            var puzzle = new Puzzle(Level());
            DragRedIntoItsExit(puzzle);
            DragBlueIntoItsExit(puzzle);
            puzzle.CompleteExit(RedBlock(puzzle));
            puzzle.Advance(Seconds(3));
            puzzle.CompleteExit(BlueBlock(puzzle));

            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
            puzzle.Advance(Seconds(120));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
            Assert.That(puzzle.Timer.HasExpired, Is.False);
        }

        [Test]
        public void OnceNoBlockIsInPlay_TheTimerStops_SoTheLastExitAnimationCannotLose()
        {
            var puzzle = new Puzzle(Level());
            DragRedIntoItsExit(puzzle);
            puzzle.Advance(Seconds(50));
            DragBlueIntoItsExit(puzzle);

            puzzle.Advance(Seconds(30));
            Assert.That(puzzle.Timer.Remaining, Is.EqualTo(Seconds(10)));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Playing), "won only once the animations finish");

            puzzle.CompleteExit(RedBlock(puzzle));
            puzzle.CompleteExit(BlueBlock(puzzle));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
        }

        [Test]
        public void Restart_RestoresTheStartingState()
        {
            var level = Level();
            var played = new Puzzle(level);
            DragRedIntoItsExit(played);
            played.CompleteExit(RedBlock(played));
            played.BeginDrag(BlueBlock(played));
            played.DragTo(At(0, 2));
            played.EndDrag();
            played.Timer.IsPaused = true;
            played.Timer.IsPaused = false;
            played.Advance(Limit);
            Assert.That(played.Status, Is.EqualTo(PuzzleStatus.Lost));

            var restarted = new Puzzle(level);

            Assert.That(restarted.Status, Is.EqualTo(PuzzleStatus.Playing));
            Assert.That(restarted.Timer.Remaining, Is.EqualTo(Limit));
            Assert.That(restarted.Timer.IsStarted, Is.False);
            Assert.That(restarted.Timer.IsPaused, Is.False);
            Assert.That(restarted.DraggedBlock, Is.Null);
            Assert.That(restarted.Blocks.Select(b => b.State), Is.All.EqualTo(BlockState.InPlay));
            Assert.That(restarted.Blocks.Select(b => b.Exit), Is.All.Null);
            Assert.That(RedBlock(restarted).Position, Is.EqualTo(At(1, 1)));
            Assert.That(BlueBlock(restarted).Position, Is.EqualTo(At(2, 0)));
            Assert.That(restarted.BlockAt(new Cell(1, 1)), Is.SameAs(RedBlock(restarted)));
            Assert.That(restarted.BlockAt(new Cell(2, 0)), Is.SameAs(BlueBlock(restarted)));
            Assert.That(restarted.BlockAt(new Cell(0, 2)), Is.Null);
        }

        [Test]
        public void SameActionsAndTimes_GiveTheSameResult()
        {
            var results = Enumerable.Range(0, 2).Select(_ =>
            {
                var puzzle = new Puzzle(Level());
                DragRedIntoItsExit(puzzle);
                puzzle.Advance(TimeSpan.FromMilliseconds(16.7));
                puzzle.CompleteExit(RedBlock(puzzle));
                puzzle.BeginDrag(BlueBlock(puzzle));
                puzzle.DragTo(At(0.4, 1.6));
                puzzle.Advance(Seconds(30.25));
                puzzle.EndDrag();
                puzzle.Advance(Seconds(40));
                return (puzzle.Status, puzzle.Timer.Remaining, BlueBlock(puzzle).Position);
            }).ToList();

            Assert.That(results[1], Is.EqualTo(results[0]));
            Assert.That(results[0].Status, Is.EqualTo(PuzzleStatus.Lost));
        }
    }
}

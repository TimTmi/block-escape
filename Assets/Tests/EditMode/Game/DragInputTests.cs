using System;
using System.Collections.Generic;
using BlockEscape.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockEscape.Game.Tests
{
    public class DragInputTests
    {
        private static readonly ColorId Red = new ColorId("Red");
        private static readonly ColorId Blue = new ColorId("Blue");

        /// <summary>Long enough to cross any test board at the default speed (20 tiles per second).</summary>
        private const float OneSecond = 1f;

        private GameObject _root;
        private BoardView _board;
        private DragInput _input;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Level");
            _root.transform.position = new Vector3(-2f, 1f, 0f);
            _board = _root.AddComponent<BoardView>();
            using (var so = new SerializedObject(_board))
            {
                so.FindProperty("_rowHeight").floatValue = 0.5f;
                so.FindProperty("_height").floatValue = 0.25f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            _input = _root.AddComponent<DragInput>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void Press_OnATopFace_PicksThatBlock()
        {
            // Two blocks in a column: the lower block's top is drawn over the upper one's front.
            var puzzle = Bind(new[] { ".", ".", "." },
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 1)));

            _input.Press(Top(0.5f, 0.9f));

            Assert.That(puzzle.DraggedBlock, Is.SameAs(puzzle.Blocks[0]));
        }

        [Test]
        public void Press_OnAFrontFaceWithNoBlockBelow_PicksThatBlock()
        {
            var puzzle = Bind(new[] { ".", "." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 1)));

            // Floor point (0.5, 1.1) is under the top of (0, 0), which is empty, and on the front of (0, 1).
            _input.Press(_board.ToWorld(new Vector2(0.5f, 1.1f)));

            Assert.That(puzzle.DraggedBlock, Is.SameAs(puzzle.Blocks[0]));
        }

        [Test]
        public void Press_WhereALeavingBlockStillStands_PicksTheBlockBehindIt()
        {
            // The lower block slides out towards the camera but holds its tile until it is
            // gone, so the point drawn on its top face is now the upper block's front.
            var board = GridText.ParseBoard(new[] { ".", "." });
            var puzzle = new Puzzle(new LevelDefinition(board,
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 1)),
                },
                new[] { new Exit(new Cell(0, 0), Direction.Down, 1, Red), new Exit(new Cell(0, 1), Direction.Up, 1, Blue) },
                TimeSpan.FromMinutes(1)));
            _input.Bind(puzzle, _board, camera: null);
            puzzle.BeginDrag(puzzle.Blocks[0]);
            puzzle.DragTo(new Position(0, -3 * Position.UnitsPerTile));
            Assume.That(puzzle.Blocks[0].State, Is.EqualTo(BlockState.Exiting));

            _input.Press(Top(0.5f, 0.9f));

            Assert.That(puzzle.DraggedBlock, Is.SameAs(puzzle.Blocks[1]));
        }

        [Test]
        public void Press_WhereALayeredBlockLosesItsLayer_PicksNothing()
        {
            // Like above, but the lower block is red over green: only its layer slides out, the
            // green block stays drawn on its tile, so it still covers the upper block's front.
            var green = new ColorId("Green");
            var board = GridText.ParseBoard(new[] { ".", "." });
            var puzzle = new Puzzle(new LevelDefinition(board,
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0), green),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 1)),
                },
                new[]
                {
                    new Exit(new Cell(0, 0), Direction.Down, 1, Red),
                    new Exit(new Cell(0, 0), Direction.Left, 1, green),
                    new Exit(new Cell(0, 1), Direction.Up, 1, Blue),
                },
                TimeSpan.FromMinutes(1)));
            _input.Bind(puzzle, _board, camera: null);
            puzzle.BeginDrag(puzzle.Blocks[0]);
            puzzle.DragTo(new Position(0, -3 * Position.UnitsPerTile));
            Assume.That(puzzle.Blocks[0].State, Is.EqualTo(BlockState.Exiting));

            _input.Press(Top(0.5f, 0.9f));

            Assert.That(puzzle.DraggedBlock, Is.Null);
        }

        [Test]
        public void Press_OnAnEmptyTile_PicksNothing()
        {
            var puzzle = Bind(new[] { "..", ".." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)));

            _input.Press(Top(1.5f, 1.5f));
            _input.Drag(Top(0.5f, 0.5f), OneSecond);
            _input.Release();

            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(new Position(0, 0)));
        }

        [Test]
        public void Press_OnAClosedShutter_PicksNothing_NotTheBlockBehindIt()
        {
            // The shutter over (0, 0) is drawn over the front of the blue block behind it.
            var board = GridText.ParseBoard(new[] { "..", ".." });
            var puzzle = new Puzzle(new LevelDefinition(board,
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 1)),
                },
                new[] { new Exit(new Cell(1, 0), Direction.Right, 1, Red), new Exit(new Cell(0, 1), Direction.Left, 1, Blue) },
                TimeSpan.FromMinutes(1),
                new[] { new Shutter(new[] { new Cell(0, 0) }, 1) }));
            _input.Bind(puzzle, _board, camera: null);

            // On the shutter's top; the floor point under it, (0.5, 1.4), is the blue block's front.
            _input.Press(Top(0.5f, 0.9f));

            Assert.That(puzzle.DraggedBlock, Is.Null);
        }

        [Test]
        public void Drag_KeepsTheGrabPointUnderThePointer_AndReleaseSnaps()
        {
            var puzzle = Bind(new[] { "...." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)));
            var block = puzzle.Blocks[0];

            _input.Press(Top(0.8f, 0.5f));
            _input.Drag(Top(2.2f, 0.5f), OneSecond);

            Assert.That(block.Position, Is.EqualTo(new Position(1400, 0)));

            _input.Release();

            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(block.Position, Is.EqualTo(new Position(1000, 0)));
        }

        [Test]
        public void Drag_StopsTouchingABlock()
        {
            var puzzle = Bind(new[] { "...." },
                new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(2, 0)));

            _input.Press(Top(0.5f, 0.5f));
            _input.Drag(Top(3.5f, 0.5f), OneSecond);

            // Both bodies are inset, so they touch two insets past the tile line.
            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(new Position(1000 + 2 * BlockShape.BodyInset, 0)));
        }

        [Test]
        public void Drag_MovesNoFasterThanTheSpeed()
        {
            var puzzle = Bind(new[] { "......" }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)));

            _input.Press(Top(0.5f, 0.5f));
            _input.Drag(Top(4.5f, 0.5f), 0.1f);

            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(new Position(2000, 0)), "20 tiles per second for 0.1 s");
        }

        [Test]
        public void Drag_IntoAMatchingExit_StartsItsExit_AndReleaseDoesNothing()
        {
            var puzzle = Bind(new[] { "..." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)));
            var block = puzzle.Blocks[0];

            _input.Press(Top(0.5f, 0.5f));
            _input.Drag(Top(4f, 0.5f), OneSecond);
            _input.Drag(Top(5f, 0.5f), OneSecond);
            _input.Release();

            // BlocksView removes it once its way out has played.
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(block.Position, Is.EqualTo(new Position(2000, 0)), "flush against the exit");
        }

        [Test]
        public void DragAndRelease_AfterTimeRanOutMidDrag_DoNothing()
        {
            var puzzle = Bind(new[] { "..." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)));

            _input.Press(Top(0.5f, 0.5f));
            puzzle.Advance(TimeSpan.FromMinutes(2));
            _input.Drag(Top(1.5f, 0.5f), OneSecond);
            _input.Release();
            _input.Press(Top(0.5f, 0.5f));

            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
            Assert.That(puzzle.DraggedBlock, Is.Null);
            Assert.That(puzzle.Blocks[0].Position, Is.EqualTo(new Position(0, 0)));
        }

        /// <summary>A puzzle on the board rows, with a red exit on the right of the bottom-right tile, bound to the input.</summary>
        private Puzzle Bind(string[] rows, params BlockDefinition[] blocks)
        {
            var board = GridText.ParseBoard(rows);
            var exits = new List<Exit> { new Exit(new Cell(rows[0].Length - 1, 0), Direction.Right, 1, Red) };
            if (Array.Exists(blocks, block => block.Color == Blue))
                exits.Add(new Exit(new Cell(0, 0), Direction.Left, 1, Blue));
            var puzzle = new Puzzle(new LevelDefinition(board, blocks, exits, TimeSpan.FromMinutes(1)));
            _input.Bind(puzzle, _board, camera: null);
            return puzzle;
        }

        /// <summary>The world point drawn at board point (x, y) on the raised top faces.</summary>
        private Vector3 Top(float x, float y) => _board.ToWorld(new Vector2(x, y)) + new Vector3(0f, 0.25f, 0f);
    }
}

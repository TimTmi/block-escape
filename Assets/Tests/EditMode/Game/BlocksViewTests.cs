using System;
using System.Collections.Generic;
using System.Linq;
using BlockEscape.Core;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockEscape.Game.Tests
{
    public class BlocksViewTests
    {
        private const float Tolerance = 1e-5f;
        private const float Inset = BlockShape.BodyInset / (float)Position.UnitsPerTile;
        private static readonly ColorId Red = new ColorId("Red");
        private static readonly ColorId Blue = new ColorId("Blue");
        private static readonly Dictionary<ColorId, Color> Colors = new Dictionary<ColorId, Color> { { Red, Color.red } };

        private GameObject _boardRoot;
        private GameObject _blocksRoot;
        private BoardView _board;

        [SetUp]
        public void SetUp()
        {
            _boardRoot = new GameObject("Board");
            _boardRoot.transform.position = new Vector3(-2f, 1f, 0f);
            _board = _boardRoot.AddComponent<BoardView>();
            using (var so = new SerializedObject(_board))
            {
                so.FindProperty("_rowHeight").floatValue = 0.5f;
                so.FindProperty("_height").floatValue = 0.25f;
                so.FindProperty("_frontShade").floatValue = 0.5f;
                // Steady and instant: which pieces light up, not how; HighlightTests covers that.
                so.FindProperty("_highlight.Amount").floatValue = 0.5f;
                so.FindProperty("_highlight.PulseDepth").floatValue = 0f;
                so.FindProperty("_highlight.Fade").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            _blocksRoot = new GameObject("Blocks");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_blocksRoot);
            Object.DestroyImmediate(_boardRoot);
        }

        [Test]
        public void Sync_BeforeBuild_DoesNothing()
        {
            // A level that fails to load never reaches Build; LateUpdate must not throw every frame.
            var view = _blocksRoot.AddComponent<BlocksView>();

            Assert.DoesNotThrow(() => view.Sync(0.1f));
        }

        [Test]
        public void Build_RaisesTheTopAndShadesAFrontFaceUnderEachOpenBottom()
        {
            // L shape: cell (0, 1) sits on (0, 0), so only the bottom row shows a front face.
            var shape = new BlockShape(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1) });
            var puzzle = NewPuzzle(new[] { "...", "..." }, new BlockDefinition(Red, shape, new Cell(1, 0)));
            var view = _blocksRoot.AddComponent<BlocksView>();

            view.Build(puzzle, _board, Colors);

            var block = _blocksRoot.transform.GetChild(0);
            Assert.That(block.position, Is.EqualTo(_board.ToWorld(new Vector2(1f, 0f))));

            var tops = Faces("top").ToList();
            var fronts = Faces("front").ToList();
            Assert.That(tops.Select(top => top.name), Is.EquivalentTo(new[] { "Cell (0, 0) top", "Cell (0, 0) top", "Cell (1, 0) top", "Cell (0, 1) top" }));
            Assert.That(fronts.Select(front => front.name), Is.EquivalentTo(new[] { "Cell (0, 0) front", "Cell (1, 0) front" }));
            Assert.That(tops.Select(top => top.color), Is.All.EqualTo(Color.red));
            Assert.That(fronts.Select(front => front.color), Is.All.EqualTo(new Color(0.5f, 0f, 0f, 1f)));
            Assert.That(tops.Select(top => top.sortingOrder), Is.All.GreaterThan(fronts[0].sortingOrder));

            // Cell (0, 0): outline sides inset, inner sides flush, and the concave corner at
            // (1, 1) cut by the inset, like the body. The top is lifted by the height and the
            // front fills the gap down to the body's bottom edge.
            var cornerTops = tops.Where(face => face.name == "Cell (0, 0) top").Select(LocalRect).OrderBy(rect => rect.yMin).ToList();
            AssertRect(cornerTops[0], Inset, Inset * 0.5f + 0.25f, 1f, (1f - Inset) * 0.5f + 0.25f);
            AssertRect(cornerTops[1], Inset, (1f - Inset) * 0.5f + 0.25f, 1f - Inset, 0.5f + 0.25f);
            AssertRect(LocalRect(fronts.Single(face => face.name == "Cell (0, 0) front")), Inset, Inset * 0.5f, 1f, Inset * 0.5f + 0.25f);
            AssertRect(LocalRect(tops.Single(face => face.name == "Cell (1, 0) top")), 1f, Inset * 0.5f + 0.25f, 2f - Inset, 0.5f - Inset * 0.5f + 0.25f);
            AssertRect(LocalRect(tops.Single(face => face.name == "Cell (0, 1) top")), Inset, 0.5f + 0.25f, 1f - Inset, 1f - Inset * 0.5f + 0.25f);
        }

        [Test]
        public void Build_UnderAConcaveCorner_TheFrontFaceRunsOnToTheCorner()
        {
            // Shape "##" over "#.": the bottom edge of cell (1, 1) continues left past its tile
            // to the concave corner at x = 1 - inset, so that strip needs a front face too.
            var shape = new BlockShape(new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1) });
            var puzzle = NewPuzzle(new[] { "..", ".." }, new BlockDefinition(Red, shape, new Cell(0, 0)));
            var view = _blocksRoot.AddComponent<BlocksView>();

            view.Build(puzzle, _board, Colors);

            var tops = Faces("top").Where(face => face.name == "Cell (0, 1) top").Select(LocalRect).OrderBy(rect => rect.xMin).ToList();
            var fronts = Faces("front").ToList();
            Assert.That(tops, Has.Count.EqualTo(2));
            AssertRect(tops[0], Inset, 0.5f + 0.25f, 1f - Inset, 1f - Inset * 0.5f + 0.25f);
            AssertRect(tops[1], 1f - Inset, (1f + Inset) * 0.5f + 0.25f, 1f, 1f - Inset * 0.5f + 0.25f);
            AssertRect(LocalRect(fronts.Single(face => face.name == "Cell (0, 1) front")), 1f - Inset, (1f + Inset) * 0.5f, 1f, (1f + Inset) * 0.5f + 0.25f);
            AssertRect(LocalRect(fronts.Single(face => face.name == "Cell (1, 1) front")), 1f, (1f + Inset) * 0.5f, 2f - Inset, (1f + Inset) * 0.5f + 0.25f);
        }

        [Test]
        public void Build_TheNearWallCoversTheFrontOfABottomRowBlock()
        {
            // Pieces taller than the near wall's band (0.25 > (0.3 + inset) * 0.5): the block's
            // front reaches up into the wall's front, which stands nearer, so must cover it.
            var puzzle = NewPuzzle(new[] { ".." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 0)));
            _board.Build(puzzle.Board, puzzle.Exits, puzzle.Shutters, Colors);
            var view = _blocksRoot.AddComponent<BlocksView>();

            view.Build(puzzle, _board, Colors);

            var blockFront = Faces("front").Single();
            var wallFronts = _boardRoot.GetComponentsInChildren<SpriteRenderer>().Where(sprite => sprite.name == "Wall (1, -1) front").ToList();
            Assert.That(wallFronts, Is.Not.Empty);
            Assert.That(wallFronts.Select(front => LocalRect(front).yMax), Is.All.GreaterThan(LocalRect(blockFront).yMin), "the faces overlap");
            Assert.That(wallFronts.Select(front => front.sortingOrder), Is.All.GreaterThan(blockFront.sortingOrder));
        }

        [Test]
        public void Sync_AnExitingBlockSlidesOutThroughItsExit_ThenIsRemovedAndHidden()
        {
            var puzzle = NewPuzzle(new[] { ".", ".", "." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                new Exit(new Cell(0, 2), Direction.Up, 1, Red));
            var block = puzzle.Blocks[0];
            var view = NewBlocksView(exitSpeed: 10f);
            view.Build(puzzle, _board, Colors);
            var blockView = _blocksRoot.transform.GetChild(0);

            puzzle.BeginDrag(block);
            puzzle.DragTo(new Position(0, 1500));
            view.Sync(0f);
            Assert.That(ShownY(blockView), Is.EqualTo(1.5f).Within(Tolerance));

            puzzle.DragTo(new Position(0, 5000));
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
            view.Sync(0.1f);

            // From where it was drawn, at 10 tiles a second, towards 0.3 tiles (the wall) past the
            // opening at y = 3. Its top face reaches past the exit's edge and is cut there; its
            // front is still short of it.
            Assert.That(ShownY(blockView), Is.EqualTo(2.5f).Within(Tolerance));
            Assert.That(ShownX(blockView), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting), "still leaving");
            Assert.That(blockView.gameObject.activeSelf, Is.True);
            float cut = _board.ExitCut(block.Exit);
            var top = WorldRect(Faces("top").Single());
            Assert.That(top.yMax, Is.EqualTo(cut).Within(Tolerance));
            Assert.That(top.yMin, Is.EqualTo(1f + 2.5f * 0.5f + Inset * 0.5f + 0.25f).Within(Tolerance), "only the far end cut");
            Assert.That(WorldRect(Faces("front").Single()).yMax, Is.LessThan(cut));

            view.Sync(0.1f);

            Assert.That(block.State, Is.EqualTo(BlockState.Removed));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
            Assert.That(ShownY(blockView), Is.EqualTo(3.3f).Within(Tolerance));
            Assert.That(blockView.gameObject.activeSelf, Is.False);
            Assert.DoesNotThrow(() => view.Sync(1f), "removed once");
        }

        [Test]
        public void Sync_TwoBlocksLeaving_EachIsCutOnlyAtItsOwnExit()
        {
            // Red leaves up into the inner wall at (1, 2), so its way out runs on over (1, 3),
            // where blue is leaving up through the top edge. Red's cut must not touch blue.
            var colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { Blue, Color.blue } };
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { "...", "...", ".#.", "...", "..." }),
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(1, 3)),
                },
                new[] { new Exit(new Cell(1, 1), Direction.Up, 1, Red), new Exit(new Cell(1, 4), Direction.Up, 1, Blue) },
                TimeSpan.FromMinutes(1)));
            var red = puzzle.Blocks[0];
            var blue = puzzle.Blocks[1];
            var view = NewBlocksView(exitSpeed: 10f);
            view.Build(puzzle, _board, colors);
            var blueView = _blocksRoot.transform.GetChild(1);
            var blueFaces = blueView.GetComponentsInChildren<SpriteRenderer>().ToList();
            var built = blueFaces.Select(LocalRect).ToList();
            foreach (var block in new[] { blue, red })
            {
                puzzle.BeginDrag(block);
                puzzle.DragTo(new Position(1000, 6000));
                Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
            }

            view.Sync(0.05f);

            // Red is drawn half a tile up, blue at 3.5: blue's front lies past red's cut.
            Assert.That(ShownY(blueView), Is.EqualTo(3.5f).Within(Tolerance));
            Assert.That(blueFaces.Select(face => WorldRect(face).yMin), Has.Some.GreaterThan(_board.ExitCut(red.Exit)));
            Assert.That(blueFaces.Select(face => face.gameObject.activeSelf), Is.All.True);
            for (int i = 0; i < built.Count; i++)
                AssertRect(LocalRect(blueFaces[i]), built[i].xMin, built[i].yMin, built[i].xMax, built[i].yMax);
        }

        [Test]
        public void Sync_ABlockSnappedOntoAnExit_SlidesSidewaysOntoItsLineFirst()
        {
            var puzzle = NewPuzzle(new[] { "...", "...", "..." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 0)),
                new Exit(new Cell(1, 2), Direction.Up, 1, Red));
            var block = puzzle.Blocks[0];
            var view = NewBlocksView(exitSpeed: 10f);
            view.Build(puzzle, _board, Colors);
            var blockView = _blocksRoot.transform.GetChild(0);

            puzzle.BeginDrag(block);
            puzzle.DragTo(new Position(1300, 2000));
            view.Sync(0f);
            puzzle.DragTo(new Position(1300, 2200));
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting), "snapped onto the exit");

            view.Sync(0.02f);
            Assert.That(ShownX(blockView), Is.EqualTo(1.1f).Within(Tolerance), "sideways first");
            Assert.That(ShownY(blockView), Is.EqualTo(2f).Within(Tolerance));

            view.Sync(0.02f);
            Assert.That(ShownX(blockView), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(ShownY(blockView), Is.EqualTo(2.1f).Within(Tolerance), "then out with the rest of the step");
        }

        [Test]
        public void Sync_TheWayOutPlaysOn_WhileAnotherBlockIsDragged_AndAfterTheLevelIsLost()
        {
            var level = new LevelDefinition(GridText.ParseBoard(new[] { "..", ".." }),
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 0)),
                },
                new[] { new Exit(new Cell(0, 1), Direction.Up, 1, Red) },
                TimeSpan.FromMinutes(1));
            var puzzle = new Puzzle(level);
            var (leaving, other) = (puzzle.Blocks[0], puzzle.Blocks[1]);
            var view = NewBlocksView(exitSpeed: 10f);
            view.Build(puzzle, _board, Colors);
            var leavingView = _blocksRoot.transform.GetChild(0);

            puzzle.BeginDrag(leaving);
            puzzle.DragTo(new Position(0, 5000));
            view.Sync(0.05f);
            float started = ShownY(leavingView);

            Assert.That(puzzle.BeginDrag(other), Is.True, "the animation does not hold up input");
            puzzle.DragTo(new Position(1000, 1000));
            view.Sync(0.05f);
            Assert.That(ShownY(leavingView), Is.EqualTo(started + 0.5f).Within(Tolerance), "a drag does not hold it up");

            puzzle.Advance(TimeSpan.FromMinutes(2));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
            view.Sync(1f);

            Assert.That(leaving.State, Is.EqualTo(BlockState.Removed), "losing does not stop it");
            Assert.That(other.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Lost));
        }

        [Test]
        public void Sync_TheDraggedBlockFollowsExactly_AReleasedOneEasesOntoItsTile()
        {
            var puzzle = NewPuzzle(new[] { "...." }, new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)));
            var block = puzzle.Blocks[0];
            var view = _blocksRoot.AddComponent<BlocksView>();
            view.Build(puzzle, _board, Colors);
            var blockView = _blocksRoot.transform.GetChild(0);

            puzzle.BeginDrag(block);
            puzzle.DragTo(new Position(1400, 0));
            view.Sync(0f);
            Assert.That(ShownX(blockView), Is.EqualTo(1.4f).Within(Tolerance), "dragged: no lag");

            puzzle.EndDrag();
            view.Sync(0.02f);
            float x = ShownX(blockView);
            Assert.That(x, Is.LessThan(1.4f - Tolerance).And.GreaterThan(1f + Tolerance), "on its way to the snapped tile");

            view.Sync(1f);
            Assert.That(blockView.position, Is.EqualTo(_board.ToWorld(new Vector2(1f, 0f))), "settled exactly");
        }

        [Test]
        public void Sync_HighlightsThePickedUpBlockAndItsExit_UntilDropped()
        {
            var blue = new ColorId("Blue");
            var colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { blue, Color.blue } };
            var level = new LevelDefinition(GridText.ParseBoard(new[] { "..." }),
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(blue, BlockShape.Rectangle(1, 1), new Cell(2, 0)),
                },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Red), new Exit(new Cell(2, 0), Direction.Right, 1, blue) },
                TimeSpan.FromMinutes(1));
            var puzzle = new Puzzle(level);
            _board.Build(puzzle.Board, puzzle.Exits, puzzle.Shutters, colors);
            var view = _blocksRoot.AddComponent<BlocksView>();
            view.Build(puzzle, _board, colors);
            var red = _blocksRoot.transform.GetChild(0).GetComponentsInChildren<SpriteRenderer>();
            var other = _blocksRoot.transform.GetChild(1).GetComponentsInChildren<SpriteRenderer>();
            var redExit = BoardFaces("Exit Left", "top");
            var blueExit = BoardFaces("Exit Right", "top");

            puzzle.BeginDrag(puzzle.Blocks[0]);
            view.Sync(0f);

            Assert.That(red.Single(face => face.name.EndsWith(" top")).color, Is.EqualTo(new Color(1f, 0.5f, 0.5f)));
            Assert.That(red.Single(face => face.name.EndsWith(" front")).color, Is.EqualTo(new Color(0.75f, 0.5f, 0.5f)));
            Assert.That(other.Single(face => face.name.EndsWith(" top")).color, Is.EqualTo(Color.blue));
            Assert.That(redExit.Select(top => top.color), Is.All.EqualTo(new Color(1f, 0.5f, 0.5f)));
            Assert.That(blueExit.Select(top => top.color), Is.All.EqualTo(Color.blue));

            puzzle.EndDrag();
            view.Sync(0f);

            Assert.That(red.Single(face => face.name.EndsWith(" top")).color, Is.EqualTo(Color.red));
            Assert.That(redExit.Select(top => top.color), Is.All.EqualTo(Color.red));
        }

        [Test]
        public void Build_ALayeredBlock_ShowsItsOuterLayer_WithTheInnerColorInTheMiddleOfItsTop()
        {
            var colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { Blue, Color.blue } };
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { "." }),
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0), Blue) },
                new[] { new Exit(new Cell(0, 0), Direction.Up, 1, Red), new Exit(new Cell(0, 0), Direction.Down, 1, Blue) },
                TimeSpan.FromMinutes(1)));
            var view = NewBlocksView(exitSpeed: 10f);

            view.Build(puzzle, _board, colors);

            var top = Faces("top").Single(face => face.name.StartsWith("Cell"));
            var core = Faces("top").Single(face => face.name.StartsWith("Core"));
            Assert.That(top.color, Is.EqualTo(Color.red));
            var front = Faces("front").Single();
            Assert.That(front.color, Is.EqualTo(new Color(0.5f, 0f, 0f, 1f)));
            Assert.That(front.sortingOrder, Is.GreaterThan((int)DrawOrder.BlockFront), "drawn over the inner block when it slides off towards the camera");
            Assert.That(core.color, Is.EqualTo(Color.blue));
            Assert.That(core.sortingOrder, Is.GreaterThan(top.sortingOrder));
            AssertRect(LocalRect(core), 0.25f, 0.25f * 0.5f + 0.25f, 0.75f, 0.75f * 0.5f + 0.25f);
            Assert.That(Faces("top").Count(), Is.EqualTo(2), "the inner block stays hidden under its layer");
        }

        [Test]
        public void Sync_ALayeredBlocksOuterLayerSlidesOut_LeavingTheInnerBlockInPlace()
        {
            // Red over blue in the middle of a column: red leaves up, blue then down.
            var colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { Blue, Color.blue } };
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { ".", ".", "." }),
                new[] { new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 1), Blue) },
                new[] { new Exit(new Cell(0, 2), Direction.Up, 1, Red), new Exit(new Cell(0, 0), Direction.Down, 1, Blue) },
                TimeSpan.FromMinutes(1)));
            var block = puzzle.Blocks[0];
            var view = NewBlocksView(exitSpeed: 10f);
            view.Build(puzzle, _board, colors);
            var blockView = _blocksRoot.transform.GetChild(0);
            var layer = blockView.Find("Outer layer");

            puzzle.BeginDrag(block);
            puzzle.DragTo(new Position(0, 1500));
            view.Sync(0f);
            puzzle.DragTo(new Position(0, 5000));
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
            view.Sync(0.1f);

            // The layer slides on up from where the block was drawn, at 10 tiles a second, towards
            // 0.3 tiles past the opening; the blue block is shown under it and eases flush onto the
            // top tile.
            Assert.That(ShownY(layer), Is.EqualTo(2.5f).Within(Tolerance));
            Assert.That(ShownY(blockView), Is.EqualTo(2f).Within(0.05f));
            Assert.That(blockView.GetComponentsInChildren<SpriteRenderer>().Select(face => face.color.b), Is.All.GreaterThan(0f), "only blue faces left on the block");
            Assert.That(Faces("top").Where(face => face.color == Color.blue && face.name.StartsWith("Cell")), Is.Not.Empty);
            // Leaving up, the layer moves behind the inner block: its front goes under the inner block's.
            var innerFront = blockView.GetComponentsInChildren<SpriteRenderer>().Single(face => face.name.EndsWith(" front"));
            var layerFront = layer.GetComponentsInChildren<SpriteRenderer>().Single(face => face.name.EndsWith(" front"));
            Assert.That(layerFront.sortingOrder, Is.LessThan(innerFront.sortingOrder));
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting), "still leaving");

            view.Sync(0.1f);

            Assert.That(block.State, Is.EqualTo(BlockState.InPlay));
            Assert.That(block.Color, Is.EqualTo(Blue));
            Assert.That(layer.gameObject.activeSelf, Is.False);
            Assert.That(blockView.gameObject.activeSelf, Is.True);
            Assert.That(Faces("top").Select(face => face.color), Is.All.EqualTo(Color.blue));

            // The blue block then leaves like any block, all of it.
            puzzle.BeginDrag(block);
            puzzle.DragTo(new Position(0, -5000));
            Assert.That(block.State, Is.EqualTo(BlockState.Exiting));
            view.Sync(1f);

            Assert.That(block.State, Is.EqualTo(BlockState.Removed));
            Assert.That(blockView.gameObject.activeSelf, Is.False);
            Assert.That(puzzle.Status, Is.EqualTo(PuzzleStatus.Won));
        }

        [Test]
        public void Sync_ALockedBlock_IsCoveredWithWhatItNeeds_ThenFadesToItsColorOnceUnlocked()
        {
            // Blue leaves left; the red block on its right is locked until then.
            var colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { Blue, Color.blue } };
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { ".." }),
                new[]
                {
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(1, 0), requiredUnits: 1),
                },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Blue), new Exit(new Cell(1, 0), Direction.Right, 1, Red) },
                TimeSpan.FromMinutes(1)));
            _board.Build(puzzle.Board, puzzle.Exits, puzzle.Shutters, colors);
            var view = _blocksRoot.AddComponent<BlocksView>();
            view.Build(puzzle, _board, colors);
            var redView = _blocksRoot.transform.GetChild(1);
            var cover = redView.Find("Lock");

            view.Sync(0f);

            Assert.That(cover.gameObject.activeSelf, Is.True);
            var coverTops = cover.GetComponentsInChildren<SpriteRenderer>().Where(face => face.name.EndsWith(" top")).ToList();
            var blockTops = redView.GetComponentsInChildren<SpriteRenderer>().Where(face => face.name.EndsWith(" top")).Except(coverTops).ToList();
            Assert.That(coverTops.Select(top => top.color), Is.All.EqualTo(_board.LockColor));
            Assert.That(coverTops.Select(top => top.sortingOrder), Is.All.GreaterThan(blockTops.Max(top => top.sortingOrder)), "drawn over the block");
            Assert.That(coverTops.Select(WorldRect), Is.EquivalentTo(blockTops.Select(WorldRect)), "hides all of it");
            var label = cover.GetComponentInChildren<TMP_Text>();
            Assert.That(label.text, Is.EqualTo("1"));
            Assert.That((Vector2)label.transform.localPosition, Is.EqualTo(new Vector2(0.5f, 0.5f)), "middle of its top: half a tile across, half a row up, raised 0.25");

            puzzle.BeginDrag(puzzle.Blocks[0]);
            puzzle.DragTo(new Position(-5 * Position.UnitsPerTile, 0));
            puzzle.CompleteExit(puzzle.Blocks[0]);
            view.Sync(0.2f); // Half the default 0.4 s fade.

            Assert.That(cover.gameObject.activeSelf, Is.True);
            Assert.That(coverTops.Select(top => top.color.a), Is.All.EqualTo(0.5f).Within(Tolerance), "fading from the lock color to the block's under it");

            view.Sync(0.2f);

            Assert.That(cover.gameObject.activeSelf, Is.False);
            Assert.That(puzzle.BeginDrag(puzzle.Blocks[1]), Is.True);
        }

        [Test]
        public void Sync_ABlockUnderAClosedShutter_IsHiddenUnderDriftingFog_ThenShowsAsTheFogClearsOnceOpen()
        {
            // Blue leaves left; the shutter over the red block on the right opens then.
            var colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { Blue, Color.blue } };
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { "..." }),
                new[]
                {
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(2, 0)),
                },
                new[] { new Exit(new Cell(0, 0), Direction.Left, 1, Blue), new Exit(new Cell(2, 0), Direction.Right, 1, Red) },
                TimeSpan.FromMinutes(1),
                new[] { new Shutter(new[] { new Cell(2, 0) }, 1) }));
            _board.Build(puzzle.Board, puzzle.Exits, puzzle.Shutters, colors);
            var view = _blocksRoot.AddComponent<BlocksView>();
            view.Build(puzzle, _board, colors);
            var redView = _blocksRoot.transform.GetChild(1);
            var redTops = redView.GetComponentsInChildren<SpriteRenderer>().Where(face => face.name.EndsWith(" top")).ToList();

            view.Sync(0f);

            Assert.That(redView.gameObject.activeSelf, Is.False, "hidden by the shutter");
            var fog = _boardRoot.GetComponentsInChildren<SpriteRenderer>().Where(sprite => sprite.name.StartsWith("Fog")).ToList();
            Assert.That(fog, Has.Count.EqualTo(5), "a puff in the middle of the tile and one towards each corner");
            var middle = WorldRect(fog[0]);
            Assert.That(redTops.Select(WorldRect).All(top => middle.Contains(top.min) && middle.Contains(top.max)), Is.True, "covers the block's top");
            Assert.That(fog.Select(puff => puff.sortingOrder), Is.All.GreaterThan(redTops.Max(top => top.sortingOrder)));
            var before = fog.Select(puff => puff.transform.position).ToList();
            var label = _boardRoot.GetComponentInChildren<TMP_Text>();
            Assert.That(label.text, Is.EqualTo("1"));

            puzzle.BeginDrag(puzzle.Blocks[0]);
            puzzle.DragTo(new Position(-5 * Position.UnitsPerTile, 0));
            puzzle.CompleteExit(puzzle.Blocks[0]);
            view.Sync(0.2f); // Half the default 0.4 s fade.

            Assert.That(redView.gameObject.activeSelf, Is.True, "shows through the clearing fog");
            Assert.That(fog.Select(puff => puff.color.a), Is.All.EqualTo(0.5f).Within(Tolerance));
            Assert.That(fog.Select(puff => puff.transform.position), Is.Not.EqualTo(before), "drifting");
            Assert.That(label.alpha, Is.EqualTo(0.5f).Within(Tolerance));

            view.Sync(0.2f);

            Assert.That(fog.Select(puff => puff.gameObject.activeInHierarchy), Is.All.False);
            Assert.That(puzzle.BeginDrag(puzzle.Blocks[1]), Is.True);
        }

        private List<SpriteRenderer> BoardFaces(string piece, string face) =>
            _boardRoot.GetComponentsInChildren<SpriteRenderer>().Where(sprite => sprite.name.StartsWith(piece) && sprite.name.EndsWith(" " + face)).ToList();

        private float ShownX(Transform blockView) => _board.WorldToTiles(blockView.position).x;

        private float ShownY(Transform blockView) => _board.WorldToTiles(blockView.position).y;

        private BlocksView NewBlocksView(float exitSpeed)
        {
            var view = _blocksRoot.AddComponent<BlocksView>();
            using (var so = new SerializedObject(view))
            {
                so.FindProperty("_exitSpeed").floatValue = exitSpeed;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return view;
        }

        private static Puzzle NewPuzzle(string[] board, BlockDefinition block, params Exit[] exits)
        {
            if (exits.Length == 0)
                exits = new[] { new Exit(new Cell(0, 0), Direction.Down, 1, Red) };
            return new Puzzle(new LevelDefinition(GridText.ParseBoard(board), new[] { block }, exits, TimeSpan.FromMinutes(1)));
        }

        private IEnumerable<SpriteRenderer> Faces(string face) =>
            _blocksRoot.GetComponentsInChildren<SpriteRenderer>().Where(sprite => sprite.name.EndsWith(" " + face));

        private static Rect LocalRect(SpriteRenderer sprite)
        {
            var center = (Vector2)sprite.transform.localPosition;
            var size = (Vector2)sprite.transform.localScale;
            return new Rect(center - size / 2f, size);
        }

        private static Rect WorldRect(SpriteRenderer sprite)
        {
            var center = (Vector2)sprite.transform.position;
            var size = (Vector2)sprite.transform.lossyScale;
            return new Rect(center - size / 2f, size);
        }

        private static void AssertRect(Rect rect, float xMin, float yMin, float xMax, float yMax)
        {
            Assert.That(rect.xMin, Is.EqualTo(xMin).Within(Tolerance), "xMin");
            Assert.That(rect.yMin, Is.EqualTo(yMin).Within(Tolerance), "yMin");
            Assert.That(rect.xMax, Is.EqualTo(xMax).Within(Tolerance), "xMax");
            Assert.That(rect.yMax, Is.EqualTo(yMax).Within(Tolerance), "yMax");
        }
    }
}

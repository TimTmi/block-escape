using System.Collections.Generic;
using System.Linq;
using BlockEscape.Core;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace BlockEscape.Game.Tests
{
    public class BoardViewTests
    {
        private const float Tolerance = 1e-5f;
        private static readonly ColorId Red = new ColorId("Red");
        private static readonly ColorId Blue = new ColorId("Blue");
        private static readonly Dictionary<ColorId, Color> Colors = new Dictionary<ColorId, Color> { { Red, Color.red }, { Blue, Color.blue } };

        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("Board");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void Build_PlacesOneTileOnEachPlayableTile_RowsSquashedByRowHeight()
        {
            // L shape: an inner corner gap at (1, 1) gets no tile.
            var board = GridText.ParseBoard(new[] { ".#", ".." });
            var view = NewView(rowHeight: 0.5f);

            view.Build(board, new Exit[0], new Shutter[0], Colors);

            var tiles = Quads("Tile").Select(sprite => sprite.transform).ToList();
            Assert.That(tiles.Select(tile => (Vector2)tile.localPosition), Is.EquivalentTo(new[]
            {
                new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.25f), new Vector2(1.5f, 0.25f),
            }));
            Assert.That(tiles.Select(tile => tile.localScale), Is.All.EqualTo(new Vector3(1f, 0.5f, 1f)));
        }

        [Test]
        public void Build_BoundsCoverEveryTile()
        {
            var board = GridText.ParseBoard(new[] { "...", "..." });
            _root.transform.position = new Vector3(-1.5f, -0.5f, 0f);
            var view = NewView(rowHeight: 0.5f);

            view.Build(board, new Exit[0], new Shutter[0], Colors);

            Assert.That(view.LocalBounds.min, Is.EqualTo(Vector3.zero));
            Assert.That(view.LocalBounds.max, Is.EqualTo(new Vector3(3f, 1f, 0f)));
            Assert.That(view.WorldBounds.center, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void ToWorld_OffsetsToLocalByTheBoardPosition()
        {
            _root.transform.position = new Vector3(-1f, 2f, 0f);
            var view = NewView(rowHeight: 0.5f);

            Assert.That(view.ToWorld(new Vector2(3f, 2f)), Is.EqualTo(new Vector3(2f, 3f, 0f)));
        }

        [Test]
        public void WorldToTiles_InvertsToWorld_OnTheFloorOrOnTheRaisedTops()
        {
            _root.transform.position = new Vector3(-1f, 2f, 0f);
            var view = NewView(rowHeight: 0.5f, height: 0.25f);

            Assert.That(view.WorldToTiles(new Vector3(2f, 3f, -10f)), Is.EqualTo(new Vector2(3f, 2f)));
            // A top face is drawn 0.25 higher, half a row at this row height.
            Assert.That(view.WorldToTiles(new Vector3(2f, 3.25f, 0f), onTop: true), Is.EqualTo(new Vector2(3f, 2f)));
        }

        [Test]
        public void ToPosition_RoundsToTheNearestUnit_AndToTilesInvertsIt()
        {
            var position = BoardView.ToPosition(new Vector2(1.2504f, -0.0004f));

            Assert.That(position, Is.EqualTo(new Position(1250, 0)));
            Assert.That(BoardView.ToTiles(position), Is.EqualTo(new Vector2(1.25f, 0f)));
        }

        [Test]
        public void Build_WallsRimTheOutlineWithoutCoveringATile()
        {
            // L shape: the inner corner (1, 1) gets wall along both its sides and its corner.
            var board = GridText.ParseBoard(new[] { ".#", ".." });
            var view = NewView(rowHeight: 1f, wallThickness: 0.25f, height: 0f);

            view.Build(board, new Exit[0], new Shutter[0], Colors);

            var walls = Faces("Wall", "top").Select(LocalRect).ToList();
            Assert.That(walls, Is.Not.Empty);
            foreach (var tile in board.Tiles)
                Assert.That(walls.Where(wall => wall.Overlaps(new Rect(tile.X, tile.Y, 1f, 1f))), Is.Empty, $"tile {tile}");

            // Points just outside the outline are walled, all around and into the inner corner.
            var outside = new[]
            {
                new Vector2(-0.1f, -0.1f), new Vector2(1f, -0.1f), new Vector2(2.1f, -0.1f), new Vector2(2.1f, 0.5f),
                new Vector2(1.9f, 1.1f), new Vector2(1.1f, 1.1f), new Vector2(1.1f, 1.9f), new Vector2(1.1f, 2.1f),
                new Vector2(0.5f, 2.1f), new Vector2(-0.1f, 2.1f), new Vector2(-0.1f, 1f),
            };
            foreach (var point in outside)
                Assert.That(walls.Any(wall => wall.Contains(point)), Is.True, $"point {point}");
            Assert.That(walls.Any(wall => wall.Contains(new Vector2(-0.3f, 1f))), Is.False, "thicker than set");
        }

        [Test]
        public void Build_RaisesWalls_FrontFacesOnlyWhereNoWallIsBelow()
        {
            var board = GridText.ParseBoard(new[] { ".." });
            var view = NewView(rowHeight: 1f, wallThickness: 0.25f, height: 0.2f);

            view.Build(board, new Exit[0], new Shutter[0], Colors);

            var tops = Faces("Wall", "top").Select(LocalRect).ToList();
            Assert.That(tops.Min(top => top.yMin), Is.EqualTo(-0.25f + 0.2f).Within(Tolerance), "lifted by the height");
            Assert.That(tops.Max(top => top.yMax), Is.EqualTo(1.25f + 0.2f).Within(Tolerance));

            // Fronts: the far wall's inner face over the board's top edge, and the near wall's
            // outer face, corners included. None where the side walls stand on more wall.
            var fronts = Faces("Wall", "front").Select(LocalRect).ToList();
            var far = fronts.Where(front => Mathf.Approximately(front.yMin, 1f)).ToList();
            var near = fronts.Where(front => Mathf.Approximately(front.yMin, -0.25f)).ToList();
            Assert.That(far.Count + near.Count, Is.EqualTo(fronts.Count), "no other fronts");
            Assert.That(fronts.Select(front => front.height), Is.All.EqualTo(0.2f).Within(Tolerance));
            Assert.That((far.Min(f => f.xMin), far.Max(f => f.xMax), far.Sum(f => f.width)), Is.EqualTo((0f, 2f, 2f)));
            Assert.That((near.Min(f => f.xMin), near.Max(f => f.xMax), near.Sum(f => f.width)), Is.EqualTo((-0.25f, 2.25f, 2.5f)));
            Assert.That(Faces("Wall", "front").Select(front => front.color), Is.All.EqualTo(Color.Lerp(Faces("Wall", "top").First().color, Color.black, 0.35f)));
        }

        [Test]
        public void Build_ExitsReplaceTheWallAcrossTheirOpeningInTheirColor()
        {
            var board = GridText.ParseBoard(new[] { "..", ".." });
            var exits = new[]
            {
                new Exit(new Cell(0, 1), Direction.Up, 2, Red),
                new Exit(new Cell(1, 0), Direction.Right, 1, Blue),
            };
            var view = NewView(rowHeight: 0.5f, wallThickness: 0.25f, height: 0.1f);

            view.Build(board, exits, new Shutter[0], Colors);

            var up = Faces("Exit Up", "top").ToList();
            var right = Faces("Exit Right", "top").ToList();
            AssertRect(Union(up.Select(LocalRect)), 0f, 1.1f, 2f, 1.225f);
            AssertRect(Union(right.Select(LocalRect)), 2f, 0.1f, 2.25f, 0.6f);
            Assert.That(up.Select(top => top.color), Is.All.EqualTo(Color.red));
            Assert.That(right.Select(top => top.color), Is.All.EqualTo(Color.blue));
            Assert.That(Faces("Exit Up", "front"), Is.Not.Empty, "faces the board");
            Assert.That(Faces("Exit Right", "front"), Is.Empty, "stands on the wall below it");

            var exitArea = new[] { Rect.MinMaxRect(0.01f, 1.11f, 1.99f, 1.215f), Rect.MinMaxRect(2.01f, 0.11f, 2.24f, 0.59f) };
            var walls = Faces("Wall", "top").Select(LocalRect);
            Assert.That(walls.Where(wall => exitArea.Any(area => area.Overlaps(wall))), Is.Empty, "no wall under an exit");
        }

        [Test]
        public void Sync_LightensOnlyTheExitsTheDraggedBlockCanUse_UntilDropped()
        {
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { "..", ".." }),
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(1, 0)),
                },
                new[]
                {
                    new Exit(new Cell(0, 1), Direction.Up, 2, Red),
                    new Exit(new Cell(1, 0), Direction.Right, 1, Blue),
                },
                System.TimeSpan.FromMinutes(1)));
            var view = NewView(rowHeight: 0.5f, highlight: 0.5f);
            view.Build(puzzle.Board, puzzle.Exits, puzzle.Shutters, Colors);
            var wallColors = Quads("Wall").Select(face => face.color).ToList();

            puzzle.BeginDrag(puzzle.Blocks[0]);
            view.Sync(puzzle, 0f);

            Assert.That(Faces("Exit Up", "top").Select(top => top.color), Is.All.EqualTo(new Color(1f, 0.5f, 0.5f)));
            Assert.That(Faces("Exit Up", "front").Select(front => front.color), Is.All.EqualTo(Color.Lerp(Color.Lerp(Color.red, Color.black, 0.35f), Color.white, 0.5f)));
            Assert.That(Faces("Exit Right", "top").Select(top => top.color), Is.All.EqualTo(Color.blue));
            Assert.That(Quads("Wall").Select(face => face.color), Is.EqualTo(wallColors));

            puzzle.EndDrag();
            view.Sync(puzzle, 0f);

            Assert.That(Faces("Exit Up", "top").Select(top => top.color), Is.All.EqualTo(Color.red));
        }

        [Test]
        public void Sync_ALockedExit_IsCoveredWithWhatItNeeds_ThenFadesToItsColorOnceUnlocked()
        {
            // Red leaves left; the blue exit on the right opens once it is out.
            var puzzle = new Puzzle(new LevelDefinition(GridText.ParseBoard(new[] { "..." }),
                new[]
                {
                    new BlockDefinition(Red, BlockShape.Rectangle(1, 1), new Cell(0, 0)),
                    new BlockDefinition(Blue, BlockShape.Rectangle(1, 1), new Cell(2, 0)),
                },
                new[]
                {
                    new Exit(new Cell(0, 0), Direction.Left, 1, Red),
                    new Exit(new Cell(2, 0), Direction.Right, 1, Blue, requiredUnits: 1),
                },
                System.TimeSpan.FromMinutes(1)));
            var view = NewView(rowHeight: 0.5f);
            view.Build(puzzle.Board, puzzle.Exits, puzzle.Shutters, Colors);
            var lockColor = view.LockColor;

            puzzle.BeginDrag(puzzle.Blocks[1]);
            view.Sync(puzzle, 0f);

            var own = Faces("Exit Right", "top").ToList();
            var locked = Faces("Locked Exit Right", "top").ToList();
            Assert.That(locked, Is.Not.Empty);
            Assert.That(locked.Select(top => top.color), Is.All.EqualTo(lockColor), "its color hidden");
            Assert.That(locked.Select(top => top.sortingOrder), Is.All.GreaterThan(own.Max(top => top.sortingOrder)), "drawn over the exit");
            Assert.That(locked.Select(LocalRect), Is.EquivalentTo(own.Select(LocalRect)), "covers all of it");
            Assert.That(own.Select(top => top.color), Is.All.EqualTo(Color.blue), "not lit for the blue block: it cannot leave there");
            AssertRect(Union(locked.Select(LocalRect)), 3f, 0.2f, 3.3f, 0.7f);
            var label = _root.GetComponentInChildren<TMP_Text>();
            Assert.That(label.text, Is.EqualTo("1"));
            Assert.That(label.transform.localPosition.x, Is.EqualTo(3.15f).Within(Tolerance), "in the middle of the wall band");

            puzzle.EndDrag();
            puzzle.BeginDrag(puzzle.Blocks[0]);
            puzzle.DragTo(new Position(-5 * Position.UnitsPerTile, 0));
            puzzle.CompleteExit(puzzle.Blocks[0]);
            view.Sync(puzzle, 0.2f); // Half the default 0.4 s fade.

            var halfway = lockColor;
            halfway.a = 0.5f;
            Assert.That(locked.Select(top => top.color), Is.All.EqualTo(halfway), "fading from the lock color to the exit's under it");
            Assert.That(label.alpha, Is.EqualTo(0.5f).Within(Tolerance));

            view.Sync(puzzle, 0.2f);

            Assert.That(Faces("Locked", "top"), Is.Empty);
            Assert.That(_root.GetComponentInChildren<TMP_Text>(), Is.Null);
            Assert.That(own.Select(top => top.color), Is.All.EqualTo(Color.blue));
        }

        [Test]
        public void ExitCut_IsTheExitsOuterEdgeInWorldSpace_TakenOnTheRaisedTops()
        {
            // Rows 0.5 tall, walls 0.3 tiles thick, pieces raised 0.2: the edge is 0.3 tiles
            // past the opening, and moved up by the height wherever a block's top face crosses it.
            _root.transform.position = new Vector3(1f, 2f, 0f);
            var view = NewView(rowHeight: 0.5f, wallThickness: 0.3f, height: 0.2f);

            Assert.That(view.ExitCut(new Exit(new Cell(0, 1), Direction.Up, 2, Red)), Is.EqualTo(2f + 2.3f * 0.5f + 0.2f).Within(Tolerance));
            Assert.That(view.ExitCut(new Exit(new Cell(0, 0), Direction.Down, 1, Red)), Is.EqualTo(2f - 0.3f * 0.5f + 0.2f).Within(Tolerance));
            Assert.That(view.ExitCut(new Exit(new Cell(1, 0), Direction.Right, 2, Red)), Is.EqualTo(1f + 2.3f).Within(Tolerance));
            Assert.That(view.ExitCut(new Exit(new Cell(0, 1), Direction.Left, 1, Red)), Is.EqualTo(1f - 0.3f).Within(Tolerance));
        }

        [Test]
        public void Build_AnInnerWallStandsSolid_ANotchInTheOutlineStaysARim()
        {
            // (1, 1) is closed in by the board: an inner wall. (2, 3) opens onto the outside: a
            // notch in the outline, rimmed like the rest of it.
            var board = GridText.ParseBoard(new[] { "..#.", "....", ".#..", "...." });
            var view = NewView(rowHeight: 1f, wallThickness: 0.25f, height: 0f);

            view.Build(board, new Exit[0], new Shutter[0], Colors);

            var walls = Faces("Wall", "top").Select(LocalRect).ToList();
            foreach (var tile in board.Tiles)
                Assert.That(walls.Where(wall => wall.Overlaps(new Rect(tile.X, tile.Y, 1f, 1f))), Is.Empty, $"tile {tile}");
            for (float x = 1.05f; x < 2f; x += 0.1f)
                for (float y = 1.05f; y < 2f; y += 0.1f)
                    Assert.That(walls.Any(wall => wall.Contains(new Vector2(x, y))), Is.True, $"inner wall point ({x}, {y})");
            Assert.That(walls.Any(wall => wall.Contains(new Vector2(2.1f, 3.5f))), Is.True, "notch side");
            Assert.That(walls.Any(wall => wall.Contains(new Vector2(2.5f, 3.5f))), Is.False, "notch middle");

            // The inner wall stands on the tile below it, so only its bottom row shows a front.
            var fronts = Faces("Wall (1, 1)", "front").Select(LocalRect).ToList();
            Assert.That(fronts, Is.Not.Empty);
            Assert.That(fronts.Select(front => front.yMin), Is.All.EqualTo(1f).Within(Tolerance));
            AssertRect(Union(fronts), 1f, 1f, 2f, 1f);
        }

        [Test]
        public void Build_AnExitOntoAnInnerWall_RecolorsOnlyTheBandAcrossItsOpening()
        {
            var board = GridText.ParseBoard(new[] { "...", ".#.", "..." });
            var view = NewView(rowHeight: 1f, wallThickness: 0.25f, height: 0f);

            view.Build(board, new[] { new Exit(new Cell(1, 0), Direction.Up, 1, Red) }, new Shutter[0], Colors);

            AssertRect(Union(Faces("Exit Up", "top").Select(LocalRect)), 1f, 1f, 2f, 1.25f);
            var walls = Faces("Wall (1, 1)", "top").Select(LocalRect).ToList();
            AssertRect(Union(walls), 1f, 1.25f, 2f, 2f);
        }

        private IEnumerable<SpriteRenderer> Faces(string piece, string face) =>
            _root.GetComponentsInChildren<SpriteRenderer>().Where(sprite => sprite.name.StartsWith(piece) && sprite.name.EndsWith(" " + face));

        private static Rect Union(IEnumerable<Rect> rects)
        {
            var all = rects.ToList();
            return Rect.MinMaxRect(all.Min(r => r.xMin), all.Min(r => r.yMin), all.Max(r => r.xMax), all.Max(r => r.yMax));
        }

        private static void AssertRect(Rect rect, float xMin, float yMin, float xMax, float yMax)
        {
            Assert.That(rect.xMin, Is.EqualTo(xMin).Within(Tolerance), "xMin");
            Assert.That(rect.yMin, Is.EqualTo(yMin).Within(Tolerance), "yMin");
            Assert.That(rect.xMax, Is.EqualTo(xMax).Within(Tolerance), "xMax");
            Assert.That(rect.yMax, Is.EqualTo(yMax).Within(Tolerance), "yMax");
        }

        private IEnumerable<SpriteRenderer> Quads(string kind) =>
            _root.GetComponentsInChildren<SpriteRenderer>().Where(sprite => sprite.name.StartsWith(kind));

        private static Rect LocalRect(SpriteRenderer sprite) => LocalRect(sprite.transform);

        private static Rect LocalRect(Transform quad)
        {
            var center = (Vector2)quad.localPosition;
            var size = (Vector2)quad.localScale;
            return new Rect(center - size / 2f, size);
        }

        private BoardView NewView(float rowHeight, float wallThickness = 0.3f, float height = 0.2f, float highlight = 0.4f)
        {
            var view = _root.AddComponent<BoardView>();
            using (var so = new SerializedObject(view))
            {
                so.FindProperty("_rowHeight").floatValue = rowHeight;
                so.FindProperty("_wallThickness").floatValue = wallThickness;
                so.FindProperty("_height").floatValue = height;
                so.FindProperty("_highlight.Amount").floatValue = highlight;
                so.FindProperty("_highlight.PulseDepth").floatValue = 0f;
                so.FindProperty("_highlight.Fade").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return view;
        }
    }
}

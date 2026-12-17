using System.Linq;
using BlockEscape.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlockEscape.Game.Tests
{
    public class BoardViewTests
    {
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

            view.Build(board);

            var tiles = _root.GetComponentsInChildren<SpriteRenderer>().Select(sprite => sprite.transform).ToList();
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

            view.Build(board);

            Assert.That(view.LocalBounds.min, Is.EqualTo(Vector3.zero));
            Assert.That(view.LocalBounds.max, Is.EqualTo(new Vector3(3f, 1f, 0f)));
            Assert.That(view.WorldBounds.center, Is.EqualTo(Vector3.zero));
        }

        private BoardView NewView(float rowHeight)
        {
            var view = _root.AddComponent<BoardView>();
            using (var so = new SerializedObject(view))
            {
                so.FindProperty("_rowHeight").floatValue = rowHeight;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return view;
        }
    }
}

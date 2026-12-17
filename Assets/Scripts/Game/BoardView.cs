using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Draws the board's playable tiles. Board space: a tile is one world unit wide and
    /// _rowHeight units tall, which reads as a board tilted away from the camera while the
    /// view stays flat 2D. Tile (x, y) covers local (x, y * _rowHeight) to
    /// (x + 1, (y + 1) * _rowHeight); every conversion between board and world goes through
    /// ToLocal so later views and input share it.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [Tooltip("A one-unit square, tinted per tile.")]
        [SerializeField] private Sprite _tileSprite;
        [SerializeField] private Color _tileColor = new Color(0.23f, 0.26f, 0.34f);
        [SerializeField] private Color _alternateTileColor = new Color(0.20f, 0.23f, 0.31f);

        [Tooltip("Height of a tile row relative to its width: 1 is straight top-down, lower tilts the board away.")]
        [SerializeField, Range(0.5f, 1f)] private float _rowHeight = 0.8f;

        /// <summary>The area the tiles cover, in local space. Set by Build.</summary>
        public Bounds LocalBounds { get; private set; }

        /// <summary>LocalBounds in world space; the board is never rotated or scaled.</summary>
        public Bounds WorldBounds => new Bounds(transform.TransformPoint(LocalBounds.center), LocalBounds.size);

        /// <summary>A board point, in tiles (tile (x, y) spans x..x+1, y..y+1), in local space.</summary>
        public Vector3 ToLocal(Vector2 tiles) => new Vector3(tiles.x, tiles.y * _rowHeight, 0f);

        /// <summary>Creates one tile sprite per playable tile. Call once per board.</summary>
        public void Build(Board board)
        {
            bool first = true;
            var bounds = new Bounds();
            var tileSize = ToLocal(Vector2.one);
            foreach (var cell in board.Tiles)
            {
                var tile = new GameObject($"Tile {cell}");
                tile.transform.SetParent(transform, false);
                tile.transform.localPosition = ToLocal(new Vector2(cell.X + 0.5f, cell.Y + 0.5f));
                tile.transform.localScale = new Vector3(tileSize.x, tileSize.y, 1f);

                var sprite = tile.AddComponent<SpriteRenderer>();
                sprite.sprite = _tileSprite;
                sprite.color = ((cell.X + cell.Y) & 1) == 0 ? _tileColor : _alternateTileColor;

                var cellBounds = new Bounds(tile.transform.localPosition, tileSize);
                if (first)
                    bounds = cellBounds;
                else
                    bounds.Encapsulate(cellBounds);
                first = false;
            }
            LocalBounds = bounds;
        }
    }
}

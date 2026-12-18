using System.Collections.Generic;
using System.Linq;
using BlockEscape.Core;
using TMPro;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Draws the static board: playable tiles, a raised wall rim along the boundary, inner walls
    /// as solid raised pieces, and each exit as a raised stretch of wall in its color (while
    /// locked, under a cover in the lock color with the units it still needs). Board space: a tile is one world unit
    /// wide and _rowHeight units tall, which reads as a board tilted away from the camera while
    /// the view stays flat 2D. Tile (x, y) covers local (x, y * _rowHeight) to
    /// (x + 1, (y + 1) * _rowHeight); every conversion between board and world goes through
    /// ToLocal so later views and input share it. Raised pieces (walls, exits, blocks) all go
    /// through AddRaised, so they share one height and shading.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [Tooltip("A one-unit square, tinted per tile and face.")]
        [SerializeField] private Sprite _tileSprite;
        [SerializeField] private Color _tileColor = new Color(0.23f, 0.26f, 0.34f);
        [SerializeField] private Color _alternateTileColor = new Color(0.20f, 0.23f, 0.31f);
        [SerializeField] private Color _wallColor = new Color(0.45f, 0.49f, 0.58f);

        [Tooltip("The cover of locked blocks and exits.")]
        [SerializeField] private Color _lockColor = new Color(0.72f, 0.74f, 0.8f);

        [Tooltip("The number on a lock: how many units it still needs.")]
        [SerializeField] private Color _labelColor = new Color(0.12f, 0.13f, 0.17f);

        [Tooltip("Seconds an opened lock takes to turn from the lock color to the piece's own. 0 switches at once.")]
        [SerializeField, Min(0f)] private float _unlockFade = 0.4f;

        [Tooltip("Height of a tile row relative to its width: 1 is straight top-down, lower tilts the board away.")]
        [SerializeField, Range(0.5f, 1f)] private float _rowHeight = 0.8f;

        [Tooltip("How far walls, exits and blocks are raised, in tile widths. Keep it low: a tall piece hides the row behind it.")]
        [SerializeField, Range(0f, 0.45f)] private float _height = 0.2f;

        [Tooltip("How much darker a raised piece's front face is than its top: 0 is the same color, 1 is black.")]
        [SerializeField, Range(0f, 1f)] private float _frontShade = 0.35f;

        [Tooltip("How far walls and exits reach out from the board edge, in tiles.")]
        [SerializeField, Range(0.1f, 0.45f)] private float _wallThickness = 0.3f;

        [Tooltip("How a highlighted piece (the picked-up block, the exits of its color) is drawn lighter.")]
        [SerializeField] private HighlightStyle _highlight = new HighlightStyle { Amount = 0.45f, PulseDepth = 0.6f, PulsePeriod = 0.9f, Fade = 0.15f };

        /// <summary>Each exit with its highlight and, for a locked exit, its cover (null otherwise).</summary>
        private readonly List<(Exit Exit, Highlight Highlight, LockCover Cover)> _exits =
            new List<(Exit, Highlight, LockCover)>();

        /// <summary>The area the tiles cover, in local space; walls lie outside it. Set by Build.</summary>
        public Bounds LocalBounds { get; private set; }

        /// <summary>LocalBounds in world space; the board is never rotated or scaled.</summary>
        public Bounds WorldBounds => new Bounds(transform.TransformPoint(LocalBounds.center), LocalBounds.size);

        /// <summary>A board point, in tiles (tile (x, y) spans x..x+1, y..y+1), in local space.</summary>
        public Vector3 ToLocal(Vector2 tiles) => new Vector3(tiles.x, tiles.y * _rowHeight, 0f);

        /// <summary>A board point, in tiles, in world space.</summary>
        public Vector3 ToWorld(Vector2 tiles) => transform.TransformPoint(ToLocal(tiles));

        /// <summary>
        /// The board point, in tiles, under a world point (z ignored): the inverse of ToWorld.
        /// With onTop, the point is taken on the raised top faces instead of the board floor,
        /// so it names the piece whose top is drawn there.
        /// </summary>
        public Vector2 WorldToTiles(Vector3 world, bool onTop = false)
        {
            var local = transform.InverseTransformPoint(world);
            return new Vector2(local.x, (local.y - (onTop ? _height : 0f)) / _rowHeight);
        }

        /// <summary>A core position as a board point, in tiles.</summary>
        public static Vector2 ToTiles(Position position) =>
            new Vector2(position.X, position.Y) / Position.UnitsPerTile;

        /// <summary>A board point, in tiles, as the nearest core position.</summary>
        public static Position ToPosition(Vector2 tiles) =>
            new Position(Mathf.RoundToInt(tiles.x * Position.UnitsPerTile), Mathf.RoundToInt(tiles.y * Position.UnitsPerTile));

        /// <summary>A highlight of the faces under root, in the style every highlighted piece shares.</summary>
        public Highlight NewHighlight(Transform root) => new Highlight(root, _highlight);

        /// <summary>
        /// Shows each exit as the puzzle has it now, elapsed seconds after the last call: a locked
        /// exit covered with the units it still needs, an opened one's cover fading out. The
        /// highlights move on towards lit for the exits the dragged block can leave through,
        /// towards normal for the others (all of them when no block is dragged).
        /// </summary>
        public void Sync(Puzzle puzzle, float elapsed)
        {
            var dragged = puzzle.DraggedBlock;
            foreach (var (exit, highlight, cover) in _exits)
            {
                highlight.Step(dragged != null && puzzle.CanExitThrough(dragged, exit), elapsed);
                cover?.Step(puzzle.UnitsToUnlock(exit), elapsed);
            }
        }

        /// <summary>The cover on a lock, made of the faces under root and a label, fading out at the shared unlock speed.</summary>
        public LockCover NewLockCover(GameObject root, TMP_Text label) => new LockCover(root, label, _unlockFade);

        /// <summary>The color of the cover on locked blocks and exits.</summary>
        public Color LockColor => _lockColor;

        /// <summary>
        /// A number lying flat on the raised top faces, centered on a board point (in tiles,
        /// relative to parent), size tiles tall. Not set: the caller writes it.
        /// </summary>
        public TMP_Text AddLabel(Transform parent, string name, Vector2 center, float size)
        {
            var label = new GameObject(name).AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = ToLocal(center) + new Vector3(0f, _height, 0f);
            label.rectTransform.sizeDelta = new Vector2(1f, size);
            // A TextMeshPro font size of 10 is about one world unit tall.
            label.fontSize = size * 10f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = _labelColor;
            label.sortingOrder = (int)DrawOrder.Label;
            return label;
        }

        /// <summary>How far walls and exits reach out from the board edge, in tiles.</summary>
        public float WallThickness => _wallThickness;

        /// <summary>
        /// Where a block leaving through an exit disappears, as drawn: the exit's outer edge, in
        /// world space (x for Left and Right exits, y for Up and Down). Taken on the raised top
        /// face, so a block leaving towards the camera vanishes behind the exit's top, not over
        /// its front.
        /// </summary>
        public float ExitCut(Exit exit)
        {
            bool alongX = exit.Side == Direction.Up || exit.Side == Direction.Down;
            bool outward = exit.Side == Direction.Up || exit.Side == Direction.Right;
            float edge = (alongX ? exit.Start.Y : exit.Start.X) + (outward ? 1f + _wallThickness : -_wallThickness);
            return alongX ? ToWorld(new Vector2(0f, edge)).y + _height : ToWorld(new Vector2(edge, 0f)).x;
        }

        /// <summary>Creates the tiles, walls and exits, replacing whatever an earlier Build left.</summary>
        public void Build(Board board, IEnumerable<Exit> exits, IReadOnlyDictionary<ColorId, Color> colors)
        {
            foreach (Transform child in transform)
                Destroy(child.gameObject);
            _exits.Clear();
            BuildTiles(board);
            BuildWalls(board, exits, colors);
        }

        /// <summary>
        /// Draws a piece standing on the board rectangle min..max (in tiles, relative to
        /// parent): its top face raised by the height and, when front is set, its darker front
        /// face filling the gap down to the rectangle's bottom edge. Leave front unset where
        /// the piece stands right behind more of itself, which hides that face.
        /// </summary>
        public void AddRaised(Transform parent, string name, Vector2 min, Vector2 max, bool front, Color color, DrawOrder frontOrder, DrawOrder topOrder)
        {
            var lift = new Vector3(0f, _height, 0f);
            var low = ToLocal(min);
            var high = ToLocal(max);
            SpriteQuad.Create(parent, $"{name} top", _tileSprite, low + lift, high + lift, color, topOrder);
            if (!front)
                return;
            var shade = Color.Lerp(color, Color.black, _frontShade);
            shade.a = color.a;
            SpriteQuad.Create(parent, $"{name} front", _tileSprite, low, new Vector3(high.x, low.y) + lift, shade, frontOrder);
        }

        private void BuildTiles(Board board)
        {
            bool first = true;
            var bounds = new Bounds();
            foreach (var cell in board.Tiles)
            {
                var min = new Vector2(cell.X, cell.Y);
                var max = min + Vector2.one;
                var color = ((cell.X + cell.Y) & 1) == 0 ? _tileColor : _alternateTileColor;
                SpriteQuad.Create(transform, $"Tile {cell}", _tileSprite, ToLocal(min), ToLocal(max), color, DrawOrder.Board);

                var cellBounds = new Bounds();
                cellBounds.SetMinMax(ToLocal(min), ToLocal(max));
                if (first)
                    bounds = cellBounds;
                else
                    bounds.Encapsulate(cellBounds);
                first = false;
            }
            LocalBounds = bounds;
        }

        /// <summary>
        /// Every non-playable tile next to the board (diagonals included) is split 3 x 3: bands
        /// _wallThickness wide along its sides and the middle. The parts facing a playable tile
        /// are wall, so any outline gets a closed rim. An inner wall (a non-playable tile the
        /// board closes in, see InnerWalls) is wall in every part, so it stands as a solid
        /// piece. An exit recolors the parts across its opening, on an inner wall too. A part shows its front face only when no part lies right below it. Each
        /// exit's parts are grouped under one object, so Sync can light it up. A locked exit gets
        /// a cover: a second set of the same parts in the lock color, drawn over the first, with
        /// a label in the middle of its run.
        /// </summary>
        private void BuildWalls(Board board, IEnumerable<Exit> exits, IReadOnlyDictionary<ColorId, Color> colors)
        {
            var parts = new Dictionary<(Cell Cell, int I, int J), (Transform Parent, string Name, Color Color)>();
            foreach (var tile in board.Tiles)
                foreach (var offset in Neighborhood())
                {
                    var cell = tile + offset;
                    if (!board.IsPlayable(cell))
                        AddFacing(parts, cell, tile, (transform, $"Wall {cell}", _wallColor));
                }
            foreach (var cell in InnerWalls(board))
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                        parts[(cell, i, j)] = (transform, $"Wall {cell}", _wallColor);
            var exitViews = new List<(Exit Exit, Transform Root, Transform Cover, TMP_Text Label)>();
            foreach (var exit in exits)
            {
                var root = new GameObject($"Exit {exit.Side} {exit.Start}").transform;
                root.SetParent(transform, false);
                foreach (var tile in exit.Cells)
                    AddFacing(parts, tile.Neighbor(exit.Side), tile, (root, root.name, colors[exit.Color]));
                Transform cover = null;
                TMP_Text label = null;
                if (exit.RequiredUnits > 0)
                {
                    cover = new GameObject($"Locked exit {exit.Side} {exit.Start}").transform;
                    cover.SetParent(transform, false);
                    label = AddLabel(cover, "Label", ExitMiddle(exit), _wallThickness);
                }
                exitViews.Add((exit, root, cover, label));
            }
            var covers = exitViews.Where(view => view.Cover != null).ToDictionary(view => view.Root, view => view.Cover);

            foreach (var pair in parts)
            {
                var (cell, i, j) = pair.Key;
                var below = j > 0 ? (cell, i, j - 1) : (cell.Neighbor(Direction.Down), i, 2);
                var min = new Vector2(cell.X + PartEdge(i), cell.Y + PartEdge(j));
                var max = new Vector2(cell.X + PartEdge(i + 1), cell.Y + PartEdge(j + 1));
                var (parent, name, color) = pair.Value;
                AddRaised(parent, name, min, max, !parts.ContainsKey(below), color, DrawOrder.WallFront, DrawOrder.WallTop);
                if (covers.TryGetValue(parent, out var cover))
                    AddRaised(cover, $"Locked {name}", min, max, !parts.ContainsKey(below), _lockColor, DrawOrder.ExitLockFront, DrawOrder.ExitLockTop);
            }
            foreach (var (exit, root, cover, label) in exitViews)
                _exits.Add((exit, NewHighlight(root), cover != null ? NewLockCover(cover.gameObject, label) : null));
        }

        /// <summary>The middle of an exit's wall band, in tiles: halfway along its run, halfway across the wall.</summary>
        private Vector2 ExitMiddle(Exit exit)
        {
            bool alongX = exit.Side == Direction.Up || exit.Side == Direction.Down;
            var step = new Cell(0, 0).Neighbor(exit.Side);
            var opening = new Vector2(exit.Start.X + 0.5f, exit.Start.Y + 0.5f)
                + (alongX ? new Vector2((exit.Length - 1) / 2f, 0f) : new Vector2(0f, (exit.Length - 1) / 2f));
            return opening + new Vector2(step.X, step.Y) * (0.5f + _wallThickness / 2f);
        }

        /// <summary>Sets the parts of cell that face the neighboring tile: one band per axis it is offset on.</summary>
        private static void AddFacing(Dictionary<(Cell, int, int), (Transform, string, Color)> parts, Cell cell, Cell tile, (Transform, string, Color) part)
        {
            foreach (int i in Band(tile.X - cell.X))
                foreach (int j in Band(tile.Y - cell.Y))
                    parts[(cell, i, j)] = part;
        }

        /// <summary>The part indexes facing a neighbor in direction d along one axis: 0 low band, 1 middle, 2 high band.</summary>
        private static IEnumerable<int> Band(int d) =>
            d < 0 ? new[] { 0 } : d > 0 ? new[] { 2 } : new[] { 0, 1, 2 };

        /// <summary>Offset of part edge k (0..3) inside its tile.</summary>
        private float PartEdge(int k) =>
            k == 0 ? 0f : k == 1 ? _wallThickness : k == 2 ? 1f - _wallThickness : 1f;

        /// <summary>
        /// The non-playable tiles the board closes in: those no side-to-side path of
        /// non-playable tiles links to the outside of the board's bounding box. A non-playable
        /// tile that does reach the outside is a notch in the outline, rimmed like the rest of it.
        /// </summary>
        private static HashSet<Cell> InnerWalls(Board board)
        {
            var inner = new HashSet<Cell>();
            if (board.Tiles.Count == 0)
                return inner;
            int minX = board.Tiles.Min(t => t.X) - 1, maxX = board.Tiles.Max(t => t.X) + 1;
            int minY = board.Tiles.Min(t => t.Y) - 1, maxY = board.Tiles.Max(t => t.Y) + 1;
            bool InBox(Cell cell) => cell.X >= minX && cell.X <= maxX && cell.Y >= minY && cell.Y <= maxY;

            // Flood the outside from the ring of cells around the tiles' bounds: none of them is playable.
            var outside = new HashSet<Cell>();
            var open = new Queue<Cell>();
            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                    if (x == minX || x == maxX || y == minY || y == maxY)
                    {
                        var cell = new Cell(x, y);
                        outside.Add(cell);
                        open.Enqueue(cell);
                    }
            while (open.Count > 0)
            {
                var cell = open.Dequeue();
                foreach (var side in Sides)
                {
                    var next = cell.Neighbor(side);
                    if (InBox(next) && !board.IsPlayable(next) && outside.Add(next))
                        open.Enqueue(next);
                }
            }

            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                {
                    var cell = new Cell(x, y);
                    if (!board.IsPlayable(cell) && !outside.Contains(cell))
                        inner.Add(cell);
                }
            return inner;
        }

        private static readonly Direction[] Sides = { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

        private static IEnumerable<Cell> Neighborhood()
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        yield return new Cell(dx, dy);
        }
    }
}

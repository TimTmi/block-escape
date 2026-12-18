using System.Collections.Generic;
using System.Linq;
using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Draws every block as a raised piece of the board (BoardView.AddRaised): its top face in
    /// the block color and a darker front face below the cells whose bottom side is open, as
    /// tall as the walls. Each outline side is inset by BlockShape.BodyInset like the core
    /// body, so blocks keep a visible gap. Follows the core every frame: position from
    /// Block.Position, hidden once removed. The dragged block follows exactly (the core
    /// already limits its speed); any other block eases to its position, so the snap on
    /// release slides instead of popping. That straight slide never crosses a wall: both
    /// ends lie within tiles the block overlapped when dropped. While a block is picked up,
    /// it and the exits of its color are highlighted (fading in, pulsing, fading out when
    /// dropped; see BoardView's highlight style). A block that entered an exit slides straight
    /// out through it and disappears past its outer edge (BoardView.ExitCut): its own faces are
    /// cut there, so nothing else is hidden, even where the way out runs on over the board past
    /// an inner wall. Then this view tells the core it is gone (Puzzle.CompleteExit). The slide runs on its own clock:
    /// input and the rest of the game carry on meanwhile, and nothing stops it. A layered block
    /// is drawn as its outer layer, with the inner color showing through the middle of its top,
    /// over its inner block, which stays hidden until the layer leaves. Then only the layer
    /// slides out, the way a whole block would, while the inner block stays and settles flush
    /// against the exit; once the layer is out, the core makes the block a plain block of the
    /// inner color. A locked block is drawn under a cover in the lock color, hiding its colors,
    /// with the units it still needs on top; once the core unlocks it, the cover fades out, so
    /// the block turns from the lock color to its own. Every set
    /// of faces a view moves sits at its origin, unrotated and unscaled.
    /// </summary>
    public sealed class BlocksView : MonoBehaviour
    {
        [Tooltip("How quickly a released block eases onto its tile: higher is snappier. About 3 / this many seconds to settle.")]
        [SerializeField, Min(1f)] private float _snapSharpness = 25f;

        [Tooltip("How fast a block slides out through its exit, in tiles per second.")]
        [SerializeField, Min(0.1f)] private float _exitSpeed = 10f;

        [Tooltip("How wide a layered block's outer layer shows around the inner color in the middle of its top, in tile widths.")]
        [SerializeField, Range(0.1f, 0.4f)] private float _layerRim = 0.25f;

        /// <summary>Every block's view, in block order.</summary>
        private readonly List<Piece> _views = new List<Piece>();

        /// <summary>
        /// A block's view and highlight; for a layered block also its outer layer and the inner
        /// block under it, for a locked one its cover (each null otherwise).
        /// </summary>
        private sealed class Piece
        {
            public Block Block;
            public Transform View;
            public Highlight Highlight;
            public Transform Layer;
            public GameObject Inner;
            public LockCover Cover;
        }

        /// <summary>
        /// Blocks (or outer layers) sliding out: where the slide ends, in tiles, and the faces of
        /// what slides as built (to cut at the exit).
        /// </summary>
        private readonly Dictionary<Block, (Vector2 End, List<(Transform Face, Rect Rect)> Faces)> _leaving =
            new Dictionary<Block, (Vector2, List<(Transform, Rect)>)>();
        private Puzzle _puzzle;
        private BoardView _board;

        /// <summary>
        /// Creates one view per block, shown where the block is, replacing the views of an
        /// earlier puzzle.
        /// </summary>
        public void Build(Puzzle puzzle, BoardView board, IReadOnlyDictionary<ColorId, Color> colors)
        {
            foreach (Transform child in transform)
                Destroy(child.gameObject);
            _views.Clear();
            _leaving.Clear();
            _puzzle = puzzle;
            _board = board;
            foreach (var block in puzzle.Blocks)
            {
                var view = Child(transform, block.ToString());
                Transform layer = null, inner = null;
                if (block.IsLayered)
                {
                    inner = Child(view, "Inner block");
                    BuildFaces(inner, block.Shape, colors[block.InnerColor.Value], BodyInsetTiles, true, DrawOrder.BlockFront, DrawOrder.BlockTop);
                    inner.gameObject.SetActive(false);
                    layer = Child(view, "Outer layer");
                    BuildFaces(layer, block.Shape, colors[block.Color], BodyInsetTiles, true, DrawOrder.LayerFront, DrawOrder.LayerTop);
                    BuildFaces(layer, block.Shape, colors[block.InnerColor.Value], _layerRim, false, DrawOrder.LayerCore, DrawOrder.LayerCore);
                }
                else
                {
                    BuildFaces(view, block.Shape, colors[block.Color], BodyInsetTiles, true, DrawOrder.BlockFront, DrawOrder.BlockTop);
                }
                var piece = new Piece
                {
                    Block = block,
                    View = view,
                    Highlight = board.NewHighlight(view),
                    Layer = layer,
                    Inner = inner != null ? inner.gameObject : null,
                };
                if (block.RequiredUnits > 0)
                {
                    // Made after the highlight, which then leaves the cover alone: a locked block is never picked up.
                    var cover = Child(view, "Lock");
                    BuildFaces(cover, block.Shape, board.LockColor, BodyInsetTiles, true, DrawOrder.LockFront, DrawOrder.LockTop);
                    piece.Cover = board.NewLockCover(cover.gameObject, board.AddLabel(cover, "Label", LabelSpot(block.Shape), LabelSize));
                }
                _views.Add(piece);
            }
            Sync(float.PositiveInfinity);
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private void LateUpdate() => Sync(Time.deltaTime);

        /// <summary>
        /// Moves each view towards its block's position, elapsed seconds after the last call:
        /// the dragged block all the way, the others eased; an exiting block slides on out and,
        /// once past its exit, is removed from the core; a layered one's outer layer does so in its
        /// place, while the block eases flush. Removed blocks are hidden. The highlights
        /// move on too: towards lit for the dragged block and the exits of its color, towards
        /// normal for every other. Locks show what they still need, and fade out once open. Does nothing
        /// before Build.
        /// </summary>
        public void Sync(float elapsed)
        {
            if (_puzzle == null) return; // Not built: the level failed to load, keep its error readable.
            float ease = 1f - Mathf.Exp(-_snapSharpness * elapsed);
            var dragged = _puzzle.DraggedBlock;
            _board.Sync(_puzzle, elapsed);
            foreach (var piece in _views)
            {
                var (block, view, layer, inner) = (piece.Block, piece.View, piece.Layer, piece.Inner);
                piece.Highlight.Step(block == dragged, elapsed);
                piece.Cover?.Step(_puzzle.UnitsToUnlock(block), elapsed);
                if (block.State == BlockState.Exiting && block.IsLayered)
                {
                    if (layer.parent == view)
                        TakeOff(layer, inner, block.Exit.Side);
                    Leave(block, layer, elapsed);
                    Follow(block, view, false, ease);
                }
                else if (block.State == BlockState.Exiting)
                    Leave(block, view, elapsed);
                else if (block.State == BlockState.InPlay)
                    Follow(block, view, block == dragged, ease);
                view.gameObject.SetActive(block.State != BlockState.Removed);
            }
        }

        /// <summary>How tall a lock's number is, in tiles.</summary>
        private const float LabelSize = 0.5f;

        /// <summary>
        /// Where a lock's number goes, relative to the block origin, in tiles: the middle of a
        /// rectangular block; for a shaped one, the middle of its cell nearest the middle of its
        /// bounding box, so it lies on the block.
        /// </summary>
        private static Vector2 LabelSpot(BlockShape shape)
        {
            var cells = shape.Cells.ToList();
            int minX = cells.Min(c => c.X), maxX = cells.Max(c => c.X);
            int minY = cells.Min(c => c.Y), maxY = cells.Max(c => c.Y);
            var middle = new Vector2((minX + maxX + 1) / 2f, (minY + maxY + 1) / 2f);
            if (cells.Count == (maxX - minX + 1) * (maxY - minY + 1))
                return middle;
            var cell = cells.OrderBy(c => (new Vector2(c.X + 0.5f, c.Y + 0.5f) - middle).sqrMagnitude).First();
            return new Vector2(cell.X + 0.5f, cell.Y + 0.5f);
        }

        /// <summary>
        /// Takes a layered block's outer layer off, to slide on its own, and shows the inner block
        /// under it. A layer leaving up moves behind the inner block, so its front goes under the
        /// inner block's front.
        /// </summary>
        private void TakeOff(Transform layer, GameObject inner, Direction side)
        {
            layer.SetParent(transform, true);
            inner.SetActive(true);
            if (side != Direction.Up)
                return;
            foreach (var face in layer.GetComponentsInChildren<SpriteRenderer>())
                if (face.sortingOrder == (int)DrawOrder.LayerFront)
                    face.sortingOrder = (int)DrawOrder.RetreatingLayerFront;
        }

        private void Follow(Block block, Transform view, bool exactly, float ease)
        {
            var target = BoardView.ToTiles(block.Position);
            var shown = _board.WorldToTiles(view.position);
            shown = exactly || (target - shown).sqrMagnitude < SettledDistance * SettledDistance
                ? target
                : Vector2.Lerp(shown, target, ease);
            view.position = _board.ToWorld(shown);
        }

        /// <summary>
        /// Slides what leaves (an exiting block's view, or a layered block's outer layer) towards
        /// the end of its way out at _exitSpeed, from wherever it is shown (poked slightly into
        /// the opening, or beside it when the core snapped it on), and completes the exit in the
        /// core once there. Sideways first, onto the line straight out, so a snapped block does
        /// not cut across the wall. A layer is hidden once out.
        /// </summary>
        private void Leave(Block block, Transform view, float elapsed)
        {
            if (!_leaving.TryGetValue(block, out var leaving))
            {
                leaving = StartLeaving(block, view);
                _leaving.Add(block, leaving);
            }

            var from = _board.WorldToTiles(view.position);
            bool alongX = block.Exit.Side == Direction.Left || block.Exit.Side == Direction.Right;
            var onLine = alongX ? new Vector2(from.x, leaving.End.y) : new Vector2(leaving.End.x, from.y);
            float budget = _exitSpeed * elapsed;
            var shown = Vector2.MoveTowards(from, onLine, budget);
            shown = Vector2.MoveTowards(shown, leaving.End, budget - Vector2.Distance(from, shown));
            view.position = _board.ToWorld(shown);
            Cut(view, block.Exit, leaving.Faces);
            if (shown != leaving.End)
                return;
            if (block.IsLayered)
                view.gameObject.SetActive(false); // Kept, not destroyed: the block's highlight still holds its faces.
            _puzzle.CompleteExit(block);
            _leaving.Remove(block);
        }

        /// <summary>
        /// The way out: straight through the exit from the tile the core put the block on, until
        /// its rearmost cell is past the exit's outer edge (exit row 0..1, opening at 1, wall
        /// beyond). Keeps each face's rectangle as built, for Cut: faces may sit in sets under the
        /// view, at its origin, so their local rectangles are the view's.
        /// </summary>
        private (Vector2 End, List<(Transform Face, Rect Rect)> Faces) StartLeaving(Block block, Transform view)
        {
            var exit = block.Exit;
            int rearmost = block.Shape.CellsAt(block.Position.NearestCell()).Min(exit.DistancePast);
            float travel = 1 - rearmost + _board.WallThickness;
            var step = new Cell(0, 0).Neighbor(exit.Side);
            var end = BoardView.ToTiles(block.Position) + new Vector2(step.X, step.Y) * travel;
            var faces = new List<(Transform, Rect)>();
            foreach (var renderer in view.GetComponentsInChildren<SpriteRenderer>())
            {
                var face = renderer.transform;
                faces.Add((face, new Rect((Vector2)face.localPosition - (Vector2)face.localScale / 2f, face.localScale)));
            }
            return (end, faces);
        }

        /// <summary>
        /// Trims each face of a leaving block to the part not yet past its exit's cut, as drawn
        /// now, and hides the faces wholly past it. The faces are rectangles relative to the
        /// view, which is never rotated or scaled.
        /// </summary>
        private void Cut(Transform view, Exit exit, List<(Transform Face, Rect Rect)> faces)
        {
            bool alongX = exit.Side == Direction.Left || exit.Side == Direction.Right;
            bool outward = exit.Side == Direction.Up || exit.Side == Direction.Right;
            float cut = _board.ExitCut(exit) - (alongX ? view.position.x : view.position.y);
            foreach (var (face, rect) in faces)
            {
                var kept = rect;
                if (alongX && outward) kept.xMax = Mathf.Min(kept.xMax, cut);
                else if (alongX) kept.xMin = Mathf.Max(kept.xMin, cut);
                else if (outward) kept.yMax = Mathf.Min(kept.yMax, cut);
                else kept.yMin = Mathf.Max(kept.yMin, cut);
                bool shown = kept.width > 0f && kept.height > 0f;
                face.gameObject.SetActive(shown);
                if (!shown)
                    continue;
                face.localPosition = kept.center;
                face.localScale = new Vector3(kept.width, kept.height, 1f);
            }
        }

        /// <summary>How near, in tiles, an easing view counts as arrived and jumps the rest.</summary>
        private const float SettledDistance = 0.001f;

        /// <summary>
        /// Faces relative to the block origin: the shape shrunk by inset (in tiles) at its
        /// outline, like the core body with BodyInsetTiles. Each cell is split 3 x 3 (inset
        /// bands along its sides, and the middle; see IsBody), so concave corners of shaped
        /// blocks are cut too. Within a cell, parts are drawn as few rectangles as possible:
        /// runs along a row, stacked on the run below when they span the same parts. With
        /// fronts, a part shows a front face where no part of the block lies right below it;
        /// without, only tops are drawn (a patch lying on the block's top). The board is never
        /// rotated or scaled, so a tile offset maps the same anywhere.
        /// </summary>
        private void BuildFaces(Transform view, BlockShape shape, Color color, float inset, bool fronts, DrawOrder frontOrder, DrawOrder topOrder)
        {
            var cells = new HashSet<Cell>(shape.Cells);
            foreach (var cell in cells)
            {
                var rects = new List<(int I0, int I1, int J0, int J1, bool Front)>();
                for (int j = 0; j < 3; j++)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (!IsBody(cells, cell, i, j))
                            continue;
                        var below = j > 0 ? (cell, j - 1) : (cell.Neighbor(Direction.Down), 2);
                        bool front = !IsBody(cells, below.Item1, i, below.Item2);
                        int last = rects.Count - 1;
                        if (last >= 0 && rects[last].J0 == j && rects[last].I1 == i - 1 && rects[last].Front == front)
                            rects[last] = (rects[last].I0, i, j, j, front);
                        else
                            rects.Add((i, i, j, j, front));
                    }
                    // Stack each run of this row on a run right below with the same span: that run
                    // covers every part under it, so it has no front face of its own.
                    for (int k = rects.Count - 1; k >= 0 && rects[k].J0 == j; k--)
                    {
                        var run = rects[k];
                        int under = rects.FindIndex(r => r.J1 == j - 1 && r.I0 == run.I0 && r.I1 == run.I1);
                        if (under < 0)
                            continue;
                        rects[under] = (run.I0, run.I1, rects[under].J0, j, rects[under].Front);
                        rects.RemoveAt(k);
                    }
                }

                foreach (var (i0, i1, j0, j1, front) in rects)
                {
                    var min = new Vector2(cell.X + PartEdge(i0, inset), cell.Y + PartEdge(j0, inset));
                    var max = new Vector2(cell.X + PartEdge(i1 + 1, inset), cell.Y + PartEdge(j1 + 1, inset));
                    _board.AddRaised(view, fronts ? $"Cell {cell}" : $"Core {cell}", min, max, fronts && front, color, frontOrder, topOrder);
                }
            }
        }

        /// <summary>
        /// Whether part (i, j) of a cell lies within the block body: indexes are 0 for the low
        /// inset band, 1 for the middle, 2 for the high band, per axis. The body is the shape
        /// shrunk by the inset at its outline, so the middle of a block cell always is; a side
        /// band only when the cell beyond that side is block too; a corner only when all three
        /// cells beyond it are.
        /// </summary>
        private static bool IsBody(HashSet<Cell> cells, Cell cell, int i, int j)
        {
            int dx = i - 1, dy = j - 1;
            return cells.Contains(cell)
                && (dx == 0 || cells.Contains(cell + new Cell(dx, 0)))
                && (dy == 0 || cells.Contains(cell + new Cell(0, dy)))
                && (dx == 0 || dy == 0 || cells.Contains(cell + new Cell(dx, dy)));
        }

        /// <summary>The core body inset, in tiles.</summary>
        private const float BodyInsetTiles = BlockShape.BodyInset / (float)Position.UnitsPerTile;

        /// <summary>Offset of part edge k (0..3) inside its cell: the inset bands and the middle.</summary>
        private static float PartEdge(int k, float inset) =>
            k == 0 ? 0f : k == 1 ? inset : k == 2 ? 1f - inset : 1f;
    }
}

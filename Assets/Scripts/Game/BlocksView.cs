using System.Collections.Generic;
using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Draws every block as a raised piece of the board (BoardView.AddRaised): its top face in
    /// the block color and a darker front face below the cells whose bottom side is open, as
    /// tall as the walls. Each outline side is inset by BlockShape.BodyInset like the core
    /// body, so blocks keep a visible gap. Follows the core every frame: position from
    /// Block.Position, hidden once removed.
    /// </summary>
    public sealed class BlocksView : MonoBehaviour
    {
        private readonly List<(Block Block, Transform View)> _views = new List<(Block, Transform)>();
        private BoardView _board;

        /// <summary>Creates one view per block. Call once per puzzle.</summary>
        public void Build(IEnumerable<Block> blocks, BoardView board, IReadOnlyDictionary<ColorId, Color> colors)
        {
            _board = board;
            foreach (var block in blocks)
            {
                var view = new GameObject(block.ToString()).transform;
                view.SetParent(transform, false);
                BuildFaces(view, block.Shape, colors[block.Color]);
                _views.Add((block, view));
            }
            Sync();
        }

        private void LateUpdate() => Sync();

        /// <summary>Moves each view to its block's position; removed blocks are hidden.</summary>
        public void Sync()
        {
            foreach (var (block, view) in _views)
            {
                view.gameObject.SetActive(block.State != BlockState.Removed);
                view.position = _board.ToWorld(ToTiles(block.Position));
            }
        }

        /// <summary>
        /// Faces relative to the block origin: each cell stands on its tile, inset on the
        /// outline sides, and shows a front face only where the cell below is not part of the
        /// block. The board is never rotated or scaled, so a tile offset maps the same anywhere.
        /// </summary>
        private void BuildFaces(Transform view, BlockShape shape, Color color)
        {
            const float inset = BlockShape.BodyInset / (float)Position.UnitsPerTile;
            var cells = new HashSet<Cell>(shape.Cells);
            foreach (var cell in cells)
            {
                bool Open(Direction side) => !cells.Contains(cell.Neighbor(side));

                var min = new Vector2(
                    cell.X + (Open(Direction.Left) ? inset : 0f),
                    cell.Y + (Open(Direction.Down) ? inset : 0f));
                var max = new Vector2(
                    cell.X + 1 - (Open(Direction.Right) ? inset : 0f),
                    cell.Y + 1 - (Open(Direction.Up) ? inset : 0f));
                _board.AddRaised(view, $"Cell {cell}", min, max, Open(Direction.Down), color, DrawOrder.BlockFront, DrawOrder.BlockTop);
            }
        }

        private static Vector2 ToTiles(Position position) =>
            new Vector2(position.X, position.Y) / Position.UnitsPerTile;
    }
}

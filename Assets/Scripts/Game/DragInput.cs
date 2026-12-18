using BlockEscape.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlockEscape.Game
{
    /// <summary>
    /// Turns the pointer (mouse or touch) into core drags: pressing on a block picks it up,
    /// moving drags it, releasing drops it. The core decides everything else: whether the
    /// block may move, where it stops against walls and blocks, the snap on release and
    /// entering an exit. BlocksView shows the result. The block keeps the point it was
    /// grabbed by under the pointer, and follows it along its path no faster than _speed,
    /// so it visibly slides around corners instead of jumping.
    /// </summary>
    public sealed class DragInput : MonoBehaviour
    {
        [Tooltip("Fastest a dragged block moves along its path, in tiles per second.")]
        [SerializeField, Min(1f)] private float _speed = 20f;

        private Puzzle _puzzle;
        private BoardView _board;
        private Camera _camera;

        /// <summary>Pointer minus block position, in tiles, at the moment of grabbing.</summary>
        private Vector2 _grabOffset;

        /// <summary>Whether the block was grabbed by its raised top face (else its front face).</summary>
        private bool _grabbedOnTop;

        /// <summary>Starts taking input for a puzzle. Call once per puzzle.</summary>
        public void Bind(Puzzle puzzle, BoardView board, Camera camera)
        {
            _puzzle = puzzle;
            _board = board;
            _camera = camera;
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (_puzzle == null || pointer == null)
                return;

            var world = _camera.ScreenToWorldPoint(pointer.position.ReadValue());
            if (pointer.press.wasPressedThisFrame)
                Press(world);
            // Releases whenever the pointer is up, not only on the release frame: a device reset
            // (focus loss) lifts the button without a release event.
            if (pointer.press.isPressed)
                Drag(world, Time.deltaTime);
            else
                Release();
        }

        private void OnDisable()
        {
            if (_puzzle != null)
                Release();
        }

        /// <summary>
        /// Picks up the block drawn under a world point, if the core allows it. A top face is
        /// drawn over the front face of the block behind it, so the top faces are tried first,
        /// then the floor, which is where front faces stand. A leaving block still holds its
        /// tiles in the core but slides away in the view, so it is passed over; a layered block
        /// losing its outer layer stays drawn in place, so it is not (it just cannot be picked up yet).
        /// A closed shutter is drawn over its tiles, so a press on it picks nothing up.
        /// </summary>
        public void Press(Vector3 world)
        {
            if (_puzzle.DraggedBlock != null)
                return;

            foreach (bool onTop in new[] { true, false })
            {
                var tiles = _board.WorldToTiles(world, onTop);
                var cell = new Cell(Mathf.FloorToInt(tiles.x), Mathf.FloorToInt(tiles.y));
                if (_puzzle.IsCovered(cell))
                    return;
                var block = _puzzle.BlockAt(cell);
                if (block == null || (block.State == BlockState.Exiting && !block.IsLayered))
                    continue;
                if (_puzzle.BeginDrag(block))
                {
                    _grabOffset = tiles - BoardView.ToTiles(block.Position);
                    _grabbedOnTop = onTop;
                }
                return;
            }
        }

        /// <summary>
        /// Drags the picked-up block towards the pointer, as far as it moves at _speed in
        /// elapsed seconds. Does nothing when no block is dragged, including after the core
        /// ended the drag (exit entered, time ran out).
        /// </summary>
        public void Drag(Vector3 world, float elapsed)
        {
            var block = _puzzle.DraggedBlock;
            if (block == null)
                return;

            var target = BoardView.ToPosition(_board.WorldToTiles(world, _grabbedOnTop) - _grabOffset);
            // Entering an exit ends the drag; BlocksView plays the way out.
            _puzzle.DragTo(target, Mathf.RoundToInt(_speed * elapsed * Position.UnitsPerTile));
        }

        /// <summary>Drops the dragged block, which the core snaps to the nearest tile. Does nothing when no block is dragged.</summary>
        public void Release()
        {
            if (_puzzle.DraggedBlock != null)
                _puzzle.EndDrag();
        }
    }
}

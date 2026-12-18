using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Runs one level: builds the core Puzzle from the level asset and sets up the views
    /// that draw it and the input that drags its blocks. An invalid level throws
    /// InvalidLevelException listing every error.
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        [SerializeField] private LevelAsset _level;
        [SerializeField] private BoardView _boardView;
        [SerializeField] private BlocksView _blocksView;
        [SerializeField] private DragInput _dragInput;
        [SerializeField] private Camera _camera;

        [Tooltip("Free space kept around the board, in tiles.")]
        [SerializeField, Min(0f)] private float _margin = 1f;

        public Puzzle Puzzle { get; private set; }

        private void Start()
        {
            Puzzle = new Puzzle(_level.ToDefinition());
            var colors = _level.DisplayColors();
            _boardView.Build(Puzzle.Board, Puzzle.Exits, colors);
            _blocksView.Build(Puzzle, _boardView, colors);
            _dragInput.Bind(Puzzle, _boardView, _camera);
            FitCamera();
        }

        /// <summary>Centers the orthographic camera on the board and zooms so all of it fits.</summary>
        private void FitCamera()
        {
            var bounds = _boardView.WorldBounds;
            var halfSize = bounds.extents + new Vector3(_margin, _margin);
            _camera.orthographicSize = Mathf.Max(halfSize.y, halfSize.x / _camera.aspect);
            _camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, _camera.transform.position.z);
        }
    }
}

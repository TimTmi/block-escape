using System;
using BlockEscape.Core;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Runs one level: builds the core Puzzle from the level asset, sets up the views that
    /// draw it and the input that drags its blocks, and moves the core's time forward every
    /// frame. An invalid level throws InvalidLevelException listing every error.
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        [SerializeField] private LevelAsset _level;
        [SerializeField] private BoardView _boardView;
        [SerializeField] private BlocksView _blocksView;
        [SerializeField] private DragInput _dragInput;
        [SerializeField] private TimerView _timerView;
        [SerializeField] private ResultView _resultView;
        [SerializeField] private Camera _camera;

        [Tooltip("HUD strip along the top of the screen (screen space overlay); the board is fitted below it.")]
        [SerializeField] private RectTransform _topBar;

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
            _timerView.Bind(Puzzle.Timer);
            _resultView.Bind(Puzzle);
            FitCamera();
        }

        /// <summary>
        /// Gives the core the frame's time. The core decides whether the timer runs (not before
        /// the first pick-up, nor once no block is left in play) and ends the level on timeout.
        /// Converted through ticks: Mono's TimeSpan.FromSeconds rounds to whole milliseconds, which
        /// would make the timer drift by up to half a millisecond a frame.
        /// </summary>
        private void Update()
        {
            if (Puzzle != null)
                Puzzle.Advance(TimeSpan.FromTicks((long)(Time.deltaTime * TimeSpan.TicksPerSecond)));
        }

        /// <summary>
        /// Zooms the orthographic camera so the whole board fits in the screen area below the
        /// top bar, and centers it there.
        /// </summary>
        private void FitCamera()
        {
            var bounds = _boardView.WorldBounds;
            var halfSize = bounds.extents + new Vector3(_margin, _margin);
            float covered = TopBarScreenFraction();
            float size = Mathf.Max(halfSize.y / (1f - covered), halfSize.x / _camera.aspect);
            _camera.orthographicSize = size;
            // The free area spans the camera's bottom up to the bar, so its center lies covered * size below the camera's.
            _camera.transform.position = new Vector3(bounds.center.x, bounds.center.y + covered * size, _camera.transform.position.z);
        }

        /// <summary>
        /// How much of the camera's height the top bar covers, from 0 to 1. Measured on screen,
        /// after the canvas scaler, so it holds for any resolution and aspect ratio.
        /// </summary>
        private float TopBarScreenFraction()
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            _topBar.GetWorldCorners(corners); // A screen space overlay canvas gives screen pixels; [0] is bottom left.
            float covered = (_camera.pixelRect.yMax - corners[0].y) / _camera.pixelHeight;
            return Mathf.Clamp(covered, 0f, 0.9f);
        }
    }
}

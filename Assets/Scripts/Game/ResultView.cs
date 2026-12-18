using BlockEscape.Core;
using TMPro;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Shows the end of a level: a panel over the board saying whether it was won or lost.
    /// Only reads Puzzle.Status, which the core decides (won once every block is removed, lost
    /// once time runs out). The panel waits a moment, so the last exit or the timeout snap can
    /// be seen, then fades in. Its buttons (restart, level selection, next level; wired by
    /// GameFlow) take clicks only once it is fully shown.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        [Tooltip("Panel shown over the board at the end of a level; hidden while playing.")]
        [SerializeField] private CanvasGroup _panel;

        [SerializeField] private TMP_Text _title;

        [Tooltip("Seconds between the level ending and the panel starting to fade in.")]
        [SerializeField, Min(0f)] private float _delay = 0.4f;

        [Tooltip("Seconds the panel takes to fade in.")]
        [SerializeField, Min(0f)] private float _fade = 0.25f;

        private Puzzle _puzzle;

        /// <summary>Seconds since the level ended, or negative while it is still being played.</summary>
        private float _sinceEnd = -1f;

        /// <summary>Starts watching a puzzle and hides the panel. Call once per puzzle.</summary>
        public void Bind(Puzzle puzzle)
        {
            _puzzle = puzzle;
            _sinceEnd = -1f;
            _panel.interactable = _panel.blocksRaycasts = false;
            _panel.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_puzzle == null || _puzzle.Status == PuzzleStatus.Playing)
                return;

            if (_sinceEnd < 0f)
            {
                _sinceEnd = 0f;
                _title.text = Title(_puzzle.Status);
                _panel.gameObject.SetActive(true);
            }
            else
            {
                _sinceEnd += Time.deltaTime;
            }
            _panel.alpha = Alpha(_sinceEnd, _delay, _fade);
            _panel.interactable = _panel.blocksRaycasts = _panel.alpha >= 1f;
        }

        /// <summary>The panel's heading for a finished level.</summary>
        public static string Title(PuzzleStatus status) =>
            status == PuzzleStatus.Won ? "Level Complete!" : "Time's Up!";

        /// <summary>Panel opacity: 0 until the delay has passed, then rising linearly to 1 over the fade.</summary>
        public static float Alpha(float sinceEnd, float delay, float fade) =>
            fade <= 0f ? (sinceEnd >= delay ? 1f : 0f) : Mathf.Clamp01((sinceEnd - delay) / fade);
    }
}

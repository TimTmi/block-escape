using System;
using BlockEscape.Core;
using TMPro;
using UnityEngine;

namespace BlockEscape.Game
{
    /// <summary>
    /// Shows a level's remaining time as minutes and seconds. The core owns the countdown
    /// (LevelTimer); this only reads it, so the label shows the full time until the first
    /// pick-up starts the timer and stops when the core stops it.
    /// </summary>
    public sealed class TimerView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        private LevelTimer _timer;

        /// <summary>The whole seconds on the label, so the text only changes once a second.</summary>
        private long _shownSeconds = -1;

        /// <summary>Starts showing a level's timer. Call once per puzzle.</summary>
        public void Bind(LevelTimer timer)
        {
            _timer = timer;
            _shownSeconds = -1;
            Show();
        }

        private void LateUpdate()
        {
            if (_timer != null)
                Show();
        }

        private void Show()
        {
            long seconds = WholeSecondsLeft(_timer.Remaining);
            if (seconds == _shownSeconds)
                return;
            _shownSeconds = seconds;
            _label.text = Format(_timer.Remaining);
        }

        /// <summary>
        /// Remaining time as m:ss, rounded up to the whole second, so 0:00 shows only once
        /// time has run out.
        /// </summary>
        public static string Format(TimeSpan remaining)
        {
            long seconds = WholeSecondsLeft(remaining);
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        private static long WholeSecondsLeft(TimeSpan remaining) =>
            (remaining.Ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond;
    }
}

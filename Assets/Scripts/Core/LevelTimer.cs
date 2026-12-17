using System;

namespace BlockEscape.Core
{
    /// <summary>
    /// A level's countdown. It waits until the first block is picked up, then counts down
    /// by the time Puzzle.Advance is given, except while paused. Time only moves through
    /// Advance, so the same inputs always give the same result.
    /// </summary>
    public sealed class LevelTimer
    {
        internal LevelTimer(TimeSpan duration)
        {
            Duration = duration;
            Remaining = duration;
        }

        /// <summary>The level's time limit, which a restart restores.</summary>
        public TimeSpan Duration { get; }

        public TimeSpan Remaining { get; private set; }

        /// <summary>Whether the first block has been picked up. Before that no time passes.</summary>
        public bool IsStarted { get; private set; }

        /// <summary>Set while a menu is open: no time passes, gameplay animations included.</summary>
        public bool IsPaused { get; set; }

        /// <summary>Whether time has run out. The level is then lost.</summary>
        public bool HasExpired => Remaining == TimeSpan.Zero;

        internal void Start() => IsStarted = true;

        /// <summary>Counts elapsed time down, stopping at zero. Does nothing before the start or while paused.</summary>
        internal void Advance(TimeSpan elapsed)
        {
            if (!IsStarted || IsPaused)
                return;
            Remaining = elapsed >= Remaining ? TimeSpan.Zero : Remaining - elapsed;
        }
    }
}

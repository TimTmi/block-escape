using System;

namespace BlockEscape.Game
{
    /// <summary>
    /// Which levels may be started, by index in play order. The first level is always
    /// unlocked; winning a level unlocks the next one. Kept in memory only, so every launch
    /// starts with just the first level unlocked (SPECS §3.15).
    /// </summary>
    public sealed class LevelUnlocks
    {
        private readonly int _levelCount;

        /// <summary>How many levels, counted from the first, are unlocked.</summary>
        private int _unlocked;

        public LevelUnlocks(int levelCount)
        {
            if (levelCount < 0)
                throw new ArgumentOutOfRangeException(nameof(levelCount));
            _levelCount = levelCount;
            _unlocked = Math.Min(1, levelCount);
        }

        /// <summary>Whether the level exists and may be started. False for any index outside the list.</summary>
        public bool IsUnlocked(int index) => index >= 0 && index < _unlocked;

        /// <summary>
        /// Records a win: the level after it unlocks, if there is one. Winning again, or a
        /// level that was never unlocked, changes nothing.
        /// </summary>
        public void Win(int index)
        {
            if (IsUnlocked(index))
                _unlocked = Math.Max(_unlocked, Math.Min(_levelCount, index + 2));
        }
    }
}

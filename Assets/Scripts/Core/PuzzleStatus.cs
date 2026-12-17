namespace BlockEscape.Core
{
    /// <summary>Whether a level attempt is still going, won or lost. Won and Lost are final: only a restart plays on.</summary>
    public enum PuzzleStatus
    {
        Playing,

        /// <summary>Every block has been removed.</summary>
        Won,

        /// <summary>The timer ran out.</summary>
        Lost,
    }
}

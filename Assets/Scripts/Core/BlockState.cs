namespace BlockEscape.Core
{
    /// <summary>Where a block is in its life: on the board, leaving through an exit, or gone.</summary>
    public enum BlockState
    {
        /// <summary>Parked or being dragged; it can be picked up.</summary>
        InPlay,

        /// <summary>
        /// Entered an exit; the exit animation is playing and cannot be interrupted. It still covers
        /// its tiles. A layered block is back InPlay, as a single-layer block, once its outer layer is out.
        /// </summary>
        Exiting,

        /// <summary>Finished leaving; it covers no tiles.</summary>
        Removed,
    }
}

namespace BlockEscape.Game
{
    /// <summary>
    /// Draw order of the flat views, fixed per kind so nothing is sorted per frame; later
    /// members draw on top. A raised top face only reaches up into the front face of whatever
    /// stands right behind it, so: blocks cover the far wall's inner face, the near wall (or
    /// an inner wall) covers the front of the block behind it, and every top covers fronts of
    /// its own kind. Holds while a piece stays lower than a row (BoardView._height range).
    /// </summary>
    public enum DrawOrder
    {
        Board,
        BlockFront,
        WallFront,
        BlockTop,
        WallTop,
    }
}

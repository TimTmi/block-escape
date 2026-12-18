namespace BlockEscape.Game
{
    /// <summary>
    /// Draw order of the flat views, fixed per kind so nothing is sorted per frame; later
    /// members draw on top. A raised top face only reaches up into the front face of whatever
    /// stands right behind it, so: blocks cover the far wall's inner face, the near wall (or
    /// an inner wall) covers the front of the block behind it, and every top covers fronts of
    /// its own kind. Holds while a piece stays lower than a row (BoardView._height range).
    /// A layered block's outer layer is a block that draws over plain blocks of its own kind
    /// (Layer just above Block), so while it slides off, it covers the inner block it leaves
    /// behind; the inner color showing through its top (LayerCore) lies on that top. A layer
    /// leaving up, away from the camera, moves behind its inner block: its front then goes
    /// under the inner block's front (RetreatingLayerFront). A locked block's cover lies over
    /// the block and any layer (Lock just above Layer), hiding its colors; a locked exit's cover
    /// lies just over the exit (ExitLock just above Wall). A closed shutter's fog lies over every
    /// block, its wisps drifting a little over the pieces around it, but under the walls, so it
    /// stays on the board. Labels (the units a lock or shutter still needs) lie on top faces,
    /// over everything.
    /// </summary>
    public enum DrawOrder
    {
        Board,
        RetreatingLayerFront,
        BlockFront,
        LayerFront,
        LockFront,
        WallFront,
        ExitLockFront,
        BlockTop,
        LayerTop,
        LayerCore,
        LockTop,
        Fog,
        WallTop,
        ExitLockTop,
        Label,
    }
}

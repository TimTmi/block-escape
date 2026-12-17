namespace BlockEscape.Core
{
    /// <summary>
    /// A side of a tile. Board coordinates: x grows right, y grows up. Level assets store
    /// the number, so keep the values fixed.
    /// </summary>
    public enum Direction
    {
        Up = 0,
        Down = 1,
        Left = 2,
        Right = 3,
    }
}

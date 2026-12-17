using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class PositionTests
    {
        private const int U = Position.UnitsPerTile;

        [TestCase(0, 0)]
        [TestCase(U - 1, 0)]
        [TestCase(U, 1)]
        [TestCase(-1, -1)]
        [TestCase(-U, -1)]
        [TestCase(-U - 1, -2)]
        public void TileFloor_RoundsDown(int units, int tile)
        {
            Assert.That(Position.TileFloor(units), Is.EqualTo(tile));
        }

        [Test]
        public void NearestCell_RoundsToTheClosestTile()
        {
            Assert.That(new Position(1400, 600).NearestCell(), Is.EqualTo(new Cell(1, 1)));
            Assert.That(new Position(-600, -400).NearestCell(), Is.EqualTo(new Cell(-1, 0)));
        }

        [Test]
        public void NearestCell_HalfwayRoundsUp()
        {
            Assert.That(new Position(U / 2, -U / 2).NearestCell(), Is.EqualTo(new Cell(1, 0)));
        }
    }
}

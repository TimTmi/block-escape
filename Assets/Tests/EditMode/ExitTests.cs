using System;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class ExitTests
    {
        private static readonly ColorId Red = new ColorId("red");

        [Test]
        public void HorizontalSide_RunsAlongX()
        {
            var exit = new Exit(new Cell(1, 3), Direction.Up, 2, Red);

            Assert.That(exit.Cells, Is.EqualTo(new[] { new Cell(1, 3), new Cell(2, 3) }));
        }

        [Test]
        public void VerticalSide_RunsAlongY()
        {
            var exit = new Exit(new Cell(0, 1), Direction.Left, 3, Red);

            Assert.That(exit.Cells, Is.EqualTo(new[] { new Cell(0, 1), new Cell(0, 2), new Cell(0, 3) }));
        }

        [TestCase(Direction.Up, 2, 4, 1, true)]
        [TestCase(Direction.Up, 2, 1, -2, true)]
        [TestCase(Direction.Up, 0, 3, 0, false)]
        [TestCase(Direction.Up, 3, 3, 0, false)]
        [TestCase(Direction.Down, 1, 1, 2, true)]
        [TestCase(Direction.Left, 0, 5, 1, false)]
        [TestCase(Direction.Left, -1, 3, 2, true)]
        [TestCase(Direction.Right, 5, 4, 4, true)]
        public void DistancePastAndSpans_FollowTheSide(Direction side, int x, int y, int distance, bool spans)
        {
            // Up/Down: cells (1..2, 3); Left/Right: cells (1, 3..4).
            var exit = new Exit(new Cell(1, 3), side, 2, Red);
            var cell = new Cell(x, y);

            Assert.That(exit.DistancePast(cell), Is.EqualTo(distance));
            Assert.That(exit.Spans(cell), Is.EqualTo(spans));
        }

        [Test]
        public void ZeroLength_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Exit(new Cell(0, 0), Direction.Up, 0, Red));
        }

        [Test]
        public void EmptyColorId_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ColorId(" "));
        }
    }
}

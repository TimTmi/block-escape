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

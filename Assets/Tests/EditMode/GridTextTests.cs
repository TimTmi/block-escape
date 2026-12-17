using System;
using System.Linq;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class GridTextTests
    {
        [Test]
        public void ParseBoard_FirstRowIsTop()
        {
            var board = GridText.ParseBoard(new[]
            {
                ".#",
                "..",
            });

            Assert.That(board.Tiles, Is.EquivalentTo(new[] { new Cell(0, 1), new Cell(0, 0), new Cell(1, 0) }));
        }

        [Test]
        public void ParseBoard_SpaceIsNotPlayable()
        {
            var board = GridText.ParseBoard(new[] { " ." });

            Assert.That(board.IsPlayable(new Cell(0, 0)), Is.False);
            Assert.That(board.IsPlayable(new Cell(1, 0)), Is.True);
        }

        [Test]
        public void ParseShape_HashIsBlockCell()
        {
            var shape = GridText.ParseShape(new[]
            {
                "#.",
                "##",
            });

            Assert.That(shape.Cells, Is.EquivalentTo(new[] { new Cell(0, 1), new Cell(0, 0), new Cell(1, 0) }));
        }

        [Test]
        public void UnknownCharacter_Throws()
        {
            Assert.Throws<FormatException>(() => GridText.ParseBoard(new[] { ".x" }));
        }
    }
}

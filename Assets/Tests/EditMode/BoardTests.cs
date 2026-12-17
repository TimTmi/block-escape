using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class BoardTests
    {
        [Test]
        public void RectangularBoard_EdgesAreOnTheOutline()
        {
            var board = GridText.ParseBoard(new[]
            {
                "...",
                "...",
            });

            Assert.That(board.IsBoundaryEdge(new Cell(0, 0), Direction.Left), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(0, 0), Direction.Down), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(2, 1), Direction.Up), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(0, 0), Direction.Right), Is.False);
            Assert.That(board.IsBoundaryEdge(new Cell(1, 0), Direction.Up), Is.False);
        }

        [Test]
        public void NonRectangularOutline_HasEdgesAtTheNotch()
        {
            var board = GridText.ParseBoard(new[]
            {
                ".#",
                "..",
            });

            Assert.That(board.IsPlayable(new Cell(1, 1)), Is.False);
            Assert.That(board.IsBoundaryEdge(new Cell(0, 1), Direction.Right), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(1, 0), Direction.Up), Is.True);
        }

        [Test]
        public void InnerWall_HasEdgesOnAllSides()
        {
            var board = GridText.ParseBoard(new[]
            {
                "...",
                ".#.",
                "...",
            });

            Assert.That(board.IsBoundaryEdge(new Cell(1, 2), Direction.Down), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(1, 0), Direction.Up), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(0, 1), Direction.Right), Is.True);
            Assert.That(board.IsBoundaryEdge(new Cell(2, 1), Direction.Left), Is.True);
        }

        [Test]
        public void NonPlayableTile_IsNeverAnEdge()
        {
            var board = GridText.ParseBoard(new[] { "#." });

            Assert.That(board.IsBoundaryEdge(new Cell(0, 0), Direction.Right), Is.False);
        }
    }
}

using System;
using NUnit.Framework;

namespace BlockEscape.Core.Tests
{
    public class BlockShapeTests
    {
        [Test]
        public void Rectangle_CoversWidthTimesHeightCells()
        {
            var shape = BlockShape.Rectangle(2, 3);

            Assert.That(shape.Cells.Count, Is.EqualTo(6));
            Assert.That(shape.Width, Is.EqualTo(2));
            Assert.That(shape.Height, Is.EqualTo(3));
            Assert.That(shape.Cells, Has.Member(new Cell(1, 2)));
        }

        [Test]
        public void Cells_AreNormalizedToOrigin()
        {
            var shape = new BlockShape(new[] { new Cell(5, 7), new Cell(6, 7) });

            Assert.That(shape.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
        }

        [Test]
        public void CellsAt_OffsetsByOrigin()
        {
            var shape = GridText.ParseShape(new[]
            {
                "#.",
                "##",
            });

            Assert.That(shape.CellsAt(new Cell(3, 4)),
                Is.EquivalentTo(new[] { new Cell(3, 5), new Cell(3, 4), new Cell(4, 4) }));
        }

        [Test]
        public void TilesUnder_AlignedPosition_EqualsCellsAt()
        {
            var shape = BlockShape.Rectangle(2, 1);

            Assert.That(shape.TilesUnder(Position.FromCell(new Cell(3, 4))),
                Is.EquivalentTo(shape.CellsAt(new Cell(3, 4))));
        }

        [Test]
        public void TilesUnder_BetweenTiles_CoversBothNeighboursOnThatAxis()
        {
            var shape = BlockShape.Rectangle(1, 1);
            int half = Position.UnitsPerTile / 2;

            Assert.That(shape.TilesUnder(new Position(half, 0)),
                Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
            Assert.That(shape.TilesUnder(new Position(-half, half)),
                Is.EquivalentTo(new[] { new Cell(-1, 0), new Cell(0, 0), new Cell(-1, 1), new Cell(0, 1) }));
        }

        [Test]
        public void TilesUnder_WithinTheBodyInset_StaysOnOneTile()
        {
            var shape = BlockShape.Rectangle(1, 1);

            Assert.That(shape.TilesUnder(new Position(BlockShape.BodyInset, -BlockShape.BodyInset)),
                Is.EquivalentTo(new[] { new Cell(0, 0) }));
            Assert.That(shape.TilesUnder(new Position(BlockShape.BodyInset + 1, 0)),
                Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
        }

        [Test]
        public void TilesUnder_NonRectangularShape_FollowsItsCells()
        {
            var shape = GridText.ParseShape(new[]
            {
                "#.",
                "##",
            });

            // Shifted half a tile right: the arm at (0, 1) reaches (1, 1) but not (2, 1).
            Assert.That(shape.TilesUnder(new Position(Position.UnitsPerTile / 2, 0)),
                Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0), new Cell(0, 1), new Cell(1, 1) }));
        }

        [Test]
        public void EmptyShape_Throws()
        {
            Assert.Throws<ArgumentException>(() => new BlockShape(new Cell[0]));
        }
    }
}

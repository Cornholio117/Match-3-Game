using System;
using System.Collections.Generic;
using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class MatchAreasTests
    {
        private readonly List<MatchArea> _areas = new List<MatchArea>();

        private static BoardWave WaveOf(params BoardStep[] steps)
        {
            var list = new List<BoardStep>(steps);
            BoardWave.TryRead(list, 0, 1, out var wave);
            return wave;
        }

        private static BoardStep Clear(PieceColor color, int x, int y) => BoardStep.Clear(color, new GridPosition(x, y));

        [Test]
        public void Find_RowOfThree_OneAreaThreeWideOneHigh()
        {
            var count = new MatchAreas().Find(WaveOf(
                Clear(PieceColor.Red, 2, 5), Clear(PieceColor.Red, 3, 5), Clear(PieceColor.Red, 4, 5)), _areas);

            Assert.That(count, Is.EqualTo(1));
            var area = _areas[0];
            Assert.That(area.Width, Is.EqualTo(3));
            Assert.That(area.Height, Is.EqualTo(1));
            Assert.That(area.CenterX, Is.EqualTo(3f));
            Assert.That(area.CenterY, Is.EqualTo(5f));
            Assert.That(area.CellCount, Is.EqualTo(3));
            Assert.That(area.MainColor, Is.EqualTo(PieceColor.Red));
        }

        [Test]
        public void Find_LShape_OneAreaWithItsBoundsAndFiveCells()
        {
            var count = new MatchAreas().Find(WaveOf(
                Clear(PieceColor.Green, 0, 0), Clear(PieceColor.Green, 1, 0), Clear(PieceColor.Green, 2, 0),
                Clear(PieceColor.Green, 0, 1), Clear(PieceColor.Green, 0, 2)), _areas);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_areas[0].Width, Is.EqualTo(3));
            Assert.That(_areas[0].Height, Is.EqualTo(3));
            Assert.That(_areas[0].CenterX, Is.EqualTo(1f));
            Assert.That(_areas[0].CenterY, Is.EqualTo(1f));
            Assert.That(_areas[0].CellCount, Is.EqualTo(5));
        }

        [Test]
        public void Find_TwoSeparateMatches_TwoAreas()
        {
            var count = new MatchAreas().Find(WaveOf(
                Clear(PieceColor.Red, 0, 0), Clear(PieceColor.Red, 1, 0), Clear(PieceColor.Red, 2, 0),
                Clear(PieceColor.Blue, 6, 4), Clear(PieceColor.Blue, 6, 5), Clear(PieceColor.Blue, 6, 6)), _areas);

            Assert.That(count, Is.EqualTo(2));
            Assert.That(_areas[0].MainColor, Is.EqualTo(PieceColor.Red));
            Assert.That(_areas[1].MainColor, Is.EqualTo(PieceColor.Blue));
            Assert.That(_areas[1].Width, Is.EqualTo(1));
            Assert.That(_areas[1].Height, Is.EqualTo(3));
        }

        [Test]
        public void Find_DiagonalNeighbours_AreSeparateAreas()
        {
            var count = new MatchAreas().Find(WaveOf(Clear(PieceColor.Red, 0, 0), Clear(PieceColor.Red, 1, 1)), _areas);

            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void Find_TouchingMatchesOfDifferentColours_OneAreaWithTheCommonestColour()
        {
            // A line blast or two matches side by side clear one block of cells: one puff covers it.
            var count = new MatchAreas().Find(WaveOf(
                Clear(PieceColor.Blue, 0, 0), Clear(PieceColor.Blue, 1, 0), Clear(PieceColor.Blue, 2, 0),
                Clear(PieceColor.Red, 0, 1), Clear(PieceColor.Red, 1, 1)), _areas);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_areas[0].MainColor, Is.EqualTo(PieceColor.Blue));
            Assert.That(_areas[0].CellCount, Is.EqualTo(5));
        }

        [Test]
        public void Find_IgnoresTheCreateStepsOfTheWave()
        {
            var count = new MatchAreas().Find(WaveOf(
                Clear(PieceColor.Green, 0, 0), Clear(PieceColor.Green, 1, 0), Clear(PieceColor.Green, 2, 0),
                BoardStep.Create(PieceColor.Green, PieceKind.LineHorizontal, new GridPosition(3, 0))), _areas);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_areas[0].Width, Is.EqualTo(3));
        }

        [Test]
        public void Find_CalledAgain_ClearsTheOldResultsAndForgetsTheOldCells()
        {
            var finder = new MatchAreas();
            finder.Find(WaveOf(Clear(PieceColor.Red, 0, 0), Clear(PieceColor.Red, 1, 0), Clear(PieceColor.Red, 2, 0)), _areas);

            var count = finder.Find(WaveOf(Clear(PieceColor.Blue, 3, 0), Clear(PieceColor.Blue, 4, 0), Clear(PieceColor.Blue, 5, 0)), _areas);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_areas.Count, Is.EqualTo(1));
            Assert.That(_areas[0].CellCount, Is.EqualTo(3), "cells of the first wave must not join this one");
        }

        [Test]
        public void Find_BiggerBoardLater_StillWorks()
        {
            var finder = new MatchAreas();
            finder.Find(WaveOf(Clear(PieceColor.Red, 0, 0)), _areas);

            var count = finder.Find(WaveOf(Clear(PieceColor.Red, 20, 30), Clear(PieceColor.Red, 20, 31)), _areas);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_areas[0].CenterY, Is.EqualTo(30.5f));
        }

        [Test]
        public void Find_SameSizeWaveAgain_AllocatesNothing()
        {
            var finder = new MatchAreas();
            var wave = WaveOf(
                Clear(PieceColor.Red, 0, 0), Clear(PieceColor.Red, 1, 0), Clear(PieceColor.Red, 2, 0),
                Clear(PieceColor.Blue, 6, 4), Clear(PieceColor.Blue, 6, 5), Clear(PieceColor.Blue, 6, 6));
            finder.Find(wave, _areas);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++)
                finder.Find(wave, _areas);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(allocated, Is.EqualTo(0));
        }

        [Test]
        public void Find_NullResults_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchAreas().Find(WaveOf(Clear(PieceColor.Red, 0, 0)), null));
        }
    }
}

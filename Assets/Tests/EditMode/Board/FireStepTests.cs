using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Common;
using Game.Core.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    /// <summary>
    /// A wave that fires special gems also records who fired and who broke what, so the view can time the destruction.
    /// </summary>
    public sealed class FireStepTests
    {
        // One run of three greens on row y = 1: cells (2,1), (3,1), (4,1).
        private static BoardModel Picture()
        {
            return BoardBuilder.FromRows(
                "BYRBB",
                "RBYRY",
                "YRGGG",
                "BYRYB");
        }

        private static List<BoardStep> ResolveOneWave(BoardModel board)
        {
            var steps = new List<BoardStep>();
            new TurnResolver(1).Resolve(board, new SeededRandom(1), 5, steps);
            return steps;
        }

        private static List<BoardStep> Fires(List<BoardStep> steps)
        {
            return steps.FindAll(step => step.Kind == BoardStepKind.Fire);
        }

        private static int CauseOfClearAt(List<BoardStep> steps, int x, int y)
        {
            var index = steps.FindIndex(step => step.Kind == BoardStepKind.Clear && step.From == new GridPosition(x, y));
            Assert.That(index, Is.GreaterThanOrEqualTo(0), $"no clear recorded at ({x},{y})");
            return steps[index].Cause;
        }

        [Test]
        public void Resolve_PlainMatch_RecordsNoFireAndNoCause()
        {
            var steps = ResolveOneWave(Picture());

            Assert.That(Fires(steps), Is.Empty);
            foreach (var step in steps)
                Assert.That(step.Cause, Is.EqualTo(-1));
        }

        [Test]
        public void Resolve_LineGemInAMatch_RecordsItsFire()
        {
            var board = Picture();
            board.SetPiece(new GridPosition(3, 1), PieceColor.Green, PieceKind.LineVertical);

            var fires = Fires(ResolveOneWave(board));

            Assert.That(fires.Count, Is.EqualTo(1));
            Assert.That(fires[0].From, Is.EqualTo(new GridPosition(3, 1)));
            Assert.That(fires[0].SpecialKind, Is.EqualTo(PieceKind.LineVertical));
            Assert.That(fires[0].Color, Is.EqualTo(PieceColor.Green));
            Assert.That(fires[0].Cause, Is.EqualTo(-1), "it was matched, nothing set it off");
        }

        [Test]
        public void Resolve_LineGemInAMatch_MatchedGemsHaveNoCauseAndBeamedGemsPointAtTheFire()
        {
            var board = Picture();
            board.SetPiece(new GridPosition(3, 1), PieceColor.Green, PieceKind.LineVertical);

            var steps = ResolveOneWave(board);

            Assert.That(CauseOfClearAt(steps, 2, 1), Is.EqualTo(-1));
            Assert.That(CauseOfClearAt(steps, 3, 1), Is.EqualTo(-1));
            Assert.That(CauseOfClearAt(steps, 4, 1), Is.EqualTo(-1));
            Assert.That(CauseOfClearAt(steps, 3, 0), Is.EqualTo(0));
            Assert.That(CauseOfClearAt(steps, 3, 2), Is.EqualTo(0));
            Assert.That(CauseOfClearAt(steps, 3, 3), Is.EqualTo(0));
        }

        [Test]
        public void Resolve_ChainReaction_TheSecondFireNamesTheFirstAsItsCause()
        {
            var board = Picture();
            board.SetPiece(new GridPosition(3, 1), PieceColor.Green, PieceKind.LineVertical);
            board.SetPiece(new GridPosition(3, 3), PieceColor.Blue, PieceKind.LineHorizontal);

            var steps = ResolveOneWave(board);
            var fires = Fires(steps);

            Assert.That(fires.Count, Is.EqualTo(2));
            Assert.That(fires[1].From, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(fires[1].SpecialKind, Is.EqualTo(PieceKind.LineHorizontal));
            Assert.That(fires[1].Cause, Is.EqualTo(0));
            Assert.That(CauseOfClearAt(steps, 3, 3), Is.EqualTo(0), "the second gem breaks when the first beam reaches it");
            Assert.That(CauseOfClearAt(steps, 0, 3), Is.EqualTo(1));
            Assert.That(CauseOfClearAt(steps, 4, 3), Is.EqualTo(1));
        }

        [Test]
        public void Resolve_WaveWithFires_RecordsAllFiresBeforeItsClears()
        {
            var board = Picture();
            board.SetPiece(new GridPosition(3, 1), PieceColor.Green, PieceKind.LineVertical);
            board.SetPiece(new GridPosition(3, 3), PieceColor.Blue, PieceKind.LineHorizontal);

            var steps = ResolveOneWave(board);

            Assert.That(steps[0].Kind, Is.EqualTo(BoardStepKind.Fire));
            Assert.That(steps[1].Kind, Is.EqualTo(BoardStepKind.Fire));
            Assert.That(steps[2].Kind, Is.EqualTo(BoardStepKind.Clear));
        }

        [Test]
        public void TryRead_AtAFire_ReadsTheWholeWave()
        {
            var steps = new List<BoardStep>
            {
                BoardStep.Fire(PieceColor.Green, PieceKind.LineVertical, new GridPosition(3, 1)),
                BoardStep.Clear(PieceColor.Green, new GridPosition(3, 1)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(3, 2), 0),
                BoardStep.Spawn(PieceColor.Blue, new GridPosition(3, 2))
            };

            var ok = BoardWave.TryRead(steps, 0, 1, out var wave);

            Assert.That(ok, Is.True);
            Assert.That(wave.Start, Is.EqualTo(0));
            Assert.That(wave.End, Is.EqualTo(3));
        }

        // The trap: a new wave is detected as "a clear after a spawn". A fire recorded between the two must not hide it,
        // or the second wave would silently lose its cascade multiplier.
        [Test]
        public void Calculate_SecondWaveStartingWithAFire_StillGetsTheCascadeMultiplier()
        {
            var steps = new List<BoardStep>
            {
                BoardStep.Clear(PieceColor.Green, new GridPosition(0, 0)),
                BoardStep.Spawn(PieceColor.Blue, new GridPosition(0, 0)),
                BoardStep.Fire(PieceColor.Red, PieceKind.LineVertical, new GridPosition(1, 0)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(1, 0))
            };

            var score = new ScoreRules(pointsPerGem: 10, specialBonus: 50, maxWaveMultiplier: 2).Calculate(steps);

            Assert.That(score, Is.EqualTo(10 + 20));
        }

        [Test]
        public void PointsForWave_AFireIsWorthNothingByItself()
        {
            var steps = new List<BoardStep>
            {
                BoardStep.Fire(PieceColor.Red, PieceKind.LineVertical, new GridPosition(1, 0)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(1, 0))
            };
            BoardWave.TryRead(steps, 0, 1, out var wave);

            Assert.That(new ScoreRules().PointsForWave(wave), Is.EqualTo(ScoreRules.DefaultPointsPerGem));
        }

        [Test]
        public void MatchAreas_GemsBrokenByASpecial_AreLeftOutBecauseTheyBreakLater()
        {
            var steps = new List<BoardStep>
            {
                BoardStep.Fire(PieceColor.Green, PieceKind.LineVertical, new GridPosition(3, 1)),
                BoardStep.Clear(PieceColor.Green, new GridPosition(2, 1)),
                BoardStep.Clear(PieceColor.Green, new GridPosition(3, 1)),
                BoardStep.Clear(PieceColor.Green, new GridPosition(4, 1)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(3, 2), 0),
                BoardStep.Clear(PieceColor.Red, new GridPosition(3, 3), 0)
            };
            BoardWave.TryRead(steps, 0, 1, out var wave);
            var areas = new List<MatchArea>();

            var count = new MatchAreas().Find(wave, areas);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(areas[0].CellCount, Is.EqualTo(3));
            Assert.That(areas[0].Height, Is.EqualTo(1));
        }

        // Two special gems swapped together. The board has no runs, so everything that clears is the combo's doing.
        private static List<BoardStep> ResolveCombo(PieceKind first, PieceKind second, GridPosition movedTo)
        {
            var board = BoardBuilder.FromRows(
                "RYRYRYR",
                "BGBGBGB",
                "YRYRYRY",
                "GBGBGBG",
                "RYRYRYR",
                "BGBGBGB",
                "YRYRYRY");
            var from = new GridPosition(movedTo.X == 0 ? 1 : movedTo.X - 1, movedTo.Y);
            board.SetPiece(from, board.GetPiece(from), first);
            board.SetPiece(movedTo, board.GetPiece(movedTo), second);

            var steps = new List<BoardStep>();
            new TurnResolver(1).Resolve(board, new SeededRandom(1), 5, steps, from, movedTo, combo: true);
            return steps;
        }

        private static int CountFires(List<BoardStep> steps, PieceKind kind)
        {
            return steps.FindAll(step => step.Kind == BoardStepKind.Fire && step.SpecialKind == kind).Count;
        }

        [Test]
        public void Resolve_ComboOfTwoLineGems_FiresABeamAlongTheRowAndOneAlongTheColumn()
        {
            var steps = ResolveCombo(PieceKind.LineHorizontal, PieceKind.LineVertical, new GridPosition(3, 3));
            var fires = Fires(steps);

            Assert.That(fires.Count, Is.EqualTo(2));
            Assert.That(fires[0].SpecialKind, Is.EqualTo(PieceKind.LineHorizontal));
            Assert.That(fires[1].SpecialKind, Is.EqualTo(PieceKind.LineVertical));
            Assert.That(fires[0].From, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(fires[1].From, Is.EqualTo(new GridPosition(3, 3)));
        }

        [Test]
        public void Resolve_ComboOfTwoLineGems_EachBeamBreaksItsOwnLine()
        {
            var steps = ResolveCombo(PieceKind.LineHorizontal, PieceKind.LineVertical, new GridPosition(3, 3));

            Assert.That(CauseOfClearAt(steps, 6, 3), Is.EqualTo(0), "far end of the row");
            Assert.That(CauseOfClearAt(steps, 3, 6), Is.EqualTo(1), "top of the column");
            Assert.That(CauseOfClearAt(steps, 3, 0), Is.EqualTo(1), "bottom of the column");
        }

        [Test]
        public void Resolve_ComboOfLineAndDiagonal_FiresBothBeams()
        {
            var steps = ResolveCombo(PieceKind.LineHorizontal, PieceKind.Diagonal, new GridPosition(3, 3));

            Assert.That(CountFires(steps, PieceKind.LineHorizontal), Is.EqualTo(1));
            Assert.That(CountFires(steps, PieceKind.LineVertical), Is.EqualTo(1));
            Assert.That(CountFires(steps, PieceKind.Diagonal), Is.EqualTo(1));
            Assert.That(CauseOfClearAt(steps, 5, 5), Is.EqualTo(2), "broken by the bolts, which are recorded after the two beams");
        }

        [Test]
        public void Resolve_ComboOfLineAndShockwave_FiresThreeBeamsEachWay()
        {
            var steps = ResolveCombo(PieceKind.LineVertical, PieceKind.Shockwave, new GridPosition(3, 3));

            Assert.That(CountFires(steps, PieceKind.LineHorizontal), Is.EqualTo(3));
            Assert.That(CountFires(steps, PieceKind.LineVertical), Is.EqualTo(3));
        }

        [Test]
        public void Resolve_ComboOfLineAndShockwaveAtTheEdge_OnlyFiresTheBeamsThatFit()
        {
            var steps = ResolveCombo(PieceKind.LineVertical, PieceKind.Shockwave, new GridPosition(6, 0));

            Assert.That(CountFires(steps, PieceKind.LineHorizontal), Is.EqualTo(2));
            Assert.That(CountFires(steps, PieceKind.LineVertical), Is.EqualTo(2));
        }

        [Test]
        public void Resolve_ComboOfLineAndShockwave_OnlyTheBeamsFromTheSwappedGemBelongToAGem()
        {
            var fires = Fires(ResolveCombo(PieceKind.LineVertical, PieceKind.Shockwave, new GridPosition(3, 3)));

            foreach (var fire in fires)
            {
                var fromTheGem = fire.From == new GridPosition(3, 3);
                Assert.That(fire.Color != PieceColor.None, Is.EqualTo(fromTheGem), fire.SpecialKind + " at " + fire.From);
            }
        }

        [TestCase(PieceKind.Diagonal, PieceKind.Diagonal)]
        [TestCase(PieceKind.Diagonal, PieceKind.Shockwave)]
        [TestCase(PieceKind.Shockwave, PieceKind.Shockwave)]
        public void Resolve_ComboWithoutALineGem_FiresNoBeams(PieceKind first, PieceKind second)
        {
            var steps = ResolveCombo(first, second, new GridPosition(3, 3));

            Assert.That(CountFires(steps, PieceKind.LineHorizontal), Is.EqualTo(0));
            Assert.That(CountFires(steps, PieceKind.LineVertical), Is.EqualTo(0));
        }

        [Test]
        public void Resolve_DiagonalGemInAMatch_GemsOnItsDiagonalsPointAtItsFire()
        {
            var board = Picture();
            board.SetPiece(new GridPosition(3, 1), PieceColor.Green, PieceKind.Diagonal);

            var steps = ResolveOneWave(board);

            Assert.That(Fires(steps).Count, Is.EqualTo(1));
            Assert.That(CauseOfClearAt(steps, 2, 0), Is.EqualTo(0));
            Assert.That(CauseOfClearAt(steps, 1, 3), Is.EqualTo(0));
            Assert.That(CauseOfClearAt(steps, 4, 2), Is.EqualTo(0));
        }

        [Test]
        public void Resolve_ComboOfTwoDiagonalGems_EachFiresFromItsOwnCell()
        {
            var fires = Fires(ResolveCombo(PieceKind.Diagonal, PieceKind.Diagonal, new GridPosition(3, 3)));

            Assert.That(fires.Count, Is.EqualTo(2));
            Assert.That(fires[0].From, Is.EqualTo(new GridPosition(2, 3)));
            Assert.That(fires[1].From, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(fires[0].Color, Is.Not.EqualTo(PieceColor.None));
            Assert.That(fires[1].Color, Is.Not.EqualTo(PieceColor.None));
        }

        [Test]
        public void Resolve_ComboOfTwoDiagonalGems_EachCellOfADiagonalIsBrokenByItsOwnGem()
        {
            var steps = ResolveCombo(PieceKind.Diagonal, PieceKind.Diagonal, new GridPosition(3, 3));

            Assert.That(CauseOfClearAt(steps, 5, 6), Is.EqualTo(0), "on a diagonal through (2,3) only");
            Assert.That(CauseOfClearAt(steps, 6, 6), Is.EqualTo(1), "on a diagonal through (3,3) only");
        }

        [Test]
        public void Resolve_ComboOfDiagonalAndShockwave_FiresThreeParallelBoltSets()
        {
            var fires = Fires(ResolveCombo(PieceKind.Diagonal, PieceKind.Shockwave, new GridPosition(3, 3)));

            Assert.That(fires.Count, Is.EqualTo(3));
            Assert.That(fires[0].From, Is.EqualTo(new GridPosition(2, 3)));
            Assert.That(fires[1].From, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(fires[2].From, Is.EqualTo(new GridPosition(4, 3)));
            foreach (var fire in fires)
            {
                Assert.That(fire.SpecialKind, Is.EqualTo(PieceKind.Diagonal));
                Assert.That(fire.Color != PieceColor.None, Is.EqualTo(fire.From.X == 3), "only the middle set belongs to the gem");
            }
        }

        [Test]
        public void Resolve_ComboOfDiagonalAndShockwave_AGemBesideTheDiagonalIsBrokenByTheSetThatCoversIt()
        {
            var steps = ResolveCombo(PieceKind.Diagonal, PieceKind.Shockwave, new GridPosition(3, 3));

            Assert.That(CauseOfClearAt(steps, 1, 2), Is.EqualTo(0), "on the line through (2,3)");
            Assert.That(CauseOfClearAt(steps, 5, 4), Is.EqualTo(2), "on the line through (4,3)");
        }

        [Test]
        public void Resolve_ComboOfTwoShockwaves_OpensOneBlackHoleWhereThePlayerMovedTo()
        {
            var fires = Fires(ResolveCombo(PieceKind.Shockwave, PieceKind.Shockwave, new GridPosition(3, 3)));

            Assert.That(fires.Count, Is.EqualTo(1));
            Assert.That(fires[0].SpecialKind, Is.EqualTo(PieceKind.Shockwave));
            Assert.That(fires[0].From, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(fires[0].Color, Is.Not.EqualTo(PieceColor.None));
        }

        [TestCase(0, 0)]
        [TestCase(6, 6)]
        [TestCase(5, 1)]
        [TestCase(2, 3)]
        public void Resolve_ComboOfTwoShockwaves_EveryOtherGemIsPulledIntoThatHole(int x, int y)
        {
            var steps = ResolveCombo(PieceKind.Shockwave, PieceKind.Shockwave, new GridPosition(3, 3));

            Assert.That(CauseOfClearAt(steps, x, y), Is.EqualTo(0));
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Common;
using Game.Core.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class BoardWaveTests
    {
        // A wave of three green clears and a special gem, then its fall and spawn, then a second wave of three reds.
        private static List<BoardStep> TwoWaves()
        {
            return new List<BoardStep>
            {
                BoardStep.Clear(PieceColor.Green, new GridPosition(0, 0)),
                BoardStep.Clear(PieceColor.Green, new GridPosition(1, 0)),
                BoardStep.Clear(PieceColor.Green, new GridPosition(2, 0)),
                BoardStep.Create(PieceColor.Green, PieceKind.LineHorizontal, new GridPosition(3, 0)),
                BoardStep.Fall(PieceColor.Red, new GridPosition(0, 1), new GridPosition(0, 0)),
                BoardStep.Spawn(PieceColor.Blue, new GridPosition(0, 1)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(4, 2)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(4, 3)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(4, 4)),
                BoardStep.Spawn(PieceColor.Blue, new GridPosition(4, 4))
            };
        }

        [Test]
        public void TryRead_AtAClear_TakesTheClearsAndTheCreatesAfterThem()
        {
            var ok = BoardWave.TryRead(TwoWaves(), 0, 1, out var wave);

            Assert.That(ok, Is.True);
            Assert.That(wave.Start, Is.EqualTo(0));
            Assert.That(wave.End, Is.EqualTo(4), "three clears and one create; the fall is not part of the wave");
            Assert.That(wave.Number, Is.EqualTo(1));
        }

        [Test]
        public void TryRead_NotAtAClear_ReturnsFalse()
        {
            Assert.That(BoardWave.TryRead(TwoWaves(), 4, 1, out _), Is.False);
            Assert.That(BoardWave.TryRead(TwoWaves(), 99, 1, out _), Is.False);
            Assert.That(BoardWave.TryRead(null, 0, 1, out _), Is.False);
        }

        [Test]
        public void CountCleared_Colour_CountsOnlyThatColourInThisWave()
        {
            var steps = TwoWaves();
            BoardWave.TryRead(steps, 0, 1, out var first);
            BoardWave.TryRead(steps, 6, 2, out var second);

            Assert.That(first.CountCleared(PieceColor.Green), Is.EqualTo(3));
            Assert.That(first.CountCleared(PieceColor.Red), Is.EqualTo(0));
            Assert.That(second.CountCleared(PieceColor.Red), Is.EqualTo(3));
        }

        [Test]
        public void GetCenter_ClearedCells_IsTheirAverage()
        {
            BoardWave.TryRead(TwoWaves(), 0, 1, out var wave);

            wave.GetCenter(out var x, out var y);

            Assert.That(x, Is.EqualTo(1f).Within(0.0001f), "cells 0, 1, 2 average to 1; the create cell does not count");
            Assert.That(y, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void PointsForWave_TwoWaves_UseTheirWaveMultiplier()
        {
            var steps = TwoWaves();
            var rules = new ScoreRules(pointsPerGem: 10, specialBonus: 50, maxWaveMultiplier: 2);
            BoardWave.TryRead(steps, 0, 1, out var first);
            BoardWave.TryRead(steps, 6, 2, out var second);

            Assert.That(rules.PointsForWave(first), Is.EqualTo(3 * 10 + 50));
            Assert.That(rules.PointsForWave(second), Is.EqualTo(3 * 10 * 2));
        }

        [Test]
        public void PointsForWave_AllWavesOfATurn_AddUpToTheTurnScore()
        {
            var rules = new ScoreRules();
            var steps = TwoWaves();

            Assert.That(SumOfWaves(steps, rules), Is.EqualTo(rules.Calculate(steps)));
        }

        [Test]
        public void PointsForWave_RealResolvedTurns_AddUpToTheTurnScore()
        {
            // The preview on the HUD must end where the real score ends, for any turn the board can produce.
            var rules = new ScoreRules();
            var checkedTurns = 0;

            for (var seed = 1; seed <= 40; seed++)
            {
                var game = BoardGame.CreateFilled(8, 8, 4, new SeededRandom(seed));
                var steps = new List<BoardStep>();
                if (!TryAnyValidSwap(game, steps))
                    continue;

                Assert.That(SumOfWaves(steps, rules), Is.EqualTo(rules.Calculate(steps)), $"seed {seed}");
                checkedTurns++;
            }

            Assert.That(checkedTurns, Is.GreaterThan(20));
        }

        [Test]
        public void Constructor_InvalidRange_Throws()
        {
            var steps = TwoWaves();
            Assert.Throws<ArgumentNullException>(() => new BoardWave(null, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardWave(steps, 5, 2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardWave(steps, 0, 99, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardWave(steps, 0, 1, 0));
        }

        // Walks the steps the way the board view plays them: each run of Clear steps starts the next wave.
        private static int SumOfWaves(List<BoardStep> steps, ScoreRules rules)
        {
            var total = 0;
            var number = 0;
            var i = 0;
            while (i < steps.Count)
            {
                if (BoardWave.TryRead(steps, i, number + 1, out var wave))
                {
                    number++;
                    total += rules.PointsForWave(wave);
                    i = wave.End;
                }
                else
                {
                    i++;
                }
            }

            return total;
        }

        private static bool TryAnyValidSwap(BoardGame game, List<BoardStep> steps)
        {
            var board = game.Board;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var a = new GridPosition(x, y);
                    var b = a.Move(Direction.Right);
                    if (b.IsInside(board.Width, board.Height) && SwapRules.IsValidSwap(board, a, b))
                        return game.TrySwap(a, b, steps).Accepted;
                }
            }

            return false;
        }
    }
}

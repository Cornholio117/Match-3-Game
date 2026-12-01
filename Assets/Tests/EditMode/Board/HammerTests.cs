using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Common;
using Game.Tests.EditMode.Common;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class HammerTests
    {
        // No three in a row or column anywhere, so the first wave of a hammer turn is only the hammer.
        private static BoardModel CalmBoard()
        {
            return BoardBuilder.FromRows(
                "GBRGB",
                "BRGBR",
                "RGBRG",
                "GBRGB",
                "BRGBR");
        }

        private static BoardGame Game(BoardModel board)
        {
            return new BoardGame(board, 3, new SeededRandom(5));
        }

        private static bool HasClear(List<BoardStep> steps, GridPosition cell)
        {
            foreach (var step in steps)
            {
                if (step.Kind == BoardStepKind.Clear && step.From == cell)
                    return true;
            }

            return false;
        }

        private static bool HasAnyRun(BoardModel board)
        {
            var matches = new List<Match>();
            MatchFinder.Find(board, matches);
            return matches.Count > 0;
        }

        private static bool IsFull(BoardModel board)
        {
            foreach (var row in BoardBuilder.ToRows(board))
            {
                if (row.Contains("."))
                    return false;
            }

            return true;
        }

        [Test]
        public void TryHammer_MiddleCell_ClearsThatCellAndItsFourNeighbours()
        {
            var game = Game(CalmBoard());
            var steps = new List<BoardStep>();

            var used = game.TryHammer(new GridPosition(2, 2), steps, out var turn);

            Assert.That(used, Is.True);
            Assert.That(HasClear(steps, new GridPosition(2, 2)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(1, 2)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(3, 2)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(2, 1)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(2, 3)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(1, 1)), Is.False, "diagonal neighbours are not part of the plus shape");
            Assert.That(turn.CellsCleared, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void TryHammer_Corner_ClearsOnlyTheCellsOnTheBoard()
        {
            var game = Game(CalmBoard());
            var steps = new List<BoardStep>();

            var used = game.TryHammer(new GridPosition(0, 0), steps, out _);

            Assert.That(used, Is.True);
            Assert.That(HasClear(steps, new GridPosition(0, 0)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(1, 0)), Is.True);
            Assert.That(HasClear(steps, new GridPosition(0, 1)), Is.True);
        }

        [Test]
        public void TryHammer_AfterTheTurn_BoardIsFullAndHasNoRuns()
        {
            var game = Game(CalmBoard());
            var steps = new List<BoardStep>();

            game.TryHammer(new GridPosition(2, 2), steps, out _);

            Assert.That(IsFull(game.Board), Is.True, "gravity and refill must fill the holes");
            Assert.That(HasAnyRun(game.Board), Is.False, "any cascade must have been resolved");
        }

        [Test]
        public void TryHammer_OffTheBoard_IsRejectedAndNothingChanges()
        {
            var board = CalmBoard();
            var before = BoardBuilder.ToRows(board);
            var game = Game(board);
            var steps = new List<BoardStep> { BoardStep.Clear(PieceColor.Green, new GridPosition(0, 0)) };

            var used = game.TryHammer(new GridPosition(5, 2), steps, out var turn);

            Assert.That(used, Is.False);
            Assert.That(steps, Is.Empty, "the step list is cleared even when the hammer is refused");
            Assert.That(turn.CellsCleared, Is.EqualTo(0));
            Assert.That(BoardBuilder.ToRows(board), Is.EqualTo(before));
        }

        [Test]
        public void TryHammer_PlusShapeContainsALineGem_TheGemFiresAndClearsItsRow()
        {
            var board = CalmBoard();
            board.SetPiece(new GridPosition(2, 3), board.GetPiece(new GridPosition(2, 3)), PieceKind.LineHorizontal);
            var game = Game(board);
            var steps = new List<BoardStep>();

            game.TryHammer(new GridPosition(2, 2), steps, out var turn);

            for (var x = 0; x < 5; x++)
                Assert.That(HasClear(steps, new GridPosition(x, 3)), Is.True, $"row 3, column {x} should be cleared by the line gem");

            Assert.That(turn.SpecialsFired, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void TryHammer_EmptyBoardCellsAreSkipped_NoStepForAnEmptyCell()
        {
            // A hole is not a gem: hammering next to it must not "clear" it.
            var board = CalmBoard();
            board.SetPiece(new GridPosition(3, 2), PieceColor.None);
            var game = Game(board);
            var steps = new List<BoardStep>();

            game.TryHammer(new GridPosition(2, 2), steps, out _);

            foreach (var step in steps)
            {
                if (step.Kind == BoardStepKind.Clear)
                    Assert.That(step.Color, Is.Not.EqualTo(PieceColor.None));
            }
        }
    }
}

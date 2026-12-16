using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Level;
using Game.Tests.EditMode.Common;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    // When a match makes a special gem, its other gems are recorded as merging into it, so the view can fly them in.
    public sealed class MergeIntoSpecialTests
    {
        private static List<BoardStep> FirstWaveClears(List<BoardStep> steps)
        {
            // A wave that fires special gems records its Fire steps before its clears.
            var first = 0;
            while (first < steps.Count && steps[first].Kind == BoardStepKind.Fire)
                first++;

            var clears = new List<BoardStep>();
            for (var i = first; i < steps.Count && steps[i].Kind == BoardStepKind.Clear; i++)
                clears.Add(steps[i]);

            return clears;
        }

        [Test]
        public void Resolve_FourInARow_TheOtherThreeMergeIntoTheLineGem()
        {
            var board = BoardBuilder.FromRows(
                "RYRYR",
                "BBBBY");
            var steps = new List<BoardStep>();

            new TurnResolver(1).Resolve(board, new ScriptedRandom(0, 1, 0), 5, steps,
                new GridPosition(2, 0), new GridPosition(2, 1));

            var clears = FirstWaveClears(steps);
            Assert.That(clears.Count, Is.EqualTo(3));
            foreach (var clear in clears)
            {
                Assert.That(clear.MergesIntoSpecial, Is.True, $"{clear.From} should merge");
                Assert.That(clear.To, Is.EqualTo(new GridPosition(2, 0)), "the line gem sits where the player moved");
            }
        }

        [Test]
        public void Resolve_TShape_AllFourMergeIntoTheDiagonalGem()
        {
            var board = BoardBuilder.FromRows(
                "YRBYR",
                "RYBRY",
                "YBBBR");
            var steps = new List<BoardStep>();

            new TurnResolver(1).Resolve(board, new ScriptedRandom(0, 1, 0, 1), 5, steps);

            var clears = FirstWaveClears(steps);
            Assert.That(clears.Count, Is.EqualTo(4));
            foreach (var clear in clears)
                Assert.That(clear.To, Is.EqualTo(new GridPosition(2, 0)), "both runs of the T merge into the crossing");
        }

        [Test]
        public void Resolve_ThreeInARow_NothingMerges()
        {
            var board = BoardBuilder.FromRows(
                "RYRYR",
                "BBBYR");
            var steps = new List<BoardStep>();

            new TurnResolver(1).Resolve(board, new ScriptedRandom(0, 1, 0), 5, steps);

            var clears = FirstWaveClears(steps);
            Assert.That(clears.Count, Is.EqualTo(3));
            foreach (var clear in clears)
            {
                Assert.That(clear.MergesIntoSpecial, Is.False);
                Assert.That(clear.To, Is.EqualTo(clear.From));
            }
        }

        [Test]
        public void Resolve_LineGemFires_TheGemsItClearsDoNotMerge()
        {
            // A line gem on the bottom row is matched with two other blues: the gems it blasts along its row vanish
            // where they are; only a special made by a match pulls gems in.
            var board = BoardBuilder.FromRows(
                "RYRYRY",
                "BBBYRG");
            board.SetPiece(new GridPosition(0, 0), PieceColor.Blue, PieceKind.LineHorizontal);
            var steps = new List<BoardStep>();

            new TurnResolver(1).Resolve(board, new ScriptedRandom(0, 1, 0), 5, steps);

            var clears = FirstWaveClears(steps);
            Assert.That(clears.Count, Is.EqualTo(6), "the whole bottom row");
            foreach (var clear in clears)
                Assert.That(clear.MergesIntoSpecial, Is.False, $"{clear.From}");
        }

        [Test]
        public void Score_MergingClears_CountTheSameAsOtherClears()
        {
            var plain = new List<BoardStep>
            {
                BoardStep.Clear(PieceColor.Blue, new GridPosition(0, 0)),
                BoardStep.Clear(PieceColor.Blue, new GridPosition(1, 0)),
                BoardStep.Clear(PieceColor.Blue, new GridPosition(3, 0))
            };
            var merging = new List<BoardStep>
            {
                BoardStep.ClearInto(PieceColor.Blue, new GridPosition(0, 0), new GridPosition(2, 0)),
                BoardStep.ClearInto(PieceColor.Blue, new GridPosition(1, 0), new GridPosition(2, 0)),
                BoardStep.ClearInto(PieceColor.Blue, new GridPosition(3, 0), new GridPosition(2, 0))
            };
            var rules = new ScoreRules();

            Assert.That(rules.Calculate(merging), Is.EqualTo(rules.Calculate(plain)));
        }

        [Test]
        public void ClearInto_SameCell_DoesNotCountAsMerging()
        {
            var step = BoardStep.ClearInto(PieceColor.Blue, new GridPosition(1, 1), new GridPosition(1, 1));

            Assert.That(step.MergesIntoSpecial, Is.False);
        }
    }
}

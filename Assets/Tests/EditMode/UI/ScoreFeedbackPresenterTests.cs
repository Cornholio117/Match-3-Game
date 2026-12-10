using System;
using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Level;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    public sealed class ScoreFeedbackPresenterTests
    {
        private sealed class FakeHud : IHudView
        {
            public int Moves = -1;
            public int Score = -1;
            public int GoalCurrent = -1;

            public void ShowMoves(int remaining) => Moves = remaining;
            public void ShowScore(int score) => Score = score;
            public void ShowGoal(LevelGoalType type, PieceColor color, int current, int target) => GoalCurrent = current;
        }

        private sealed class FakeFloating : IFloatingScoreView
        {
            public readonly List<int> Points = new List<int>();
            public float X;
            public float Y;

            public void Show(int points, float cellX, float cellY)
            {
                Points.Add(points);
                X = cellX;
                Y = cellY;
            }
        }

        private static readonly ScoreRules Rules = new ScoreRules(pointsPerGem: 10, specialBonus: 50, maxWaveMultiplier: 2);

        private static List<BoardStep> Turn(PieceColor color)
        {
            return new List<BoardStep>
            {
                BoardStep.Clear(color, new GridPosition(0, 0)),
                BoardStep.Clear(color, new GridPosition(1, 0)),
                BoardStep.Clear(color, new GridPosition(2, 0)),
                BoardStep.Spawn(PieceColor.Blue, new GridPosition(0, 0)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(5, 5)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(5, 6)),
                BoardStep.Clear(PieceColor.Red, new GridPosition(5, 7)),
                BoardStep.Spawn(PieceColor.Blue, new GridPosition(5, 7))
            };
        }

        private static BoardWave Wave(List<BoardStep> steps, int start, int number)
        {
            BoardWave.TryRead(steps, start, number, out var wave);
            return wave;
        }

        [Test]
        public void BeginTurn_Swap_ShowsOneMoveLessAtOnce()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            var hud = new FakeHud();
            var presenter = new ScoreFeedbackPresenter(progress, Rules, hud, new FakeFloating());

            presenter.BeginTurn(usesMove: true);

            Assert.That(hud.Moves, Is.EqualTo(9));
            Assert.That(progress.Moves.Remaining, Is.EqualTo(10), "the model is not changed: only the screen runs ahead");
        }

        [Test]
        public void BeginTurn_Hammer_KeepsTheMoves()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            var hud = new FakeHud();

            new ScoreFeedbackPresenter(progress, Rules, hud, new FakeFloating()).BeginTurn(usesMove: false);

            Assert.That(hud.Moves, Is.EqualTo(10));
        }

        [Test]
        public void ShowWave_EachWave_AddsItsPointsToTheScoreAndTheScoreGoal()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            var hud = new FakeHud();
            var floating = new FakeFloating();
            var presenter = new ScoreFeedbackPresenter(progress, Rules, hud, floating);
            var steps = Turn(PieceColor.Green);
            presenter.BeginTurn(true);

            presenter.ShowWave(Wave(steps, 0, 1));
            Assert.That(hud.Score, Is.EqualTo(30));
            Assert.That(hud.GoalCurrent, Is.EqualTo(30));

            presenter.ShowWave(Wave(steps, 4, 2));
            Assert.That(hud.Score, Is.EqualTo(30 + 60), "the second wave doubles");
            Assert.That(floating.Points, Is.EqualTo(new[] { 30, 60 }));
        }

        [Test]
        public void ShowWave_FloatingPoints_AppearAtTheMiddleOfTheMatch()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            var floating = new FakeFloating();
            var presenter = new ScoreFeedbackPresenter(progress, Rules, new FakeHud(), floating);

            presenter.ShowWave(Wave(Turn(PieceColor.Green), 4, 2));

            Assert.That(floating.X, Is.EqualTo(5f).Within(0.0001f));
            Assert.That(floating.Y, Is.EqualTo(6f).Within(0.0001f));
        }

        [Test]
        public void ShowWave_CollectGoal_CountsTheGoalColourPerWave()
        {
            var progress = new LevelProgress(LevelGoalType.CollectColor, 20, PieceColor.Red, 10, Rules);
            var hud = new FakeHud();
            var presenter = new ScoreFeedbackPresenter(progress, Rules, hud, new FakeFloating());
            var steps = Turn(PieceColor.Green);

            presenter.ShowWave(Wave(steps, 0, 1));
            Assert.That(hud.GoalCurrent, Is.EqualTo(0), "the first wave cleared greens, not reds");

            presenter.ShowWave(Wave(steps, 4, 2));
            Assert.That(hud.GoalCurrent, Is.EqualTo(3));
        }

        [Test]
        public void EndTurn_AfterTheModelCountedTheTurn_PreviewMatchesTheRealValues()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            var hud = new FakeHud();
            var presenter = new ScoreFeedbackPresenter(progress, Rules, hud, new FakeFloating());
            var steps = Turn(PieceColor.Green);
            presenter.BeginTurn(true);
            presenter.ShowWave(Wave(steps, 0, 1));
            presenter.ShowWave(Wave(steps, 4, 2));
            var previewScore = hud.Score;
            var previewMoves = hud.Moves;

            progress.ApplyTurn(steps);
            presenter.EndTurn();

            Assert.That(hud.Score, Is.EqualTo(previewScore));
            Assert.That(hud.Moves, Is.EqualTo(previewMoves));
            Assert.That(hud.GoalCurrent, Is.EqualTo(progress.Score));
        }

        [Test]
        public void BeginTurn_AfterATurn_StartsTheNewPreviewFromZero()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            var hud = new FakeHud();
            var presenter = new ScoreFeedbackPresenter(progress, Rules, hud, new FakeFloating());
            var steps = Turn(PieceColor.Green);
            presenter.BeginTurn(true);
            presenter.ShowWave(Wave(steps, 0, 1));
            progress.ApplyTurn(steps);
            presenter.EndTurn();

            presenter.BeginTurn(true);
            presenter.ShowWave(Wave(steps, 0, 1));

            Assert.That(hud.Score, Is.EqualTo(progress.Score + 30), "an earlier turn's waves are not counted twice");
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var progress = new LevelProgress(LevelGoalType.Score, 1000, PieceColor.None, 10, Rules);
            Assert.Throws<ArgumentNullException>(() => new ScoreFeedbackPresenter(null, Rules, new FakeHud(), new FakeFloating()));
            Assert.Throws<ArgumentNullException>(() => new ScoreFeedbackPresenter(progress, null, new FakeHud(), new FakeFloating()));
            Assert.Throws<ArgumentNullException>(() => new ScoreFeedbackPresenter(progress, Rules, null, new FakeFloating()));
            Assert.Throws<ArgumentNullException>(() => new ScoreFeedbackPresenter(progress, Rules, new FakeHud(), null));
        }
    }
}

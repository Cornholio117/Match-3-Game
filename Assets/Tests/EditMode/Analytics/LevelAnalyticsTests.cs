using System.Collections.Generic;
using Game.Core.Analytics;
using Game.Core.Board;
using Game.Core.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Analytics
{
    public sealed class LevelAnalyticsTests
    {
        private FakeAnalyticsService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new FakeAnalyticsService();
        }

        private LevelAnalytics Track(LevelProgress progress, int levelIndex = 2)
        {
            var analytics = new LevelAnalytics(_service, progress, levelIndex);
            analytics.Enable();
            return analytics;
        }

        private static LevelProgress ScoreLevel(int goal, int moves)
        {
            return new LevelProgress(LevelGoalType.Score, goal, PieceColor.None, moves, new ScoreRules());
        }

        private static List<BoardStep> ThreeCleared(PieceColor color)
        {
            var steps = new List<BoardStep>();
            for (var x = 0; x < 3; x++)
                steps.Add(BoardStep.Clear(color, new GridPosition(x, 0)));
            return steps;
        }

        [Test]
        public void Enable_NewLevel_LogsLevelStartWithTheNumberThePlayerSees()
        {
            Track(ScoreLevel(1000, 5), levelIndex: 2);

            Assert.That(_service.Names, Is.EqualTo(new[] { "level_start" }));
            Assert.That(_service.Number(0, "level"), Is.EqualTo(3));
        }

        [Test]
        public void Enable_CalledTwice_LogsLevelStartOnce()
        {
            var analytics = Track(ScoreLevel(1000, 5));

            analytics.Enable();

            Assert.That(_service.Names.Count, Is.EqualTo(1));
        }

        [Test]
        public void LevelWon_LogsScoreMovesLeftAndStars()
        {
            var progress = ScoreLevel(10, 5);
            Track(progress);

            progress.ApplyTurn(ThreeCleared(PieceColor.Red));

            Assert.That(_service.Names, Is.EqualTo(new[] { "level_start", "level_win" }));
            Assert.That(_service.Number(1, "level"), Is.EqualTo(3));
            Assert.That(_service.Number(1, "score"), Is.EqualTo(progress.Score));
            Assert.That(_service.Number(1, "moves_left"), Is.EqualTo(4));
            Assert.That(_service.Number(1, "stars"), Is.EqualTo(StarRating.Calculate(progress)));
        }

        [Test]
        public void LevelLost_ScoreGoal_LogsHowCloseThePlayerGot()
        {
            var progress = ScoreLevel(3000, 1);
            Track(progress);

            progress.ApplyTurn(ThreeCleared(PieceColor.Red));

            Assert.That(_service.Names, Is.EqualTo(new[] { "level_start", "level_fail" }));
            Assert.That(_service.Number(1, "score"), Is.EqualTo(progress.Score));
            Assert.That(_service.Text(1, "goal_type"), Is.EqualTo("score"));
            Assert.That(_service.Number(1, "goal_progress"), Is.EqualTo(progress.Score));
            Assert.That(_service.Number(1, "goal"), Is.EqualTo(3000));
        }

        [Test]
        public void LevelLost_CollectGoal_LogsGemsCollectedNotScore()
        {
            var progress = new LevelProgress(LevelGoalType.CollectColor, 50, PieceColor.Green, 1, new ScoreRules());
            Track(progress);

            progress.ApplyTurn(ThreeCleared(PieceColor.Green));

            Assert.That(_service.Text(1, "goal_type"), Is.EqualTo("collect"));
            Assert.That(_service.Number(1, "goal_progress"), Is.EqualTo(3));
            Assert.That(_service.Number(1, "goal"), Is.EqualTo(50));
        }

        [Test]
        public void Disable_LevelEndsAfterwards_LogsNothingMore()
        {
            var progress = ScoreLevel(3000, 1);
            var analytics = Track(progress);

            analytics.Disable();
            progress.ApplyTurn(ThreeCleared(PieceColor.Red));

            Assert.That(_service.Names, Is.EqualTo(new[] { "level_start" }));
        }

        [Test]
        public void LevelRevived_AfterALoss_LogsLevelRevive()
        {
            var progress = ScoreLevel(3000, 1);
            Track(progress);
            progress.ApplyTurn(new List<BoardStep>());

            progress.Revive(5);

            Assert.That(_service.Names, Is.EqualTo(new[] { "level_start", "level_fail", "level_revive" }));
            Assert.That(_service.Number(2, "level"), Is.EqualTo(3));
        }
    }
}

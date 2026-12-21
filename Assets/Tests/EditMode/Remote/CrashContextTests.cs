using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Crash;
using Game.Core.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Remote
{
    public sealed class CrashContextTests
    {
        private FakeCrashReporter _reporter;

        [SetUp]
        public void SetUp()
        {
            _reporter = new FakeCrashReporter();
        }

        private CrashContext Track(LevelProgress progress, int levelIndex = 3)
        {
            var context = new CrashContext(_reporter, progress, levelIndex);
            context.Enable();
            return context;
        }

        private static LevelProgress ScoreLevel(int goal, int moves) =>
            new LevelProgress(LevelGoalType.Score, goal, PieceColor.None, moves, new ScoreRules());

        [Test]
        public void Enable_NewLevel_NotesTheLevelAsAKeyAndABreadcrumb()
        {
            Track(ScoreLevel(3000, 5), levelIndex: 3);

            Assert.That(_reporter.Keys["level"], Is.EqualTo("4"));
            Assert.That(_reporter.Breadcrumbs, Is.EqualTo(new[] { "level 4 started" }));
        }

        [Test]
        public void Enable_CalledTwice_NotesTheStartOnce()
        {
            var context = Track(ScoreLevel(3000, 5));

            context.Enable();

            Assert.That(_reporter.Breadcrumbs.Count, Is.EqualTo(1));
        }

        [Test]
        public void LevelLost_AddsABreadcrumb()
        {
            var progress = ScoreLevel(3000, 1);
            Track(progress, 3);

            progress.ApplyTurn(new List<BoardStep>());

            Assert.That(_reporter.Breadcrumbs, Is.EqualTo(new[] { "level 4 started", "level 4 lost" }));
        }

        [Test]
        public void LevelRevived_AddsABreadcrumb()
        {
            var progress = ScoreLevel(3000, 1);
            Track(progress, 3);
            progress.ApplyTurn(new List<BoardStep>());

            progress.Revive(5);

            Assert.That(_reporter.Breadcrumbs[2], Is.EqualTo("level 4 revived"));
        }

        [Test]
        public void Disable_LevelEndsAfterwards_AddsNothingMore()
        {
            var progress = ScoreLevel(3000, 1);
            var context = Track(progress);

            context.Disable();
            progress.ApplyTurn(new List<BoardStep>());

            Assert.That(_reporter.Breadcrumbs.Count, Is.EqualTo(1));
        }
    }
}

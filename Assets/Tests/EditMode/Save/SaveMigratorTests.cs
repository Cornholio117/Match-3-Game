using System;
using Game.Core.Save;
using NUnit.Framework;

namespace Game.Tests.EditMode.Save
{
    public sealed class SaveMigratorTests
    {
        // A pretend upgrade from version 1 to 2: every level gets one extra star.
        private static SaveSnapshot AddOneStar(SaveSnapshot old)
        {
            var stars = new int[old.LevelStars.Length];
            for (var i = 0; i < stars.Length; i++)
                stars[i] = old.LevelStars[i] + 1;

            return new SaveSnapshot(2, stars);
        }

        // A pretend upgrade from version 2 to 3: the last level is dropped.
        private static SaveSnapshot DropLastLevel(SaveSnapshot old)
        {
            var stars = new int[old.LevelStars.Length - 1];
            Array.Copy(old.LevelStars, stars, stars.Length);
            return new SaveSnapshot(3, stars);
        }

        [Test]
        public void CurrentVersion_NoSteps_IsOne()
        {
            Assert.That(new SaveMigrator().CurrentVersion, Is.EqualTo(1));
        }

        [Test]
        public void CurrentVersion_TwoSteps_IsThree()
        {
            Assert.That(new SaveMigrator(AddOneStar, DropLastLevel).CurrentVersion, Is.EqualTo(3));
        }

        [Test]
        public void TryMigrate_AlreadyCurrent_ReturnsTheSameDataUnchanged()
        {
            var migrator = new SaveMigrator();
            var input = new SaveSnapshot(1, new[] { 3, 1, 0 });

            var result = migrator.TryMigrate(input, out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Ok));
            Assert.That(output.Version, Is.EqualTo(1));
            Assert.That(output.LevelStars, Is.EqualTo(new[] { 3, 1, 0 }));
        }

        [Test]
        public void TryMigrate_OldVersion_RunsTheStepAndEndsAtTheCurrentVersion()
        {
            var migrator = new SaveMigrator(AddOneStar);

            var result = migrator.TryMigrate(new SaveSnapshot(1, new[] { 1, 0, 2 }), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Ok));
            Assert.That(output.Version, Is.EqualTo(2));
            Assert.That(output.LevelStars, Is.EqualTo(new[] { 2, 1, 3 }));
        }

        [Test]
        public void TryMigrate_TwoVersionsBehind_RunsBothStepsInOrder()
        {
            var migrator = new SaveMigrator(AddOneStar, DropLastLevel);

            var result = migrator.TryMigrate(new SaveSnapshot(1, new[] { 0, 0, 0, 0 }), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Ok));
            Assert.That(output.Version, Is.EqualTo(3));
            Assert.That(output.LevelStars, Is.EqualTo(new[] { 1, 1, 1 }));
        }

        [Test]
        public void TryMigrate_OneVersionBehind_OnlyRunsTheLaterStep()
        {
            var migrator = new SaveMigrator(AddOneStar, DropLastLevel);

            migrator.TryMigrate(new SaveSnapshot(2, new[] { 5, 5, 5 }), out var output);

            Assert.That(output.Version, Is.EqualTo(3));
            Assert.That(output.LevelStars, Is.EqualTo(new[] { 5, 5 }), "the first step (add a star) must not run again");
        }

        [Test]
        public void TryMigrate_NewerThanTheGameKnows_IsRefusedAndNothingIsChanged()
        {
            var migrator = new SaveMigrator();

            var result = migrator.TryMigrate(new SaveSnapshot(7, new[] { 3 }), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.TooNew));
            Assert.That(output, Is.Null);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void TryMigrate_VersionBelowOne_IsInvalid(int version)
        {
            var result = new SaveMigrator().TryMigrate(new SaveSnapshot(version, new[] { 1 }), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Invalid));
            Assert.That(output, Is.Null);
        }

        [Test]
        public void TryMigrate_StepThatForgetsToBumpTheVersion_Throws()
        {
            // A step that returns the wrong version is a programmer mistake, so it fails loudly instead of looping or lying.
            var migrator = new SaveMigrator(old => new SaveSnapshot(1, old.LevelStars));

            Assert.Throws<InvalidOperationException>(() => migrator.TryMigrate(new SaveSnapshot(1, new[] { 0 }), out _));
        }

        [Test]
        public void Constructor_NullStep_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SaveMigrator(AddOneStar, null));
        }

        [Test]
        public void SaveSnapshot_NullStars_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SaveSnapshot(1, null));
        }
    }
}

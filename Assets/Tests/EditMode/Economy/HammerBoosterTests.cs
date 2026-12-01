using System;
using Game.Core.Board;
using Game.Core.Economy;
using Game.Core.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Economy
{
    public sealed class HammerBoosterTests
    {
        private static LevelProgress Level()
        {
            return new LevelProgress(LevelGoalType.Score, 30, PieceColor.None, 5, new ScoreRules());
        }

        private sealed class Setup
        {
            public readonly BoosterInventory Inventory = new BoosterInventory();
            public readonly LevelProgress Progress = Level();
            public readonly HammerBooster Booster;

            public Setup(int hammers = 1, int usesPerLevel = 1)
            {
                Inventory.AddHammers(hammers);
                Booster = new HammerBooster(Inventory, Progress, usesPerLevel);
                Booster.Enable();
            }
        }

        [Test]
        public void TryArm_OwnsAHammer_ArmsWithoutSpendingIt()
        {
            var setup = new Setup(hammers: 1);

            var armed = setup.Booster.TryArm();

            Assert.That(armed, Is.True);
            Assert.That(setup.Booster.Armed, Is.True);
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1), "arming is free; the hammer is spent when used");
        }

        [Test]
        public void TryArm_NoHammers_StaysOff()
        {
            var setup = new Setup(hammers: 0);

            Assert.That(setup.Booster.CanArm, Is.False);
            Assert.That(setup.Booster.TryArm(), Is.False);
            Assert.That(setup.Booster.Armed, Is.False);
        }

        [Test]
        public void TryArm_NoUsesPerLevel_StaysOff()
        {
            var setup = new Setup(hammers: 3, usesPerLevel: 0);

            Assert.That(setup.Booster.TryArm(), Is.False);
        }

        [Test]
        public void TryArm_RaisesChangedOnce()
        {
            var setup = new Setup();
            var raised = 0;
            setup.Booster.Changed += () => raised++;

            setup.Booster.TryArm();
            setup.Booster.TryArm();

            Assert.That(raised, Is.EqualTo(1), "arming an armed hammer changes nothing");
        }

        [Test]
        public void Disarm_WhenArmed_CancelsWithoutSpending()
        {
            var setup = new Setup();
            setup.Booster.TryArm();

            setup.Booster.Disarm();

            Assert.That(setup.Booster.Armed, Is.False);
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1));
            Assert.That(setup.Booster.UsesLeft, Is.EqualTo(1));
        }

        [Test]
        public void TryUse_WhenArmed_SpendsOneHammerAndOneUseAndDisarms()
        {
            var setup = new Setup(hammers: 2, usesPerLevel: 1);
            setup.Booster.TryArm();

            var used = setup.Booster.TryUse();

            Assert.That(used, Is.True);
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1));
            Assert.That(setup.Booster.UsesLeft, Is.EqualTo(0));
            Assert.That(setup.Booster.Armed, Is.False);
        }

        [Test]
        public void TryUse_NotArmed_SpendsNothing()
        {
            var setup = new Setup();

            var used = setup.Booster.TryUse();

            Assert.That(used, Is.False);
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1));
            Assert.That(setup.Booster.UsesLeft, Is.EqualTo(1));
        }

        [Test]
        public void CanArm_AfterTheLevelsOnlyUse_IsFalseEvenWithMoreHammers()
        {
            var setup = new Setup(hammers: 3, usesPerLevel: 1);
            setup.Booster.TryArm();
            setup.Booster.TryUse();

            Assert.That(setup.Inventory.Hammers, Is.EqualTo(2));
            Assert.That(setup.Booster.CanArm, Is.False, "one hammer per level, however many are owned");
        }

        [Test]
        public void StateChanged_LevelWon_DisarmsAnArmedHammer()
        {
            var setup = new Setup();
            setup.Booster.TryArm();

            var steps = new System.Collections.Generic.List<BoardStep>();
            for (var x = 0; x < 3; x++)
                steps.Add(BoardStep.Clear(PieceColor.Green, new GridPosition(x, 0)));
            setup.Progress.ApplyTurn(steps);

            Assert.That(setup.Progress.State, Is.EqualTo(LevelState.Won));
            Assert.That(setup.Booster.Armed, Is.False);
            Assert.That(setup.Booster.CanArm, Is.False, "no hammer once the level has ended");
        }

        [Test]
        public void HammersChanged_LastHammerGone_DisarmsAnArmedHammer()
        {
            var setup = new Setup(hammers: 1);
            setup.Booster.TryArm();

            setup.Inventory.Restore(0);

            Assert.That(setup.Booster.Armed, Is.False);
        }

        [Test]
        public void Disable_DisarmsAndStopsListening()
        {
            var setup = new Setup();
            setup.Booster.TryArm();

            setup.Booster.Disable();

            Assert.That(setup.Booster.Armed, Is.False);
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new HammerBooster(null, Level(), 1));
            Assert.Throws<ArgumentNullException>(() => new HammerBooster(new BoosterInventory(), null, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HammerBooster(new BoosterInventory(), Level(), -1));
        }
    }
}

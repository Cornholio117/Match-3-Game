using System;
using Game.Core.Board;
using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    public sealed class HammerPresenterTests
    {
        private sealed class FakeHammerView : IHammerView
        {
            public event Action Clicked;
            public int Hammers = -1;
            public bool Armed;
            public bool Interactable;

            public void Show(int hammers, bool armed, bool interactable)
            {
                Hammers = hammers;
                Armed = armed;
                Interactable = interactable;
            }

            public void Press() => Clicked?.Invoke();
        }

        private sealed class Setup
        {
            public readonly BoosterInventory Inventory = new BoosterInventory();
            public readonly HammerBooster Booster;
            public readonly FakeHammerView View = new FakeHammerView();
            public readonly HammerPresenter Presenter;

            public Setup(int hammers)
            {
                Inventory.AddHammers(hammers);
                var progress = new LevelProgress(LevelGoalType.Score, 100, PieceColor.None, 5, new ScoreRules());
                Booster = new HammerBooster(Inventory, progress, 1);
                Booster.Enable();
                Presenter = new HammerPresenter(Booster, Inventory, View);
                Presenter.Enable();
            }
        }

        [Test]
        public void Enable_ShowsTheHammerCountAndAnActiveButton()
        {
            var setup = new Setup(hammers: 2);

            Assert.That(setup.View.Hammers, Is.EqualTo(2));
            Assert.That(setup.View.Armed, Is.False);
            Assert.That(setup.View.Interactable, Is.True);
        }

        [Test]
        public void Enable_NoHammers_ButtonIsNotInteractable()
        {
            var setup = new Setup(hammers: 0);

            Assert.That(setup.View.Interactable, Is.False);
        }

        [Test]
        public void Clicked_NotArmed_ArmsTheHammer()
        {
            var setup = new Setup(hammers: 1);

            setup.View.Press();

            Assert.That(setup.Booster.Armed, Is.True);
            Assert.That(setup.View.Armed, Is.True);
            Assert.That(setup.View.Interactable, Is.True, "an armed button stays pressable so it can be cancelled");
        }

        [Test]
        public void Clicked_Armed_CancelsTheHammer()
        {
            var setup = new Setup(hammers: 1);
            setup.View.Press();

            setup.View.Press();

            Assert.That(setup.Booster.Armed, Is.False);
            Assert.That(setup.View.Armed, Is.False);
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1));
        }

        [Test]
        public void HammerUsed_RefreshesTheCountAndDisablesTheButton()
        {
            var setup = new Setup(hammers: 1);
            setup.View.Press();

            setup.Booster.TryUse();

            Assert.That(setup.View.Hammers, Is.EqualTo(0));
            Assert.That(setup.View.Armed, Is.False);
            Assert.That(setup.View.Interactable, Is.False);
        }

        [Test]
        public void HammersBought_WhileOpen_RefreshesTheCount()
        {
            var setup = new Setup(hammers: 0);

            setup.Inventory.AddHammers(3);

            Assert.That(setup.View.Hammers, Is.EqualTo(3));
            Assert.That(setup.View.Interactable, Is.True);
        }

        [Test]
        public void Disable_StopsListening()
        {
            var setup = new Setup(hammers: 1);
            setup.Presenter.Disable();

            setup.View.Press();

            Assert.That(setup.Booster.Armed, Is.False);
        }

        [Test]
        public void Enable_CalledTwice_ListensOnlyOnce()
        {
            var setup = new Setup(hammers: 1);
            setup.Presenter.Enable();

            setup.View.Press();

            Assert.That(setup.Booster.Armed, Is.True, "one press must arm once, not arm and cancel");
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var inventory = new BoosterInventory();
            var progress = new LevelProgress(LevelGoalType.Score, 100, PieceColor.None, 5, new ScoreRules());
            var booster = new HammerBooster(inventory, progress, 1);
            var view = new FakeHammerView();

            Assert.Throws<ArgumentNullException>(() => new HammerPresenter(null, inventory, view));
            Assert.Throws<ArgumentNullException>(() => new HammerPresenter(booster, null, view));
            Assert.Throws<ArgumentNullException>(() => new HammerPresenter(booster, inventory, null));
        }
    }
}

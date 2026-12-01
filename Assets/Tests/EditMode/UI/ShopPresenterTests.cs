using System;
using Game.Core.Economy;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    public sealed class ShopPresenterTests
    {
        private sealed class FakeShopView : IShopView
        {
            public event Action BuyHammerClicked;
            public event Action BackClicked;
            public int Coins = -1;
            public int Hammers = -1;
            public int Price = -1;
            public bool BuyEnabled;

            public void ShowCoins(int coins) => Coins = coins;
            public void ShowHammers(int hammers) => Hammers = hammers;
            public void ShowHammerPrice(int price) => Price = price;
            public void SetBuyEnabled(bool enabled) => BuyEnabled = enabled;

            public void PressBuy() => BuyHammerClicked?.Invoke();
            public void PressBack() => BackClicked?.Invoke();
        }

        private sealed class FakeMenuFlow : IMenuFlow
        {
            public int GoBackCalls;

            public void OpenLevelSelect()
            {
            }

            public void OpenShop()
            {
            }

            public void PlayLevel(int levelIndex)
            {
            }

            public void GoBack() => GoBackCalls++;
        }

        private static readonly EconomyRules Rules = new EconomyRules(5, 10, 50);

        private sealed class Setup
        {
            public readonly Wallet Wallet = new Wallet();
            public readonly BoosterInventory Inventory = new BoosterInventory();
            public readonly FakeShopView View = new FakeShopView();
            public readonly FakeMenuFlow Flow = new FakeMenuFlow();
            public readonly ShopPresenter Presenter;

            public Setup(int coins = 0)
            {
                Wallet.Add(coins);
                Presenter = new ShopPresenter(new ShopModel(Wallet, Inventory, Rules), Wallet, Inventory, View, Flow);
            }
        }

        [Test]
        public void Enable_ShowsTheCoinsHammersAndPrice()
        {
            var setup = new Setup(coins: 30);
            setup.Inventory.AddHammers(2);

            setup.Presenter.Enable();

            Assert.That(setup.View.Coins, Is.EqualTo(30));
            Assert.That(setup.View.Hammers, Is.EqualTo(2));
            Assert.That(setup.View.Price, Is.EqualTo(50));
        }

        [Test]
        public void Enable_NotEnoughCoins_BuyIsDisabled()
        {
            var setup = new Setup(coins: 49);

            setup.Presenter.Enable();

            Assert.That(setup.View.BuyEnabled, Is.False);
        }

        [Test]
        public void Enable_EnoughCoins_BuyIsEnabled()
        {
            var setup = new Setup(coins: 50);

            setup.Presenter.Enable();

            Assert.That(setup.View.BuyEnabled, Is.True);
        }

        [Test]
        public void BuyClicked_EnoughCoins_SpendsCoinsAddsAHammerAndRefreshesTheScreen()
        {
            var setup = new Setup(coins: 70);
            setup.Presenter.Enable();

            setup.View.PressBuy();

            Assert.That(setup.Wallet.Coins, Is.EqualTo(20));
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1));
            Assert.That(setup.View.Coins, Is.EqualTo(20));
            Assert.That(setup.View.Hammers, Is.EqualTo(1));
            Assert.That(setup.View.BuyEnabled, Is.False, "20 coins no longer buys a 50-coin hammer");
        }

        [Test]
        public void BuyClicked_NotEnoughCoins_ChangesNothing()
        {
            var setup = new Setup(coins: 10);
            setup.Presenter.Enable();

            setup.View.PressBuy();

            Assert.That(setup.Wallet.Coins, Is.EqualTo(10));
            Assert.That(setup.Inventory.Hammers, Is.EqualTo(0));
        }

        [Test]
        public void CoinsChanged_WhileOpen_RefreshesTheCoinsAndTheBuyButton()
        {
            var setup = new Setup();
            setup.Presenter.Enable();
            Assert.That(setup.View.BuyEnabled, Is.False);

            setup.Wallet.Add(50);

            Assert.That(setup.View.Coins, Is.EqualTo(50));
            Assert.That(setup.View.BuyEnabled, Is.True);
        }

        [Test]
        public void BackClicked_AsksTheFlowToGoBack()
        {
            var setup = new Setup();
            setup.Presenter.Enable();

            setup.View.PressBack();

            Assert.That(setup.Flow.GoBackCalls, Is.EqualTo(1));
        }

        [Test]
        public void Disable_StopsListeningToTheViewAndTheWallet()
        {
            var setup = new Setup(coins: 100);
            setup.Presenter.Enable();
            setup.Presenter.Disable();

            setup.View.PressBuy();
            setup.View.PressBack();
            setup.Wallet.Add(5);

            Assert.That(setup.Inventory.Hammers, Is.EqualTo(0));
            Assert.That(setup.Flow.GoBackCalls, Is.EqualTo(0));
            Assert.That(setup.View.Coins, Is.EqualTo(100), "the screen must not refresh after Disable");
        }

        [Test]
        public void Enable_CalledTwice_ListensOnlyOnce()
        {
            var setup = new Setup(coins: 100);
            setup.Presenter.Enable();
            setup.Presenter.Enable();

            setup.View.PressBuy();

            Assert.That(setup.Inventory.Hammers, Is.EqualTo(1), "one click must buy one hammer, not two");
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var wallet = new Wallet();
            var inventory = new BoosterInventory();
            var shop = new ShopModel(wallet, inventory, Rules);
            var view = new FakeShopView();
            var flow = new FakeMenuFlow();

            Assert.Throws<ArgumentNullException>(() => new ShopPresenter(null, wallet, inventory, view, flow));
            Assert.Throws<ArgumentNullException>(() => new ShopPresenter(shop, null, inventory, view, flow));
            Assert.Throws<ArgumentNullException>(() => new ShopPresenter(shop, wallet, null, view, flow));
            Assert.Throws<ArgumentNullException>(() => new ShopPresenter(shop, wallet, inventory, null, flow));
            Assert.Throws<ArgumentNullException>(() => new ShopPresenter(shop, wallet, inventory, view, null));
        }
    }
}

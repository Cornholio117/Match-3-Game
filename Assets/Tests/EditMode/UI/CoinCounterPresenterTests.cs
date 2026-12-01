using System;
using Game.Core.Economy;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    public sealed class CoinCounterPresenterTests
    {
        private sealed class FakeCoinView : ICoinCounterView
        {
            public int Coins = -1;
            public int Calls;

            public void ShowCoins(int coins)
            {
                Coins = coins;
                Calls++;
            }
        }

        [Test]
        public void Enable_ShowsTheCurrentCoins()
        {
            var wallet = new Wallet();
            wallet.Add(35);
            var view = new FakeCoinView();

            new CoinCounterPresenter(wallet, view).Enable();

            Assert.That(view.Coins, Is.EqualTo(35));
        }

        [Test]
        public void CoinsChanged_UpdatesTheCounter()
        {
            var wallet = new Wallet();
            var view = new FakeCoinView();
            new CoinCounterPresenter(wallet, view).Enable();

            wallet.Add(15);
            wallet.TrySpend(5);

            Assert.That(view.Coins, Is.EqualTo(10));
        }

        [Test]
        public void Disable_StopsUpdating()
        {
            var wallet = new Wallet();
            var view = new FakeCoinView();
            var presenter = new CoinCounterPresenter(wallet, view);
            presenter.Enable();
            presenter.Disable();
            var callsBefore = view.Calls;

            wallet.Add(10);

            Assert.That(view.Calls, Is.EqualTo(callsBefore));
        }

        [Test]
        public void Enable_CalledTwice_UpdatesOncePerChange()
        {
            var wallet = new Wallet();
            var view = new FakeCoinView();
            var presenter = new CoinCounterPresenter(wallet, view);
            presenter.Enable();
            presenter.Enable();
            var callsBefore = view.Calls;

            wallet.Add(10);

            Assert.That(view.Calls, Is.EqualTo(callsBefore + 1));
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new CoinCounterPresenter(null, new FakeCoinView()));
            Assert.Throws<ArgumentNullException>(() => new CoinCounterPresenter(new Wallet(), null));
        }
    }
}

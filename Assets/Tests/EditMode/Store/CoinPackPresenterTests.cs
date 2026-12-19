using System;
using Game.Core.Economy;
using Game.Core.Store;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.Store
{
    public sealed class CoinPackPresenterTests
    {
        private sealed class FakeView : ICoinPackView
        {
            public string Offer = "";
            public bool Unavailable;
            public bool Busy;
            public string Message = "";

            public event Action BuyClicked;

            public void ShowOffer(int coins, string price)
            {
                Offer = coins + " for " + price;
                Unavailable = false;
            }

            public void ShowUnavailable() => Unavailable = true;

            public void SetBusy(bool busy) => Busy = busy;

            public void ShowMessage(string message) => Message = message;

            public void Click() => BuyClicked?.Invoke();
        }

        private const string Product = "coins_500";

        private FakeStoreService _store;
        private FakeView _view;
        private Wallet _wallet;

        [SetUp]
        public void SetUp()
        {
            _store = new FakeStoreService();
            _view = new FakeView();
            _wallet = new Wallet();
            var pack = new CoinPack(Product, 500);
            var delivery = new CoinPackDelivery(_store, _wallet, new PurchaseLedger(), pack, () => { });
            delivery.Enable();
            new CoinPackPresenter(_store, delivery, pack, _view).Enable();
        }

        [Test]
        public void Enable_StoreDoesNotKnowTheProduct_ShowsUnavailable()
        {
            Assert.That(_view.Unavailable, Is.True);
        }

        [Test]
        public void ProductsChanged_PriceKnown_ShowsTheOfferWithTheStoresPrice()
        {
            _store.Sell(Product, "$0.99");

            Assert.That(_view.Unavailable, Is.False);
            Assert.That(_view.Offer, Is.EqualTo("500 for $0.99"));
        }

        [Test]
        public void Click_ProductForSale_StartsThePurchaseAndShowsBusy()
        {
            _store.Sell(Product, "$0.99");

            _view.Click();

            Assert.That(_store.Bought, Is.EqualTo(new[] { Product }));
            Assert.That(_view.Busy, Is.True);
        }

        [Test]
        public void Click_StoreNotReady_StartsNothingAndSaysSo()
        {
            _view.Click();

            Assert.That(_store.Bought, Is.Empty);
            Assert.That(_view.Busy, Is.False);
            Assert.That(_view.Message, Is.Not.Empty);
        }

        [Test]
        public void Click_ThePaymentIsOnlyStarted_GivesNoCoinsYet()
        {
            _store.Sell(Product, "$0.99");

            _view.Click();

            Assert.That(_wallet.Coins, Is.EqualTo(0), "coins come only when the store says it is paid");
        }

        [Test]
        public void PurchaseReceived_ThePaymentWentThrough_GivesCoinsAndShowsItAndIsNoLongerBusy()
        {
            _store.Sell(Product, "$0.99");
            _view.Click();

            _store.Receive(new StorePurchase(Product, "GPA.1", 0.99, "USD"));

            Assert.That(_wallet.Coins, Is.EqualTo(500));
            Assert.That(_view.Busy, Is.False);
            Assert.That(_view.Message, Is.EqualTo("+500 coins!"));
        }

        [Test]
        public void PurchaseFailed_PlayerCancelled_NoCoinsAndNotBusy()
        {
            _store.Sell(Product, "$0.99");
            _view.Click();

            _store.Fail(Product);

            Assert.That(_wallet.Coins, Is.EqualTo(0));
            Assert.That(_view.Busy, Is.False);
        }

        [Test]
        public void PurchaseDeferred_WaitingForApproval_NoCoinsYet()
        {
            _store.Sell(Product, "$0.99");
            _view.Click();

            _store.Defer(Product);

            Assert.That(_wallet.Coins, Is.EqualTo(0));
            Assert.That(_view.Busy, Is.False);
            Assert.That(_view.Message, Is.EqualTo("Waiting for approval."));
        }
    }
}

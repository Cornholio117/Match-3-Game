using System.Collections.Generic;
using Game.Core.Economy;
using Game.Core.Store;
using NUnit.Framework;

namespace Game.Tests.EditMode.Store
{
    public sealed class CoinPackDeliveryTests
    {
        private const string Product = "coins_500";

        private FakeStoreService _store;
        private Wallet _wallet;
        private PurchaseLedger _ledger;
        private List<string> _events;
        private CoinPackDelivery _delivery;
        private int _delivered;

        [SetUp]
        public void SetUp()
        {
            // NUnit uses one object for the whole class, so everything is made again for each test.
            _store = new FakeStoreService();
            _wallet = new Wallet();
            _ledger = new PurchaseLedger();
            _events = new List<string>();
            _delivered = 0;

            _store.Sell(Product, "$0.99");
            _delivery = new CoinPackDelivery(_store, _wallet, _ledger, new CoinPack(Product, 500), () => _events.Add("saved"));
            _delivery.Delivered += _ => _delivered++;
            _delivery.Enable();
        }

        private static StorePurchase Purchase(string transaction, string product = Product) => new StorePurchase(product, transaction, 0.99, "USD");

        [Test]
        public void Receive_NewPurchase_GivesTheCoins()
        {
            _store.Receive(Purchase("GPA.1"));

            Assert.That(_wallet.Coins, Is.EqualTo(500));
            Assert.That(_delivered, Is.EqualTo(1));
        }

        [Test]
        public void Receive_NewPurchase_ConfirmsItWithTheStore()
        {
            _store.Receive(Purchase("GPA.1"));

            Assert.That(_store.Confirmed, Is.EqualTo(new[] { "GPA.1" }));
        }

        [Test]
        public void Receive_NewPurchase_SavesBeforeItConfirms()
        {
            // The rule that protects the player's money: if the game dies right after confirming, the store will not
            // report the purchase again, so the coins must already be safely saved.
            _store.Receive(Purchase("GPA.1"));
            _store.Log.Insert(0, string.Join(",", _events));

            Assert.That(_events, Is.EqualTo(new[] { "saved" }));
            Assert.That(_store.Log[0], Is.EqualTo("saved"));
            Assert.That(_store.Log[1], Is.EqualTo("confirm GPA.1"));
        }

        [Test]
        public void Receive_TheSamePurchaseAgain_DoesNotGiveCoinsTwice()
        {
            _store.Receive(Purchase("GPA.1"));

            _store.Receive(Purchase("GPA.1"));

            Assert.That(_wallet.Coins, Is.EqualTo(500));
            Assert.That(_delivered, Is.EqualTo(1));
        }

        [Test]
        public void Receive_TheSamePurchaseAgain_ConfirmsItAgain()
        {
            // The store reports it again because the first confirm never reached it, so it must be confirmed again.
            _store.Receive(Purchase("GPA.1"));

            _store.Receive(Purchase("GPA.1"));

            Assert.That(_store.Confirmed, Is.EqualTo(new[] { "GPA.1", "GPA.1" }));
        }

        [Test]
        public void Receive_TwoDifferentPurchases_GivesCoinsForBoth()
        {
            _store.Receive(Purchase("GPA.1"));
            _store.Receive(Purchase("GPA.2"));

            Assert.That(_wallet.Coins, Is.EqualTo(1000));
        }

        [Test]
        public void Receive_AGameThatDiedAfterGivingCoins_DoesNotGiveThemAgainAfterRestart()
        {
            _store.Receive(Purchase("GPA.1"));

            // A restart: the saved ledger is loaded into a new delivery, and the store reports the open purchase again.
            var savedLedger = _ledger.ToArray();
            var restarted = new PurchaseLedger();
            restarted.Restore(savedLedger);
            var wallet = new Wallet();
            wallet.Restore(500);
            var delivery = new CoinPackDelivery(_store, wallet, restarted, new CoinPack(Product, 500), () => { });
            delivery.Enable();

            _store.Receive(Purchase("GPA.1"));

            Assert.That(wallet.Coins, Is.EqualTo(500));
        }

        [Test]
        public void Receive_AnotherProduct_IsNotDeliveredNorConfirmed()
        {
            _store.Receive(Purchase("GPA.9", "remove_ads"));

            Assert.That(_wallet.Coins, Is.EqualTo(0));
            Assert.That(_store.Confirmed, Is.Empty);
        }

        [Test]
        public void Receive_AfterDisable_DoesNothing()
        {
            _delivery.Disable();

            _store.Receive(Purchase("GPA.1"));

            Assert.That(_wallet.Coins, Is.EqualTo(0));
            Assert.That(_store.Confirmed, Is.Empty);
        }

        [Test]
        public void Receive_TheGameCannotSave_DoesNotConfirm()
        {
            var failing = new CoinPackDelivery(_store, new Wallet(), new PurchaseLedger(), new CoinPack(Product, 500),
                () => throw new System.InvalidOperationException("disk full"));
            failing.Enable();
            _delivery.Disable();

            Assert.Throws<System.InvalidOperationException>(() => _store.Receive(Purchase("GPA.1")));

            Assert.That(_store.Confirmed, Is.Empty, "unconfirmed purchases are reported again, so nothing is lost");
        }
    }
}

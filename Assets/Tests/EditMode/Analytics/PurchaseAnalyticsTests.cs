using Game.Core.Analytics;
using Game.Core.Economy;
using Game.Core.Store;
using Game.Tests.EditMode.Store;
using NUnit.Framework;

namespace Game.Tests.EditMode.Analytics
{
    public sealed class PurchaseAnalyticsTests
    {
        [Test]
        public void Delivered_LogsARealMoneyPurchaseWithPriceAndCurrency()
        {
            var service = new FakeAnalyticsService();
            var store = new FakeStoreService();
            var delivery = new CoinPackDelivery(store, new Wallet(), new PurchaseLedger(), new CoinPack("coins_500", 500), () => { });
            delivery.Enable();
            new PurchaseAnalytics(service, delivery).Enable();

            store.Receive(new StorePurchase("coins_500", "GPA.1", 0.99, "USD"));

            Assert.That(service.Names, Is.EqualTo(new[] { "purchase" }));
            Assert.That(service.Text(0, "currency"), Is.EqualTo("USD"));
            Assert.That(service.Decimal(0, "value"), Is.EqualTo(0.99).Within(0.0001));
            Assert.That(service.Text(0, "transaction_id"), Is.EqualTo("GPA.1"));
        }

        [Test]
        public void Delivered_TheSamePurchaseReportedAgain_IsLoggedOnlyOnce()
        {
            var service = new FakeAnalyticsService();
            var store = new FakeStoreService();
            var delivery = new CoinPackDelivery(store, new Wallet(), new PurchaseLedger(), new CoinPack("coins_500", 500), () => { });
            delivery.Enable();
            new PurchaseAnalytics(service, delivery).Enable();

            store.Receive(new StorePurchase("coins_500", "GPA.1", 0.99, "USD"));
            store.Receive(new StorePurchase("coins_500", "GPA.1", 0.99, "USD"));

            Assert.That(service.Names.Count, Is.EqualTo(1));
        }
    }
}

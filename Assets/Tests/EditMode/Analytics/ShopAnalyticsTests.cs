using Game.Core.Analytics;
using Game.Core.Economy;
using NUnit.Framework;

namespace Game.Tests.EditMode.Analytics
{
    public sealed class ShopAnalyticsTests
    {
        private FakeAnalyticsService _service;
        private Wallet _wallet;
        private ShopModel _shop;
        private ShopAnalytics _analytics;

        [SetUp]
        public void SetUp()
        {
            _service = new FakeAnalyticsService();
            _wallet = new Wallet();
            _shop = new ShopModel(_wallet, new BoosterInventory(), new EconomyRules(5, 10, 50, 3));
            _analytics = new ShopAnalytics(_service, _shop);
            _analytics.Enable();
        }

        [Test]
        public void HammerBought_LogsTheItemAndItsPriceInCoins()
        {
            _wallet.Add(60);

            _shop.TryBuyHammer();

            Assert.That(_service.Names, Is.EqualTo(new[] { "spend_virtual_currency" }));
            Assert.That(_service.Text(0, "item_name"), Is.EqualTo("hammer"));
            Assert.That(_service.Text(0, "virtual_currency_name"), Is.EqualTo("coins"));
            Assert.That(_service.Number(0, "value"), Is.EqualTo(50));
        }

        [Test]
        public void HammerNotAfforded_LogsNothing()
        {
            _wallet.Add(10);

            _shop.TryBuyHammer();

            Assert.That(_service.Names, Is.Empty);
        }

        [Test]
        public void Disable_HammerBoughtAfterwards_LogsNothing()
        {
            _wallet.Add(60);

            _analytics.Disable();
            _shop.TryBuyHammer();

            Assert.That(_service.Names, Is.Empty);
        }
    }
}

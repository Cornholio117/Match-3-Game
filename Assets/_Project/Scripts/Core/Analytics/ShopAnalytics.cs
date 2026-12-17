using System;
using Game.Core.Economy;
using Game.Core.Services;

namespace Game.Core.Analytics
{
    /// <summary>Reports what the player buys in the shop with coins.</summary>
    public sealed class ShopAnalytics
    {
        private readonly IAnalyticsService _analytics;
        private readonly ShopModel _shop;
        private bool _enabled;

        public ShopAnalytics(IAnalyticsService analytics, ShopModel shop)
        {
            _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            _shop = shop ?? throw new ArgumentNullException(nameof(shop));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _shop.HammerBought += HandleHammerBought;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _shop.HammerBought -= HandleHammerBought;
        }

        private void HandleHammerBought(int price)
        {
            // Firebase's own name for spending in-game currency. "purchase" is reserved for real money.
            _analytics.LogEvent("spend_virtual_currency",
                new AnalyticsParameter("item_name", "hammer"),
                new AnalyticsParameter("virtual_currency_name", "coins"),
                new AnalyticsParameter("value", price));
        }
    }
}

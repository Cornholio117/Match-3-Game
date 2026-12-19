using System;
using Game.Core.Services;
using Game.Core.Store;

namespace Game.Core.Analytics
{
    /// <summary>Reports each coin pack that was delivered, as a real-money purchase.</summary>
    public sealed class PurchaseAnalytics
    {
        private readonly IAnalyticsService _analytics;
        private readonly CoinPackDelivery _delivery;
        private bool _enabled;

        public PurchaseAnalytics(IAnalyticsService analytics, CoinPackDelivery delivery)
        {
            _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            _delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _delivery.Delivered += HandleDelivered;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _delivery.Delivered -= HandleDelivered;
        }

        private void HandleDelivered(StorePurchase purchase)
        {
            // "purchase" is Firebase's own name for a sale in real money; it feeds the revenue reports.
            _analytics.LogEvent("purchase",
                new AnalyticsParameter("currency", purchase.CurrencyCode),
                new AnalyticsParameter("value", purchase.Price),
                new AnalyticsParameter("transaction_id", purchase.TransactionId),
                new AnalyticsParameter("item_name", purchase.ProductId));
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Core.Store;

namespace Game.Tests.EditMode.Store
{
    /// <summary>A store a test controls: it decides what is for sale and which purchases arrive, and remembers what was confirmed.</summary>
    public sealed class FakeStoreService : IStoreService
    {
        public readonly List<string> Log = new List<string>();
        public readonly List<string> Confirmed = new List<string>();
        public readonly List<string> Bought = new List<string>();

        private readonly Dictionary<string, string> _prices = new Dictionary<string, string>();

        public event Action ProductsChanged;
        public event Action<StorePurchase> PurchaseReceived;
        public event Action<string> PurchaseFailed;
        public event Action<string> PurchaseDeferred;

        public int Connections { get; private set; }

        public void Connect() => Connections++;

        public void Sell(string productId, string price)
        {
            _prices[productId] = price;
            ProductsChanged?.Invoke();
        }

        public bool TryGetPrice(string productId, out string localizedPrice) => _prices.TryGetValue(productId, out localizedPrice);

        public bool Buy(string productId)
        {
            if (!_prices.ContainsKey(productId))
                return false;

            Bought.Add(productId);
            return true;
        }

        public void Confirm(StorePurchase purchase)
        {
            Confirmed.Add(purchase.TransactionId);
            Log.Add("confirm " + purchase.TransactionId);
        }

        public void Receive(StorePurchase purchase) => PurchaseReceived?.Invoke(purchase);

        public void Fail(string productId) => PurchaseFailed?.Invoke(productId);

        public void Defer(string productId) => PurchaseDeferred?.Invoke(productId);
    }
}

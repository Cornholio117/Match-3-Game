using System;

namespace Game.Core.Store
{
    /// <summary>Stand-in for platforms without a store, and for tests. It sells nothing.</summary>
    public sealed class NullStoreService : IStoreService
    {
        public event Action ProductsChanged
        {
            add { }
            remove { }
        }

        public event Action<StorePurchase> PurchaseReceived
        {
            add { }
            remove { }
        }

        public event Action<string> PurchaseFailed
        {
            add { }
            remove { }
        }

        public event Action<string> PurchaseDeferred
        {
            add { }
            remove { }
        }

        public void Connect()
        {
        }

        public bool TryGetPrice(string productId, out string localizedPrice)
        {
            localizedPrice = null;
            return false;
        }

        public bool Buy(string productId) => false;

        public void Confirm(StorePurchase purchase)
        {
        }
    }
}

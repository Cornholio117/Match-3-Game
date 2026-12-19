using System;

namespace Game.Core.Store
{
    /// <summary>A purchase the store reports: what was bought, the store's unique id for this payment, and what was paid.</summary>
    public readonly struct StorePurchase
    {
        public string ProductId { get; }

        /// <summary>The store's unique id for this payment. The same id again means the same purchase, reported again.</summary>
        public string TransactionId { get; }

        /// <summary>What the player paid, in the currency below.</summary>
        public double Price { get; }

        /// <summary>The currency of Price as an ISO code (for example "USD").</summary>
        public string CurrencyCode { get; }

        public StorePurchase(string productId, string transactionId, double price = 0, string currencyCode = "")
        {
            ProductId = productId;
            TransactionId = transactionId;
            Price = price;
            CurrencyCode = currencyCode ?? "";
        }
    }

    /// <summary>Sells things for real money. The game only talks to this; one class knows which store SDK is behind it.</summary>
    public interface IStoreService
    {
        /// <summary>Raised when the list of products and their prices becomes known or changes.</summary>
        event Action ProductsChanged;

        /// <summary>
        /// A purchase is paid and waiting to be delivered. It stays open, and is reported again on every start, until it is confirmed.
        /// </summary>
        event Action<StorePurchase> PurchaseReceived;

        /// <summary>A purchase did not go through (cancelled, declined, store problem). Carries the product id.</summary>
        event Action<string> PurchaseFailed;

        /// <summary>A purchase is waiting for someone's approval (for example a parent). Nothing may be delivered yet.</summary>
        event Action<string> PurchaseDeferred;

        /// <summary>
        /// Starts talking to the store. Call it only after the player's saved progress has loaded: the store reports open
        /// purchases as soon as it connects, and delivering one needs to know which purchases were delivered before.
        /// </summary>
        void Connect();

        /// <summary>The price as the store shows it, in the player's currency. False until the store has told us about the product.</summary>
        bool TryGetPrice(string productId, out string localizedPrice);

        /// <summary>Starts a purchase. Returns false, and starts nothing, if the store is not ready or does not sell the product.</summary>
        bool Buy(string productId);

        /// <summary>Tells the store the purchase was delivered, so it is closed and never reported again.</summary>
        void Confirm(StorePurchase purchase);
    }
}

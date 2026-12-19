using System;
using Game.Core.Economy;

namespace Game.Core.Store
{
    /// <summary>
    /// Delivers a coin pack once the store says it is paid, exactly once. The order is the whole point:
    /// record the id, give the coins, SAVE, and only then confirm with the store. A purchase that is never confirmed stays
    /// open and is reported again at the next start, so a crash at any point loses no money; the worst case is that the
    /// ledger already knows the id, so the repeat is confirmed without paying out twice.
    /// </summary>
    public sealed class CoinPackDelivery
    {
        private readonly IStoreService _store;
        private readonly Wallet _wallet;
        private readonly PurchaseLedger _ledger;
        private readonly CoinPack _pack;
        private readonly Action _persist;
        private bool _enabled;

        /// <summary>Raised once per purchase, after the coins were given and saved, and before the store was told.</summary>
        public event Action<StorePurchase> Delivered;

        /// <summary>persist writes the player's progress (coins and ledger) to disk. It must not return before the data is safe.</summary>
        public CoinPackDelivery(IStoreService store, Wallet wallet, PurchaseLedger ledger, CoinPack pack, Action persist)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            _pack = pack;
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _store.PurchaseReceived += HandleReceived;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _store.PurchaseReceived -= HandleReceived;
        }

        private void HandleReceived(StorePurchase purchase)
        {
            // Not ours: leave it open for whoever sells that product.
            if (purchase.ProductId != _pack.ProductId)
                return;

            if (!_ledger.Contains(purchase.TransactionId))
            {
                // The id goes in first, without a save of its own: the coins then trigger one save that holds both.
                _ledger.Record(purchase.TransactionId);
                _wallet.Add(_pack.Coins);

                // If this throws, nothing is confirmed and the store reports the purchase again.
                _persist();
                Delivered?.Invoke(purchase);
            }

            _store.Confirm(purchase);
        }
    }
}

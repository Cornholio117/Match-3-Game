using System;
using System.Collections.Generic;
using Game.Core.Store;
using UnityEngine;
using UnityEngine.Purchasing;
using IStoreService = Game.Core.Store.IStoreService; // Unity IAP has an interface with the same name

namespace Game.Runtime.Store
{
    /// <summary>
    /// Sells products through Unity In-App Purchasing. This is the only class in the game that knows Unity IAP exists.
    /// Every purchase is a two-step handshake: the store reports it as pending, the game delivers it, then the game confirms
    /// it here. A purchase never confirmed is reported again at the next start.
    /// </summary>
    public sealed class UnityIapStoreService : IStoreService, IDisposable
    {
        private readonly List<ProductDefinition> _definitions = new List<ProductDefinition>();
        private readonly Dictionary<string, PendingOrder> _pending = new Dictionary<string, PendingOrder>();
        private StoreController _store;
        private bool _connecting;
        private bool _disposed;

        public event Action ProductsChanged;
        public event Action<StorePurchase> PurchaseReceived;
        public event Action<string> PurchaseFailed;
        public event Action<string> PurchaseDeferred;

        /// <summary>consumableProductIds are the products that can be bought again and again, like a pack of coins.</summary>
        public UnityIapStoreService(IEnumerable<string> consumableProductIds)
        {
            foreach (var id in consumableProductIds)
                _definitions.Add(new ProductDefinition(id, ProductType.Consumable));
        }

        public void Connect()
        {
            if (_connecting || _disposed)
                return;

            _connecting = true;
            _ = ConnectAsync();
        }

        public bool TryGetPrice(string productId, out string localizedPrice)
        {
            var product = _store?.GetProductById(productId);
            if (product == null || product.metadata == null)
            {
                localizedPrice = null;
                return false;
            }

            localizedPrice = product.metadata.localizedPriceString;
            return !string.IsNullOrEmpty(localizedPrice);
        }

        public bool Buy(string productId)
        {
            var product = _store?.GetProductById(productId);
            if (product == null)
                return false;

            _store.PurchaseProduct(product);
            return true;
        }

        public void Confirm(StorePurchase purchase)
        {
            if (_store != null && _pending.TryGetValue(purchase.TransactionId, out var order))
            {
                _pending.Remove(purchase.TransactionId);
                _store.ConfirmPurchase(order);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            if (_store != null)
                Unsubscribe();
        }

        private async Awaitable ConnectAsync()
        {
            try
            {
                _store = UnityIAPServices.StoreController();

                // Everything is subscribed before Connect: open purchases from the last session are reported as soon as it connects.
                _store.OnStoreConnected += HandleConnected;
                _store.OnStoreDisconnected += HandleDisconnected;
                _store.OnProductsFetched += HandleProductsFetched;
                _store.OnProductsFetchFailed += HandleProductsFetchFailed;
                _store.OnPurchasePending += HandlePending;
                _store.OnPurchaseConfirmed += HandleConfirmed;
                _store.OnPurchaseFailed += HandleFailed;
                _store.OnPurchaseDeferred += HandleDeferred;
                _store.OnPurchasesFetched += HandlePurchasesFetched;
                _store.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;

                await _store.Connect();
            }
            catch (Exception exception)
            {
                // The game works without a store: the shop just shows the pack as unavailable.
                GameLog.Error(nameof(UnityIapStoreService), exception.ToString());
            }
        }

        private void Unsubscribe()
        {
            _store.OnStoreConnected -= HandleConnected;
            _store.OnStoreDisconnected -= HandleDisconnected;
            _store.OnProductsFetched -= HandleProductsFetched;
            _store.OnProductsFetchFailed -= HandleProductsFetchFailed;
            _store.OnPurchasePending -= HandlePending;
            _store.OnPurchaseConfirmed -= HandleConfirmed;
            _store.OnPurchaseFailed -= HandleFailed;
            _store.OnPurchaseDeferred -= HandleDeferred;
            _store.OnPurchasesFetched -= HandlePurchasesFetched;
            _store.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
        }

        private void HandleConnected()
        {
            GameLog.Info(nameof(UnityIapStoreService), "store connected");
            _store.FetchProducts(_definitions);

            // Asks for purchases that were paid but never confirmed; each one is then reported as pending.
            _store.FetchPurchases();
        }

        private void HandleDisconnected(StoreConnectionFailureDescription failure)
        {
            GameLog.Warn(nameof(UnityIapStoreService), $"store disconnected: {failure.Message}");
        }

        private void HandleProductsFetched(List<Product> products)
        {
            GameLog.Info(nameof(UnityIapStoreService), $"{products.Count} product(s) fetched");
            ProductsChanged?.Invoke();
        }

        private void HandleProductsFetchFailed(ProductFetchFailed failure)
        {
            GameLog.Warn(nameof(UnityIapStoreService), $"products could not be fetched: {failure.FailureReason}");
        }

        // Open purchases found by FetchPurchases arrive one by one through OnPurchasePending, so there is nothing to do here.
        private void HandlePurchasesFetched(Orders orders)
        {
            GameLog.Info(nameof(UnityIapStoreService), $"{orders.PendingOrders.Count} open purchase(s) found");
        }

        private void HandlePurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            GameLog.Warn(nameof(UnityIapStoreService), $"purchases could not be fetched: {failure.Message}");
        }

        private void HandlePending(PendingOrder order)
        {
            var product = FirstProduct(order);
            if (product == null)
                return;

            var transactionId = order.Info.TransactionID;
            _pending[transactionId] = order;

            var metadata = product.metadata;
            PurchaseReceived?.Invoke(new StorePurchase(
                product.definition.id,
                transactionId,
                metadata != null ? (double)metadata.localizedPrice : 0d,
                metadata?.isoCurrencyCode));
        }

        private void HandleConfirmed(Order order)
        {
            if (order is FailedOrder failed)
                GameLog.Warn(nameof(UnityIapStoreService), $"confirming a purchase failed: {failed.FailureReason}. It will be reported again.");
        }

        private void HandleFailed(FailedOrder order)
        {
            GameLog.Info(nameof(UnityIapStoreService), $"purchase failed: {order.FailureReason}");
            PurchaseFailed?.Invoke(FirstProduct(order)?.definition.id ?? "");
        }

        private void HandleDeferred(DeferredOrder order)
        {
            PurchaseDeferred?.Invoke(FirstProduct(order)?.definition.id ?? "");
        }

        private static Product FirstProduct(Order order)
        {
            var items = order.CartOrdered?.Items();
            return items != null && items.Count > 0 ? items[0].Product : null;
        }
    }
}

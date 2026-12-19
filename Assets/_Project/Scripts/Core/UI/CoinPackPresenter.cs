using System;
using Game.Core.Store;

namespace Game.Core.UI
{
    /// <summary>What the presenter needs from the coin pack button on the shop screen.</summary>
    public interface ICoinPackView
    {
        event Action BuyClicked;

        /// <summary>Shows the pack and its price, as the store writes it for the player's country.</summary>
        void ShowOffer(int coins, string price);

        /// <summary>The store has not told us about the product (offline, or not set up): nothing can be bought.</summary>
        void ShowUnavailable();

        /// <summary>True while a purchase is in progress, so the button cannot be tapped twice.</summary>
        void SetBusy(bool busy);

        /// <summary>A short line about the last purchase ("+500 coins!", "Cancelled").</summary>
        void ShowMessage(string message);
    }

    /// <summary>
    /// Runs the coin pack button: it shows the store's price when it is known, starts the purchase when tapped, and says how
    /// it ended. It never gives coins itself: that is the delivery's job, once the store confirms the payment.
    /// </summary>
    public sealed class CoinPackPresenter
    {
        private readonly IStoreService _store;
        private readonly CoinPackDelivery _delivery;
        private readonly CoinPack _pack;
        private readonly ICoinPackView _view;
        private bool _enabled;

        public CoinPackPresenter(IStoreService store, CoinPackDelivery delivery, CoinPack pack, ICoinPackView view)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _pack = pack;
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _store.ProductsChanged += Refresh;
            _store.PurchaseFailed += HandleFailed;
            _store.PurchaseDeferred += HandleDeferred;
            _delivery.Delivered += HandleDelivered;
            _view.BuyClicked += HandleBuyClicked;
            Refresh();
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _store.ProductsChanged -= Refresh;
            _store.PurchaseFailed -= HandleFailed;
            _store.PurchaseDeferred -= HandleDeferred;
            _delivery.Delivered -= HandleDelivered;
            _view.BuyClicked -= HandleBuyClicked;
        }

        private void Refresh()
        {
            if (_store.TryGetPrice(_pack.ProductId, out var price))
                _view.ShowOffer(_pack.Coins, price);
            else
                _view.ShowUnavailable();
        }

        private void HandleBuyClicked()
        {
            if (_store.Buy(_pack.ProductId))
            {
                _view.SetBusy(true);
                _view.ShowMessage("");
            }
            else
            {
                _view.ShowMessage("The store is not ready. Try again in a moment.");
            }
        }

        private void HandleFailed(string productId)
        {
            if (productId != _pack.ProductId && !string.IsNullOrEmpty(productId))
                return;

            _view.SetBusy(false);
            _view.ShowMessage("Purchase cancelled.");
        }

        private void HandleDeferred(string productId)
        {
            _view.SetBusy(false);
            _view.ShowMessage("Waiting for approval.");
        }

        private void HandleDelivered(StorePurchase purchase)
        {
            _view.SetBusy(false);
            _view.ShowMessage("+" + _pack.Coins + " coins!");
        }
    }
}

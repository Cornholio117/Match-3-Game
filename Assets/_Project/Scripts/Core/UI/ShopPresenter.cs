using System;
using Game.Core.Economy;

namespace Game.Core.UI
{
    /// <summary>What the presenter needs from the shop screen: its buttons, and places to show the numbers.</summary>
    public interface IShopView
    {
        event Action BuyHammerClicked;
        event Action BackClicked;

        void ShowCoins(int coins);
        void ShowHammers(int hammers);
        void ShowHammerPrice(int price);

        /// <summary>Turns the Buy button on or off (off while the player cannot afford the hammer).</summary>
        void SetBuyEnabled(bool enabled);
    }

    /// <summary>
    /// Runs the shop screen: it shows the coins, the hammers owned and the price, lets the player buy a hammer, and
    /// keeps the Buy button in step with what the player can afford. The shop model decides whether a buy works.
    /// </summary>
    public sealed class ShopPresenter
    {
        private readonly ShopModel _shop;
        private readonly Wallet _wallet;
        private readonly BoosterInventory _inventory;
        private readonly IShopView _view;
        private readonly IMenuFlow _flow;
        private bool _enabled;

        public ShopPresenter(ShopModel shop, Wallet wallet, BoosterInventory inventory, IShopView view, IMenuFlow flow)
        {
            _shop = shop ?? throw new ArgumentNullException(nameof(shop));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _view.BuyHammerClicked += HandleBuyClicked;
            _view.BackClicked += HandleBackClicked;
            _wallet.CoinsChanged += HandleCoinsChanged;
            _inventory.HammersChanged += HandleHammersChanged;
            _view.ShowHammerPrice(_shop.HammerPrice);
            Refresh();
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _view.BuyHammerClicked -= HandleBuyClicked;
            _view.BackClicked -= HandleBackClicked;
            _wallet.CoinsChanged -= HandleCoinsChanged;
            _inventory.HammersChanged -= HandleHammersChanged;
        }

        private void Refresh()
        {
            _view.ShowCoins(_wallet.Coins);
            _view.ShowHammers(_inventory.Hammers);
            _view.SetBuyEnabled(_shop.CanAffordHammer);
        }

        // The wallet and inventory events refresh the screen, so a buy needs no extra view calls here.
        private void HandleBuyClicked()
        {
            _shop.TryBuyHammer();
        }

        private void HandleBackClicked()
        {
            _flow.GoBack();
        }

        private void HandleCoinsChanged(int coins)
        {
            Refresh();
        }

        private void HandleHammersChanged(int hammers)
        {
            Refresh();
        }
    }
}

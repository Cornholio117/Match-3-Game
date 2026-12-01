using System;
using Game.Core.Economy;

namespace Game.Core.UI
{
    /// <summary>What the presenter needs from a coin label: a place to show the number.</summary>
    public interface ICoinCounterView
    {
        void ShowCoins(int coins);
    }

    /// <summary>Keeps a coin counter on screen in step with the wallet. Several counters can share one wallet.</summary>
    public sealed class CoinCounterPresenter
    {
        private readonly Wallet _wallet;
        private readonly ICoinCounterView _view;
        private bool _enabled;

        public CoinCounterPresenter(Wallet wallet, ICoinCounterView view)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _wallet.CoinsChanged += HandleCoinsChanged;
            _view.ShowCoins(_wallet.Coins);
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _wallet.CoinsChanged -= HandleCoinsChanged;
        }

        private void HandleCoinsChanged(int coins)
        {
            _view.ShowCoins(coins);
        }
    }
}

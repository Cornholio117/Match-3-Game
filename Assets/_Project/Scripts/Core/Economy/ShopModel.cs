using System;

namespace Game.Core.Economy
{
    /// <summary>The outcome of trying to buy something in the shop.</summary>
    public enum BuyResult
    {
        Bought = 0,
        NotEnoughCoins = 1
    }

    /// <summary>The shop: it sells hammers for coins. All or nothing: a failed purchase changes neither coins nor hammers.</summary>
    public sealed class ShopModel
    {
        private readonly Wallet _wallet;
        private readonly BoosterInventory _inventory;
        private readonly EconomyRules _rules;

        /// <summary>Raised after a hammer was bought, with the coins it cost.</summary>
        public event Action<int> HammerBought;

        public ShopModel(Wallet wallet, BoosterInventory inventory, EconomyRules rules)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public int HammerPrice => _rules.HammerPrice;

        public bool CanAffordHammer => _wallet.Coins >= _rules.HammerPrice;

        public BuyResult TryBuyHammer()
        {
            if (!_wallet.TrySpend(_rules.HammerPrice))
                return BuyResult.NotEnoughCoins;

            _inventory.AddHammers(1);
            HammerBought?.Invoke(_rules.HammerPrice);
            return BuyResult.Bought;
        }
    }
}

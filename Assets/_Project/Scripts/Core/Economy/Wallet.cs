using System;

namespace Game.Core.Economy
{
    /// <summary>The player's coins. Coins never go below zero, and a spend that is too big changes nothing.</summary>
    public sealed class Wallet
    {
        /// <summary>Raised with the new total whenever the coins change.</summary>
        public event Action<int> CoinsChanged;

        public int Coins { get; private set; }

        /// <summary>Adds coins. Zero or negative amounts are ignored; the total stops at int.MaxValue instead of wrapping.</summary>
        public void Add(int amount)
        {
            if (amount <= 0)
                return;

            Coins = amount > int.MaxValue - Coins ? int.MaxValue : Coins + amount;
            CoinsChanged?.Invoke(Coins);
        }

        /// <summary>Takes coins if there are enough. Returns false, and changes nothing, otherwise.</summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > Coins)
                return false;

            Coins -= amount;
            CoinsChanged?.Invoke(Coins);
            return true;
        }

        /// <summary>Sets the total from saved data (negative values become 0). Raises the event only if it changed.</summary>
        public void Restore(int coins)
        {
            var value = Math.Max(0, coins);
            if (value == Coins)
                return;

            Coins = value;
            CoinsChanged?.Invoke(Coins);
        }
    }
}

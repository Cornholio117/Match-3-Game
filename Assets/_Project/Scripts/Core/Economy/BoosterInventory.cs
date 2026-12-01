using System;

namespace Game.Core.Economy
{
    /// <summary>How many hammers the player owns. The count never goes below zero.</summary>
    public sealed class BoosterInventory
    {
        /// <summary>Raised with the new count whenever the hammers change.</summary>
        public event Action<int> HammersChanged;

        public int Hammers { get; private set; }

        /// <summary>Adds hammers. Zero or negative amounts are ignored; the count stops at int.MaxValue.</summary>
        public void AddHammers(int amount)
        {
            if (amount <= 0)
                return;

            Hammers = amount > int.MaxValue - Hammers ? int.MaxValue : Hammers + amount;
            HammersChanged?.Invoke(Hammers);
        }

        /// <summary>Uses one hammer. Returns false, and changes nothing, when there is none.</summary>
        public bool TryUseHammer()
        {
            if (Hammers == 0)
                return false;

            Hammers--;
            HammersChanged?.Invoke(Hammers);
            return true;
        }

        /// <summary>Sets the count from saved data (negative values become 0). Raises the event only if it changed.</summary>
        public void Restore(int hammers)
        {
            var value = Math.Max(0, hammers);
            if (value == Hammers)
                return;

            Hammers = value;
            HammersChanged?.Invoke(Hammers);
        }
    }
}

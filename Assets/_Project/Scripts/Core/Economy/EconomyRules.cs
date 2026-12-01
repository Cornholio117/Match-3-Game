using System;

namespace Game.Core.Economy
{
    /// <summary>The numbers of the economy: what a win pays and what the hammer costs. Plain data, read-only.</summary>
    public sealed class EconomyRules
    {
        /// <summary>Coins paid for every win, including replays of a level already won.</summary>
        public int WinReward { get; }

        /// <summary>Extra coins for each star above the best stars the player had before on that level.</summary>
        public int NewStarReward { get; }

        /// <summary>Coins one hammer costs in the shop.</summary>
        public int HammerPrice { get; }

        /// <summary>How many hammers the player may use in one level.</summary>
        public int HammersPerLevel { get; }

        public EconomyRules(int winReward, int newStarReward, int hammerPrice, int hammersPerLevel = 1)
        {
            if (winReward < 0)
                throw new ArgumentOutOfRangeException(nameof(winReward));
            if (newStarReward < 0)
                throw new ArgumentOutOfRangeException(nameof(newStarReward));
            if (hammerPrice <= 0)
                throw new ArgumentOutOfRangeException(nameof(hammerPrice));
            if (hammersPerLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(hammersPerLevel));

            WinReward = winReward;
            NewStarReward = newStarReward;
            HammerPrice = hammerPrice;
            HammersPerLevel = hammersPerLevel;
        }
    }
}

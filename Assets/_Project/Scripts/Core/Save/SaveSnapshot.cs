using System;

namespace Game.Core.Save
{
    /// <summary>
    /// What is written to disk, as plain data: the format version, the best stars per level, coins, hammers and the store purchases already delivered. It carries a version
    /// so an older save can be upgraded when the format changes instead of being thrown away.
    /// </summary>
    public sealed class SaveSnapshot
    {
        public int Version { get; }

        /// <summary>The best stars (0 to 3) of each level, in level order. Treat it as read-only.</summary>
        public int[] LevelStars { get; }

        /// <summary>The coins the player owns (version 2 and later; 0 in a version 1 file).</summary>
        public int Coins { get; }

        /// <summary>The hammers the player owns (version 2 and later; 0 in a version 1 file).</summary>
        public int Hammers { get; }

        /// <summary>The store transaction ids already delivered, oldest first (version 3 and later; empty before).</summary>
        public string[] DeliveredPurchases { get; }

        public SaveSnapshot(int version, int[] levelStars, int coins = 0, int hammers = 0, string[] deliveredPurchases = null)
        {
            Version = version;
            LevelStars = levelStars ?? throw new ArgumentNullException(nameof(levelStars));
            Coins = coins;
            Hammers = hammers;
            DeliveredPurchases = deliveredPurchases ?? new string[0];
        }
    }
}

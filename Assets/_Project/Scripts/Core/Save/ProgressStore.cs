using System;
using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.Services;
using Game.Core.Store;

namespace Game.Core.Save
{
    /// <summary>How loading the saved progress went.</summary>
    public enum LoadResult
    {
        /// <summary>Nothing was saved yet (a new player).</summary>
        NoSave = 0,

        /// <summary>The save was read and applied.</summary>
        Loaded = 1,

        /// <summary>The save was damaged. A copy was kept and the player starts fresh.</summary>
        Corrupt = 2,

        /// <summary>The save is from a newer game version. A copy was kept and it was not used.</summary>
        NewerVersion = 3
    }

    /// <summary>
    /// Saves and loads the player's progress through the save service. Loading never throws on bad data: a damaged or
    /// too-new save is copied aside under another key, so nothing is lost, and the game starts from defaults.
    /// </summary>
    public sealed class ProgressStore
    {
        public const string CorruptSuffix = ".corrupt";
        public const string NewerSuffix = ".newer";

        private readonly ISaveService _save;
        private readonly ISaveSerializer _serializer;
        private readonly SaveMigrator _migrator;
        private readonly string _key;

        public ProgressStore(ISaveService save, ISaveSerializer serializer, SaveMigrator migrator, string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("A save key is required.", nameof(key));

            _save = save ?? throw new ArgumentNullException(nameof(save));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _migrator = migrator ?? throw new ArgumentNullException(nameof(migrator));
            _key = key;
        }

        /// <summary>Writes the current progress, always in the current version's format.</summary>
        public void Save(PlayerProgress player, Wallet wallet, BoosterInventory inventory, PurchaseLedger purchases = null)
        {
            var delivered = purchases != null ? purchases.ToArray() : new string[0];
            var snapshot = new SaveSnapshot(_migrator.CurrentVersion, player.ToArray(), wallet.Coins, inventory.Hammers, delivered);
            _save.Save(_key, _serializer.ToJson(snapshot));
        }

        /// <summary>Reads the saved progress, coins and hammers into the player's models. See LoadResult for what can happen.</summary>
        public LoadResult Load(PlayerProgress player, Wallet wallet, BoosterInventory inventory, PurchaseLedger purchases = null)
        {
            if (!_save.TryLoad(_key, out var json))
                return LoadResult.NoSave;

            if (string.IsNullOrEmpty(json))
                return LoadResult.Corrupt;

            if (!_serializer.TryFromJson(json, out var snapshot))
                return KeepCopy(json, CorruptSuffix, LoadResult.Corrupt);

            switch (_migrator.TryMigrate(snapshot, out var current))
            {
                case MigrationResult.Ok:
                    player.Restore(current.LevelStars);
                    wallet.Restore(current.Coins);
                    inventory.Restore(current.Hammers);
                    purchases?.Restore(current.DeliveredPurchases);
                    return LoadResult.Loaded;
                case MigrationResult.TooNew:
                    return KeepCopy(json, NewerSuffix, LoadResult.NewerVersion);
                default:
                    return KeepCopy(json, CorruptSuffix, LoadResult.Corrupt);
            }
        }

        // The next Save overwrites the main file, so the unreadable text is kept under its own key first.
        private LoadResult KeepCopy(string json, string suffix, LoadResult result)
        {
            _save.Save(_key + suffix, json);
            return result;
        }
    }
}

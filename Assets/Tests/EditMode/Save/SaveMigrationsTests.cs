using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.Save;
using Game.Runtime.Save;
using NUnit.Framework;

namespace Game.Tests.EditMode.Save
{
    public sealed class SaveMigrationsTests
    {
        private const string Key = "progress";

        private static ProgressStore RealStore(InMemorySaveService save)
        {
            return new ProgressStore(save, new JsonSaveSerializer(), SaveMigrations.Create(), Key);
        }

        [Test]
        public void Create_CurrentVersion_IsThree()
        {
            Assert.That(SaveMigrations.Create().CurrentVersion, Is.EqualTo(3));
        }

        [Test]
        public void V1ToV2_KeepsTheStarsAndStartsCoinsAndHammersAtZero()
        {
            var upgraded = SaveMigrations.V1ToV2(new SaveSnapshot(1, new[] { 3, 1, 0 }));

            Assert.That(upgraded.Version, Is.EqualTo(2));
            Assert.That(upgraded.LevelStars, Is.EqualTo(new[] { 3, 1, 0 }));
            Assert.That(upgraded.Coins, Is.EqualTo(0));
            Assert.That(upgraded.Hammers, Is.EqualTo(0));
        }

        [Test]
        public void TryMigrate_VersionOneSnapshot_ComesOutAsTheCurrentVersion()
        {
            var result = SaveMigrations.Create().TryMigrate(new SaveSnapshot(1, new[] { 2 }), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Ok));
            Assert.That(output.Version, Is.EqualTo(3));
        }

        [Test]
        public void TryMigrate_VersionTwoSnapshot_KeepsItsCoinsAndHammers()
        {
            var result = SaveMigrations.Create().TryMigrate(new SaveSnapshot(2, new[] { 2 }, 80, 2), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Ok));
            Assert.That(output.Coins, Is.EqualTo(80));
            Assert.That(output.Hammers, Is.EqualTo(2));
        }

        [Test]
        public void Load_OldVersionOneFile_RestoresTheStarsAndLeavesCoinsAtZero()
        {
            // A real player's file from before the economy existed.
            var save = new InMemorySaveService();
            save.Save(Key, "{\"_version\":1,\"_levelStars\":[3,1,0,0,0]}");
            var player = new PlayerProgress(5);
            var wallet = new Wallet();
            var inventory = new BoosterInventory();

            var result = RealStore(save).Load(player, wallet, inventory);

            Assert.That(result, Is.EqualTo(LoadResult.Loaded));
            Assert.That(player.ToArray(), Is.EqualTo(new[] { 3, 1, 0, 0, 0 }));
            Assert.That(wallet.Coins, Is.EqualTo(0));
            Assert.That(inventory.Hammers, Is.EqualTo(0));
        }

        [Test]
        public void SaveThenLoad_CoinsAndHammers_AreRestored()
        {
            var save = new InMemorySaveService();
            var player = new PlayerProgress(5);
            player.RecordResult(0, 2);
            var wallet = new Wallet();
            wallet.Add(135);
            var inventory = new BoosterInventory();
            inventory.AddHammers(2);
            RealStore(save).Save(player, wallet, inventory);

            var loadedWallet = new Wallet();
            var loadedInventory = new BoosterInventory();
            var result = RealStore(save).Load(new PlayerProgress(5), loadedWallet, loadedInventory);

            Assert.That(result, Is.EqualTo(LoadResult.Loaded));
            Assert.That(loadedWallet.Coins, Is.EqualTo(135));
            Assert.That(loadedInventory.Hammers, Is.EqualTo(2));
        }

        [Test]
        public void Save_WithTheRealMigrator_WritesVersionThreeWithCoinsAndHammers()
        {
            var save = new InMemorySaveService();
            var wallet = new Wallet();
            wallet.Add(15);

            RealStore(save).Save(new PlayerProgress(2), wallet, new BoosterInventory());

            Assert.That(save.Get(Key), Is.EqualTo("{\"_version\":3,\"_levelStars\":[0,0],\"_coins\":15,\"_hammers\":0,\"_deliveredPurchases\":[]}"));
        }

        [Test]
        public void Load_FileWithNegativeCoins_ClampsToZero()
        {
            var save = new InMemorySaveService();
            save.Save(Key, "{\"_version\":2,\"_levelStars\":[0],\"_coins\":-500,\"_hammers\":-2}");
            var wallet = new Wallet();
            var inventory = new BoosterInventory();

            RealStore(save).Load(new PlayerProgress(1), wallet, inventory);

            Assert.That(wallet.Coins, Is.EqualTo(0));
            Assert.That(inventory.Hammers, Is.EqualTo(0));
        }
    }
}

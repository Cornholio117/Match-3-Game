using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.Save;
using Game.Core.Store;
using Game.Runtime.Save;
using NUnit.Framework;

namespace Game.Tests.EditMode.Save
{
    public sealed class SaveMigrationsV3Tests
    {
        [Test]
        public void V2ToV3_KeepsEverythingAndStartsWithNoDeliveredPurchases()
        {
            var upgraded = SaveMigrations.V2ToV3(new SaveSnapshot(2, new[] { 3, 1 }, 120, 4));

            Assert.That(upgraded.Version, Is.EqualTo(3));
            Assert.That(upgraded.LevelStars, Is.EqualTo(new[] { 3, 1 }));
            Assert.That(upgraded.Coins, Is.EqualTo(120));
            Assert.That(upgraded.Hammers, Is.EqualTo(4));
            Assert.That(upgraded.DeliveredPurchases, Is.Empty);
        }

        [Test]
        public void Create_OldVersionOneFile_UpgradesAllTheWayToThree()
        {
            var result = SaveMigrations.Create().TryMigrate(new SaveSnapshot(1, new[] { 2 }), out var output);

            Assert.That(result, Is.EqualTo(MigrationResult.Ok));
            Assert.That(output.Version, Is.EqualTo(3));
        }

        [Test]
        public void SaveThenLoad_WithDeliveredPurchases_BringsTheLedgerBack()
        {
            var save = new InMemorySaveService();
            var store = new ProgressStore(save, new JsonSaveSerializer(), SaveMigrations.Create(), "progress");
            var ledger = new PurchaseLedger();
            ledger.Record("GPA.1");
            ledger.Record("GPA.2");
            store.Save(new PlayerProgress(2), new Wallet(), new BoosterInventory(), ledger);

            var loaded = new PurchaseLedger();
            store.Load(new PlayerProgress(2), new Wallet(), new BoosterInventory(), loaded);

            Assert.That(loaded.Contains("GPA.1"), Is.True);
            Assert.That(loaded.Contains("GPA.2"), Is.True);
            Assert.That(loaded.Count, Is.EqualTo(2));
        }

        [Test]
        public void Load_AVersionTwoFileOnDisk_LoadsWithAnEmptyLedger()
        {
            var save = new InMemorySaveService();
            save.Save("progress", "{\"_version\":2,\"_levelStars\":[1,0],\"_coins\":50,\"_hammers\":1}");
            var store = new ProgressStore(save, new JsonSaveSerializer(), SaveMigrations.Create(), "progress");
            var wallet = new Wallet();
            var ledger = new PurchaseLedger();

            var result = store.Load(new PlayerProgress(2), wallet, new BoosterInventory(), ledger);

            Assert.That(result, Is.EqualTo(LoadResult.Loaded));
            Assert.That(wallet.Coins, Is.EqualTo(50));
            Assert.That(ledger.Count, Is.EqualTo(0));
        }
    }
}

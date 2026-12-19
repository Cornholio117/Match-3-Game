using System;
using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.Save;
using Game.Runtime.Save;
using NUnit.Framework;

namespace Game.Tests.EditMode.Save
{
    public sealed class ProgressStoreTests
    {
        private const string Key = "progress";

        private static ProgressStore NewStore(InMemorySaveService save, SaveMigrator migrator = null)
        {
            return new ProgressStore(save, new JsonSaveSerializer(), migrator ?? new SaveMigrator(), Key);
        }

        private static string JsonWithVersion(int version, string stars)
        {
            return "{\"_version\":" + version + ",\"_levelStars\":" + stars + "}";
        }

        [Test]
        public void SaveThenLoad_RoundTrip_RestoresTheSameStars()
        {
            var save = new InMemorySaveService();
            var original = new PlayerProgress(5);
            original.RecordResult(0, 3);
            original.RecordResult(1, 1);
            NewStore(save).Save(original, new Wallet(), new BoosterInventory());
            var loaded = new PlayerProgress(5);

            var result = NewStore(save).Load(loaded, new Wallet(), new BoosterInventory());

            Assert.That(result, Is.EqualTo(LoadResult.Loaded));
            Assert.That(loaded.ToArray(), Is.EqualTo(new[] { 3, 1, 0, 0, 0 }));
            Assert.That(loaded.IsUnlocked(2), Is.True, "level 2 has a star, so level 3 is unlocked");
        }

        [Test]
        public void Save_WritesTheCurrentVersionAndTheStarsAsJson()
        {
            var save = new InMemorySaveService();
            var progress = new PlayerProgress(3);
            progress.RecordResult(0, 2);

            NewStore(save).Save(progress, new Wallet(), new BoosterInventory());

            Assert.That(save.Get(Key), Is.EqualTo("{\"_version\":1,\"_levelStars\":[2,0,0],\"_coins\":0,\"_hammers\":0,\"_deliveredPurchases\":[]}"));
        }

        [Test]
        public void Load_NothingSaved_ReturnsNoSaveAndKeepsTheDefaults()
        {
            var progress = new PlayerProgress(5);

            var result = NewStore(new InMemorySaveService()).Load(progress, new Wallet(), new BoosterInventory());

            Assert.That(result, Is.EqualTo(LoadResult.NoSave));
            Assert.That(progress.TotalStars, Is.EqualTo(0));
        }

        [TestCase("{this is not json")]
        [TestCase("hello")]
        [TestCase("{}")]
        [TestCase("{\"_version\":1}")]
        [TestCase("{\"_version\":0,\"_levelStars\":[1,1]}")]
        public void Load_DamagedSave_KeepsABackupStartsFreshAndDoesNotThrow(string badJson)
        {
            var save = new InMemorySaveService();
            save.Save(Key, badJson);
            save.Save(Key + ".keep", "other data");
            var progress = new PlayerProgress(5);

            var result = NewStore(save).Load(progress, new Wallet(), new BoosterInventory());

            Assert.That(result, Is.EqualTo(LoadResult.Corrupt));
            Assert.That(progress.TotalStars, Is.EqualTo(0));
            Assert.That(save.Get(Key + ".corrupt"), Is.EqualTo(badJson), "the damaged text is kept for later inspection");
        }

        [Test]
        public void Load_EmptySave_IsTreatedAsDamaged()
        {
            var save = new InMemorySaveService();
            save.Save(Key, "");

            var result = NewStore(save).Load(new PlayerProgress(5), new Wallet(), new BoosterInventory());

            Assert.That(result, Is.EqualTo(LoadResult.Corrupt));
        }

        [Test]
        public void Load_SaveFromANewerGame_IsKeptAsABackupAndNotUsed()
        {
            var save = new InMemorySaveService();
            var newer = JsonWithVersion(9, "[3,3,3,3,3]");
            save.Save(Key, newer);
            var progress = new PlayerProgress(5);

            var result = NewStore(save).Load(progress, new Wallet(), new BoosterInventory());

            Assert.That(result, Is.EqualTo(LoadResult.NewerVersion));
            Assert.That(progress.TotalStars, Is.EqualTo(0));
            Assert.That(save.Get(Key + ".newer"), Is.EqualTo(newer), "the newer data must not be lost when the next save overwrites the file");
        }

        [Test]
        public void Load_OldVersion_IsUpgradedByTheMigrator()
        {
            var save = new InMemorySaveService();
            save.Save(Key, JsonWithVersion(1, "[1,0,0]"));
            var addOneStar = new SaveMigrator(old =>
            {
                var stars = new int[old.LevelStars.Length];
                for (var i = 0; i < stars.Length; i++)
                    stars[i] = old.LevelStars[i] + 1;

                return new SaveSnapshot(2, stars);
            });
            var progress = new PlayerProgress(3);

            var result = NewStore(save, addOneStar).Load(progress, new Wallet(), new BoosterInventory());

            Assert.That(result, Is.EqualTo(LoadResult.Loaded));
            Assert.That(progress.ToArray(), Is.EqualTo(new[] { 2, 1, 1 }));
        }

        [Test]
        public void Load_SaveWithFewerLevelsThanTheGame_RestoresWhatItHas()
        {
            var save = new InMemorySaveService();
            save.Save(Key, JsonWithVersion(1, "[3,2]"));
            var progress = new PlayerProgress(5);

            NewStore(save).Load(progress, new Wallet(), new BoosterInventory());

            Assert.That(progress.ToArray(), Is.EqualTo(new[] { 3, 2, 0, 0, 0 }));
        }

        [Test]
        public void Load_SaveWithMoreLevelsThanTheGame_IgnoresTheExtraOnes()
        {
            var save = new InMemorySaveService();
            save.Save(Key, JsonWithVersion(1, "[1,1,1,1,1,3,3]"));
            var progress = new PlayerProgress(5);

            Assert.DoesNotThrow(() => NewStore(save).Load(progress, new Wallet(), new BoosterInventory()));
            Assert.That(progress.TotalStars, Is.EqualTo(5));
        }

        [Test]
        public void Load_StarsOutsideZeroToThree_AreClamped()
        {
            var save = new InMemorySaveService();
            save.Save(Key, JsonWithVersion(1, "[9,-2,3]"));
            var progress = new PlayerProgress(3);

            NewStore(save).Load(progress, new Wallet(), new BoosterInventory());

            Assert.That(progress.ToArray(), Is.EqualTo(new[] { 3, 0, 3 }));
        }

        [Test]
        public void Constructor_NullOrEmptyArguments_Throw()
        {
            var save = new InMemorySaveService();
            var serializer = new JsonSaveSerializer();
            var migrator = new SaveMigrator();

            Assert.Throws<ArgumentNullException>(() => new ProgressStore(null, serializer, migrator, Key));
            Assert.Throws<ArgumentNullException>(() => new ProgressStore(save, null, migrator, Key));
            Assert.Throws<ArgumentNullException>(() => new ProgressStore(save, serializer, null, Key));
            Assert.Throws<ArgumentException>(() => new ProgressStore(save, serializer, migrator, ""));
        }
    }
}

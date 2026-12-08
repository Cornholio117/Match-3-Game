using System;
using System.Collections.Generic;
using Game.Runtime.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace Game.Tests.EditMode.Config
{
    public sealed class LevelCatalogTests
    {
        [Test]
        public void Catalog_Exists_AndListsAtLeastFiveLevels()
        {
            var catalog = LevelAssets.LoadCatalog();

            Assert.That(catalog, Is.Not.Null, "SO_LevelCatalog is missing");
            Assert.That(catalog.Count, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void Catalog_EveryAddressLeadsToALevel_AndNoneIsListedTwice()
        {
            var catalog = LevelAssets.LoadCatalog();
            var seen = new HashSet<LevelConfig>();

            for (var i = 0; i < catalog.Count; i++)
            {
                var level = LevelAssets.Get(catalog, i);
                Assert.That(level, Is.Not.Null, $"slot {i}: nothing in Addressables is a level at '{catalog.GetAddress(i)}'");
                Assert.That(seen.Add(level), Is.True, $"slot {i} ({level.name}) is listed twice");
            }
        }

        // A level asset that is not in the catalog could never be played, so this catches a forgotten new level.
        [Test]
        public void Catalog_ListsEveryLevelAssetInTheProject()
        {
            var catalog = LevelAssets.LoadCatalog();
            var listed = new HashSet<LevelConfig>();
            for (var i = 0; i < catalog.Count; i++)
                listed.Add(LevelAssets.Get(catalog, i));

            foreach (var guid in AssetDatabase.FindAssets("t:LevelConfig"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var level = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
                Assert.That(listed.Contains(level), Is.True, $"{path} is not in the catalog");
            }
        }

        [Test]
        public void Catalog_IsInOrderOfTheLevelNames()
        {
            var catalog = LevelAssets.LoadCatalog();

            for (var i = 1; i < catalog.Count; i++)
            {
                var before = LevelAssets.Get(catalog, i - 1).name;
                var after = LevelAssets.Get(catalog, i).name;
                Assert.That(string.CompareOrdinal(before, after), Is.LessThan(0),
                    $"{after} comes after {before} in the catalog but sorts before it");
            }
        }

        [Test]
        public void EveryLevel_IsPackedInItsOwnBundle()
        {
            // One bundle per level means a content update downloads only the levels that changed.
            var catalog = LevelAssets.LoadCatalog();

            for (var i = 0; i < catalog.Count; i++)
            {
                var entry = LevelAssets.FindEntry(catalog.GetAddress(i));
                var schema = entry.parentGroup.GetSchema<BundledAssetGroupSchema>();
                Assert.That(schema.BundleMode, Is.EqualTo(BundledAssetGroupSchema.BundlePackingMode.PackSeparately));
            }
        }

        [Test]
        public void GetAddress_OutOfRange_Throws()
        {
            var catalog = LevelAssets.LoadCatalog();

            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.GetAddress(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.GetAddress(catalog.Count));
        }
    }
}

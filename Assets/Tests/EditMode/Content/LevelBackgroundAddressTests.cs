using Game.Runtime.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Game.Tests.EditMode.Content
{
    // A level names its background by a text address, which nothing checks at compile time. These tests do.
    public sealed class LevelBackgroundAddressTests
    {
        private const string CatalogPath = "Assets/_Project/ScriptableObjects/SO_LevelCatalog.asset";

        private static AddressableAssetEntry FindEntry(string address)
        {
            foreach (var group in AddressableAssetSettingsDefaultObject.Settings.groups)
            {
                foreach (var entry in group.entries)
                {
                    if (entry.address == address)
                        return entry;
                }
            }

            return null;
        }

        [Test]
        public void EveryLevel_BackgroundAddress_PointsToASprite()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);

            for (var i = 0; i < catalog.Count; i++)
            {
                var address = Game.Tests.EditMode.Config.LevelAssets.Get(catalog, i).BackgroundAddress;
                Assert.That(address, Is.Not.Empty, $"level {i + 1} has no background address");

                var entry = FindEntry(address);
                Assert.That(entry, Is.Not.Null, $"level {i + 1}: nothing in Addressables has the address '{address}'");
                Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(entry.AssetPath), Is.Not.Null,
                    $"level {i + 1}: '{entry.AssetPath}' is not a sprite");
            }
        }

        [Test]
        public void EveryLevel_Background_IsPackedInItsOwnBundle()
        {
            // Sharing a bundle would keep every background in memory while any one of them is in use.
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);

            for (var i = 0; i < catalog.Count; i++)
            {
                var entry = FindEntry(Game.Tests.EditMode.Config.LevelAssets.Get(catalog, i).BackgroundAddress);
                Assert.That(entry, Is.Not.Null);

                var schema = entry.parentGroup.GetSchema<BundledAssetGroupSchema>();
                Assert.That(schema.BundleMode, Is.EqualTo(BundledAssetGroupSchema.BundlePackingMode.PackSeparately));
            }
        }
    }
}

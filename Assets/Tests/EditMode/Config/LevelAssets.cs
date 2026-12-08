using Game.Runtime.Config;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

namespace Game.Tests.EditMode.Config
{
    /// <summary>Finds the level assets behind the catalog's addresses, the way the game will find them at runtime.</summary>
    public static class LevelAssets
    {
        public const string CatalogPath = "Assets/_Project/ScriptableObjects/SO_LevelCatalog.asset";

        public static LevelCatalog LoadCatalog()
        {
            return AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
        }

        /// <summary>The Addressables entry with this address, or null.</summary>
        public static AddressableAssetEntry FindEntry(string address)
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

        /// <summary>The level asset at this catalog index, or null when its address leads nowhere.</summary>
        public static LevelConfig Get(LevelCatalog catalog, int index)
        {
            var entry = FindEntry(catalog.GetAddress(index));
            return entry == null ? null : AssetDatabase.LoadAssetAtPath<LevelConfig>(entry.AssetPath);
        }
    }
}

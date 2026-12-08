using System;
using UnityEngine;

namespace Game.Runtime.Config
{
    /// <summary>
    /// The levels of the game in play order, as Addressables addresses. The level data itself is loaded when a level
    /// starts, so it can be updated from the content server without a new app. Read-only at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Match3/Level Catalog", fileName = "SO_LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Header("Levels")]
        [Tooltip("The address of every level, first to last. A level unlocks when the one before it is won. Adding a level here needs a new app build.")]
        [SerializeField] private string[] _levelAddresses = new string[0];

        public int Count => _levelAddresses.Length;

        public string GetAddress(int index)
        {
            if (index < 0 || index >= _levelAddresses.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            return _levelAddresses[index];
        }
    }
}

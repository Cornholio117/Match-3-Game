using System;
using UnityEngine;

namespace Game.Runtime.Save
{
    /// <summary>
    /// The shape of the save file for Unity's JSON tool. JsonUtility reads serialized fields, and the field names become
    /// the JSON names, so renaming one is a change of file format and needs a new save version.
    /// </summary>
    [Serializable]
    public sealed class SaveDataDto
    {
        [SerializeField] private int _version;
        [SerializeField] private int[] _levelStars;
        [SerializeField] private int _coins;
        [SerializeField] private int _hammers;
        [SerializeField] private string[] _deliveredPurchases;

        public int Version => _version;
        public int[] LevelStars => _levelStars;
        public int Coins => _coins;
        public int Hammers => _hammers;

        /// <summary>Null in a file written before version 3.</summary>
        public string[] DeliveredPurchases => _deliveredPurchases;

        public SaveDataDto(int version, int[] levelStars, int coins, int hammers, string[] deliveredPurchases)
        {
            _deliveredPurchases = deliveredPurchases;
            _version = version;
            _levelStars = levelStars;
            _coins = coins;
            _hammers = hammers;
        }
    }
}

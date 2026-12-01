using Game.Core.Economy;
using UnityEngine;

namespace Game.Runtime.Economy
{
    /// <summary>The tunable numbers of the economy. Read-only at runtime; the game turns them into EconomyRules.</summary>
    [CreateAssetMenu(menuName = "Match3/Economy Config", fileName = "SO_EconomyConfig")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Header("Rewards")]
        [Tooltip("Coins for every win, including replays of a level already won.")]
        [SerializeField, Min(0)] private int _winReward = 5;

        [Tooltip("Extra coins for each star above the best stars earned before on that level.")]
        [SerializeField, Min(0)] private int _newStarReward = 10;

        [Header("Shop")]
        [Tooltip("Coins one hammer costs.")]
        [SerializeField, Min(1)] private int _hammerPrice = 50;

        [Tooltip("How many hammers the player may use in one level.")]
        [SerializeField, Min(0)] private int _hammersPerLevel = 1;

        public EconomyRules ToRules()
        {
            return new EconomyRules(_winReward, _newStarReward, _hammerPrice, _hammersPerLevel);
        }
    }
}

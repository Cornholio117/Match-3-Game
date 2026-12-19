using UnityEngine;

namespace Game.Runtime.Config
{
    /// <summary>What the shop sells for real money. The product id must match the product in the store's console. Read-only at runtime.</summary>
    [CreateAssetMenu(menuName = "Match3/Store Config", fileName = "SO_StoreConfig")]
    public sealed class StoreConfig : ScriptableObject
    {
        [Header("Coin pack")]
        [Tooltip("The product id in the store's console (Google Play: Monetize > In-app products). Lowercase letters, digits and underscores.")]
        [SerializeField] private string _coinPackProductId = "coins_500";

        [Tooltip("Coins the player gets for buying the pack.")]
        [SerializeField, Min(1)] private int _coinPackCoins = 500;

        public string CoinPackProductId => _coinPackProductId;
        public int CoinPackCoins => _coinPackCoins;
    }
}

namespace Game.Core.Store
{
    /// <summary>One thing the shop sells for real money: a store product id and the coins it gives.</summary>
    public readonly struct CoinPack
    {
        public string ProductId { get; }
        public int Coins { get; }

        public CoinPack(string productId, int coins)
        {
            ProductId = productId;
            Coins = coins;
        }
    }
}

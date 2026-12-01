using System;
using Game.Core.Economy;
using NUnit.Framework;

namespace Game.Tests.EditMode.Economy
{
    public sealed class ShopModelTests
    {
        private static readonly EconomyRules Rules = new EconomyRules(5, 10, 50);

        private static ShopModel Shop(Wallet wallet, BoosterInventory inventory)
        {
            return new ShopModel(wallet, inventory, Rules);
        }

        [Test]
        public void TryBuyHammer_EnoughCoins_SpendsThePriceAndAddsOneHammer()
        {
            var wallet = new Wallet();
            wallet.Add(70);
            var inventory = new BoosterInventory();

            var result = Shop(wallet, inventory).TryBuyHammer();

            Assert.That(result, Is.EqualTo(BuyResult.Bought));
            Assert.That(wallet.Coins, Is.EqualTo(20));
            Assert.That(inventory.Hammers, Is.EqualTo(1));
        }

        [Test]
        public void TryBuyHammer_ExactPrice_Works()
        {
            var wallet = new Wallet();
            wallet.Add(50);
            var inventory = new BoosterInventory();

            Assert.That(Shop(wallet, inventory).TryBuyHammer(), Is.EqualTo(BuyResult.Bought));
            Assert.That(wallet.Coins, Is.EqualTo(0));
        }

        [Test]
        public void TryBuyHammer_OneCoinShort_ChangesNothing()
        {
            var wallet = new Wallet();
            wallet.Add(49);
            var inventory = new BoosterInventory();

            var result = Shop(wallet, inventory).TryBuyHammer();

            Assert.That(result, Is.EqualTo(BuyResult.NotEnoughCoins));
            Assert.That(wallet.Coins, Is.EqualTo(49));
            Assert.That(inventory.Hammers, Is.EqualTo(0));
        }

        [Test]
        public void TryBuyHammer_TwiceWithCoinsForOne_OnlyTheFirstSucceeds()
        {
            var wallet = new Wallet();
            wallet.Add(60);
            var inventory = new BoosterInventory();
            var shop = Shop(wallet, inventory);

            shop.TryBuyHammer();
            var second = shop.TryBuyHammer();

            Assert.That(second, Is.EqualTo(BuyResult.NotEnoughCoins));
            Assert.That(inventory.Hammers, Is.EqualTo(1));
        }

        [Test]
        public void CanAffordHammer_FollowsTheCoins()
        {
            var wallet = new Wallet();
            var shop = Shop(wallet, new BoosterInventory());
            Assert.That(shop.CanAffordHammer, Is.False);

            wallet.Add(50);

            Assert.That(shop.CanAffordHammer, Is.True);
            Assert.That(shop.HammerPrice, Is.EqualTo(50));
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new ShopModel(null, new BoosterInventory(), Rules));
            Assert.Throws<ArgumentNullException>(() => new ShopModel(new Wallet(), null, Rules));
            Assert.Throws<ArgumentNullException>(() => new ShopModel(new Wallet(), new BoosterInventory(), null));
        }
    }
}

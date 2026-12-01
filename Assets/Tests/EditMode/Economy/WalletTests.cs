using Game.Core.Economy;
using NUnit.Framework;

namespace Game.Tests.EditMode.Economy
{
    public sealed class WalletTests
    {
        [Test]
        public void Add_PositiveAmount_RaisesTheCoinsAndTheEvent()
        {
            var wallet = new Wallet();
            var raised = -1;
            wallet.CoinsChanged += coins => raised = coins;

            wallet.Add(15);

            Assert.That(wallet.Coins, Is.EqualTo(15));
            Assert.That(raised, Is.EqualTo(15));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Add_ZeroOrNegative_ChangesNothingAndRaisesNothing(int amount)
        {
            var wallet = new Wallet();
            wallet.Add(10);
            var raised = 0;
            wallet.CoinsChanged += _ => raised++;

            wallet.Add(amount);

            Assert.That(wallet.Coins, Is.EqualTo(10));
            Assert.That(raised, Is.EqualTo(0));
        }

        [Test]
        public void Add_BeyondIntMax_StopsAtTheMaximumInsteadOfWrapping()
        {
            var wallet = new Wallet();
            wallet.Add(int.MaxValue);

            wallet.Add(10);

            Assert.That(wallet.Coins, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void TrySpend_EnoughCoins_TakesThemAndReturnsTrue()
        {
            var wallet = new Wallet();
            wallet.Add(60);

            var spent = wallet.TrySpend(50);

            Assert.That(spent, Is.True);
            Assert.That(wallet.Coins, Is.EqualTo(10));
        }

        [Test]
        public void TrySpend_ExactlyAllCoins_LeavesZero()
        {
            var wallet = new Wallet();
            wallet.Add(50);

            Assert.That(wallet.TrySpend(50), Is.True);
            Assert.That(wallet.Coins, Is.EqualTo(0));
        }

        [Test]
        public void TrySpend_NotEnoughCoins_ChangesNothingAndRaisesNothing()
        {
            var wallet = new Wallet();
            wallet.Add(49);
            var raised = 0;
            wallet.CoinsChanged += _ => raised++;

            var spent = wallet.TrySpend(50);

            Assert.That(spent, Is.False);
            Assert.That(wallet.Coins, Is.EqualTo(49));
            Assert.That(raised, Is.EqualTo(0));
        }

        [TestCase(0)]
        [TestCase(-10)]
        public void TrySpend_ZeroOrNegative_IsRefused(int amount)
        {
            var wallet = new Wallet();
            wallet.Add(20);

            Assert.That(wallet.TrySpend(amount), Is.False);
            Assert.That(wallet.Coins, Is.EqualTo(20), "a negative spend must not be a way to gain coins");
        }

        [Test]
        public void Restore_SavedValue_SetsTheCoinsAndRaisesTheEvent()
        {
            var wallet = new Wallet();
            var raised = 0;
            wallet.CoinsChanged += _ => raised++;

            wallet.Restore(120);

            Assert.That(wallet.Coins, Is.EqualTo(120));
            Assert.That(raised, Is.EqualTo(1));
        }

        [Test]
        public void Restore_NegativeValue_BecomesZero()
        {
            var wallet = new Wallet();
            wallet.Add(5);

            wallet.Restore(-40);

            Assert.That(wallet.Coins, Is.EqualTo(0));
        }

        [Test]
        public void Restore_SameValue_RaisesNoEvent()
        {
            var wallet = new Wallet();
            wallet.Add(5);
            var raised = 0;
            wallet.CoinsChanged += _ => raised++;

            wallet.Restore(5);

            Assert.That(raised, Is.EqualTo(0));
        }
    }
}

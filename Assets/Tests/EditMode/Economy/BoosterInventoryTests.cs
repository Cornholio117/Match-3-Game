using Game.Core.Economy;
using NUnit.Framework;

namespace Game.Tests.EditMode.Economy
{
    public sealed class BoosterInventoryTests
    {
        [Test]
        public void AddHammers_PositiveAmount_RaisesTheCountAndTheEvent()
        {
            var inventory = new BoosterInventory();
            var raised = -1;
            inventory.HammersChanged += count => raised = count;

            inventory.AddHammers(2);

            Assert.That(inventory.Hammers, Is.EqualTo(2));
            Assert.That(raised, Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void AddHammers_ZeroOrNegative_ChangesNothing(int amount)
        {
            var inventory = new BoosterInventory();
            inventory.AddHammers(1);

            inventory.AddHammers(amount);

            Assert.That(inventory.Hammers, Is.EqualTo(1));
        }

        [Test]
        public void TryUseHammer_OneOwned_UsesItAndReturnsTrue()
        {
            var inventory = new BoosterInventory();
            inventory.AddHammers(1);

            var used = inventory.TryUseHammer();

            Assert.That(used, Is.True);
            Assert.That(inventory.Hammers, Is.EqualTo(0));
        }

        [Test]
        public void TryUseHammer_NoneOwned_ReturnsFalseAndStaysAtZero()
        {
            var inventory = new BoosterInventory();
            var raised = 0;
            inventory.HammersChanged += _ => raised++;

            var used = inventory.TryUseHammer();

            Assert.That(used, Is.False);
            Assert.That(inventory.Hammers, Is.EqualTo(0));
            Assert.That(raised, Is.EqualTo(0));
        }

        [Test]
        public void Restore_SavedValue_SetsTheCount()
        {
            var inventory = new BoosterInventory();

            inventory.Restore(4);

            Assert.That(inventory.Hammers, Is.EqualTo(4));
        }

        [Test]
        public void Restore_NegativeValue_BecomesZero()
        {
            var inventory = new BoosterInventory();
            inventory.AddHammers(2);

            inventory.Restore(-3);

            Assert.That(inventory.Hammers, Is.EqualTo(0));
        }
    }
}

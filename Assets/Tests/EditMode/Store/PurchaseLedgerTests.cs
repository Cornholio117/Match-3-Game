using Game.Core.Store;
using NUnit.Framework;

namespace Game.Tests.EditMode.Store
{
    public sealed class PurchaseLedgerTests
    {
        [Test]
        public void Contains_NewLedger_IsFalse()
        {
            Assert.That(new PurchaseLedger().Contains("GPA.1"), Is.False);
        }

        [Test]
        public void Record_ThenContains_IsTrue()
        {
            var ledger = new PurchaseLedger();

            ledger.Record("GPA.1");

            Assert.That(ledger.Contains("GPA.1"), Is.True);
            Assert.That(ledger.Contains("GPA.2"), Is.False);
        }

        [Test]
        public void Record_SameIdTwice_IsStoredOnce()
        {
            var ledger = new PurchaseLedger();

            ledger.Record("GPA.1");
            ledger.Record("GPA.1");

            Assert.That(ledger.Count, Is.EqualTo(1));
        }

        [Test]
        public void Record_BeyondTheCapacity_ForgetsTheOldestFirst()
        {
            var ledger = new PurchaseLedger(3);

            ledger.Record("A");
            ledger.Record("B");
            ledger.Record("C");
            ledger.Record("D");

            Assert.That(ledger.Contains("A"), Is.False);
            Assert.That(ledger.Contains("B"), Is.True);
            Assert.That(ledger.Contains("D"), Is.True);
            Assert.That(ledger.Count, Is.EqualTo(3));
        }

        [Test]
        public void Record_EmptyOrNullId_IsIgnored()
        {
            var ledger = new PurchaseLedger();

            ledger.Record("");
            ledger.Record(null);

            Assert.That(ledger.Count, Is.EqualTo(0));
        }

        [Test]
        public void ToArray_ThenRestore_GivesTheSameLedgerInTheSameOrder()
        {
            var ledger = new PurchaseLedger(3);
            ledger.Record("A");
            ledger.Record("B");

            var copy = new PurchaseLedger(3);
            copy.Restore(ledger.ToArray());
            copy.Record("C");
            copy.Record("D");

            Assert.That(copy.Contains("A"), Is.False, "A is the oldest, so it is the one forgotten");
            Assert.That(copy.Contains("B"), Is.True);
        }

        [Test]
        public void Restore_NullList_ClearsTheLedger()
        {
            var ledger = new PurchaseLedger();
            ledger.Record("A");

            ledger.Restore(null);

            Assert.That(ledger.Count, Is.EqualTo(0));
        }
    }
}

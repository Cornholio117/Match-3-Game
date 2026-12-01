using System;
using Game.Core.Economy;
using NUnit.Framework;

namespace Game.Tests.EditMode.Economy
{
    public sealed class EconomyRulesTests
    {
        [Test]
        public void Constructor_ValidNumbers_KeepsThem()
        {
            var rules = new EconomyRules(5, 10, 50);

            Assert.That(rules.WinReward, Is.EqualTo(5));
            Assert.That(rules.NewStarReward, Is.EqualTo(10));
            Assert.That(rules.HammerPrice, Is.EqualTo(50));
        }

        [Test]
        public void Constructor_HammersPerLevelOmitted_DefaultsToOne()
        {
            Assert.That(new EconomyRules(5, 10, 50).HammersPerLevel, Is.EqualTo(1));
            Assert.That(new EconomyRules(5, 10, 50, 2).HammersPerLevel, Is.EqualTo(2));
        }

        [Test]
        public void Constructor_NegativeHammersPerLevel_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EconomyRules(5, 10, 50, -1));
        }

        [Test]
        public void Constructor_InvalidNumbers_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EconomyRules(-1, 10, 50));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EconomyRules(5, -1, 50));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EconomyRules(5, 10, 0), "a free hammer would break the economy");
        }
    }
}

using System;
using Game.Core.Economy;
using NUnit.Framework;

namespace Game.Tests.EditMode.Economy
{
    public sealed class RewardCalculatorTests
    {
        // 5 coins per win, 10 per new star.
        private static RewardCalculator Calculator()
        {
            return new RewardCalculator(new EconomyRules(winReward: 5, newStarReward: 10, hammerPrice: 50));
        }

        [TestCase(0, 1, 15)]   // first win, 1 star: 5 + 10
        [TestCase(0, 3, 35)]   // first win, 3 stars: 5 + 30
        [TestCase(1, 3, 25)]   // improved from 1 to 3: 5 + 2 new stars * 10
        [TestCase(2, 3, 15)]   // improved by one star
        [TestCase(3, 3, 5)]    // replay of a 3-star level: only the flat reward
        [TestCase(3, 1, 5)]    // a worse result never pays a negative bonus
        public void ForWin_BestStarsBeforeAndStarsEarned_PaysTheExpectedCoins(int before, int earned, int expected)
        {
            Assert.That(Calculator().ForWin(before, earned), Is.EqualTo(expected));
        }

        [TestCase(-1, 1)]
        [TestCase(4, 1)]
        [TestCase(0, -1)]
        [TestCase(0, 4)]
        public void ForWin_StarsOutOfRange_Throws(int before, int earned)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculator().ForWin(before, earned));
        }

        [Test]
        public void Constructor_NullRules_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RewardCalculator(null));
        }
    }
}

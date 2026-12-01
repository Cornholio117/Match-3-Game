using System;
using Game.Core.Level;

namespace Game.Core.Economy
{
    /// <summary>Works out how many coins a won level pays.</summary>
    public sealed class RewardCalculator
    {
        private readonly EconomyRules _rules;

        public RewardCalculator(EconomyRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        /// <summary>
        /// The coins for a win: a flat reward every time (so replays still pay, and the player can always save up for a
        /// hammer) plus a bonus for each star above the best stars the player had on that level before.
        /// </summary>
        public int ForWin(int bestStarsBefore, int starsEarned)
        {
            if (bestStarsBefore < 0 || bestStarsBefore > StarRating.MaxStars)
                throw new ArgumentOutOfRangeException(nameof(bestStarsBefore));
            if (starsEarned < 0 || starsEarned > StarRating.MaxStars)
                throw new ArgumentOutOfRangeException(nameof(starsEarned));

            var newStars = Math.Max(0, starsEarned - bestStarsBefore);
            return _rules.WinReward + _rules.NewStarReward * newStars;
        }
    }
}

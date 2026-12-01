using System;
using Game.Core.Economy;
using Game.Core.Level;

namespace Game.Core.UI
{
    /// <summary>Tells a popup how many coins the level that just ended paid.</summary>
    public interface IRewardSource
    {
        /// <summary>The coins paid for the level just won; 0 after a loss.</summary>
        int LastReward { get; }
    }

    /// <summary>
    /// Handles the end of a level: it pays the coins, records the stars the player earned, then opens the win or lose
    /// popup. Both are done first, so the popup already sees the new stars, the unlocked next level and the reward.
    /// </summary>
    public sealed class LevelEndPresenter : IRewardSource
    {
        private readonly LevelProgress _progress;
        private readonly PopupStack _stack;
        private readonly PlayerProgress _player;
        private readonly Wallet _wallet;
        private readonly RewardCalculator _rewards;
        private readonly int _levelIndex;
        private bool _enabled;

        /// <summary>The coins paid for the level just won; 0 until a win, and 0 after a loss.</summary>
        public int LastReward { get; private set; }

        public LevelEndPresenter(LevelProgress progress, PopupStack stack, PlayerProgress player, Wallet wallet, RewardCalculator rewards, int levelIndex)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _stack = stack ?? throw new ArgumentNullException(nameof(stack));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
            _levelIndex = levelIndex;
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _progress.StateChanged += HandleStateChanged;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _progress.StateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(LevelState state)
        {
            if (state == LevelState.Won)
            {
                // The reward is worked out from the stars BEFORE this win is recorded. Coins go in first so the save that
                // follows the star change already contains them.
                var stars = StarRating.Calculate(_progress);
                LastReward = _rewards.ForWin(_player.GetStars(_levelIndex), stars);
                _wallet.Add(LastReward);
                _player.RecordResult(_levelIndex, stars);
                _stack.Open(PopupId.Win);
            }
            else if (state == LevelState.Lost)
            {
                LastReward = 0;
                _stack.Open(PopupId.Lose);
            }
        }
    }
}

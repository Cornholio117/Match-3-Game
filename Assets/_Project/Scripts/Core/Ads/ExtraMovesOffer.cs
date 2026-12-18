using System;
using Game.Core.Level;

namespace Game.Core.Ads
{
    /// <summary>
    /// The offer "watch a video for extra moves" after a level is lost. It decides when the offer exists and what
    /// an ad's ending is worth: only an ad watched to the end revives the level, and only once per attempt.
    /// </summary>
    public sealed class ExtraMovesOffer
    {
        private readonly IAdsService _ads;
        private readonly LevelProgress _progress;
        private readonly int _moves;
        private bool _enabled;
        private bool _showing;
        private bool _used;

        /// <summary>Raised when CanOffer may have changed (an ad became ready, started or ended).</summary>
        public event Action Changed;

        /// <summary>Raised after the reward was given: the level plays on.</summary>
        public event Action Revived;

        /// <summary>True when the player can be offered an ad right now. The offer is never made without an ad to show.</summary>
        public bool CanOffer => _enabled && !_used && !_showing && _progress.State == LevelState.Lost && _ads.IsRewardedReady;

        public ExtraMovesOffer(IAdsService ads, LevelProgress progress, int moves)
        {
            if (moves <= 0)
                throw new ArgumentOutOfRangeException(nameof(moves));

            _ads = ads ?? throw new ArgumentNullException(nameof(ads));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _moves = moves;
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _ads.RewardedReadyChanged += HandleReadyChanged;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _ads.RewardedReadyChanged -= HandleReadyChanged;
        }

        /// <summary>Starts the ad if the offer exists. Returns false (and shows nothing) if it does not.</summary>
        public bool Request()
        {
            if (!CanOffer)
                return false;

            // Set before asking: an ad service may answer at once.
            _showing = true;
            Changed?.Invoke();
            _ads.ShowRewarded(HandleFinished);
            return true;
        }

        // The reward goes here and only here: not when the button is tapped, and not just because the ad closed.
        private void HandleFinished(RewardedAdResult result)
        {
            _showing = false;

            if (!_enabled)
                return;

            if (result == RewardedAdResult.Completed)
            {
                _used = true;
                _progress.Revive(_moves);
                Revived?.Invoke();
            }

            Changed?.Invoke();
        }

        private void HandleReadyChanged()
        {
            Changed?.Invoke();
        }
    }
}

using System;

namespace Game.Core.Ads
{
    /// <summary>
    /// Works out how one rewarded ad ended from what the ad SDK reports. The SDK reports the reward and the close as
    /// separate events, and ad networks disagree about their order: a reward can arrive before the close or just after it.
    /// So a close without a reward does not end the ad at once: it waits for the reward for a short time, and only
    /// WaitForRewardEnded makes it dismissed. It finishes exactly once.
    /// </summary>
    public sealed class RewardedAdOutcome
    {
        private bool _earned;
        private bool _finished;

        /// <summary>True once the ad has been closed.</summary>
        public bool IsClosed { get; private set; }

        /// <summary>Raised once, with how the ad ended.</summary>
        public event Action<RewardedAdResult> Finished;

        /// <summary>The SDK said the player earned the reward.</summary>
        public void Rewarded()
        {
            _earned = true;

            if (IsClosed)
                Finish(RewardedAdResult.Completed);
        }

        /// <summary>The ad was closed.</summary>
        public void Closed()
        {
            IsClosed = true;

            if (_earned)
                Finish(RewardedAdResult.Completed);
        }

        /// <summary>The time allowed for a late reward after the close has run out.</summary>
        public void WaitForRewardEnded()
        {
            if (IsClosed)
                Finish(_earned ? RewardedAdResult.Completed : RewardedAdResult.Dismissed);
        }

        /// <summary>The ad could not be shown.</summary>
        public void ShowFailed()
        {
            Finish(RewardedAdResult.Failed);
        }

        private void Finish(RewardedAdResult result)
        {
            if (_finished)
                return;

            _finished = true;
            Finished?.Invoke(result);
        }
    }
}

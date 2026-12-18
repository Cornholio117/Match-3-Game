using System;

namespace Game.Core.Ads
{
    /// <summary>How a rewarded ad ended. Only Completed earns the reward.</summary>
    public enum RewardedAdResult
    {
        /// <summary>The player watched it to the end.</summary>
        Completed = 0,

        /// <summary>The player closed it before the end: nothing is earned, nothing is lost.</summary>
        Dismissed = 1,

        /// <summary>The ad could not be shown (network, or the ad network failed).</summary>
        Failed = 2,

        /// <summary>No ad was ready when it was asked for.</summary>
        NotReady = 3
    }

    /// <summary>Shows ads. The game only ever talks to this; one class knows which ad SDK is behind it.</summary>
    public interface IAdsService
    {
        /// <summary>True when a rewarded ad has loaded and can be shown right now.</summary>
        bool IsRewardedReady { get; }

        /// <summary>Raised when IsRewardedReady changes (an ad finished loading, or was used up).</summary>
        event Action RewardedReadyChanged;

        /// <summary>Shows a rewarded ad and reports how it ended, once. Reports NotReady at once if there is none.</summary>
        void ShowRewarded(Action<RewardedAdResult> onFinished);
    }
}

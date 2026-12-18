using System;

namespace Game.Core.Ads
{
    /// <summary>Stand-in for platforms without an ad SDK, and for tests. It never has an ad to show.</summary>
    public sealed class NullAdsService : IAdsService
    {
        public bool IsRewardedReady => false;

        public event Action RewardedReadyChanged
        {
            add { }
            remove { }
        }

        public void ShowRewarded(Action<RewardedAdResult> onFinished)
        {
            onFinished?.Invoke(RewardedAdResult.NotReady);
        }
    }
}

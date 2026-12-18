using System;
using Game.Core.Ads;

namespace Game.Tests.EditMode.Ads
{
    /// <summary>An ad service a test controls: it decides when an ad is ready and how it ends.</summary>
    public sealed class FakeAdsService : IAdsService
    {
        private Action<RewardedAdResult> _pending;
        private bool _ready;

        public int TimesShown { get; private set; }

        public bool IsRewardedReady => _ready;

        public event Action RewardedReadyChanged;

        public void SetReady(bool ready)
        {
            if (_ready == ready)
                return;

            _ready = ready;
            RewardedReadyChanged?.Invoke();
        }

        public void ShowRewarded(Action<RewardedAdResult> onFinished)
        {
            TimesShown++;
            _pending = onFinished;
        }

        /// <summary>The ad ends the way the test says. Does nothing if no ad is showing.</summary>
        public void Finish(RewardedAdResult result)
        {
            var callback = _pending;
            _pending = null;
            callback?.Invoke(result);
        }
    }
}

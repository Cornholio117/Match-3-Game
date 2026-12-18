using System;
using System.Threading;
using Game.Core.Ads;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Game.Runtime.Ads
{
    /// <summary>
    /// Shows rewarded ads through Unity LevelPlay. This is the only class in the game that knows LevelPlay exists. It starts
    /// the SDK, keeps one rewarded ad loaded, and reports how each ad ended. Networks disagree about whether the reward
    /// or the close comes first, so RewardedAdOutcome decides the result and a close waits briefly for a late reward.
    /// </summary>
    public sealed class LevelPlayAdsService : IAdsService, IDisposable
    {
        private readonly string _adUnitId;
        private readonly float _retrySeconds;
        private readonly bool _launchTestSuite;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private LevelPlayRewardedAd _ad;
        private readonly float _rewardWaitSeconds;
        private Action<RewardedAdResult> _onFinished;
        private RewardedAdOutcome _outcome;
        private bool _disposed;

        public bool IsRewardedReady => _ad != null && _ad.IsAdReady();

        public event Action RewardedReadyChanged;

        public LevelPlayAdsService(string appKey, string adUnitId, float retrySeconds, float rewardWaitSeconds, bool launchTestSuite)
        {
            _adUnitId = adUnitId;
            _retrySeconds = retrySeconds;
            _rewardWaitSeconds = rewardWaitSeconds;
            _launchTestSuite = launchTestSuite;

            // TODO(coppa): the app is registered as partially directed to children. Until the age question exists, no
            // under-13 setting is applied here; call LevelPlayPrivacySettings.SetCOPPA(true) for a player who is under 13.
            if (_launchTestSuite)
                LevelPlay.SetMetaData("is_test_suite", "enable");

            LevelPlay.OnInitSuccess += HandleInitSuccess;
            LevelPlay.OnInitFailed += HandleInitFailed;
            LevelPlay.Init(appKey);
        }

        public void ShowRewarded(Action<RewardedAdResult> onFinished)
        {
            if (onFinished == null)
                return;

            if (_onFinished != null)
            {
                // One ad at a time: a second request while one is on screen is refused, not queued.
                onFinished(RewardedAdResult.Failed);
                return;
            }

            if (!IsRewardedReady)
            {
                onFinished(RewardedAdResult.NotReady);
                return;
            }

            _onFinished = onFinished;
            _outcome = new RewardedAdOutcome();
            _outcome.Finished += Finish;
            _ad.ShowAd();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _lifetime.Cancel();
            _lifetime.Dispose();
            LevelPlay.OnInitSuccess -= HandleInitSuccess;
            LevelPlay.OnInitFailed -= HandleInitFailed;

            if (_ad != null)
            {
                Unsubscribe(_ad);
                _ad.DestroyAd();
                _ad = null;
            }

            _onFinished = null;
            _outcome = null;
        }

        private void HandleInitSuccess(LevelPlayConfiguration configuration)
        {
            GameLog.Info(nameof(LevelPlayAdsService), "LevelPlay initialized");

            if (_disposed)
                return;

            if (_launchTestSuite)
                LevelPlay.LaunchTestSuite();

            _ad = new LevelPlayRewardedAd(_adUnitId);
            _ad.OnAdLoaded += HandleLoaded;
            _ad.OnAdLoadFailed += HandleLoadFailed;
            _ad.OnAdDisplayFailed += HandleDisplayFailed;
            _ad.OnAdDisplayed += HandleDisplayed;
            _ad.OnAdRewarded += HandleRewarded;
            _ad.OnAdClosed += HandleClosed;
            _ad.LoadAd();
        }

        private void HandleInitFailed(LevelPlayInitError error)
        {
            // The game works without ads: IsRewardedReady stays false, so no offer is ever made.
            GameLog.Error(nameof(LevelPlayAdsService), $"LevelPlay did not start: {error.ErrorMessage}");
        }

        private void HandleLoaded(LevelPlayAdInfo info)
        {
            GameLog.Info(nameof(LevelPlayAdsService), $"rewarded ad loaded ({info.AdNetwork})");
            RewardedReadyChanged?.Invoke();
        }

        private void HandleLoadFailed(LevelPlayAdError error)
        {
            GameLog.Warn(nameof(LevelPlayAdsService), $"rewarded ad did not load: {error.ErrorMessage}");
            _ = LoadAgainAsync();
        }

        private void HandleDisplayed(LevelPlayAdInfo info)
        {
            GameLog.Info(nameof(LevelPlayAdsService), "rewarded ad on screen");
        }

        private void HandleRewarded(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            GameLog.Info(nameof(LevelPlayAdsService), $"reward earned: {reward.Amount} {reward.Name}");
            _outcome?.Rewarded();
        }

        private void HandleClosed(LevelPlayAdInfo info)
        {
            GameLog.Info(nameof(LevelPlayAdsService), "rewarded ad closed");
            if (_outcome == null)
                return;

            _outcome.Closed();

            // No reward yet: it may still arrive. Give it a moment before calling the ad dismissed.
            if (_onFinished != null)
                _ = WaitForRewardAsync(_outcome);
        }

        private void HandleDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            GameLog.Warn(nameof(LevelPlayAdsService), $"rewarded ad could not be shown: {error.ErrorMessage}");
            _outcome?.ShowFailed();
        }

        private async Awaitable WaitForRewardAsync(RewardedAdOutcome outcome)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(_rewardWaitSeconds, _lifetime.Token);
                outcome.WaitForRewardEnded();
            }
            catch (OperationCanceledException)
            {
                // The game is closing; nothing to do.
            }
        }

        private void Finish(RewardedAdResult result)
        {
            GameLog.Info(nameof(LevelPlayAdsService), $"rewarded ad result: {result}");
            var callback = _onFinished;
            _onFinished = null;
            _outcome = null;

            // That ad is used up: say so first (the button hides), then start loading the next one.
            RewardedReadyChanged?.Invoke();
            callback?.Invoke(result);

            if (!_disposed && _ad != null)
                _ad.LoadAd();
        }

        private async Awaitable LoadAgainAsync()
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(_retrySeconds, _lifetime.Token);
                if (!_disposed && _ad != null)
                    _ad.LoadAd();
            }
            catch (OperationCanceledException)
            {
                // The game is closing; nothing to do.
            }
        }

        private void Unsubscribe(LevelPlayRewardedAd ad)
        {
            ad.OnAdLoaded -= HandleLoaded;
            ad.OnAdLoadFailed -= HandleLoadFailed;
            ad.OnAdDisplayFailed -= HandleDisplayFailed;
            ad.OnAdDisplayed -= HandleDisplayed;
            ad.OnAdRewarded -= HandleRewarded;
            ad.OnAdClosed -= HandleClosed;
        }
    }
}

using Game.Core.Ads;
using NUnit.Framework;

namespace Game.Tests.EditMode.Ads
{
    public sealed class RewardedAdOutcomeTests
    {
        private RewardedAdOutcome _outcome;
        private int _finished;
        private RewardedAdResult _result;

        [SetUp]
        public void SetUp()
        {
            _finished = 0;
            _outcome = new RewardedAdOutcome();
            _outcome.Finished += result =>
            {
                _finished++;
                _result = result;
            };
        }

        [Test]
        public void Rewarded_ThenClosed_IsCompleted()
        {
            _outcome.Rewarded();
            Assert.That(_finished, Is.EqualTo(0), "the player may still be looking at the ad");

            _outcome.Closed();

            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_result, Is.EqualTo(RewardedAdResult.Completed));
        }

        [Test]
        public void Closed_ThenRewarded_IsCompleted()
        {
            _outcome.Closed();
            Assert.That(_finished, Is.EqualTo(0), "the reward may still arrive");

            _outcome.Rewarded();

            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_result, Is.EqualTo(RewardedAdResult.Completed));
        }

        [Test]
        public void Closed_ThenTheWaitEnds_IsDismissed()
        {
            _outcome.Closed();

            _outcome.WaitForRewardEnded();

            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_result, Is.EqualTo(RewardedAdResult.Dismissed));
        }

        [Test]
        public void Dismissed_ThenALateReward_IsIgnored()
        {
            _outcome.Closed();
            _outcome.WaitForRewardEnded();

            _outcome.Rewarded();

            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_result, Is.EqualTo(RewardedAdResult.Dismissed));
        }

        [Test]
        public void WaitEnds_BeforeTheAdClosed_DoesNothing()
        {
            _outcome.WaitForRewardEnded();

            Assert.That(_finished, Is.EqualTo(0));
        }

        [Test]
        public void ShowFailed_IsFailed()
        {
            _outcome.ShowFailed();

            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_result, Is.EqualTo(RewardedAdResult.Failed));
        }

        [Test]
        public void Completed_ThenClosedAgain_FinishesOnlyOnce()
        {
            _outcome.Rewarded();
            _outcome.Closed();

            _outcome.Closed();
            _outcome.WaitForRewardEnded();

            Assert.That(_finished, Is.EqualTo(1));
        }

        [Test]
        public void IsClosed_AfterClose_IsTrue()
        {
            Assert.That(_outcome.IsClosed, Is.False);

            _outcome.Closed();

            Assert.That(_outcome.IsClosed, Is.True);
        }
    }
}

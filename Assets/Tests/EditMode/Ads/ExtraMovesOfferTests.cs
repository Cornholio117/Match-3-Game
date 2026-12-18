using System.Collections.Generic;
using Game.Core.Ads;
using Game.Core.Board;
using Game.Core.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Ads
{
    public sealed class ExtraMovesOfferTests
    {
        private const int ExtraMoves = 5;

        private FakeAdsService _ads;
        private LevelProgress _progress;
        private ExtraMovesOffer _offer;
        private int _changed;
        private int _revived;

        [SetUp]
        public void SetUp()
        {
            // NUnit uses one object for the whole class, so counters from the last test must be cleared.
            _changed = 0;
            _revived = 0;
            _ads = new FakeAdsService();
            _progress = new LevelProgress(LevelGoalType.Score, 3000, PieceColor.None, 1, new ScoreRules());
            _offer = new ExtraMovesOffer(_ads, _progress, ExtraMoves);
            _offer.Changed += () => _changed++;
            _offer.Revived += () => _revived++;
            _offer.Enable();
        }

        private void LoseTheLevel()
        {
            _progress.ApplyTurn(new List<BoardStep>());
        }

        [Test]
        public void CanOffer_LevelStillInProgress_IsFalse()
        {
            _ads.SetReady(true);

            Assert.That(_offer.CanOffer, Is.False);
        }

        [Test]
        public void CanOffer_LevelLostAndNoAdReady_IsFalse()
        {
            LoseTheLevel();

            Assert.That(_offer.CanOffer, Is.False);
        }

        [Test]
        public void CanOffer_LevelLostAndAdReady_IsTrue()
        {
            LoseTheLevel();
            _ads.SetReady(true);

            Assert.That(_offer.CanOffer, Is.True);
        }

        [Test]
        public void Changed_AdBecomesReady_IsRaised()
        {
            _ads.SetReady(true);

            Assert.That(_changed, Is.EqualTo(1));
        }

        [Test]
        public void Request_AdWatchedToTheEnd_ReviveTheLevelWithTheExtraMoves()
        {
            LoseTheLevel();
            _ads.SetReady(true);

            _offer.Request();
            _ads.Finish(RewardedAdResult.Completed);

            Assert.That(_progress.State, Is.EqualTo(LevelState.InProgress));
            Assert.That(_progress.Moves.Remaining, Is.EqualTo(ExtraMoves));
            Assert.That(_revived, Is.EqualTo(1));
        }

        [Test]
        public void Request_AdClosedEarly_GivesNothing()
        {
            LoseTheLevel();
            _ads.SetReady(true);

            _offer.Request();
            _ads.Finish(RewardedAdResult.Dismissed);

            Assert.That(_progress.State, Is.EqualTo(LevelState.Lost));
            Assert.That(_progress.Moves.Remaining, Is.EqualTo(0));
            Assert.That(_revived, Is.EqualTo(0));
        }

        [Test]
        public void Request_AdFailed_GivesNothing()
        {
            LoseTheLevel();
            _ads.SetReady(true);

            _offer.Request();
            _ads.Finish(RewardedAdResult.Failed);

            Assert.That(_progress.State, Is.EqualTo(LevelState.Lost));
        }

        [Test]
        public void Request_AdClosedEarly_PlayerMayTryAgain()
        {
            LoseTheLevel();
            _ads.SetReady(true);
            _offer.Request();
            _ads.Finish(RewardedAdResult.Dismissed);

            Assert.That(_offer.CanOffer, Is.True);
        }

        [Test]
        public void Request_WhileAnAdIsAlreadyShowing_ShowsOnlyOne()
        {
            LoseTheLevel();
            _ads.SetReady(true);

            _offer.Request();
            var second = _offer.Request();

            Assert.That(second, Is.False);
            Assert.That(_ads.TimesShown, Is.EqualTo(1));
            Assert.That(_offer.CanOffer, Is.False);
        }

        [Test]
        public void Request_NoAdReady_DoesNotAskTheAdService()
        {
            LoseTheLevel();

            var asked = _offer.Request();

            Assert.That(asked, Is.False);
            Assert.That(_ads.TimesShown, Is.EqualTo(0));
        }

        [Test]
        public void CanOffer_AfterTheRewardWasEarnedOnceAndLostAgain_IsFalse()
        {
            LoseTheLevel();
            _ads.SetReady(true);
            _offer.Request();
            _ads.Finish(RewardedAdResult.Completed);

            _progress.ApplyTurn(new List<BoardStep>(), usesMove: true);
            for (var i = 0; i < ExtraMoves - 1; i++)
                _progress.ApplyTurn(new List<BoardStep>());

            Assert.That(_progress.State, Is.EqualTo(LevelState.Lost));
            Assert.That(_offer.CanOffer, Is.False, "one extra-moves offer per attempt");
        }

        [Test]
        public void Disable_AdFinishesAfterwards_GivesNothing()
        {
            LoseTheLevel();
            _ads.SetReady(true);
            _offer.Request();

            _offer.Disable();
            _ads.Finish(RewardedAdResult.Completed);

            Assert.That(_progress.State, Is.EqualTo(LevelState.Lost));
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Core.Ads;
using Game.Core.Board;
using Game.Core.Level;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.Ads
{
    public sealed class ExtraMovesPresenterTests
    {
        private sealed class FakeView : IExtraMovesView
        {
            public bool Visible { get; private set; }

            public event Action WatchClicked;

            public void SetVisible(bool visible) => Visible = visible;

            public void Click() => WatchClicked?.Invoke();
        }

        private FakeAdsService _ads;
        private LevelProgress _progress;
        private PopupStack _stack;
        private FakeView _view;
        private ExtraMovesPresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _ads = new FakeAdsService();
            _progress = new LevelProgress(LevelGoalType.Score, 3000, PieceColor.None, 1, new ScoreRules());
            _stack = new PopupStack();
            _view = new FakeView();
            _presenter = new ExtraMovesPresenter(new ExtraMovesOffer(_ads, _progress, 5), _view, _stack);
            _presenter.Enable();
        }

        private void LoseAndOpenThePopup()
        {
            _progress.ApplyTurn(new List<BoardStep>());
            _stack.Open(PopupId.Lose);
        }

        [Test]
        public void LosePopupOpens_AdReady_ShowsTheButton()
        {
            _ads.SetReady(true);

            LoseAndOpenThePopup();

            Assert.That(_view.Visible, Is.True);
        }

        [Test]
        public void LosePopupOpens_NoAdReady_HidesTheButton()
        {
            LoseAndOpenThePopup();

            Assert.That(_view.Visible, Is.False);
        }

        [Test]
        public void AdFinishesLoading_WhileThePopupIsOpen_ShowsTheButtonThen()
        {
            LoseAndOpenThePopup();

            _ads.SetReady(true);

            Assert.That(_view.Visible, Is.True);
        }

        [Test]
        public void Click_AdWatched_ClosesThePopupAndLevelPlaysOn()
        {
            _ads.SetReady(true);
            LoseAndOpenThePopup();

            _view.Click();
            _ads.Finish(RewardedAdResult.Completed);

            Assert.That(_stack.IsOpen(PopupId.Lose), Is.False);
            Assert.That(_progress.State, Is.EqualTo(LevelState.InProgress));
        }

        [Test]
        public void Click_AdClosedEarly_KeepsThePopupOpen()
        {
            _ads.SetReady(true);
            LoseAndOpenThePopup();

            _view.Click();
            _ads.Finish(RewardedAdResult.Dismissed);

            Assert.That(_stack.IsOpen(PopupId.Lose), Is.True);
            Assert.That(_progress.State, Is.EqualTo(LevelState.Lost));
        }

        [Test]
        public void Click_WhileTheAdIsShowing_HidesTheButton()
        {
            _ads.SetReady(true);
            LoseAndOpenThePopup();

            _view.Click();

            Assert.That(_view.Visible, Is.False);
        }

        [Test]
        public void Disable_ThenClick_DoesNothing()
        {
            _ads.SetReady(true);
            LoseAndOpenThePopup();

            _presenter.Disable();
            _view.Click();

            Assert.That(_ads.TimesShown, Is.EqualTo(0));
        }
    }
}

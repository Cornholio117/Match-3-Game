using System;
using Game.Core.Ads;

namespace Game.Core.UI
{
    /// <summary>What the presenter needs from the "Watch a video for extra moves" button on the lose popup.</summary>
    public interface IExtraMovesView
    {
        event Action WatchClicked;

        /// <summary>Shows or hides the button. It is hidden whenever there is no ad to offer.</summary>
        void SetVisible(bool visible);
    }

    /// <summary>
    /// Runs the extra-moves button on the lose popup: it shows the button only while the offer exists, starts the ad when
    /// the player taps it, and closes the popup when the ad was watched and the level plays on.
    /// </summary>
    public sealed class ExtraMovesPresenter
    {
        private readonly ExtraMovesOffer _offer;
        private readonly IExtraMovesView _view;
        private readonly PopupStack _stack;
        private bool _enabled;

        public ExtraMovesPresenter(ExtraMovesOffer offer, IExtraMovesView view, PopupStack stack)
        {
            _offer = offer ?? throw new ArgumentNullException(nameof(offer));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _stack = stack ?? throw new ArgumentNullException(nameof(stack));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _offer.Enable();
            _stack.Opened += HandleOpened;
            _offer.Changed += Refresh;
            _offer.Revived += HandleRevived;
            _view.WatchClicked += HandleWatchClicked;
            _view.SetVisible(false);
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _offer.Disable();
            _stack.Opened -= HandleOpened;
            _offer.Changed -= Refresh;
            _offer.Revived -= HandleRevived;
            _view.WatchClicked -= HandleWatchClicked;
        }

        private void HandleOpened(PopupId id)
        {
            if (id == PopupId.Lose)
                Refresh();
        }

        // An ad may finish loading while the popup is already open, so the button can appear later.
        private void Refresh()
        {
            _view.SetVisible(_stack.IsOpen(PopupId.Lose) && _offer.CanOffer);
        }

        private void HandleWatchClicked()
        {
            _offer.Request();
        }

        private void HandleRevived()
        {
            _stack.Close(PopupId.Lose);
        }
    }
}

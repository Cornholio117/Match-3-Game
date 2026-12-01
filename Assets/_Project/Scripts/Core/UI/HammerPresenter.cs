using System;
using Game.Core.Economy;

namespace Game.Core.UI
{
    /// <summary>What the presenter needs from the hammer button: its click, and a way to show its state.</summary>
    public interface IHammerView
    {
        event Action Clicked;

        /// <summary>Shows how many hammers the player owns, whether the hammer is armed, and whether the button can be pressed.</summary>
        void Show(int hammers, bool armed, bool interactable);
    }

    /// <summary>
    /// Runs the hammer button: a press arms the hammer, a press while armed cancels it. The button is pressable while
    /// the hammer can be armed, or is already armed (so it can be cancelled).
    /// </summary>
    public sealed class HammerPresenter
    {
        private readonly HammerBooster _booster;
        private readonly BoosterInventory _inventory;
        private readonly IHammerView _view;
        private bool _enabled;

        public HammerPresenter(HammerBooster booster, BoosterInventory inventory, IHammerView view)
        {
            _booster = booster ?? throw new ArgumentNullException(nameof(booster));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _view.Clicked += HandleClicked;
            _booster.Changed += HandleBoosterChanged;
            _inventory.HammersChanged += HandleHammersChanged;
            Refresh();
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _view.Clicked -= HandleClicked;
            _booster.Changed -= HandleBoosterChanged;
            _inventory.HammersChanged -= HandleHammersChanged;
        }

        private void Refresh()
        {
            _view.Show(_inventory.Hammers, _booster.Armed, _booster.Armed || _booster.CanArm);
        }

        private void HandleClicked()
        {
            if (_booster.Armed)
                _booster.Disarm();
            else
                _booster.TryArm();
        }

        private void HandleBoosterChanged()
        {
            Refresh();
        }

        private void HandleHammersChanged(int hammers)
        {
            Refresh();
        }
    }
}

using System;
using Game.Core.Level;

namespace Game.Core.UI
{
    /// <summary>How a level looks on the map: closed, open, or the next level to beat.</summary>
    public enum LevelNodeState
    {
        Locked,
        Unlocked,
        Current
    }

    /// <summary>What the presenter needs from the level select screen: its buttons, and a way to show one level.</summary>
    public interface ILevelSelectView
    {
        event Action<int> LevelClicked;
        event Action BackClicked;
        event Action ShopClicked;

        /// <summary>Shows one level button: its earned stars (0 to 3) and its state on the map.</summary>
        void ShowLevel(int levelIndex, int stars, LevelNodeState state);
    }

    /// <summary>
    /// Keeps the level select screen in step with the player's progress and decides what a tap does: an unlocked level
    /// starts, a locked one does nothing, and the Shop button opens the shop. The buttons refresh whenever stars
    /// change, so a newly unlocked level is ready when the player returns to the screen.
    /// </summary>
    public sealed class LevelSelectPresenter
    {
        private readonly PlayerProgress _player;
        private readonly ILevelSelectView _view;
        private readonly IMenuFlow _flow;
        private bool _enabled;

        public LevelSelectPresenter(PlayerProgress player, ILevelSelectView view, IMenuFlow flow)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _view.LevelClicked += HandleLevelClicked;
            _view.BackClicked += HandleBackClicked;
            _view.ShopClicked += HandleShopClicked;
            _player.LevelStarsChanged += HandleStarsChanged;
            RefreshAll();
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _view.LevelClicked -= HandleLevelClicked;
            _view.BackClicked -= HandleBackClicked;
            _view.ShopClicked -= HandleShopClicked;
            _player.LevelStarsChanged -= HandleStarsChanged;
        }

        private void RefreshAll()
        {
            var current = _player.CurrentLevelIndex;
            for (var i = 0; i < _player.LevelCount; i++)
                _view.ShowLevel(i, _player.GetStars(i), GetState(i, current));
        }

        private LevelNodeState GetState(int levelIndex, int currentLevelIndex)
        {
            if (levelIndex == currentLevelIndex)
                return LevelNodeState.Current;

            return _player.IsUnlocked(levelIndex) ? LevelNodeState.Unlocked : LevelNodeState.Locked;
        }

        private void HandleStarsChanged(int levelIndex)
        {
            RefreshAll();
        }

        private void HandleLevelClicked(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= _player.LevelCount)
                return;

            if (_player.IsUnlocked(levelIndex))
                _flow.PlayLevel(levelIndex);
        }

        private void HandleBackClicked()
        {
            _flow.GoBack();
        }

        private void HandleShopClicked()
        {
            _flow.OpenShop();
        }
    }
}

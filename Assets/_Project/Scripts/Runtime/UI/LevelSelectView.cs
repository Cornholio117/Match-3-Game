using System;
using Game.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>The level select screen on screen: a button per level, a Shop button and a Back button. It only reports taps.</summary>
    public sealed class LevelSelectView : MonoBehaviour, ILevelSelectView
    {
        [Header("References")]
        [Tooltip("One button per level, in level order.")]
        [SerializeField] private LevelButtonView[] _levelButtons = new LevelButtonView[0];
        [SerializeField] private Button _backButton;

        [Tooltip("Opens the shop screen.")]
        [SerializeField] private Button _shopButton;

        public event Action<int> LevelClicked;
        public event Action BackClicked;
        public event Action ShopClicked;

        private void Awake()
        {
            if (_backButton == null || _shopButton == null || _levelButtons.Length == 0)
            {
                GameLog.Error(nameof(LevelSelectView), $"Missing Back button, Shop button or level buttons on {name}");
                enabled = false;
            }
        }

        private void OnEnable()
        {
            for (var i = 0; i < _levelButtons.Length; i++)
                _levelButtons[i].Clicked += HandleLevelButton;

            if (_backButton != null)
                _backButton.onClick.AddListener(HandleBackButton);

            if (_shopButton != null)
                _shopButton.onClick.AddListener(HandleShopButton);
        }

        private void OnDisable()
        {
            for (var i = 0; i < _levelButtons.Length; i++)
                _levelButtons[i].Clicked -= HandleLevelButton;

            if (_backButton != null)
                _backButton.onClick.RemoveListener(HandleBackButton);

            if (_shopButton != null)
                _shopButton.onClick.RemoveListener(HandleShopButton);
        }

        public void ShowLevel(int levelIndex, int stars, LevelNodeState state)
        {
            if (levelIndex >= 0 && levelIndex < _levelButtons.Length)
                _levelButtons[levelIndex].Show(levelIndex + 1, stars, state);
        }

        private void HandleLevelButton(LevelButtonView button)
        {
            var index = Array.IndexOf(_levelButtons, button);
            if (index >= 0)
                LevelClicked?.Invoke(index);
        }

        private void HandleBackButton()
        {
            BackClicked?.Invoke();
        }

        private void HandleShopButton()
        {
            ShopClicked?.Invoke();
        }
    }
}

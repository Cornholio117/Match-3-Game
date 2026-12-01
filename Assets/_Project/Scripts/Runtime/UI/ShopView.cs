using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>The shop screen on screen: the coins, the hammers owned, a Buy button with its price, and Back. It only reports taps.</summary>
    public sealed class ShopView : MonoBehaviour, IShopView
    {
        [Header("References")]
        [SerializeField] private TMP_Text _coinsLabel;
        [SerializeField] private TMP_Text _hammersLabel;
        [SerializeField] private TMP_Text _priceLabel;
        [SerializeField] private Button _buyButton;
        [SerializeField] private Button _backButton;

        public event Action BuyHammerClicked;
        public event Action BackClicked;

        private void Awake()
        {
            if (_coinsLabel == null || _hammersLabel == null || _priceLabel == null || _buyButton == null || _backButton == null)
            {
                GameLog.Error(nameof(ShopView), $"Missing label or button on {name}");
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_buyButton != null)
                _buyButton.onClick.AddListener(HandleBuyButton);

            if (_backButton != null)
                _backButton.onClick.AddListener(HandleBackButton);
        }

        private void OnDisable()
        {
            if (_buyButton != null)
                _buyButton.onClick.RemoveListener(HandleBuyButton);

            if (_backButton != null)
                _backButton.onClick.RemoveListener(HandleBackButton);
        }

        // SetText with number arguments writes into the text buffer without creating a string (R5.1).
        public void ShowCoins(int coins)
        {
            if (_coinsLabel != null)
                _coinsLabel.SetText("Coins: {0}", coins);
        }

        public void ShowHammers(int hammers)
        {
            if (_hammersLabel != null)
                _hammersLabel.SetText("Hammers owned: {0}", hammers);
        }

        public void ShowHammerPrice(int price)
        {
            if (_priceLabel != null)
                _priceLabel.SetText("Buy Hammer\n{0} coins", price);
        }

        public void SetBuyEnabled(bool enabled)
        {
            if (_buyButton != null)
                _buyButton.interactable = enabled;
        }

        private void HandleBuyButton()
        {
            BuyHammerClicked?.Invoke();
        }

        private void HandleBackButton()
        {
            BackClicked?.Invoke();
        }
    }
}

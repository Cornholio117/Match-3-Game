using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>The shop screen on screen: the coins, the hammers owned, a Buy button with its price, and Back. It only reports taps.</summary>
    public sealed class ShopView : MonoBehaviour, IShopView, ICoinPackView
    {
        [Header("References")]
        [SerializeField] private TMP_Text _coinsLabel;
        [SerializeField] private TMP_Text _hammersLabel;
        [SerializeField] private TMP_Text _priceLabel;
        [SerializeField] private Button _buyButton;
        [SerializeField] private Button _backButton;

        [Header("Coin pack (real money)")]
        [SerializeField] private Button _coinPackButton;
        [Tooltip("The price, on the button.")]
        [SerializeField] private TMP_Text _coinPackLabel;

        [Tooltip("The pack's content above the button, for example \"500 coins\".")]
        [SerializeField] private TMP_Text _coinPackTitle;
        [Tooltip("A short line under the button about the last purchase.")]
        [SerializeField] private TMP_Text _coinPackMessage;

        public event Action BuyHammerClicked;
        public event Action BackClicked;
        public event Action BuyClicked;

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

            if (_coinPackButton != null)
                _coinPackButton.onClick.AddListener(HandleCoinPackButton);
        }

        private void OnDisable()
        {
            if (_buyButton != null)
                _buyButton.onClick.RemoveListener(HandleBuyButton);

            if (_backButton != null)
                _backButton.onClick.RemoveListener(HandleBackButton);

            if (_coinPackButton != null)
                _coinPackButton.onClick.RemoveListener(HandleCoinPackButton);
        }

        private void HandleCoinPackButton()
        {
            BuyClicked?.Invoke();
        }

        // These change only when the store answers or a purchase ends, never every frame.
        public void ShowOffer(int coins, string price)
        {
            if (_coinPackTitle != null)
                _coinPackTitle.text = coins + " <sprite=0>";

            if (_coinPackLabel != null)
                _coinPackLabel.text = price;

            if (_coinPackButton != null)
                _coinPackButton.interactable = true;
        }

        public void ShowUnavailable()
        {
            if (_coinPackTitle != null)
                _coinPackTitle.text = "Coins not available";

            if (_coinPackLabel != null)
                _coinPackLabel.text = "-";

            if (_coinPackButton != null)
                _coinPackButton.interactable = false;
        }

        public void SetBusy(bool busy)
        {
            if (_coinPackButton != null)
                _coinPackButton.interactable = !busy;
        }

        public void ShowMessage(string message)
        {
            if (_coinPackMessage != null)
                _coinPackMessage.text = message;
        }

        // SetText with number arguments writes into the text buffer without creating a string (R5.1).
        public void ShowCoins(int coins)
        {
            if (_coinsLabel != null)
                _coinsLabel.SetText("<sprite=0> {0}", coins); // <sprite=0> is the coin icon from the label's TMP sprite asset
        }

        public void ShowHammers(int hammers)
        {
            if (_hammersLabel != null)
                _hammersLabel.SetText("Hammers owned: {0}", hammers);
        }

        public void ShowHammerPrice(int price)
        {
            if (_priceLabel != null)
                _priceLabel.SetText("{0}", price); // the coin is painted on the Buy button, next to this number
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

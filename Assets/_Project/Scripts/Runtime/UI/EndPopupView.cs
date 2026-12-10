using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// A win or lose popup on screen: it shows the result, the stars, the coins earned and, when offered, a Next Level button, and
    /// reports the button clicks. The star row, the coins label and the Next Level button are optional, so the lose popup can leave them out.
    /// </summary>
    public sealed class EndPopupView : PopupView, IEndPopupView
    {
        [Header("References")]
        [SerializeField] private TMP_Text _resultLabel;
        [SerializeField] private Button _retryButton;

        [Tooltip("Leaves the level and opens the level select screen.")]
        [SerializeField] private Button _levelSelectButton;

        [Header("Optional (win popup)")]
        [Tooltip("The button that starts the next level. Hidden when there is no next level to play.")]
        [SerializeField] private Button _nextLevelButton;

        [Tooltip("Three star images, left to right. Earned stars show the filled sprite, the rest the empty one.")]
        [SerializeField] private Image[] _stars = new Image[0];

        [Tooltip("Shows \"+N\" and the coin icon when the level paid coins. Hidden when it paid none.")]
        [SerializeField] private TMP_Text _coinsLabel;

        [Header("Star sprites")]
        [SerializeField] private Sprite _filledStar;
        [SerializeField] private Sprite _emptyStar;

        public event Action RetryClicked;
        public event Action NextLevelClicked;
        public event Action LevelSelectClicked;

        private void Awake()
        {
            if (_resultLabel == null || _retryButton == null || _levelSelectButton == null)
            {
                GameLog.Error(nameof(EndPopupView), $"Missing result label, Retry or Level Select button on {name}");
                enabled = false;
                return;
            }

            if (_stars.Length > 0 && (_filledStar == null || _emptyStar == null))
                GameLog.Error(nameof(EndPopupView), $"Missing filled or empty star sprite on {name}");
        }

        private void OnEnable()
        {
            if (_retryButton != null)
                _retryButton.onClick.AddListener(HandleRetryButton);

            if (_nextLevelButton != null)
                _nextLevelButton.onClick.AddListener(HandleNextLevelButton);

            if (_levelSelectButton != null)
                _levelSelectButton.onClick.AddListener(HandleLevelSelectButton);
        }

        private void OnDisable()
        {
            if (_retryButton != null)
                _retryButton.onClick.RemoveListener(HandleRetryButton);

            if (_nextLevelButton != null)
                _nextLevelButton.onClick.RemoveListener(HandleNextLevelButton);

            if (_levelSelectButton != null)
                _levelSelectButton.onClick.RemoveListener(HandleLevelSelectButton);
        }

        // SetText with number arguments writes into the text buffer without creating a string (R5.1).
        public void ShowResult(int score, int goalProgress, int goalAmount, int stars, bool canGoNext, int coinsEarned)
        {
            _resultLabel.SetText("Score: {0:0}\nGoal: {1:0} / {2:0}", score, goalProgress, goalAmount);

            for (var i = 0; i < _stars.Length; i++)
                _stars[i].sprite = i < stars ? _filledStar : _emptyStar;

            if (_coinsLabel != null)
            {
                _coinsLabel.gameObject.SetActive(coinsEarned > 0);
                _coinsLabel.SetText("+{0} <sprite=0>", coinsEarned); // <sprite=0> is the coin icon
            }

            if (_nextLevelButton != null)
                _nextLevelButton.gameObject.SetActive(canGoNext);
        }

        private void HandleRetryButton()
        {
            RetryClicked?.Invoke();
        }

        private void HandleNextLevelButton()
        {
            NextLevelClicked?.Invoke();
        }

        private void HandleLevelSelectButton()
        {
            LevelSelectClicked?.Invoke();
        }
    }
}

using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>The "Watch a video for extra moves" button on the lose popup. It only reports taps and shows or hides itself.</summary>
    public sealed class ExtraMovesButtonView : MonoBehaviour, IExtraMovesView
    {
        [Header("References")]
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;

        public event Action WatchClicked;

        private void Awake()
        {
            if (_button == null || _label == null)
            {
                GameLog.Error(nameof(ExtraMovesButtonView), $"Missing button or label on {name}");
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_button != null)
                _button.onClick.AddListener(HandleButton);
        }

        private void OnDisable()
        {
            if (_button != null)
                _button.onClick.RemoveListener(HandleButton);
        }

        /// <summary>Says how many moves the ad is worth, from the ads config.</summary>
        public void ShowMoves(int moves)
        {
            // SetText with a number argument writes into the text buffer without creating a string (R5.1).
            _label.SetText("Watch a video\n+{0} moves", moves);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        private void HandleButton()
        {
            WatchClicked?.Invoke();
        }
    }
}

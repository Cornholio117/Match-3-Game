using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>The hammer button on the HUD: it shows the hammers owned or "Cancel" while armed. It only reports clicks.</summary>
    public sealed class HammerButtonView : MonoBehaviour, IHammerView
    {
        [Header("References")]
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;

        [Tooltip("The image tinted while the hammer is armed.")]
        [SerializeField] private Image _background;

        [Header("Colours")]
        [SerializeField] private Color _normalColor = new Color(0.2f, 0.49f, 0.65f, 1f);
        [SerializeField] private Color _armedColor = new Color(0.9f, 0.55f, 0.1f, 1f);

        public event Action Clicked;

        private void Awake()
        {
            if (_button == null || _label == null || _background == null)
            {
                GameLog.Error(nameof(HammerButtonView), $"Missing button, label or background on {name}");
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

        // SetText with a number argument writes into the text buffer without creating a string (R5.1).
        public void Show(int hammers, bool armed, bool interactable)
        {
            if (_label == null)
                return;

            _label.SetText(armed ? "Tap a gem\n(tap to cancel)" : "Hammer: {0}", hammers);
            _background.color = armed ? _armedColor : _normalColor;
            _button.interactable = interactable;
        }

        private void HandleButton()
        {
            Clicked?.Invoke();
        }
    }
}

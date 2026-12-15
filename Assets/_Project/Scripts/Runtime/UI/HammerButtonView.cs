using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// The pickaxe button on the HUD: the pickaxe icon with the number owned on a badge. While armed the icon grows, a
    /// glow shows behind it and a hint asks for a gem to hit; with none left it is greyed out. It only reports clicks.
    /// </summary>
    public sealed class HammerButtonView : MonoBehaviour, IHammerView
    {
        [Header("References")]
        [SerializeField] private Button _button;

        [Tooltip("The pickaxe picture. It is greyed when the player has none left.")]
        [SerializeField] private Image _icon;

        [Tooltip("The number of pickaxes owned, on the badge.")]
        [SerializeField] private TMP_Text _countLabel;

        [Header("Optional")]
        [Tooltip("Shown behind the icon while armed.")]
        [SerializeField] private GameObject _armedGlow;

        [Tooltip("Shown while armed, to say what to do next.")]
        [SerializeField] private TMP_Text _hint;

        [Header("Look")]
        [SerializeField] private Color _unavailableColor = new Color(0.45f, 0.45f, 0.5f, 1f);

        [Tooltip("How much bigger the icon is while armed.")]
        [SerializeField, Range(1f, 1.5f)] private float _armedScale = 1.15f;

        public event Action Clicked;

        private void Awake()
        {
            if (_button == null || _icon == null || _countLabel == null)
            {
                GameLog.Error(nameof(HammerButtonView), $"Missing button, icon or count label on {name}");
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
            if (_countLabel == null)
                return;

            _countLabel.SetText("{0}", hammers);
            _icon.color = interactable || armed ? Color.white : _unavailableColor;
            _icon.rectTransform.localScale = armed ? new Vector3(_armedScale, _armedScale, 1f) : Vector3.one;
            _button.interactable = interactable;

            if (_armedGlow != null)
                _armedGlow.SetActive(armed);

            if (_hint != null)
                _hint.gameObject.SetActive(armed);
        }

        private void HandleButton()
        {
            Clicked?.Invoke();
        }
    }
}

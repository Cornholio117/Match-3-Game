using System;
using Game.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// One level node on the level map: its number, its look for the state (locked, unlocked or current), and its stars,
    /// which sit on an arc hugging the bottom of the node.
    /// </summary>
    public sealed class LevelButtonView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private TMP_Text _numberLabel;

        [Tooltip("Three star images, left to right. Their positions are set by the arc below.")]
        [SerializeField] private Image[] _stars = new Image[0];

        [Header("Node sprites")]
        [SerializeField] private Sprite _lockedSprite;
        [SerializeField] private Sprite _unlockedSprite;

        [Tooltip("The next level to beat.")]
        [SerializeField] private Sprite _currentSprite;

        [Tooltip("Colour of the level number on a locked node.")]
        [SerializeField] private Color _lockedNumberColor = new Color(1f, 1f, 1f, 0.45f);

        [Header("Stars")]
        [SerializeField] private Sprite _filledStar;
        [SerializeField] private Sprite _emptyStar;

        [Tooltip("Distance from the node's centre to each star's centre, in UI units (pixels at the 1080 reference width).")]
        [SerializeField, Min(0f)] private float _starArcRadius = 82f;

        [Tooltip("Angle between the first and last star, in degrees. 0 stacks them at the bottom; bigger spreads them up the sides.")]
        [SerializeField, Range(0f, 180f)] private float _starArcSpread = 80f;

        /// <summary>Raised with this button when it is tapped.</summary>
        public event Action<LevelButtonView> Clicked;

        private void Awake()
        {
            if (_button == null || _background == null || _numberLabel == null)
            {
                GameLog.Error(nameof(LevelButtonView), $"Missing button, background or number label on {name}");
                enabled = false;
                return;
            }

            ArrangeStars();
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

        /// <summary>levelNumber is the number the player sees (counting from 1).</summary>
        public void Show(int levelNumber, int stars, LevelNodeState state)
        {
            _numberLabel.SetText("{0:0}", levelNumber);
            _numberLabel.color = state == LevelNodeState.Locked ? _lockedNumberColor : Color.white;
            _background.sprite = GetNodeSprite(state);

            for (var i = 0; i < _stars.Length; i++)
                _stars[i].sprite = i < stars ? _filledStar : _emptyStar;
        }

        private Sprite GetNodeSprite(LevelNodeState state)
        {
            switch (state)
            {
                case LevelNodeState.Locked: return _lockedSprite;
                case LevelNodeState.Current: return _currentSprite;
                default: return _unlockedSprite;
            }
        }

        // Runs once when the screen loads (and in the Editor when a value changes), not per frame.
        private void ArrangeStars()
        {
            for (var i = 0; i < _stars.Length; i++)
            {
                if (_stars[i] == null) continue;

                StarArc.GetPosition(i, _stars.Length, _starArcRadius, _starArcSpread, out var x, out var y);
                var rect = _stars[i].rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(x, y);
            }
        }

        private void HandleButton()
        {
            Clicked?.Invoke(this);
        }

        [ContextMenu("Debug/Arrange Stars")]
        private void ArrangeStarsFromMenu()
        {
            ArrangeStars();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Preview the arc in the Scene and Game views while tuning the radius and spread. Moving RectTransforms
            // inside OnValidate itself is not allowed (Unity warns), so it waits for the next Editor tick.
            UnityEditor.EditorApplication.delayCall += ArrangeStarsIfAlive;
        }

        private void ArrangeStarsIfAlive()
        {
            if (this != null)
                ArrangeStars();
        }
#endif
    }
}

using Game.Core.Board;
using Game.Runtime.Effects;
using UnityEngine;

namespace Game.Runtime.Board
{
    /// <summary>One gem on screen. It only shows a colour and, for a special gem, an overlay; the model decides the rest.</summary>
    public sealed class PieceView : MonoBehaviour, IPoolable
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("Child renderer drawn on top of the gem to mark a special gem (the laser, the X, the black hole's ring).")]
        [SerializeField] private SpriteRenderer _overlayRenderer;

        [Header("Selected (finger on the gem)")]
        [Tooltip("Seconds for the quick lift when a gem is touched, up to the largest breathe size.")]
        [SerializeField, Min(0.01f)] private float _liftSeconds = 0.08f;

        [Tooltip("Smallest size while the selected gem breathes, relative to normal size.")]
        [SerializeField, Range(1f, 1.2f)] private float _breatheMin = 1.03f;

        [Tooltip("Largest size while the selected gem breathes (also the size of the lift). 1 with a minimum of 1 turns the motion off.")]
        [SerializeField, Range(1f, 1.2f)] private float _breatheMax = 1.07f;

        [Tooltip("Seconds for one breath (largest, smallest, largest again).")]
        [SerializeField, Min(0.1f)] private float _breatheSeconds = 1f;

        private SpecialGemAnimator _animator;
        private Sprite _normalSprite;
        private Sprite _glowSprite;
        private float _selectedTime;

        public PieceColor Color { get; private set; }
        public PieceKind Kind { get; private set; }

        /// <summary>The overlay renderer, so the animator can change its sprite (the laser's pulse).</summary>
        public SpriteRenderer Overlay => _overlayRenderer;

        /// <summary>Gives the gem the animator that plays idle animations on special gems. Called when the board creates it.</summary>
        public void Bind(SpecialGemAnimator animator)
        {
            _animator = animator;
        }

        private void Awake()
        {
            if (_renderer == null || _overlayRenderer == null)
            {
                GameLog.Error(nameof(PieceView), $"Missing renderer or overlay renderer on {name}");
                enabled = false;
                return;
            }

            // Update only runs while the gem is selected (R5.4); a board of 64 idle gems runs none.
            enabled = false;
        }

        /// <summary>Shows a colour. glowSprite is the same gem with a glowing rim, shown while it is selected.</summary>
        public void SetPiece(PieceColor color, Sprite sprite, Sprite glowSprite = null)
        {
            Color = color;
            _normalSprite = sprite;
            _glowSprite = glowSprite;
            _renderer.sprite = sprite;
        }

        /// <summary>Selected: the gem glows, lifts a little and breathes gently until it is deselected.</summary>
        public void SetSelected(bool selected)
        {
            if (_renderer == null)
                return;

            _selectedTime = 0f;
            _renderer.sprite = selected && _glowSprite != null ? _glowSprite : _normalSprite;
            enabled = selected;

            if (!selected)
                transform.localScale = Vector3.one;
        }

        private void Update()
        {
            _selectedTime += Time.deltaTime;

            float scale;
            if (_selectedTime < _liftSeconds)
            {
                scale = Mathf.Lerp(1f, _breatheMax, BoardMotion.EaseOutQuad(_selectedTime / _liftSeconds));
            }
            else
            {
                // A cosine starts at its top, so the breathe continues smoothly from the end of the lift.
                var phase = (_selectedTime - _liftSeconds) / _breatheSeconds * 2f * Mathf.PI;
                var middle = (_breatheMin + _breatheMax) * 0.5f;
                var reach = (_breatheMax - _breatheMin) * 0.5f;
                scale = middle + reach * Mathf.Cos(phase);
            }

            transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// Marks the gem as a special kind (or back to normal) and draws its overlay. The idle animation (a laser pulse,
        /// the X's bolts, the black hole's spin) is played by the animator while the gem is special.
        /// </summary>
        public void SetKind(PieceKind kind, Sprite overlay)
        {
            Kind = kind;

            var show = kind != PieceKind.Normal && overlay != null;
            _overlayRenderer.enabled = show;
            _overlayRenderer.sprite = show ? overlay : null;

            if (_animator == null)
                return;

            if (show)
                _animator.Register(this, kind);
            else
                _animator.Unregister(this);
        }

        /// <summary>Shows the gem in its firing look (an empty laser capsule) and stops its idle animation.</summary>
        public void ShowFiring(Sprite overlay)
        {
            if (_animator != null)
                _animator.Unregister(this);

            _overlayRenderer.enabled = overlay != null;
            _overlayRenderer.sprite = overlay;
        }

        public void OnSpawned()
        {
            // A reused gem may have been shrunk by the clear animation or marked special, so reset everything visual.
            SetSelected(false);
            transform.localScale = Vector3.one;
            _renderer.color = UnityEngine.Color.white;
            SetKind(PieceKind.Normal, null);
        }

        public void OnDespawned()
        {
            SetSelected(false);
            transform.localScale = Vector3.one;
            Color = PieceColor.None;
            SetKind(PieceKind.Normal, null);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
        }
#endif
    }
}

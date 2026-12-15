using Game.Core.Board;
using Game.Runtime.Board;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// The pickaxe booster's hit: a pickaxe swings down onto the chosen gem, and at the moment it lands six glowing layers
    /// (flash, rings, rays, shards, glow) burst out, the gems around it are shoved outward and the screen gives a short
    /// shake. PlayAsync returns at the hit so the board can start clearing while the layers are still fading.
    /// It does nothing per frame unless an effect is showing.
    /// </summary>
    public sealed class PickaxeStrike : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BoardView _boardView;
        [SerializeField] private CameraShaker _shaker;

        [Tooltip("The pickaxe that swings. Its pivot is the end of the handle, where a hand would hold it.")]
        [SerializeField] private SpriteRenderer _pickaxe;

        [Tooltip("Parent of the impact layers. Scaled by Stack Size.")]
        [SerializeField] private Transform _impactRoot;

        [SerializeField] private ImpactLayer[] _layers = new ImpactLayer[0];

        [Header("Swing")]
        [Tooltip("Where the pickaxe's handle end is held, in cells from the target gem's centre (x right, y up).")]
        [SerializeField] private Vector2 _handOffset = new Vector2(0.9f, -0.6f);

        [Tooltip("How big the pickaxe is drawn, relative to its sprite (1 = the sprite's own size).")]
        [SerializeField, Min(0.1f)] private float _pickaxeScale = 0.8f;

        [Tooltip("Angle of the pickaxe at the top of the wind-up, in degrees (counter-clockwise).")]
        [SerializeField] private float _windupAngle = 35f;

        [Tooltip("Angle of the pickaxe when it hits, in degrees.")]
        [SerializeField] private float _hitAngle = -40f;

        [Tooltip("Seconds to appear and pull the pickaxe back.")]
        [SerializeField, Min(0.01f)] private float _windupSeconds = 0.16f;

        [Tooltip("Seconds of the swing itself, from the top of the wind-up to the hit.")]
        [SerializeField, Min(0.01f)] private float _strikeSeconds = 0.08f;

        [Tooltip("Seconds the pickaxe takes to fade away after the hit.")]
        [SerializeField, Min(0.01f)] private float _fadeOutSeconds = 0.2f;

        [Header("Impact")]
        [Tooltip("Width in cells of the whole layer stack at size 1. The ring ends about 1.06 times this wide, so 2.84 makes it about 3 cells.")]
        [SerializeField, Min(0.5f)] private float _stackSize = 2.84f;

        [Header("Gems around the hit")]
        [Tooltip("Gems within this many cells are shoved.")]
        [SerializeField, Min(0)] private int _nudgeRadius = 2;

        [Tooltip("How far they are shoved away from the hit, in cells (0.07 is about 8 px on the test phone).")]
        [SerializeField, Min(0f)] private float _nudgeDistance = 0.07f;

        [SerializeField, Min(0.01f)] private float _nudgeSeconds = 0.1f;

        [Header("Screen shake")]
        [Tooltip("Strength of the shake, in world units (cells). 0 turns it off.")]
        [SerializeField, Min(0f)] private float _shakeAmplitude = 0.05f;

        [SerializeField, Min(0.01f)] private float _shakeSeconds = 0.15f;

        [Tooltip("Seconds after the hit before the shake starts.")]
        [SerializeField, Min(0f)] private float _shakeDelay = 0.05f;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private float _hitTime;
        private bool _shakeFired;

        private void Awake()
        {
            if (_boardView == null || _pickaxe == null || _impactRoot == null)
            {
                GameLog.Error(nameof(PickaxeStrike), $"Missing board view, pickaxe or impact root on {name}");
                enabled = false;
                return;
            }

            _impactRoot.localScale = new Vector3(_stackSize, _stackSize, 1f);
            HideAll();
            enabled = false;
        }

        /// <summary>Plays the swing at a board cell and returns at the moment of the hit.</summary>
        public async Awaitable PlayAsync(GridPosition cell)
        {
            if (_pickaxe == null)
                return;

            var target = _boardView.CellToWorld(cell);
            transform.position = target;
            _impactRoot.localScale = new Vector3(_stackSize, _stackSize, 1f);
            _pickaxe.transform.localPosition = new Vector3(_handOffset.x, _handOffset.y, 0f);
            _pickaxe.transform.localScale = new Vector3(_pickaxeScale, _pickaxeScale, 1f);
            _pickaxe.enabled = true;
            enabled = false; // stops the previous effect's fade, if one is still running

            var windupStart = Time.time;
            var strikeStart = windupStart + _windupSeconds;
            var hitAt = strikeStart + _strikeSeconds;
            while (Time.time < hitAt)
            {
                var now = Time.time;
                float angle;
                float alpha;
                if (now < strikeStart)
                {
                    var p = BoardMotion.EaseOutQuad((now - windupStart) / _windupSeconds);
                    angle = Mathf.Lerp(0f, _windupAngle, p);
                    alpha = p;
                }
                else
                {
                    // Slow to start, then fast: a swing gathers speed like a falling object.
                    angle = Mathf.Lerp(_windupAngle, _hitAngle, BoardMotion.EaseInQuad((now - strikeStart) / _strikeSeconds));
                    alpha = 1f;
                }

                _pickaxe.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                _pickaxe.color = new Color(1f, 1f, 1f, alpha);
                await Awaitable.NextFrameAsync();
                destroyCancellationToken.ThrowIfCancellationRequested();
            }

            _pickaxe.transform.localRotation = Quaternion.Euler(0f, 0f, _hitAngle);
            _pickaxe.color = Color.white;

            _boardView.PlayNudge(cell, _nudgeRadius, _nudgeDistance, _nudgeSeconds);
            _hitTime = Time.time;
            _shakeFired = false;
            enabled = true;

            if (_debugMode)
                GameLog.Info(nameof(PickaxeStrike), $"hit at {cell}");
        }

        private void Update()
        {
            var t = Time.time - _hitTime;
            var showing = false;

            for (var i = 0; i < _layers.Length; i++)
            {
                var layer = _layers[i];
                var renderer = layer.Renderer;
                var life = (t - layer.Delay) / layer.Duration;
                if (life < 0f)
                {
                    renderer.enabled = false;
                    showing = true;
                    continue;
                }

                if (life >= 1f)
                {
                    renderer.enabled = false;
                    continue;
                }

                showing = true;
                renderer.enabled = true;
                var scale = layer.EvaluateScale(life);
                renderer.transform.localScale = new Vector3(scale, scale, 1f);
                renderer.color = new Color(1f, 1f, 1f, layer.EvaluateAlpha(life));
            }

            var fade = 1f - t / _fadeOutSeconds;
            if (fade > 0f)
            {
                showing = true;
                _pickaxe.color = new Color(1f, 1f, 1f, fade);
            }
            else
            {
                _pickaxe.enabled = false;
            }

            if (!_shakeFired && t >= _shakeDelay)
            {
                _shakeFired = true;
                if (_shaker != null)
                    _shaker.Shake(_shakeAmplitude, _shakeSeconds);
            }

            if (!showing && _shakeFired)
                enabled = false;
        }

        private void HideAll()
        {
            _pickaxe.enabled = false;
            for (var i = 0; i < _layers.Length; i++)
            {
                if (_layers[i].Renderer != null)
                    _layers[i].Renderer.enabled = false;
            }
        }

        [ContextMenu("Debug/Play At Board Centre")]
        private void PlayAtCentre()
        {
            if (Application.isPlaying)
                _ = PlayAsync(new GridPosition(3, 3));
        }

        [ContextMenu("Debug/Reset Layers To The Artist's Timeline")]
        private void ResetLayersToArtistTimeline()
        {
            // Values from the artist's note (about 1 second, all layers centred on the same point). Times are
            // converted to each layer's own 0..1 life; the thin ring starts 0.1 s later.
            var timeline = new[]
            {
                (Name: "Glow", Delay: 0f, Duration: 0.9f, Scale: Curve((0f, 0.6f), (1f, 1.3f)), Alpha: Curve((0f, 0.7f), (0.167f, 0.9f), (1f, 0f))),
                (Name: "Flash", Delay: 0f, Duration: 0.7f, Scale: Curve((0f, 0.3f), (0.214f, 1f), (1f, 1.3f)), Alpha: Curve((0f, 1f), (0.214f, 1f), (1f, 0f))),
                (Name: "Rays", Delay: 0f, Duration: 0.8f, Scale: Curve((0f, 0.4f), (1f, 1.25f)), Alpha: Curve((0f, 0f), (0.1875f, 1f), (1f, 0f))),
                (Name: "Shards", Delay: 0f, Duration: 0.9f, Scale: Curve((0f, 0.3f), (0.15f, 1.0f), (0.4f, 1.4f), (1f, 1.7f)), Alpha: Curve((0f, 1f), (0.333f, 1f), (1f, 0f))),
                (Name: "Ring", Delay: 0f, Duration: 0.9f, Scale: Curve((0f, 0.15f), (0.1f, 0.7f), (0.3f, 1.05f), (1f, 1.3f)), Alpha: Curve((0f, 0f), (0.111f, 1f), (1f, 0f))),
                (Name: "RingThin", Delay: 0.1f, Duration: 0.8f, Scale: Curve((0f, 0.2f), (0.12f, 0.7f), (0.35f, 1f), (1f, 1.15f)), Alpha: Curve((0f, 0f), (0.125f, 1f), (1f, 0f)))
            };

            for (var i = 0; i < _layers.Length && i < timeline.Length; i++)
            {
                var entry = timeline[i];
                _layers[i].Configure(entry.Name, _layers[i].Renderer, entry.Delay, entry.Duration, entry.Scale, entry.Alpha);
            }
        }

        // A curve through (time, value) points with straight lines between them.
        private static AnimationCurve Curve(params (float time, float value)[] points)
        {
            var keys = new Keyframe[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var slopeIn = i == 0 ? 0f : (points[i].value - points[i - 1].value) / (points[i].time - points[i - 1].time);
                var slopeOut = i == points.Length - 1 ? 0f : (points[i + 1].value - points[i].value) / (points[i + 1].time - points[i].time);
                keys[i] = new Keyframe(points[i].time, points[i].value, i == 0 ? slopeOut : slopeIn, slopeOut);
            }

            return new AnimationCurve(keys);
        }

        private void OnDrawGizmosSelected()
        {
            if (!_debugMode) return;

            // The ring's final width (cyan, like other effect areas) and where the hand holds the pickaxe.
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _stackSize * 0.81f * 1.3f * 0.5f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + new Vector3(_handOffset.x, _handOffset.y, 0f), 0.1f);
        }
    }
}

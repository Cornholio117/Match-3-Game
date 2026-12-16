using Game.Core.Board;
using Game.Runtime.Config;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// Draws the black hole of a shockwave gem that fires: the hole and its swirl open under the gems, spin while the gems
    /// are pulled in, and close with a flash and a ring. The gems themselves are moved by the board view. Holes are pooled
    /// sprites; with none showing this component is switched off.
    /// </summary>
    public sealed class BlackHoles : MonoBehaviour
    {
        private struct Hole
        {
            public SpriteRenderer Swirl;
            public SpriteRenderer Core;
            public SpriteRenderer Flash;
            public float Width;
            public float Start;
            public bool Active;
        }

        [Header("References")]
        [SerializeField] private SpecialGemSet _set;

        [Tooltip("Additive material, so the swirl and the flash add light to the board.")]
        [SerializeField] private Material _material;

        [Header("Drawing")]
        [Tooltip("Sorting order of the swirl (the hole is one above it). Above the grid and below the gems, so the gems fly over it.")]
        [SerializeField] private int _holeSortingOrder = -5;

        [Tooltip("Sorting order of the closing flash, above the gems.")]
        [SerializeField] private int _flashSortingOrder = 22;

        [Tooltip("Black holes that can show at the same time. A longer chain reaction reuses the oldest.")]
        [SerializeField, Min(1)] private int _poolSize = 8;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private Hole[] _holes;
        private int _next;

        private void Awake()
        {
            if (_set == null || _material == null || _set.SwirlFrames.Length == 0 || _set.HoleSprite == null || _set.HoleFlash == null)
            {
                GameLog.Error(nameof(BlackHoles), $"Missing special gem set, black hole sprites or material on {name}");
                enabled = false;
                return;
            }

            _holes = new Hole[_poolSize];
            for (var i = 0; i < _holes.Length; i++)
            {
                _holes[i].Swirl = CreateRenderer("Swirl", _holeSortingOrder, _material);
                _holes[i].Core = CreateRenderer("Hole", _holeSortingOrder + 1, null);
                _holes[i].Core.sprite = _set.HoleSprite;
                _holes[i].Flash = CreateRenderer("Flash", _flashSortingOrder, _material);
                _holes[i].Flash.sprite = _set.HoleFlash;
            }

            enabled = false;
        }

        private SpriteRenderer CreateRenderer(string childName, int sortingOrder, Material material)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var created = child.AddComponent<SpriteRenderer>();
            if (material != null)
                created.sharedMaterial = material;
            created.sortingOrder = sortingOrder;
            created.enabled = false;
            return created;
        }

        /// <summary>Schedules a black hole that opens at center at startTime (Time.time).</summary>
        public void Play(Vector3 center, bool wholeBoard, float startTime)
        {
            if (_holes == null)
                return;

            ref var hole = ref _holes[_next];
            _next = (_next + 1) % _holes.Length;
            hole.Width = wholeBoard ? _set.HoleBoardWidth : _set.HoleWidth;
            hole.Start = startTime;
            hole.Active = true;
            hole.Swirl.transform.position = center;
            hole.Core.transform.position = center;
            hole.Flash.transform.position = center;
            Hide(ref hole);
            enabled = true;

            if (_debugMode)
                GameLog.Info(nameof(BlackHoles), $"Black hole at {center} opens in {startTime - Time.time:F2}s");
        }

        /// <summary>Drops every black hole at once (the board is being rebuilt).</summary>
        public void CancelAll()
        {
            if (_holes == null)
                return;

            for (var i = 0; i < _holes.Length; i++)
            {
                _holes[i].Active = false;
                Hide(ref _holes[i]);
            }

            enabled = false;
        }

        private static void Hide(ref Hole hole)
        {
            hole.Swirl.enabled = false;
            hole.Core.enabled = false;
            hole.Flash.enabled = false;
        }

        private void Update()
        {
            var now = Time.time;
            var length = _set.ShockwaveTiming.Length;
            var closeStart = length - _set.HoleCloseSeconds - _set.HoleFlashSeconds * 0.6f;
            var closeEnd = closeStart + _set.HoleCloseSeconds;
            var flashStart = length - _set.HoleFlashSeconds;
            var frames = _set.SwirlFrames;
            var any = false;

            for (var i = 0; i < _holes.Length; i++)
            {
                ref var hole = ref _holes[i];
                if (!hole.Active)
                    continue;

                var t = now - hole.Start;
                if (t >= length)
                {
                    hole.Active = false;
                    Hide(ref hole);
                    continue;
                }

                any = true;
                if (t < 0f)
                    continue;

                var size = Size(t, closeStart, closeEnd);
                var open = size > 0.001f;
                hole.Swirl.enabled = open;
                hole.Core.enabled = open;
                if (open)
                {
                    var sprite = frames[(int)(t * _set.SwirlFramesPerSecond) % frames.Length];
                    hole.Swirl.sprite = sprite;
                    SetWidth(hole.Swirl, hole.Width * size);
                    SetWidth(hole.Core, hole.Width * size);
                }

                var flash = (t - flashStart) / _set.HoleFlashSeconds;
                hole.Flash.enabled = flash >= 0f;
                if (flash >= 0f)
                {
                    var spread = BoardMotion.EaseOutQuad(flash);
                    var color = _set.HoleFlashColor;
                    color.a *= 1f - flash * flash;
                    hole.Flash.color = color;
                    SetWidth(hole.Flash, hole.Width * Mathf.Lerp(0.25f, 0.95f, spread));
                }
            }

            if (!any)
                enabled = false;
        }

        // Opens from nothing to a little too big and settles; closes to 70% first and then collapses.
        private float Size(float t, float closeStart, float closeEnd)
        {
            var openSeconds = _set.HoleOpenSeconds;
            if (t < openSeconds)
            {
                var p = t / openSeconds;
                return p < 0.75f
                    ? 1.1f * BoardMotion.EaseOutQuad(p / 0.75f)
                    : Mathf.Lerp(1.1f, 1f, BoardMotion.EaseInOutSine((p - 0.75f) / 0.25f));
            }

            if (t < closeStart)
                return 1f;

            if (t >= closeEnd)
                return 0f;

            var c = (t - closeStart) / (closeEnd - closeStart);
            return c < 0.5f
                ? Mathf.Lerp(1f, 0.7f, BoardMotion.EaseInOutSine(c * 2f))
                : Mathf.Lerp(0.7f, 0f, BoardMotion.EaseInQuad(c * 2f - 1f));
        }

        private static void SetWidth(SpriteRenderer renderer, float width)
        {
            var scale = width / renderer.sprite.bounds.size.x;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

using Game.Core.Board;
using Game.Runtime.Board;
using Game.Runtime.Config;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// Draws the beams of laser gems that fire. At its ignition time the capsule switches to its empty case, then the
    /// beam grows out of it in both directions at the speed the timeline breaks gems, stops at the board's edges and
    /// fades. The beams are a small pool of sprites; with none showing this component is switched off.
    /// </summary>
    public sealed class LaserBeams : MonoBehaviour
    {
        private struct Beam
        {
            public SpriteRenderer Renderer;
            public PieceView Piece;
            public PieceKind Kind;
            public Vector3 Center;
            public float Back;
            public float Forward;
            public float Start;
            public bool Active;
            public bool Opened;
        }

        [Header("References")]
        [SerializeField] private SpecialGemSet _set;

        [Tooltip("Additive material, so the beam adds light to the board.")]
        [SerializeField] private Material _material;

        [Header("Drawing")]
        [Tooltip("Above the gems and the dust, below the floating points.")]
        [SerializeField] private int _sortingOrder = 22;

        [Tooltip("Beams that can show at the same time. A long chain reaction with more reuses the oldest.")]
        [SerializeField, Min(1)] private int _poolSize = 16;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private Beam[] _beams;
        private int _next;

        private void Awake()
        {
            if (_set == null || _material == null)
            {
                GameLog.Error(nameof(LaserBeams), $"Missing special gem set or material on {name}");
                enabled = false;
                return;
            }

            _beams = new Beam[_poolSize];
            for (var i = 0; i < _beams.Length; i++)
            {
                var child = new GameObject("Beam");
                child.transform.SetParent(transform, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = _set.LaserBeam;
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.sharedMaterial = _material;
                renderer.sortingOrder = _sortingOrder;
                renderer.enabled = false;
                _beams[i].Renderer = renderer;
            }

            enabled = false;
        }

        /// <summary>
        /// Schedules the beam of a laser gem that ignites at startTime (Time.time). back and forward are how far the beam
        /// can reach from the gem, in cells: left and right for a horizontal laser, down and up for a vertical one.
        /// </summary>
        public void Play(PieceView piece, PieceKind kind, Vector3 center, float back, float forward, float startTime)
        {
            if (_beams == null)
                return;

            var index = _next;
            _next = (_next + 1) % _beams.Length;

            ref var beam = ref _beams[index];
            beam.Piece = piece;
            beam.Kind = kind;
            beam.Center = center;
            beam.Back = back;
            beam.Forward = forward;
            beam.Start = startTime;
            beam.Active = true;
            beam.Opened = false;
            beam.Renderer.enabled = false;
            beam.Renderer.transform.localRotation =
                Quaternion.Euler(0f, 0f, kind == PieceKind.LineVertical ? 90f : 0f);
            enabled = true;

            if (_debugMode)
                GameLog.Info(nameof(LaserBeams), $"{kind} at {center} ignites in {startTime - Time.time:F2}s");
        }

        /// <summary>Drops every beam at once (the board is being rebuilt).</summary>
        public void CancelAll()
        {
            if (_beams == null)
                return;

            for (var i = 0; i < _beams.Length; i++)
            {
                _beams[i].Active = false;
                _beams[i].Piece = null;
                _beams[i].Renderer.enabled = false;
            }

            enabled = false;
        }

        private void Update()
        {
            var now = Time.time;
            var timing = _set.LaserTiming;
            var any = false;

            for (var i = 0; i < _beams.Length; i++)
            {
                ref var beam = ref _beams[i];
                if (!beam.Active)
                    continue;

                var t = now - beam.Start;
                if (t >= timing.Length)
                {
                    beam.Active = false;
                    beam.Piece = null;
                    beam.Renderer.enabled = false;
                    continue;
                }

                any = true;
                if (t < 0f)
                    continue;

                if (!beam.Opened)
                {
                    beam.Opened = true;
                    if (beam.Piece != null && beam.Piece.Kind == beam.Kind)
                        beam.Piece.ShowFiring(_set.GetFiringOverlay(beam.Kind));
                }

                if (t < timing.Windup)
                    continue;

                // The tip is where the timeline says a gem breaks: one cell further every SecondsPerCell.
                var reached = timing.SecondsPerCell > 0f ? (t - timing.Windup) / timing.SecondsPerCell : float.MaxValue;
                var tip = reached + 0.5f;
                var back = Mathf.Min(beam.Back, tip);
                var forward = Mathf.Min(beam.Forward, tip);

                var fade = Mathf.Clamp01((timing.Length - t) / _set.LaserFadeSeconds);
                var axis = beam.Kind == PieceKind.LineVertical ? Vector3.up : Vector3.right;
                var renderer = beam.Renderer;
                renderer.enabled = true;
                renderer.transform.position = beam.Center + axis * ((forward - back) * 0.5f);
                renderer.size = new Vector2(back + forward, _set.LaserThickness * Mathf.Lerp(0.35f, 1f, fade));
                renderer.color = new Color(1f, 1f, 1f, fade);
            }

            if (!any)
                enabled = false;
        }
    }
}

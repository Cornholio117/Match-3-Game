using System.Collections.Generic;
using Game.Core.Board;
using Game.Runtime.Board;
using Game.Runtime.Config;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// Plays the idle animations of every special gem on the board from one place, instead of a script on each of the 64
    /// gems: a pulsing laser, the X's flickering bolts, the black hole's spinning core. Gems register when they become
    /// special and unregister when they stop; the extra parts (bolts, core, lightning) come from a small pool and ride
    /// on the gem. With no special gem on the board this object is switched off and costs nothing.
    /// </summary>
    public sealed class SpecialGemAnimator : MonoBehaviour
    {
        private struct Entry
        {
            public PieceView Piece;
            public PieceKind Kind;
            public SpecialGemFx Fx;
            public float Phase;
            public int Frame;
        }

        [Header("References")]
        [SerializeField] private SpecialGemSet _set;

        [Tooltip("The bolts, core and lightning that ride on an X gem or a black hole.")]
        [SerializeField] private SpecialGemFx _fxPrefab;

        [Header("Pool")]
        [Tooltip("Special gems that can be on the board at once without creating a new effect object.")]
        [SerializeField, Min(1)] private int _prewarmCount = 8;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private readonly List<Entry> _entries = new List<Entry>();
        private ObjectPool<SpecialGemFx> _pool;

        /// <summary>How many special gems are being animated.</summary>
        public int ActiveCount => _entries.Count;

        private void Awake()
        {
            if (_set == null || _fxPrefab == null)
            {
                GameLog.Error(nameof(SpecialGemAnimator), $"Missing special gem set or effect prefab on {name}");
                enabled = false;
                return;
            }

            _pool = new ObjectPool<SpecialGemFx>(
                createFunc: CreateFx,
                actionOnGet: fx => fx.gameObject.SetActive(true),
                actionOnRelease: ReleaseFx,
                actionOnDestroy: fx => Destroy(fx.gameObject),
                collectionCheck: Application.isEditor,
                defaultCapacity: _prewarmCount,
                maxSize: _prewarmCount * 4);

            var warm = new SpecialGemFx[_prewarmCount]; // one-time allocation at load, not per frame
            for (var i = 0; i < warm.Length; i++) warm[i] = _pool.Get();
            for (var i = 0; i < warm.Length; i++) _pool.Release(warm[i]);

            enabled = false;
        }

        /// <summary>A gem became special (or its kind changed): start animating it.</summary>
        public void Register(PieceView piece, PieceKind kind)
        {
            if (_pool == null)
                return;

            Unregister(piece);

            var entry = new Entry { Piece = piece, Kind = kind, Phase = Random.value * 10f, Frame = -1 };

            // The X gem is drawn a little bigger than the art (its bolts grow with it); the others as drawn.
            var scale = kind == PieceKind.Diagonal ? _set.XGemScale : 1f;
            piece.Overlay.transform.localScale = new Vector3(scale, scale, 1f);
            if (kind == PieceKind.Diagonal || kind == PieceKind.Shockwave)
            {
                entry.Fx = _pool.Get();
                entry.Fx.transform.SetParent(piece.transform, false);
                entry.Fx.transform.localPosition = Vector3.zero;
                entry.Fx.transform.localRotation = Quaternion.identity;
                entry.Fx.transform.localScale = new Vector3(scale, scale, 1f);
                entry.Fx.Begin(kind, _set, Time.time);
            }

            _entries.Add(entry);
            enabled = true;

            if (_debugMode)
                GameLog.Info(nameof(SpecialGemAnimator), $"{kind} registered, {_entries.Count} active");
        }

        /// <summary>A gem stopped being special (cleared, or turned normal): stop animating it and return its parts.</summary>
        public void Unregister(PieceView piece)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Piece != piece)
                    continue;

                if (_entries[i].Fx != null)
                    _pool.Release(_entries[i].Fx);

                piece.Overlay.transform.localScale = Vector3.one;

                var last = _entries.Count - 1;
                _entries[i] = _entries[last];
                _entries.RemoveAt(last);

                if (_entries.Count == 0)
                    enabled = false;

                return;
            }
        }

        private void Update()
        {
            var now = Time.time;
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                var spinTime = now + entry.Phase;

                switch (entry.Kind)
                {
                    case PieceKind.LineHorizontal:
                    case PieceKind.LineVertical:
                        var frames = entry.Kind == PieceKind.LineHorizontal ? _set.LaserHorizontal : _set.LaserVertical;
                        if (frames.Length == 0)
                            break;

                        var frame = SpecialGemMotion.PingPongFrame(spinTime, _set.PulseFramesPerSecond, frames.Length);
                        if (frame != entry.Frame)
                        {
                            entry.Piece.Overlay.sprite = frames[frame];
                            entry.Frame = frame;
                            _entries[i] = entry;
                        }

                        break;

                    case PieceKind.Diagonal:
                        entry.Fx.TickXGem(_set, now);
                        break;

                    case PieceKind.Shockwave:
                        entry.Fx.TickBlackHole(_set, now, spinTime);
                        break;
                }
            }
        }

        private SpecialGemFx CreateFx()
        {
            var fx = Instantiate(_fxPrefab, transform);
            fx.gameObject.SetActive(false);
            return fx;
        }

        private void ReleaseFx(SpecialGemFx fx)
        {
            fx.End();
            fx.transform.SetParent(transform, false);
            fx.gameObject.SetActive(false);
        }

        [ContextMenu("Debug/Log Active Gems")]
        private void LogActive()
        {
            GameLog.Info(nameof(SpecialGemAnimator), $"{_entries.Count} special gems animating");
        }
    }
}

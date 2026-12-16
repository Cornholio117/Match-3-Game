using Game.Core.Board;
using Game.Runtime.Board;
using Game.Runtime.Config;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// Throws the pieces of a gem that breaks: shards cut from its own art that fly out, spin and fall, plus a few glints.
    /// All pieces are pooled sprites moved by this one Update, which is switched off while nothing is flying.
    /// </summary>
    public sealed class GemDebris : MonoBehaviour
    {
        private struct Particle
        {
            public SpriteRenderer Renderer;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Gravity;
            public float Angle;
            public float Spin;
            public float Scale;
            public float Start;
            public float Life;
            public Color Color;
            public bool IsGlint;
        }

        [Header("References")]
        [SerializeField] private BoardView _boardView;
        [SerializeField] private GemDebrisSet _set;

        [Tooltip("Additive material for glints and glowing pieces, so they add light.")]
        [SerializeField] private Material _glintMaterial;

        [Header("Drawing")]
        [Tooltip("Above the gems, below the special gems' effects.")]
        [SerializeField] private int _sortingOrder = 15;

        [Tooltip("Pieces that can fly at the same time. A full board breaking at once can ask for more; beyond the limit no new pieces appear.")]
        [SerializeField, Min(16)] private int _poolSize = 640;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        // The first _count entries are flying; the rest are free.
        private Particle[] _particles;
        private int _count;
        private Material _shardMaterial;

        private void Awake()
        {
            if (_boardView == null || _set == null || _glintMaterial == null)
            {
                GameLog.Error(nameof(GemDebris), $"Missing board view, debris set or glint material on {name}");
                enabled = false;
                return;
            }

            _particles = new Particle[_poolSize];
            for (var i = 0; i < _particles.Length; i++)
            {
                var child = new GameObject("Debris");
                child.transform.SetParent(transform, false);
                var created = child.AddComponent<SpriteRenderer>();
                created.enabled = false;
                _particles[i].Renderer = created;
            }

            _shardMaterial = _particles[0].Renderer.sharedMaterial;

            // Subscribed for the whole lifetime, not in OnEnable: this component switches itself off between breaks.
            _boardView.GemBroke += HandleGemBroke;
            _boardView.Rebuilt += HandleRebuilt;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_boardView == null)
                return;

            _boardView.GemBroke -= HandleGemBroke;
            _boardView.Rebuilt -= HandleRebuilt;
        }

        private void HandleRebuilt()
        {
            for (var i = 0; i < _count; i++)
                _particles[i].Renderer.enabled = false;

            _count = 0;
            enabled = false;
        }

        private void HandleGemBroke(GridPosition cell, PieceColor color, BreakHit hit)
        {
            var entry = _set.Find(color);
            if (entry == null)
                return;

            var center = _boardView.CellToWorld(cell);
            var cellSize = (_boardView.CellToWorld(1f, 0f) - _boardView.CellToWorld(0f, 0f)).magnitude;
            var now = Time.time;

            var byEffect = hit != BreakHit.Match;
            Throw(entry.Shards, hit, center, cellSize, now);
            Throw(entry.Bits, hit, center, cellSize, now);

            if (hit == BreakHit.Lightning && _set.LightningFlash != null && _count < _particles.Length)
            {
                // A flash is a glint without the sparkle shape: it swells and dies in place.
                ref var p = ref _particles[_count++];
                p.Position = center;
                p.Velocity = Vector3.zero;
                p.Gravity = 0f;
                p.Angle = 0f;
                p.Spin = 0f;
                p.Scale = _set.LightningFlashSize * cellSize / _set.LightningFlash.bounds.size.x;
                p.Start = now;
                p.Life = _set.LightningFlashSeconds;
                p.Color = _set.LightningFlashColor;
                p.IsGlint = true;
                Show(ref p, _set.LightningFlash, _glintMaterial, _sortingOrder + 1);
            }

            if (entry.Glint != null)
            {
                var glints = byEffect ? entry.GlintsOnHit : entry.GlintsOnMatch;
                for (var n = 0; n < glints && _count < _particles.Length; n++)
                {
                    ref var p = ref _particles[_count++];
                    p.Position = center + (Vector3)(Random.insideUnitCircle * (0.38f * cellSize));
                    p.Velocity = Vector3.zero;
                    p.Gravity = 0f;
                    p.Angle = Random.Range(-20f, 20f);
                    p.Spin = 90f;
                    p.Scale = entry.GlintSize * cellSize * Random.Range(0.7f, 1f) / entry.Glint.bounds.size.x;
                    p.Start = now + n * 0.06f;
                    p.Life = entry.GlintSeconds;
                    p.Color = entry.GlintColor;
                    p.IsGlint = true;
                    Show(ref p, entry.Glint, _glintMaterial, _sortingOrder + 1);
                }
            }

            enabled = _count > 0;

            if (_debugMode)
                GameLog.Info(nameof(GemDebris), $"{color} broke at {cell}, {_count} pieces flying");
        }

        private void Throw(GemDebrisSet.Layer layer, BreakHit hit, Vector3 center, float cellSize, float now)
        {
            var pieces = layer.Pieces;
            if (pieces.Length == 0)
                return;

            var wanted = hit == BreakHit.Match ? layer.OnMatch : layer.OnHit;
            var spread = _set.GetSpread(hit);
            var push = _set.PickaxePush;
            var boost = hit == BreakHit.Lightning ? _set.LightningSpeed : 1f;
            var first = Random.Range(0, pieces.Length);
            for (var n = 0; n < wanted && _count < _particles.Length; n++)
            {
                // With fewer pieces than shapes, take shapes from all round the gem rather than neighbours.
                var step = wanted < pieces.Length ? n * pieces.Length / wanted : n;
                var piece = pieces[(first + step) % pieces.Length];
                DebrisMotion.Aim(hit, piece.Offset.x, piece.Offset.y, push.x, push.y, spread, Random.Range(-1f, 1f), out var aimX, out var aimY);
                var velocity = new Vector2(aimX, aimY) * (Random.Range(layer.Speed.x, layer.Speed.y) * boost);
                velocity.y += layer.Lift;

                ref var p = ref _particles[_count++];
                p.Position = center + (Vector3)(piece.Offset * cellSize);
                p.Velocity = velocity * cellSize;
                p.Gravity = layer.Gravity * cellSize;
                p.Angle = 0f;
                p.Spin = Random.Range(layer.Spin.x, layer.Spin.y) * (Random.value < 0.5f ? -1f : 1f);
                p.Scale = layer.Size * cellSize;
                p.Start = now + layer.Delay;
                p.Life = Random.Range(layer.Life.x, layer.Life.y);
                p.Color = layer.Tint;
                p.IsGlint = false;
                Show(ref p, piece.Sprite, layer.Glow ? _glintMaterial : _shardMaterial, layer.Glow ? _sortingOrder + 1 : _sortingOrder);
            }
        }

        private static void Show(ref Particle p, Sprite sprite, Material material, int sortingOrder)
        {
            var renderer = p.Renderer;
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.color = p.Color;
            renderer.transform.position = p.Position;
            renderer.transform.localScale = p.IsGlint || p.Start > Time.time ? Vector3.zero : new Vector3(p.Scale, p.Scale, 1f);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
            renderer.enabled = true;
        }

        private void Update()
        {
            var now = Time.time;
            var delta = Time.deltaTime;

            for (var i = _count - 1; i >= 0; i--)
            {
                ref var p = ref _particles[i];
                var age = now - p.Start;
                if (age < 0f)
                    continue;

                var t = age / p.Life;
                if (t >= 1f)
                {
                    // Swap the finished piece with the last flying one, so its renderer goes back to the free end.
                    p.Renderer.enabled = false;
                    _count--;
                    (_particles[i], _particles[_count]) = (_particles[_count], _particles[i]);
                    continue;
                }

                p.Velocity.y -= p.Gravity * delta;
                p.Position += p.Velocity * delta;
                p.Angle += p.Spin * delta;

                float scale;
                var color = p.Color;
                if (p.IsGlint)
                {
                    scale = p.Scale * Mathf.Sin(t * Mathf.PI);
                }
                else
                {
                    // Full size for most of the flight, then shrinks and fades together.
                    var left = Mathf.Clamp01((1f - t) / 0.35f);
                    scale = p.Scale * Mathf.Lerp(0.45f, 1f, left);
                    color.a *= left;
                }

                var renderer = p.Renderer;
                renderer.color = color;
                var body = renderer.transform;
                body.position = p.Position;
                body.localScale = new Vector3(scale, scale, 1f);
                body.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
            }

            if (_count == 0)
                enabled = false;
        }
    }
}

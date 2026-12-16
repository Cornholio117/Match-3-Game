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

        [Tooltip("Additive material for the glints, so they add light.")]
        [SerializeField] private Material _glintMaterial;

        [Header("Drawing")]
        [Tooltip("Above the gems, below the special gems' effects.")]
        [SerializeField] private int _sortingOrder = 15;

        [Tooltip("Pieces that can fly at the same time. A full board breaking into six pieces each is 384; beyond the limit no new pieces appear.")]
        [SerializeField, Min(16)] private int _poolSize = 448;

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

        private void HandleGemBroke(GridPosition cell, PieceColor color, bool byEffect)
        {
            var entry = _set.Find(color);
            if (entry == null)
                return;

            var center = _boardView.CellToWorld(cell);
            var cellSize = (_boardView.CellToWorld(1f, 0f) - _boardView.CellToWorld(0f, 0f)).magnitude;
            var now = Time.time;

            var shards = entry.Shards;
            var wanted = shards.Length == 0 ? 0 : byEffect ? entry.ShardsOnHit : entry.ShardsOnMatch;
            var first = shards.Length == 0 ? 0 : Random.Range(0, shards.Length);
            for (var n = 0; n < wanted && _count < _particles.Length; n++)
            {
                // With fewer pieces than shapes, take shapes from all round the gem rather than neighbours.
                var step = wanted < shards.Length ? n * shards.Length / wanted : n;
                var shard = shards[(first + step) % shards.Length];
                var outward = shard.Offset.sqrMagnitude > 0.0001f ? shard.Offset.normalized : Random.insideUnitCircle.normalized;
                var direction = (outward + Random.insideUnitCircle * 0.45f).normalized;
                var velocity = direction * Random.Range(entry.Speed.x, entry.Speed.y);
                velocity.y += entry.Lift;

                ref var p = ref _particles[_count++];
                p.Position = center + (Vector3)(shard.Offset * cellSize);
                p.Velocity = velocity * cellSize;
                p.Gravity = entry.Gravity * cellSize;
                p.Angle = 0f;
                p.Spin = Random.Range(entry.Spin.x, entry.Spin.y) * (Random.value < 0.5f ? -1f : 1f);
                p.Scale = entry.Size * cellSize;
                p.Start = now;
                p.Life = Random.Range(entry.Life.x, entry.Life.y);
                p.Color = Color.white;
                p.IsGlint = false;
                Show(ref p, shard.Sprite, _shardMaterial, _sortingOrder);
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

        private static void Show(ref Particle p, Sprite sprite, Material material, int sortingOrder)
        {
            var renderer = p.Renderer;
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.color = p.Color;
            renderer.transform.position = p.Position;
            renderer.transform.localScale = p.IsGlint ? Vector3.zero : new Vector3(p.Scale, p.Scale, 1f);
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

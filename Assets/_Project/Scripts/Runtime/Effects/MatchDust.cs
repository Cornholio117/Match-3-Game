using System.Collections.Generic;
using Game.Core.Board;
using Game.Runtime.Board;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// A puff of rock dust over every match. One particle system serves the whole board: when a wave starts clearing,
    /// each block of cleared gems (MatchAreas) gets a burst, with the emitter moved onto it and stretched to its size,
    /// so a row of three gives a long thin puff and a big cascade a big one. No Update and no garbage per match.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class MatchDust : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BoardView _boardView;

        [Header("Amount")]
        [Tooltip("Dust particles emitted for each cleared gem.")]
        [SerializeField, Min(0)] private int _particlesPerGem = 6;

        [Tooltip("Extra size of the emitter around a match, in cells, so the dust also covers the gems' edges.")]
        [SerializeField, Min(0f)] private float _padding = 0.15f;

        [Header("Colour")]
        [Tooltip("The dust's own colour: crushed rock.")]
        [SerializeField] private Color _rockDust = new Color(0.72f, 0.66f, 0.6f, 1f);

        [Tooltip("How far the dust takes on the colour of the gems that broke (0 = plain rock dust, 1 = the gem colour).")]
        [SerializeField, Range(0f, 1f)] private float _gemTint = 0.55f;

        [Tooltip("Gem colours, in PieceColor order: None, Green, Blue, Red, Purple, Yellow, White, Pink.")]
        [SerializeField] private Color[] _gemColors =
        {
            Color.white,
            new Color(0.15f, 0.9f, 0.25f), new Color(0.3f, 0.75f, 1f), new Color(1f, 0.25f, 0.1f),
            new Color(0.6f, 0.2f, 1f), new Color(1f, 0.8f, 0.1f), new Color(0.92f, 0.92f, 0.95f), new Color(1f, 0.35f, 0.7f)
        };

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private readonly MatchAreas _finder = new MatchAreas();
        private readonly List<MatchArea> _areas = new List<MatchArea>();
        private ParticleSystem _particles;

        private void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            if (_boardView == null)
            {
                GameLog.Error(nameof(MatchDust), $"Missing BoardView on {name}");
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_boardView == null)
                return;

            _boardView.WavePlayed += HandleWavePlayed;
            _boardView.GemBroke += HandleGemBroke;
        }

        private void OnDisable()
        {
            if (_boardView == null)
                return;

            _boardView.WavePlayed -= HandleWavePlayed;
            _boardView.GemBroke -= HandleGemBroke;
        }

        // A gem broken by a special gem's effect gets its own puff, at the moment it breaks. Matched gems are already
        // covered by their match's puff.
        private void HandleGemBroke(GridPosition cell, PieceColor color, BreakHit hit)
        {
            if (hit == BreakHit.Match || hit == BreakHit.Pickaxe)
                return;

            Burst(new MatchArea(cell.X, cell.Y, cell.X, cell.Y, 1, color));
        }

        private void HandleWavePlayed(BoardWave wave)
        {
            var count = _finder.Find(wave, _areas);
            for (var i = 0; i < count; i++)
            {
                var area = _areas[i];
                Burst(area);

                if (_debugMode)
                    GameLog.Info(nameof(MatchDust), $"wave {wave.Number}: {area.Width}x{area.Height} at ({area.CenterX}, {area.CenterY}), {area.CellCount} gems");
            }
        }

        // Moves and stretches the emitter onto an area, then bursts; the next area moves it again.
        private void Burst(MatchArea area)
        {
            var origin = _boardView.CellToWorld(0f, 0f);
            var cellSize = (_boardView.CellToWorld(1f, 0f) - origin).magnitude;
            var shape = _particles.shape;
            shape.position = transform.InverseTransformPoint(_boardView.CellToWorld(area.CenterX, area.CenterY));
            shape.scale = new Vector3((area.Width + _padding * 2f) * cellSize, (area.Height + _padding * 2f) * cellSize, 1f);

            var emit = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = true,
                startColor = GetDustColor(area.MainColor)
            };
            _particles.Emit(emit, area.CellCount * _particlesPerGem);
        }

        private Color GetDustColor(PieceColor color)
        {
            var index = (int)color;
            var gem = index < _gemColors.Length ? _gemColors[index] : Color.white;
            return Color.Lerp(_rockDust, gem, _gemTint);
        }

        private void OnDrawGizmos()
        {
            if (!_debugMode || _particles == null) return;

            // The emitter box as last used.
            var shape = _particles.shape;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.TransformPoint(shape.position), shape.scale);
        }
    }
}

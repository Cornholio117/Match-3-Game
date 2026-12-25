using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Haptics;
using Game.Runtime.Board;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>Vibrates the phone when special gems go off and when the pickaxe hits (see HapticRules).</summary>
    public sealed class HapticsFeedback : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Bootstrap _bootstrap;
        [SerializeField] private BoardController _board;
        [SerializeField] private BoardView _boardView;

        [Header("Line gem (match of 4)")]
        [Tooltip("Length of the tap in milliseconds.")]
        [SerializeField, Range(1, 500)] private int _lineMilliseconds = 80;
        [SerializeField, Range(1, HapticPattern.MaxAmplitude)] private int _lineAmplitude = 80;

        [Header("Diagonal gem")]
        [SerializeField, Range(1, 500)] private int _diagonalMilliseconds = 130;
        [SerializeField, Range(1, HapticPattern.MaxAmplitude)] private int _diagonalAmplitude = 95;

        [Header("5-match gem (fades out)")]
        [SerializeField, Range(3, 500)] private int _shockwaveMilliseconds = 250;
        [SerializeField, Range(3, HapticPattern.MaxAmplitude)] private int _shockwaveAmplitude = 110;

        [Header("Pickaxe hit")]
        [SerializeField, Range(1, 500)] private int _pickaxeMilliseconds = 80;
        [SerializeField, Range(1, HapticPattern.MaxAmplitude)] private int _pickaxeAmplitude = 110;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        // True from the pickaxe's hit until its wave has started, so a gem it sets off keeps the hit in front.
        private bool _pickaxeHit;

        private readonly List<HapticHit> _hits = new List<HapticHit>();

        private HapticTuning Tuning => new HapticTuning(
            new HapticTap(_lineMilliseconds, _lineAmplitude),
            new HapticTap(_diagonalMilliseconds, _diagonalAmplitude),
            new HapticTap(_shockwaveMilliseconds, _shockwaveAmplitude),
            new HapticTap(_pickaxeMilliseconds, _pickaxeAmplitude));

        private void Awake()
        {
            if (_bootstrap == null || _board == null || _boardView == null)
            {
                GameLog.Error(nameof(HapticsFeedback), $"Missing Bootstrap, BoardController or BoardView on {name}");
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_board == null || _boardView == null)
                return;

            _board.TurnStarted += HandleTurnStarted;
            _boardView.SpecialFired += HandleSpecialFired;
            _boardView.WavePlayed += HandleWavePlayed;
        }

        private void OnDisable()
        {
            if (_board == null || _boardView == null)
                return;

            _board.TurnStarted -= HandleTurnStarted;
            _boardView.SpecialFired -= HandleSpecialFired;
            _boardView.WavePlayed -= HandleWavePlayed;
        }

        // A hammer turn (it uses no move) starts at the moment the pickaxe hits.
        private void HandleTurnStarted(bool usesMove)
        {
            _pickaxeHit = !usesMove;
            if (_pickaxeHit)
                Play(HapticRules.Pickaxe(Tuning));
        }

        // Gems announce themselves one by one; the wave that follows plays them all as one timed buzz.
        private void HandleSpecialFired(PieceKind kind, float secondsUntilBlast) => _hits.Add(new HapticHit(kind, secondsUntilBlast));

        private void HandleWavePlayed(BoardWave wave)
        {
            if (_hits.Count > 0)
                Play(HapticRules.Chain(_hits, _pickaxeHit, Tuning));

            _hits.Clear();
            _pickaxeHit = false;
        }

        private void Play(HapticPattern pattern)
        {
            if (pattern == null || _bootstrap == null)
                return;

            _bootstrap.Haptics.Play(pattern);

            if (_debugMode)
                GameLog.Info(nameof(HapticsFeedback), $"{pattern.TotalMilliseconds} ms in all, peak {Mathf.Max(pattern.Amplitudes)}");
        }

        [ContextMenu("Debug/Play pickaxe buzz")]
        private void DebugPlayPickaxe() => Play(HapticRules.Pickaxe(Tuning));
    }
}

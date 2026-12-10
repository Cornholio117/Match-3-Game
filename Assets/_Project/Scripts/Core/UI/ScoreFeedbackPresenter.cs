using System;
using Game.Core.Board;
using Game.Core.Level;

namespace Game.Core.UI
{
    /// <summary>What the presenter needs to show a wave's points where its match happened.</summary>
    public interface IFloatingScoreView
    {
        /// <summary>Shows "+points" at a board position in cell units (x across, y up; fractions are between cells).</summary>
        void Show(int points, float cellX, float cellY);
    }

    /// <summary>
    /// Lets the HUD follow a turn while it plays: moves drop as soon as a swap is accepted, and the score and the goal
    /// go up with each wave, with a floating "+N" at the match. These are a preview: LevelProgress counts the turn
    /// when it ends, and EndTurn then shows its real values, which match the preview.
    /// </summary>
    public sealed class ScoreFeedbackPresenter
    {
        private readonly LevelProgress _progress;
        private readonly ScoreRules _rules;
        private readonly IHudView _hud;
        private readonly IFloatingScoreView _floating;
        private int _pendingMoves;
        private int _pendingScore;
        private int _pendingCollected;

        public ScoreFeedbackPresenter(LevelProgress progress, ScoreRules rules, IHudView hud, IFloatingScoreView floating)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _hud = hud ?? throw new ArgumentNullException(nameof(hud));
            _floating = floating ?? throw new ArgumentNullException(nameof(floating));
        }

        /// <summary>A turn started playing. A swap uses a move; the hammer does not.</summary>
        public void BeginTurn(bool usesMove)
        {
            _pendingMoves = usesMove ? 1 : 0;
            _pendingScore = 0;
            _pendingCollected = 0;
            _hud.ShowMoves(Math.Max(0, _progress.Moves.Remaining - _pendingMoves));
        }

        /// <summary>A wave started playing: add its points and gems to the preview and float its points.</summary>
        public void ShowWave(BoardWave wave)
        {
            var points = _rules.PointsForWave(wave);
            _pendingScore += points;
            _hud.ShowScore(_progress.Score + _pendingScore);

            if (_progress.GoalType == LevelGoalType.CollectColor)
                _pendingCollected += wave.CountCleared(_progress.GoalColor);

            ShowGoal(_progress.Score + _pendingScore, _progress.Collected + _pendingCollected);

            if (points > 0)
            {
                wave.GetCenter(out var x, out var y);
                _floating.Show(points, x, y);
            }
        }

        /// <summary>The turn has been counted by LevelProgress: show its real values and forget the preview.</summary>
        public void EndTurn()
        {
            _pendingMoves = 0;
            _pendingScore = 0;
            _pendingCollected = 0;
            _hud.ShowMoves(_progress.Moves.Remaining);
            _hud.ShowScore(_progress.Score);
            ShowGoal(_progress.Score, _progress.Collected);
        }

        private void ShowGoal(int score, int collected)
        {
            var current = _progress.GoalType == LevelGoalType.Score ? score : collected;
            _hud.ShowGoal(_progress.GoalType, _progress.GoalColor, current, _progress.GoalAmount);
        }
    }
}

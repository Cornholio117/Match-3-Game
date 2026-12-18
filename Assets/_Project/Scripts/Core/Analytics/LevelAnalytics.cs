using System;
using Game.Core.Level;
using Game.Core.Services;

namespace Game.Core.Analytics
{
    /// <summary>Reports one attempt at a level: that it started, and how it ended (won or failed).</summary>
    public sealed class LevelAnalytics
    {
        private readonly IAnalyticsService _analytics;
        private readonly LevelProgress _progress;
        private readonly int _levelNumber;
        private bool _enabled;
        private bool _lost;

        public LevelAnalytics(IAnalyticsService analytics, LevelProgress progress, int levelIndex)
        {
            _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));

            // Code counts levels from 0; a dashboard is read by people, who count from 1.
            _levelNumber = levelIndex + 1;
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _progress.StateChanged += HandleStateChanged;
            _analytics.LogEvent("level_start", new AnalyticsParameter("level", _levelNumber));
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _progress.StateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(LevelState state)
        {
            if (state == LevelState.InProgress)
            {
                // Only a lost level goes back to in progress: the player watched an ad and got more moves.
                if (_lost)
                {
                    _lost = false;
                    _analytics.LogEvent("level_revive",
                        new AnalyticsParameter("level", _levelNumber),
                        new AnalyticsParameter("score", _progress.Score),
                        new AnalyticsParameter("goal_progress", _progress.GoalProgress),
                        new AnalyticsParameter("goal", _progress.GoalAmount));
                }
            }
            else if (state == LevelState.Won)
            {
                _analytics.LogEvent("level_win",
                    new AnalyticsParameter("level", _levelNumber),
                    new AnalyticsParameter("score", _progress.Score),
                    new AnalyticsParameter("moves_left", _progress.Moves.Remaining),
                    new AnalyticsParameter("stars", StarRating.Calculate(_progress)));
            }
            else if (state == LevelState.Lost)
            {
                _lost = true;
                _analytics.LogEvent("level_fail",
                    new AnalyticsParameter("level", _levelNumber),
                    new AnalyticsParameter("score", _progress.Score),
                    new AnalyticsParameter("goal_type", _progress.GoalType == LevelGoalType.Score ? "score" : "collect"),
                    new AnalyticsParameter("goal_progress", _progress.GoalProgress),
                    new AnalyticsParameter("goal", _progress.GoalAmount));
            }
        }
    }
}

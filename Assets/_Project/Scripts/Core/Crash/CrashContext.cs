using System;
using Game.Core.Level;

namespace Game.Core.Crash
{
    /// <summary>
    /// Writes what the player is doing into the crash reporter: which level is being played, and short notes when it
    /// starts, is lost or is revived. A crash report then says what the player was doing just before it.
    /// </summary>
    public sealed class CrashContext
    {
        private readonly ICrashReporter _reporter;
        private readonly LevelProgress _progress;
        private readonly string _levelNumber;
        private bool _enabled;
        private bool _lost;

        public CrashContext(ICrashReporter reporter, LevelProgress progress, int levelIndex)
        {
            _reporter = reporter ?? throw new ArgumentNullException(nameof(reporter));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));

            // Code counts levels from 0; a report is read by people, who count from 1.
            _levelNumber = (levelIndex + 1).ToString();
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _progress.StateChanged += HandleStateChanged;
            _reporter.SetKey("level", _levelNumber);
            _reporter.Log("level " + _levelNumber + " started");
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
            switch (state)
            {
                case LevelState.Won:
                    _reporter.Log("level " + _levelNumber + " won");
                    break;
                case LevelState.Lost:
                    _lost = true;
                    _reporter.Log("level " + _levelNumber + " lost");
                    break;
                case LevelState.InProgress:
                    // Only a lost level goes back to in progress: the player watched an ad for extra moves.
                    if (_lost)
                    {
                        _lost = false;
                        _reporter.Log("level " + _levelNumber + " revived");
                    }

                    break;
            }
        }
    }
}

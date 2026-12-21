using System;
using System.Collections.Generic;
using Game.Core.Ads;
using Game.Core.Analytics;
using Game.Core.Crash;
using Game.Core.Board;
using Game.Core.Content;
using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.UI;
using Game.Runtime.Board;
using Game.Runtime.Config;
using Game.Runtime.Content;
using Game.Runtime.Effects;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Level
{
    /// <summary>
    /// Puts levels together in the scene and runs them one after another: it starts any level from the catalog,
    /// builds that level's progress, shows it on the HUD, opens the win or lose popup when the level ends, and counts
    /// each finished turn from the board. It remembers the player's stars. It is a composition point, so it holds no
    /// rules of its own. It starts no level by itself: the app flow calls StartLevel when the player picks one.
    /// </summary>
    public sealed class LevelSession : MonoBehaviour, ILevelFlow
    {
        [Header("References")]
        [SerializeField] private Bootstrap _bootstrap;
        [SerializeField] private BoardController _board;
        [SerializeField] private HudView _hud;
        [SerializeField] private PopupManager _popups;
        [SerializeField] private PausePopupView _pausePopup;
        [SerializeField] private EndPopupView _winPopup;
        [SerializeField] private EndPopupView _losePopup;

        [Tooltip("The \"Watch a video for extra moves\" button on the lose popup.")]
        [SerializeField] private ExtraMovesButtonView _extraMovesButton;

        [Tooltip("The hammer button on the HUD.")]
        [SerializeField] private HammerButtonView _hammerButton;

        [Tooltip("Draws the level's background behind the board.")]
        [SerializeField] private LevelBackgroundView _background;

        [Tooltip("Shows a wave's points where its match happened.")]
        [SerializeField] private FloatingScorePool _floatingScores;

        [Header("Levels")]
        [SerializeField] private LevelCatalog _catalog;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private PlayerProgress _player;
        private LevelProgress _progress;
        private int _levelIndex;
        private PausePopupPresenter _pausePresenter;
        private HudPresenter _hudPresenter;
        private LevelEndPresenter _levelEndPresenter;
        private EndPopupPresenter _winPresenter;
        private EndPopupPresenter _losePresenter;
        private HammerBooster _hammer;
        private HammerPresenter _hammerPresenter;
        private ScoreFeedbackPresenter _scoreFeedback;
        private LevelAnalytics _levelAnalytics;
        private CrashContext _crashContext;
        private ExtraMovesPresenter _extraMovesPresenter;
        private AssetSlot<Sprite> _backgroundSlot;
        private AssetSlot<LevelConfig> _levelSlot;
        private int _startTicket;

        /// <summary>Raised when a popup button asks to leave the level for the level select screen.</summary>
        public event Action LevelSelectRequested;

        /// <summary>The progress of the level being played; null until a level has started.</summary>
        public LevelProgress Progress => _progress;

        /// <summary>
        /// The stars the player has earned so far. Created on first use, so other objects can ask for it in their own
        /// Awake without depending on which object Unity wakes first.
        /// </summary>
        public PlayerProgress Player => _player ??= new PlayerProgress(_catalog.Count);

        /// <summary>Which level is being played, counting from 0.</summary>
        public int LevelIndex => _levelIndex;

        /// <summary>True when there is a next level and the player has unlocked it.</summary>
        public bool CanStartNextLevel => _progress != null && Player.HasNextLevel(_levelIndex) && Player.IsUnlocked(_levelIndex + 1);

        private void Awake()
        {
            if (_bootstrap == null || _board == null || _hud == null || _popups == null || _pausePopup == null || _winPopup == null || _losePopup == null || _hammerButton == null || _extraMovesButton == null || _background == null || _floatingScores == null
                || _catalog == null || _catalog.Count == 0)
            {
                GameLog.Error(nameof(LevelSession), $"Missing board, HUD, popup or level catalog reference on {name}");
                enabled = false;
                return;
            }

            _pausePresenter = new PausePopupPresenter(_pausePopup, _popups.Stack, this);
            _backgroundSlot = new AssetSlot<Sprite>(_bootstrap.SpriteLoader);
            _levelSlot = new AssetSlot<LevelConfig>(_bootstrap.LevelLoader);
        }

        private void OnEnable()
        {
            _board.TurnPlayed += HandleTurnPlayed;
            _board.HammerPlayed += HandleHammerPlayed;
            _board.TurnStarted += HandleTurnStarted;
            _board.WavePlayed += HandleWavePlayed;
            _backgroundSlot.Changed += HandleBackgroundChanged;
            _pausePresenter.Enable();
        }

        private void OnDisable()
        {
            _board.TurnPlayed -= HandleTurnPlayed;
            _board.HammerPlayed -= HandleHammerPlayed;
            _board.TurnStarted -= HandleTurnStarted;
            _board.WavePlayed -= HandleWavePlayed;
            _pausePresenter.Disable();
            DisablePresenters();

            // Emptied while still listening, so the view lets go of the sprite before it is released.
            LeaveLevel();
            _backgroundSlot.Changed -= HandleBackgroundChanged;
        }

        /// <summary>
        /// Starts a level from the catalog: its data is loaded (from memory, the download cache or the content server),
        /// then the board, progress and presenters are built. If the data cannot be loaded, the player is sent back
        /// to the level select screen.
        /// </summary>
        public void StartLevel(int index)
        {
            _ = StartLevelAsync(index);
        }

        private async Awaitable StartLevelAsync(int index)
        {
            // The ticket works like AssetSlot's: if another level is started, or the player leaves, while this one
            // is loading, this start is dropped when it wakes up.
            var ticket = ++_startTicket;

            DisablePresenters();

            // No turn may count while the next level is loading (the old board is still on screen for a moment).
            _progress = null;

            // A new level never starts with the last level's result popups still open (the buttons close them first,
            // but a restart from code or a back-navigation must be safe too).
            _popups.Stack.Close(PopupId.Win);
            _popups.Stack.Close(PopupId.Lose);

            _levelIndex = index;

            LevelConfig level;
            try
            {
                level = await _levelSlot.ShowAsync(_catalog.GetAddress(index));
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(LevelSession), exception.ToString());
                level = null;
            }

            if (ticket != _startTicket)
                return;

            if (level == null)
            {
                GameLog.Error(nameof(LevelSession), $"Level {index + 1} could not be loaded; back to level select.");
                OpenLevelSelect();
                return;
            }

            _board.StartLevel(level);
            _ = ShowBackgroundAsync(level.BackgroundAddress);
            BuildProgress(level);
            EnablePresenters();

            if (_debugMode)
                GameLog.Info(nameof(LevelSession), $"started level {index + 1} ({level.name})");
        }

        /// <summary>
        /// Releases what only a level needs (its background) and drops a level start that is still loading. The level
        /// data stays loaded: it is tiny, and the board keeps using it until the next level replaces it.
        /// </summary>
        public void LeaveLevel()
        {
            _startTicket++;
            _backgroundSlot?.Clear();
        }

        // The level is playable at once; the picture appears when it has loaded.
        private async Awaitable ShowBackgroundAsync(string address)
        {
            try
            {
                await _backgroundSlot.ShowAsync(address);
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(LevelSession), exception.ToString());
            }
        }

        private void HandleBackgroundChanged(Sprite sprite)
        {
            _background.SetSprite(sprite);

            if (_debugMode)
                GameLog.Info(nameof(LevelSession), $"background {(sprite != null ? sprite.name : "none")}");
        }

        /// <summary>Starts the current level over.</summary>
        public void Restart()
        {
            StartLevel(_levelIndex);
        }

        /// <summary>Starts the next level; does nothing when there is none or it is still locked.</summary>
        public void StartNextLevel()
        {
            if (CanStartNextLevel)
                StartLevel(_levelIndex + 1);
        }

        /// <summary>Asks the app to leave this level for the level select screen.</summary>
        public void OpenLevelSelect()
        {
            LevelSelectRequested?.Invoke();
        }

        private void BuildProgress(LevelConfig level)
        {
            var stack = _popups.Stack;

            // One set of rules for the real count and for the live preview, so they cannot disagree.
            var rules = new ScoreRules();
            // The moves are chosen once, here, when the level starts: a value arriving from the server later cannot change a level in play.
            var moves = _bootstrap.Tuning.MovesFor(_levelIndex, level.Moves);
            _progress = new LevelProgress(level.GoalType, level.GoalAmount, level.GoalColor, moves, rules);
            _levelAnalytics = new LevelAnalytics(_bootstrap.Analytics, _progress, _levelIndex);
            _crashContext = new CrashContext(_bootstrap.CrashReporter, _progress, _levelIndex);
            _scoreFeedback = new ScoreFeedbackPresenter(_progress, rules, _hud, _floatingScores);
            _hudPresenter = new HudPresenter(_progress, _hud);
            _levelEndPresenter = new LevelEndPresenter(_progress, stack, Player, _bootstrap.Wallet, new RewardCalculator(_bootstrap.Economy), _levelIndex);
            _winPresenter = new EndPopupPresenter(_winPopup, stack, PopupId.Win, _progress, _levelEndPresenter, this);
            _hammer = new HammerBooster(_bootstrap.Boosters, _progress, _bootstrap.Economy.HammersPerLevel);
            _hammerPresenter = new HammerPresenter(_hammer, _bootstrap.Boosters, _hammerButton);
            _losePresenter = new EndPopupPresenter(_losePopup, stack, PopupId.Lose, _progress, _levelEndPresenter, this);
            _extraMovesButton.ShowMoves(_bootstrap.ExtraMovesFromAd);
            _extraMovesPresenter = new ExtraMovesPresenter(new ExtraMovesOffer(_bootstrap.Ads, _progress, _bootstrap.ExtraMovesFromAd), _extraMovesButton, stack);
        }

        private void EnablePresenters()
        {
            _hudPresenter.Enable();
            _levelEndPresenter.Enable();
            _winPresenter.Enable();
            _losePresenter.Enable();
            _extraMovesPresenter.Enable();
            _hammer.Changed += HandleHammerChanged;
            _hammer.Enable();
            _hammerPresenter.Enable();
            _progress.StateChanged += HandleStateChanged;

            // The notes for the analytics and crash dashboards come last: what the player sees must never wait for them.
            _levelAnalytics.Enable();
            _crashContext.Enable();
        }

        // Safe to call before any level has started: there is nothing to disable yet.
        private void DisablePresenters()
        {
            if (_progress == null)
                return;

            _progress.StateChanged -= HandleStateChanged;
            _hammerPresenter.Disable();
            _hammer.Disable();
            _hammer.Changed -= HandleHammerChanged;
            _board.SetHammerArmed(false);
            _extraMovesPresenter.Disable();
            _losePresenter.Disable();
            _winPresenter.Disable();
            _levelEndPresenter.Disable();
            _hudPresenter.Disable();
            _levelAnalytics.Disable();
            _crashContext.Disable();
        }

        private void HandleTurnPlayed(List<BoardStep> steps)
        {
            if (_progress == null)
                return;

            _progress.ApplyTurn(steps);
            _scoreFeedback.EndTurn();

            if (_debugMode)
                GameLog.Info(nameof(LevelSession), $"score {_progress.Score}, moves {_progress.Moves.Remaining}, goal {_progress.GoalProgress}/{_progress.GoalAmount}");
        }

        // The board only needs to know whether a tap means "hammer this gem" or nothing.
        private void HandleHammerChanged()
        {
            _board.SetHammerArmed(_hammer.Armed);
        }

        // The hammer is spent first, then the turn is counted without using a move. Counting always happens, because
        // the board has already changed and the score must follow it.
        private void HandleHammerPlayed(List<BoardStep> steps)
        {
            if (_progress == null)
                return;

            _hammer.TryUse();
            _progress.ApplyTurn(steps, usesMove: false);
            _scoreFeedback.EndTurn();

            if (_debugMode)
                GameLog.Info(nameof(LevelSession), $"hammer used, score {_progress.Score}, hammers left {_bootstrap.Boosters.Hammers}");
        }

        // The HUD runs ahead of the model while a turn plays; the turn is counted when it ends.
        private void HandleTurnStarted(bool usesMove)
        {
            if (_progress != null)
                _scoreFeedback.BeginTurn(usesMove);
        }

        private void HandleWavePlayed(BoardWave wave)
        {
            if (_progress != null)
                _scoreFeedback.ShowWave(wave);
        }

        private void HandleStateChanged(LevelState state)
        {
            GameLog.Info(nameof(LevelSession), $"level {state}, total stars {Player.TotalStars}");
        }
    }
}

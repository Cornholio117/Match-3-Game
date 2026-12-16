using System;
using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Common;
using Game.Runtime.Config;
using Game.Runtime.Effects;
using UnityEngine;

namespace Game.Runtime.Board
{
    /// <summary>
    /// Connects input, the board game and the board view. It owns the busy flag: while the view is animating a turn,
    /// new swipes are ignored, so two turns can never overlap.
    /// </summary>
    public sealed class BoardController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BoardView _boardView;
        [SerializeField] private BoardInputHandler _input;

        [Tooltip("The pickaxe's swing and impact. Optional: without it the hammer clears at once, as before.")]
        [SerializeField] private PickaxeStrike _pickaxeStrike;

        [Header("Game")]
        [Tooltip("How far a shockwave gem reaches, in cells: 2 clears a 5x5 square, 1 a 3x3 square.")]
        [SerializeField, Range(1, 4)] private int _shockwaveRadius = 2;

        [Tooltip("Board seed. 0 means a different board every run, taken from the clock; the seed is logged so a board can be replayed.")]
        [SerializeField] private int _seed;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private readonly List<BoardStep> _steps = new List<BoardStep>();
        private BoardGame _game;
        private LevelConfig _level;
        private bool _isBusy;
        private bool _inputEnabled = true;
        private bool _hammerArmed;
        private int _introTicket;
        private readonly TapSelection _selection = new TapSelection();

        /// <summary>
        /// Switches swipes on or off. The app turns them off while a menu is showing, because the board is hidden
        /// then and a stray touch must not play a turn.
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
                ClearSelection();
        }

        /// <summary>
        /// Arms or disarms the hammer. While it is armed a tap on a gem plays a hammer turn, and swipes are ignored so a
        /// slip of the finger cannot play a move by mistake.
        /// </summary>
        public void SetHammerArmed(bool armed)
        {
            _hammerArmed = armed;
            if (armed)
                ClearSelection();
        }

        /// <summary>The level being played; null until StartLevel has been called.</summary>
        public LevelConfig Level => _level;

        /// <summary>
        /// Raised after an accepted swap has finished animating, with the steps of that turn. The list is reused for
        /// the next turn, so listeners must use it during the call and not keep it.
        /// </summary>
        public event Action<List<BoardStep>> TurnPlayed;

        /// <summary>Raised after a hammer turn has finished animating, with its steps (same reuse rule as TurnPlayed).</summary>
        public event Action<List<BoardStep>> HammerPlayed;

        /// <summary>Raised when an accepted turn starts playing: true for a swap (it uses a move), false for the hammer.</summary>
        public event Action<bool> TurnStarted;

        /// <summary>Raised when each wave of a turn starts playing (see BoardView.WavePlayed).</summary>
        public event Action<BoardWave> WavePlayed;

        private void Awake()
        {
            if (_boardView == null || _input == null)
            {
                GameLog.Error(nameof(BoardController), $"Missing board view or input on {name}");
                enabled = false;
            }
        }

        /// <summary>
        /// Starts a level with a fresh board: its size, colours and shockwave radius decide the board. Nothing is built
        /// until this is called, so the game decides when and which level. Call it between turns (from a button or at
        /// start-up), never while a turn is animating. It must not run before the board view's own Awake, so call it
        /// from Start or later.
        /// </summary>
        public void StartLevel(LevelConfig level)
        {
            if (level == null)
            {
                GameLog.Error(nameof(BoardController), $"StartLevel called with no level on {name}");
                return;
            }

            _level = level;
            StartNewGame();
        }

        private void StartNewGame()
        {
            var seed = _seed != 0 ? _seed : Environment.TickCount;
            _game = BoardGame.CreateFilled(_level.Width, _level.Height, _level.ColorCount, new SeededRandom(seed),
                shockwaveRadius: _shockwaveRadius);
            _selection.Clear();
            _boardView.Build(_game.Board);
            GameLog.Info(nameof(BoardController), $"New board, seed {seed}");
            _ = PlayIntroAsync();
        }

        // The gems fill the board with a sweep from the left; no move can be played until they have landed.
        private async Awaitable PlayIntroAsync()
        {
            var ticket = ++_introTicket;
            _isBusy = true;

            try
            {
                await _boardView.PlayIntroAsync();
            }
            catch (OperationCanceledException)
            {
                // The scene is being torn down mid-animation; nothing to do.
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(BoardController), exception.ToString());
            }
            finally
            {
                // A level started meanwhile has its own intro, which owns the flag now.
                if (ticket == _introTicket)
                    _isBusy = false;
            }
        }

        private void OnEnable()
        {
            _input.SwapRequested += HandleSwapRequested;
            _input.CellTapped += HandleCellTapped;
            _boardView.WavePlayed += HandleWavePlayed;
            _input.PressStarted += HandlePressStarted;
            _input.PressEnded += HandlePressEnded;
        }

        private void OnDisable()
        {
            _input.SwapRequested -= HandleSwapRequested;
            _input.CellTapped -= HandleCellTapped;
            _boardView.WavePlayed -= HandleWavePlayed;
            _input.PressStarted -= HandlePressStarted;
            _input.PressEnded -= HandlePressEnded;
        }

        private void HandleSwapRequested(GridPosition a, GridPosition b)
        {
            if (!_inputEnabled || _isBusy || _game == null || _hammerArmed)
                return;

            // A swipe off the edge of the board has no neighbour to swap with.
            if (!a.IsInside(_level.Width, _level.Height) || !b.IsInside(_level.Width, _level.Height))
                return;

            // A swipe replaces any tap selection.
            ClearSelection();
            _ = ResolveSwapAsync(a, b);
        }

        // Finger down: with nothing selected yet, the touched gem lights up at once as feedback. With a gem already
        // selected the highlight stays on it, because this press may be the tap that swaps with it.
        private void HandlePressStarted(GridPosition cell)
        {
            if (CanPlay && !_selection.HasSelection)
                _boardView.Select(cell);
        }

        // Finger up (or a popup opened): show what is really selected; a tap that follows may change it.
        private void HandlePressEnded()
        {
            ShowSelection();
        }

        private bool CanPlay => _inputEnabled && !_isBusy && _game != null;

        private void ShowSelection()
        {
            if (_selection.HasSelection)
                _boardView.Select(_selection.Selected);
            else
                _boardView.Deselect();
        }

        private void ClearSelection()
        {
            _selection.Clear();
            _boardView.Deselect();
        }

        private void HandleWavePlayed(BoardWave wave)
        {
            WavePlayed?.Invoke(wave);
        }

        // A tap uses the hammer when it is armed; otherwise it selects, deselects or swaps (see TapSelection).
        private void HandleCellTapped(GridPosition cell)
        {
            if (!CanPlay || !cell.IsInside(_level.Width, _level.Height))
                return;

            if (_hammerArmed)
            {
                _ = ResolveHammerAsync(cell);
                return;
            }

            var result = _selection.Tap(cell);
            ShowSelection();
            if (result.Kind == TapResultKind.Swap)
                _ = ResolveSwapAsync(result.First, result.Second);
        }

        private async Awaitable ResolveHammerAsync(GridPosition cell)
        {
            _isBusy = true;

            try
            {
                if (_game.TryHammer(cell, _steps, out var turn))
                {
                    // The model has already decided the turn; the swing is only the show. It returns at the hit,
                    // and the gems start to clear while the impact layers are still fading.
                    if (_pickaxeStrike != null)
                        await _pickaxeStrike.PlayAsync(cell);

                    TurnStarted?.Invoke(false);
                    await _boardView.PlayStepsAsync(_steps, cell);
                    HammerPlayed?.Invoke(_steps);

                    if (_debugMode)
                        GameLog.Info(nameof(BoardController), $"hammer at {cell}: cascades {turn.Cascades}, cleared {turn.CellsCleared}");
                }
            }
            catch (OperationCanceledException)
            {
                // The scene is being torn down mid-animation; nothing to do.
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(BoardController), exception.ToString());
            }
            finally
            {
                _isBusy = false;
            }
        }

        private async Awaitable ResolveSwapAsync(GridPosition a, GridPosition b)
        {
            _isBusy = true;

            try
            {
                // The model resolves the whole turn instantly; the view then plays it back step by step.
                var outcome = _game.TrySwap(a, b, _steps);

                if (outcome.Accepted)
                {
                    TurnStarted?.Invoke(true);
                    await _boardView.PlaySwapAsync(a, b);
                    await _boardView.PlayStepsAsync(_steps);
                    TurnPlayed?.Invoke(_steps);

                    if (_debugMode)
                        GameLog.Info(nameof(BoardController), $"cascades {outcome.Turn.Cascades}, cleared {outcome.Turn.CellsCleared}, limit hit {outcome.Turn.HitLimit}");
                }
                else
                {
                    await _boardView.PlayRejectedSwapAsync(a, b);
                }
            }
            catch (OperationCanceledException)
            {
                // The scene is being torn down mid-animation; nothing to do.
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(BoardController), exception.ToString());
            }
            finally
            {
                _isBusy = false;
            }
        }
    }
}

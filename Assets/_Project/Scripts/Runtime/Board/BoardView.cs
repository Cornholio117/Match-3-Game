using System;
using System.Collections.Generic;
using Game.Core.Board;
using Game.Runtime.Config;
using Game.Runtime.Effects;
using UnityEngine;

namespace Game.Runtime.Board
{
    /// <summary>
    /// Shows the board and plays back what happened to it. It holds no game rules: the model decides, this only
    /// animates the recorded steps (clear, create, fall, spawn), the swap itself and the fill at the start of a level.
    /// A wave of steps is played as overlapping animations (the fall starts while the clear is finishing, columns start
    /// one after another from the left), but the next wave waits until every gem has landed.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PiecePool _pool;
        [SerializeField] private PieceSet _pieceSet;

        [Tooltip("The art and timings of the special gems (laser, X, black hole).")]
        [SerializeField] private SpecialGemSet _specialGems;

        [Tooltip("Plays the idle animations of special gems.")]
        [SerializeField] private SpecialGemAnimator _specialAnimator;

        [Tooltip("Draws the beams of laser gems that fire.")]
        [SerializeField] private LaserBeams _laserBeams;

        [Tooltip("Draws the lightning of X gems that fire.")]
        [SerializeField] private LightningStrikes _lightningStrikes;

        [Tooltip("Draws the black holes of shockwave gems that fire.")]
        [SerializeField] private BlackHoles _blackHoles;

        [Header("Swap")]
        [Tooltip("Seconds for two gems to trade places.")]
        [SerializeField, Min(0.01f)] private float _swapSeconds = 0.15f;

        [Header("Refused swap")]
        [Tooltip("Seconds for two gems to slide toward each other's cell when the swap makes no match. It eases in and out.")]
        [SerializeField, Min(0.01f)] private float _refuseOutSeconds = 0.28f;

        [Tooltip("Seconds the gems rest in the other cell before they come back: the beat where the 'no' registers.")]
        [SerializeField, Min(0f)] private float _refuseHoldSeconds = 0.06f;

        [Tooltip("Seconds for the gems to slide back home, easing in and out.")]
        [SerializeField, Min(0.01f)] private float _refuseBackSeconds = 0.34f;

        [Header("Clear")]
        [Tooltip("Seconds for cleared gems to grow a little and then shrink away.")]
        [SerializeField, Min(0.01f)] private float _clearSeconds = 0.2f;

        [Tooltip("How big a clearing gem grows before it shrinks, relative to normal size. 1 turns the grow off.")]
        [SerializeField, Range(1f, 1.5f)] private float _clearGrowScale = 1.15f;

        [Tooltip("The share of the clear time spent growing before the shrink starts.")]
        [SerializeField, Range(0.05f, 0.8f)] private float _clearGrowShare = 0.3f;

        [Tooltip("How far into the clear animation the gems above start to fall (0 = at once, 1 = after it ends).")]
        [SerializeField, Range(0f, 1f)] private float _fallStartsAt = 0.55f;

        [Header("Fall")]
        [Tooltip("How fast gems accelerate when they fall, in cells per second squared. Higher falls faster. A 1-cell fall takes sqrt(2 / gravity) seconds.")]
        [SerializeField, Min(1f)] private float _gravity = 60f;

        [Tooltip("Extra start delay for each column to the right, in seconds, so a wave sweeps from left to right. 0 drops all columns together.")]
        [SerializeField, Min(0f)] private float _columnDelay = 0.03f;

        [Tooltip("Seconds of a short squash when a gem lands.")]
        [SerializeField, Min(0.01f)] private float _squashSeconds = 0.1f;

        [Tooltip("How much a landing gem is squashed at its deepest (0.12 = 12% shorter). 0 turns the squash off: gems are rocks, so they land stiff. Try a small value for softer gems.")]
        [SerializeField, Range(0f, 0.3f)] private float _squashDepth = 0f;

        [Header("Merge into a special gem")]
        [Tooltip("Seconds for the gems of a 4+ match to fly into the new special gem. Its pop starts when they arrive.")]
        [SerializeField, Min(0.01f)] private float _mergeSeconds = 0.18f;

        [Tooltip("How much a merging gem shrinks on its way (0.6 = it arrives at 40% of its size).")]
        [SerializeField, Range(0f, 1f)] private float _mergeShrink = 0.6f;

        [Header("New special gem")]
        [Tooltip("Seconds for the pop when a gem turns into a special gem.")]
        [SerializeField, Min(0.01f)] private float _createSeconds = 0.2f;

        [Tooltip("How big a new special gem grows at the peak of its pop, relative to normal size.")]
        [SerializeField, Min(1f)] private float _popScale = 1.35f;

        [Header("Level start")]
        [Tooltip("Extra start delay for each column to the right when the board fills at the start of a level.")]
        [SerializeField, Min(0f)] private float _introColumnDelay = 0.06f;

        [Tooltip("Extra start delay for each row going up when the board fills at the start of a level.")]
        [SerializeField, Min(0f)] private float _introRowDelay = 0.025f;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        // Reused every animation so playing a turn creates no garbage.
        private readonly List<PieceView> _moving = new List<PieceView>();
        private readonly List<Vector3> _from = new List<Vector3>();
        private readonly List<Vector3> _to = new List<Vector3>();

        // Gems that a special gem will break later in the wave, so effects (dust) can react at that moment.
        private struct PendingBreak
        {
            public float Time;
            public GridPosition Cell;
            public PieceColor Color;
            public BreakHit Hit;
        }

        private readonly FireTimeline _timeline = new FireTimeline();
        private readonly List<PendingBreak> _pendingBreaks = new List<PendingBreak>();
        private PieceView[,] _pieces;
        private PieceView _selected;
        private float _popsStartAt;
        private GridPosition? _struckCell;
        private PieceTweener _tweener;
        private int[] _spawnsInColumn;
        private int _width;
        private int _height;

        /// <summary>
        /// Raised when a wave of the turn starts playing (its gems start to clear), with the wave's steps and number.
        /// The steps belong to the turn's shared list: use them during the call, do not keep them.
        /// </summary>
        public event Action<BoardWave> WavePlayed;

        /// <summary>
        /// Raised for each special gem that goes off in a wave, just before WavePlayed: its kind and the seconds from now
        /// until it blasts. In a chain reaction each gem has its own time.
        /// </summary>
        public event Action<PieceKind, float> SpecialFired;

        /// <summary>Raised when a gem broken by a special gem's effect actually breaks, which is later than its wave's start.</summary>
        public event Action<GridPosition, PieceColor, BreakHit> GemBroke;

        /// <summary>Raised when the board is rebuilt from scratch, so effects still on screen can clear themselves.</summary>
        public event Action Rebuilt;

        // Changes whenever the board is rebuilt, so an animation that is still running for the old board stops.
        private int _generation;

        private void Awake()
        {
            if (_pool == null || _pieceSet == null || _specialGems == null)
            {
                GameLog.Error(nameof(BoardView), $"Missing pool, piece set or special gem set on {name}");
                enabled = false;
                return;
            }

            _tweener = new PieceTweener(_pool);
        }

        /// <summary>Shows a board instantly, with every gem in its cell.</summary>
        public void Build(BoardModel board)
        {
            _generation++;
            _tweener.CancelAll();
            _pendingBreaks.Clear();
            Rebuilt?.Invoke();
            if (_laserBeams != null)
                _laserBeams.CancelAll();
            if (_lightningStrikes != null)
                _lightningStrikes.CancelAll();
            if (_blackHoles != null)
                _blackHoles.CancelAll();
            _selected = null;
            ReleaseAll();

            _width = board.Width;
            _height = board.Height;
            _pieces = new PieceView[_width, _height];
            _spawnsInColumn = new int[_width];

            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    var position = new GridPosition(x, y);
                    var piece = CreatePiece(board.GetPiece(position), CellToWorld(position));
                    piece.SetKind(board.GetKind(position), _specialGems.GetOverlay(board.GetKind(position)));
                    _pieces[x, y] = piece;
                }
            }
        }

        public Vector3 CellToWorld(GridPosition cell)
        {
            return transform.TransformPoint(cell.X, cell.Y, 0f);
        }

        /// <summary>A board position in cell units (fractions are between cells) in world space.</summary>
        public Vector3 CellToWorld(float x, float y)
        {
            return transform.TransformPoint(x, y, 0f);
        }

        /// <summary>Finds the board cell under a world position. False when the position is outside the board.</summary>
        public bool TryGetCell(Vector3 world, out GridPosition cell)
        {
            var local = transform.InverseTransformPoint(world);
            cell = new GridPosition(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.y));
            return cell.IsInside(_width, _height);
        }

        /// <summary>Lights up the gem in this cell (the player is touching it). Only one gem is selected at a time.</summary>
        public void Select(GridPosition cell)
        {
            Deselect();
            if (_pieces == null || !cell.IsInside(_width, _height))
                return;

            _selected = _pieces[cell.X, cell.Y];
            if (_selected != null)
                _selected.SetSelected(true);
        }

        /// <summary>Returns the selected gem, if any, to normal.</summary>
        public void Deselect()
        {
            if (_selected == null)
                return;

            _selected.SetSelected(false);
            _selected = null;
        }

        /// <summary>
        /// Fills the board that Build just showed: every gem drops in from above, the bottom row of the left column
        /// first, so the board fills like a wave sweeping to the right. Call it right after Build, in the same frame.
        /// </summary>
        public async Awaitable PlayIntroAsync()
        {
            ConfigureTweener();
            var generation = _generation;
            var now = Time.time;

            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    var piece = _pieces[x, y];
                    var target = CellToWorld(new GridPosition(x, y));
                    var from = target + transform.up * (_height + 1);
                    var delay = BoardMotion.ColumnDelay(x, _introColumnDelay) + y * _introRowDelay;
                    var seconds = BoardMotion.FallSeconds(_height + 1, _gravity);
                    piece.transform.position = from;
                    _tweener.Add(piece, PieceMotion.Fall, from, target, now + delay, seconds, hiddenUntilStart: true);
                    ScheduleSquash(piece, now + delay + seconds);
                }
            }

            await AdvanceUntilIdleAsync(generation);
        }

        /// <summary>
        /// Shoves the gems within radius cells of a hit away from it by distance (in cells) and lets them settle back
        /// after seconds. It only schedules the motion; the next PlayStepsAsync waits for it to finish before it clears.
        /// </summary>
        public void PlayNudge(GridPosition center, int radius, float distance, float seconds)
        {
            if (_pieces == null)
                return;

            ConfigureTweener();
            var now = Time.time;
            for (var y = center.Y - radius; y <= center.Y + radius; y++)
            {
                for (var x = center.X - radius; x <= center.X + radius; x++)
                {
                    var cell = new GridPosition(x, y);
                    if (!cell.IsInside(_width, _height) || !NudgeMath.InRange(cell, center, radius))
                        continue;

                    var piece = _pieces[x, y];
                    if (piece == null)
                        continue;

                    NudgeMath.Offset(cell, center, distance, out var dx, out var dy);
                    var from = piece.transform.position;
                    _tweener.Add(piece, PieceMotion.Nudge, from, from + transform.TransformVector(dx, dy, 0f), now, seconds);
                }
            }
        }

        /// <summary>Slides two gems into each other's cell.</summary>
        public async Awaitable PlaySwapAsync(GridPosition a, GridPosition b)
        {
            var first = _pieces[a.X, a.Y];
            var second = _pieces[b.X, b.Y];
            _pieces[a.X, a.Y] = second;
            _pieces[b.X, b.Y] = first;

            BeginMoves();
            AddMove(first, CellToWorld(b));
            AddMove(second, CellToWorld(a));
            await RunMovesAsync(_swapSeconds);
        }

        /// <summary>Slides two gems toward each other and back, to show a swap that was not allowed.</summary>
        public async Awaitable PlayRejectedSwapAsync(GridPosition a, GridPosition b)
        {
            var first = _pieces[a.X, a.Y];
            var second = _pieces[b.X, b.Y];

            BeginMoves();
            AddMove(first, CellToWorld(b));
            AddMove(second, CellToWorld(a));
            await RunMovesAsync(_refuseOutSeconds, gentle: true);

            // Nothing is queued to move, so this only waits.
            BeginMoves();
            if (_refuseHoldSeconds > 0f)
                await RunMovesAsync(_refuseHoldSeconds);

            BeginMoves();
            AddMove(first, CellToWorld(a));
            AddMove(second, CellToWorld(b));
            await RunMovesAsync(_refuseBackSeconds, gentle: true);
        }

        /// <summary>
        /// Plays the recorded steps in order. Within a wave the animations overlap; each wave starts only after the
        /// last one has finished, so a gem is never cleared while it is still in the air.
        /// </summary>
        public async Awaitable PlayStepsAsync(List<BoardStep> steps, GridPosition? struckCell = null)
        {
            _struckCell = struckCell;
            ConfigureTweener();
            var generation = _generation;
            var start = 0;
            var waveNumber = 0;

            while (start < steps.Count)
            {
                var kind = steps[start].Kind;
                var end = start;
                if (kind == BoardStepKind.Fire || kind == BoardStepKind.Clear)
                {
                    // One wave: the special gems that fire in it (if any), then every gem it clears.
                    while (end < steps.Count && steps[end].Kind == BoardStepKind.Fire)
                        end++;
                    while (end < steps.Count && steps[end].Kind == BoardStepKind.Clear)
                        end++;
                }
                else
                {
                    while (end < steps.Count && steps[end].Kind == kind)
                        end++;
                }

                switch (kind)
                {
                    case BoardStepKind.Fire:
                    case BoardStepKind.Clear:
                        if (!await AdvanceUntilIdleAsync(generation))
                            return;

                        _timeline.Build(steps, start, end, _specialGems.FireTimings);
                        ScheduleEffects(steps, start);
                        var lastBreak = ScheduleClears(steps, start + _timeline.FireCount, end);
                        // Only the first wave holds the gem the pickaxe hit; later waves are ordinary cascades.
                        _struckCell = null;

                        if (BoardWave.TryRead(steps, start, ++waveNumber, out var wave))
                            WavePlayed?.Invoke(wave);

                        // The gems above start falling while the last clear is still finishing, but never before
                        // every special gem's effect has played out.
                        var wait = Mathf.Max(lastBreak + _clearSeconds * _fallStartsAt, _timeline.Duration);
                        if (!await AdvanceForAsync(generation, wait))
                            return;

                        break;
                    case BoardStepKind.Create:
                        SchedulePops(steps, start, end);
                        break;
                    case BoardStepKind.Fall:
                        ScheduleFalls(steps, start, end);
                        break;
                    case BoardStepKind.Spawn:
                        ScheduleSpawns(steps, start, end);
                        break;
                }

                start = end;
            }

            await AdvanceUntilIdleAsync(generation);
        }

        private void ConfigureTweener()
        {
            _tweener.MergeShrink = _mergeShrink;
            _tweener.ClearPeak = _clearGrowScale;
            _tweener.ClearGrowShare = _clearGrowShare;
            _tweener.PopPeak = _popScale;
            _tweener.SquashDepth = _squashDepth;
            if (_specialGems != null)
                _tweener.SuckTurns = _specialGems.SuckTurns;
        }

        // Starts the effect of every special gem that fires in the wave, each at its ignition time.
        private void ScheduleEffects(List<BoardStep> steps, int start)
        {
            var now = Time.time;
            for (var f = 0; f < _timeline.FireCount; f++)
            {
                var fire = steps[start + f];
                var cell = fire.From;
                var at = now + _timeline.GetFireTime(f);
                SpecialFired?.Invoke(fire.SpecialKind, _timeline.GetFireTime(f) + _specialGems.FireTimings.For(fire.SpecialKind).Windup);

                if (fire.SpecialKind == PieceKind.Diagonal)
                {
                    // The outer X shapes of a wide combo can be centred just off the board, so this needs no gem.
                    if (_lightningStrikes != null)
                        _lightningStrikes.Play(cell, _width, _height, CellToWorld(cell), fire.Color != PieceColor.None, at);
                    continue;
                }

                if (fire.SpecialKind == PieceKind.Shockwave)
                {
                    if (_blackHoles != null)
                        _blackHoles.Play(CellToWorld(cell), TakesWholeBoard(steps, start, f), at);
                    continue;
                }

                if (_laserBeams == null || !cell.IsInside(_width, _height))
                    continue;

                var piece = _pieces[cell.X, cell.Y];

                // A beam reaches to the outer edge of the last cell on each side.
                if (fire.SpecialKind == PieceKind.LineHorizontal)
                    _laserBeams.Play(piece, fire.SpecialKind, CellToWorld(cell), cell.X + 0.5f, _width - cell.X - 0.5f, at);
                else if (fire.SpecialKind == PieceKind.LineVertical)
                    _laserBeams.Play(piece, fire.SpecialKind, CellToWorld(cell), cell.Y + 0.5f, _height - cell.Y - 0.5f, at);
            }
        }

        // A shockwave gem on its own breaks at most a 5x5 square. A hole that takes more gems than that is the combo.
        private bool TakesWholeBoard(List<BoardStep> steps, int start, int fireIndex)
        {
            var taken = 0;
            var clears = start + _timeline.FireCount;
            for (var i = clears; i < clears + _timeline.ClearCount; i++)
            {
                if (steps[i].Cause == fireIndex)
                    taken++;
            }

            return taken > 25;
        }

        // The black hole a cleared gem goes into: its own if it is the gem that opened one, or the one that broke it.
        // A special gem with an effect of its own is not pulled in.
        private bool TryGetBlackHole(List<BoardStep> steps, int firstFire, BoardStep clear, out GridPosition hole, out bool isItsOwn)
        {
            for (var f = 0; f < _timeline.FireCount; f++)
            {
                var fire = steps[firstFire + f];
                if (fire.Color == PieceColor.None || fire.From != clear.From)
                    continue;

                hole = fire.From;
                isItsOwn = true;
                return fire.SpecialKind == PieceKind.Shockwave;
            }

            isItsOwn = false;
            if (clear.Cause >= 0 && steps[firstFire + clear.Cause].SpecialKind == PieceKind.Shockwave)
            {
                hole = steps[firstFire + clear.Cause].From;
                return true;
            }

            hole = default;
            return false;
        }

        // Gems of a 4+ match fly into the new special gem; every other cleared gem grows a little and shrinks in place,
        // at once if it was matched or when the effect that breaks it arrives. Returns the latest of those moments.
        private float ScheduleClears(List<BoardStep> steps, int start, int end)
        {
            var now = Time.time;
            var last = 0f;
            _popsStartAt = now;
            for (var i = start; i < end; i++)
            {
                var cell = steps[i].From;
                var piece = _pieces[cell.X, cell.Y];
                _pieces[cell.X, cell.Y] = null;
                var position = piece.transform.position;
                var delay = _timeline.GetBreakTime(i - start);
                last = Mathf.Max(last, delay);

                var hole = default(GridPosition);
                var ownHole = false;
                var sucked = _blackHoles != null && !steps[i].MergesIntoSpecial
                    && TryGetBlackHole(steps, start - _timeline.FireCount, steps[i], out hole, out ownHole);

                if (sucked)
                {
                    // The gem that opened the hole shrinks away while it opens; the others spiral in when it reaches them.
                    var selfSeconds = _specialGems.ShockwaveTiming.Hold;
                    if (ownHole)
                        _tweener.Add(piece, PieceMotion.Suck, position, position, now + delay - selfSeconds, selfSeconds);
                    else
                        _tweener.Add(piece, PieceMotion.Suck, position, CellToWorld(hole), now + delay, _specialGems.SuckSeconds);
                }
                else if (steps[i].MergesIntoSpecial)
                {
                    _tweener.Add(piece, PieceMotion.Merge, position, CellToWorld(steps[i].To), now + delay, _mergeSeconds);
                    _popsStartAt = Mathf.Max(_popsStartAt, now + delay + _mergeSeconds);
                }
                else
                {
                    _tweener.Add(piece, PieceMotion.Clear, position, position, now + delay, _clearSeconds);
                }

                // Gems that fly into a new special gem or a black hole leave whole; every other gem breaks here.
                if (!sucked && !steps[i].MergesIntoSpecial)
                    _pendingBreaks.Add(new PendingBreak { Time = now + delay, Cell = cell, Color = steps[i].Color, Hit = GetBreakHit(steps, start - _timeline.FireCount, steps[i]) });
            }

            return last;
        }

        private BreakHit GetBreakHit(List<BoardStep> steps, int firstFire, BoardStep clear)
        {
            if (clear.Cause < 0)
                return _struckCell.HasValue && _struckCell.Value == clear.From ? BreakHit.Pickaxe : BreakHit.Match;

            switch (steps[firstFire + clear.Cause].SpecialKind)
            {
                case PieceKind.LineHorizontal:
                    return BreakHit.LaserHorizontal;
                case PieceKind.LineVertical:
                    return BreakHit.LaserVertical;
                case PieceKind.Diagonal:
                    return BreakHit.Lightning;
                default:
                    return BreakHit.Other;
            }
        }

        private void RaiseBreaks(float now)
        {
            for (var i = _pendingBreaks.Count - 1; i >= 0; i--)
            {
                var pending = _pendingBreaks[i];
                if (pending.Time > now)
                    continue;

                var lastIndex = _pendingBreaks.Count - 1;
                _pendingBreaks[i] = _pendingBreaks[lastIndex];
                _pendingBreaks.RemoveAt(lastIndex);
                GemBroke?.Invoke(pending.Cell, pending.Color, pending.Hit);
            }
        }

        // The gem stays in its cell. When the merging gems arrive it gets its overlay and a short pop, so the player
        // sees the match turn into the new special gem.
        private void SchedulePops(List<BoardStep> steps, int start, int end)
        {
            var begin = Mathf.Max(Time.time, _popsStartAt);
            for (var i = start; i < end; i++)
            {
                var cell = steps[i].From;
                var piece = _pieces[cell.X, cell.Y];
                var kind = steps[i].SpecialKind;
                _tweener.AddPop(piece, begin, _createSeconds, kind, _specialGems.GetOverlay(kind));
            }
        }

        private void ScheduleFalls(List<BoardStep> steps, int start, int end)
        {
            var now = Time.time;
            for (var i = start; i < end; i++)
            {
                var from = steps[i].From;
                var to = steps[i].To;
                var piece = _pieces[from.X, from.Y];
                _pieces[from.X, from.Y] = null;
                _pieces[to.X, to.Y] = piece;

                var seconds = BoardMotion.FallSeconds(from.Y - to.Y, _gravity);
                var begin = now + BoardMotion.ColumnDelay(to.X, _columnDelay);
                _tweener.Add(piece, PieceMotion.Fall, piece.transform.position, CellToWorld(to), begin, seconds);
                ScheduleSquash(piece, begin + seconds);
            }
        }

        // New gems enter just above the top edge, stacked in the order they will sit, so they keep their spacing and
        // all travel the same distance: as many cells as there are new gems in their column.
        private void ScheduleSpawns(List<BoardStep> steps, int start, int end)
        {
            var now = Time.time;
            for (var x = 0; x < _width; x++)
                _spawnsInColumn[x] = 0;

            for (var i = start; i < end; i++)
                _spawnsInColumn[steps[i].From.X]++;

            for (var i = start; i < end; i++)
            {
                var cell = steps[i].From;
                var distance = _spawnsInColumn[cell.X];
                var target = CellToWorld(cell);
                var from = target + transform.up * distance;
                var piece = CreatePiece(steps[i].Color, from);
                _pieces[cell.X, cell.Y] = piece;

                var seconds = BoardMotion.FallSeconds(distance, _gravity);
                var begin = now + BoardMotion.ColumnDelay(cell.X, _columnDelay);
                _tweener.Add(piece, PieceMotion.Fall, from, target, begin, seconds);
                ScheduleSquash(piece, begin + seconds);
            }
        }

        private void ScheduleSquash(PieceView piece, float landsAt)
        {
            if (_squashDepth <= 0f)
                return;

            var position = piece.transform.position;
            _tweener.Add(piece, PieceMotion.Squash, position, position, landsAt, _squashSeconds);
        }

        // Runs the animations until none is left. False when the board was rebuilt meanwhile and this should stop.
        private async Awaitable<bool> AdvanceUntilIdleAsync(int generation)
        {
            while (_tweener.HasActive)
            {
                // Checking the token by hand is cheaper than passing it to NextFrameAsync every frame, which
                // registers a new cancellation callback (and allocates) on each await.
                await Awaitable.NextFrameAsync();
                destroyCancellationToken.ThrowIfCancellationRequested();
                if (generation != _generation)
                    return false;

                _tweener.Tick(Time.time);
                RaiseBreaks(Time.time);
            }

            return generation == _generation;
        }

        private async Awaitable<bool> AdvanceForAsync(int generation, float seconds)
        {
            var until = Time.time + seconds;
            while (Time.time < until)
            {
                await Awaitable.NextFrameAsync();
                destroyCancellationToken.ThrowIfCancellationRequested();
                if (generation != _generation)
                    return false;

                _tweener.Tick(Time.time);
                RaiseBreaks(Time.time);
            }

            return true;
        }

        private PieceView CreatePiece(PieceColor color, Vector3 position)
        {
            var piece = _pool.Get();
            piece.Bind(_specialAnimator);
            piece.SetPiece(color, _pieceSet.GetSprite(color), _pieceSet.GetGlowSprite(color));
            piece.transform.position = position;
            return piece;
        }

        private void ReleaseAll()
        {
            if (_pieces == null)
                return;

            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    if (_pieces[x, y] != null)
                        _pool.Release(_pieces[x, y]);
                }
            }
        }

        private void BeginMoves()
        {
            _moving.Clear();
            _from.Clear();
            _to.Clear();
        }

        private void AddMove(PieceView piece, Vector3 target)
        {
            _moving.Add(piece);
            _from.Add(piece.transform.position);
            _to.Add(target);
        }

        // Moves every queued gem from where it is to its target together. A normal move eases out so it settles softly;
        // a gentle one also eases in.
        private async Awaitable RunMovesAsync(float seconds, bool gentle = false)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                await Awaitable.NextFrameAsync();
                destroyCancellationToken.ThrowIfCancellationRequested();
                elapsed += Time.deltaTime;
                var t = elapsed / seconds;
                var eased = gentle ? BoardMotion.EaseInOutSine(t) : BoardMotion.EaseOutQuad(t);
                for (var i = 0; i < _moving.Count; i++)
                    _moving[i].transform.position = Vector3.Lerp(_from[i], _to[i], eased);
            }

            for (var i = 0; i < _moving.Count; i++)
                _moving[i].transform.position = _to[i];

            if (_debugMode)
                GameLog.Info(nameof(BoardView), $"moved {_moving.Count} gems in {seconds:F2}s");
        }

        private void OnDrawGizmos()
        {
            if (!_debugMode || _width == 0) return;

            Gizmos.color = Color.green;
            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                    Gizmos.DrawWireCube(CellToWorld(new GridPosition(x, y)), new Vector3(1f, 1f, 0f));
            }
        }
    }
}

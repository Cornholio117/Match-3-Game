using System;
using System.Collections.Generic;
using Game.Core.Common;

namespace Game.Core.Board
{
    /// <summary>What a resolved turn did: waves, gems cleared, whether it was cut short, and special gems made and fired.</summary>
    public readonly struct TurnResult
    {
        public int Cascades { get; }
        public int CellsCleared { get; }
        public bool HitLimit { get; }
        public int SpecialsCreated { get; }
        public int SpecialsFired { get; }

        public TurnResult(int cascades, int cellsCleared, bool hitLimit, int specialsCreated = 0, int specialsFired = 0)
        {
            Cascades = cascades;
            CellsCleared = cellsCleared;
            HitLimit = hitLimit;
            SpecialsCreated = specialsCreated;
            SpecialsFired = specialsFired;
        }
    }

    /// <summary>Runs the clear, fall, refill loop until the board has no runs left, or the cascade limit is reached.</summary>
    public sealed class TurnResolver
    {
        public const int DefaultMaxCascades = 50;
        public const int DefaultShockwaveRadius = 2;

        // A shockwave combo clears bands one cell either side of the centre line, so 3 cells wide. Fixed by design.
        private const int ThickHalfWidth = 1;

        private readonly struct Creation
        {
            public GridPosition Cell { get; }
            public PieceColor Color { get; }
            public PieceKind Kind { get; }

            public Creation(GridPosition cell, PieceColor color, PieceKind kind)
            {
                Cell = cell;
                Color = color;
                Kind = kind;
            }
        }

        private readonly int _maxCascades;
        private readonly int _shockwaveRadius;
        private readonly List<Match> _matches = new List<Match>();
        private readonly HashSet<GridPosition> _cells = new HashSet<GridPosition>();
        private readonly HashSet<GridPosition> _protected = new HashSet<GridPosition>();
        private readonly Dictionary<GridPosition, GridPosition> _mergeTargets = new Dictionary<GridPosition, GridPosition>();
        private readonly HashSet<GridPosition> _fired = new HashSet<GridPosition>();
        private readonly List<GridPosition> _queue = new List<GridPosition>();

        // For the view: the special gems that fired this wave, in order, and which of them broke each cell.
        private readonly List<BoardStep> _fireSteps = new List<BoardStep>();
        private readonly Dictionary<GridPosition, int> _causes = new Dictionary<GridPosition, int>();
        private int _firing = -1;
        private readonly List<Creation> _creations = new List<Creation>();
        private readonly List<bool> _consumed = new List<bool>();

        /// <summary>shockwaveRadius is how far a shockwave gem reaches: 2 clears a 5x5 square, 1 a 3x3 square.</summary>
        public TurnResolver(int maxCascades = DefaultMaxCascades, int shockwaveRadius = DefaultShockwaveRadius)
        {
            if (maxCascades < 1)
                throw new ArgumentOutOfRangeException(nameof(maxCascades));

            if (shockwaveRadius < 1)
                throw new ArgumentOutOfRangeException(nameof(shockwaveRadius));

            _maxCascades = maxCascades;
            _shockwaveRadius = shockwaveRadius;
        }

        /// <summary>
        /// Resolves everything on the board, appending what happened to steps. swapFirst and swapSecond are the cells
        /// the player just swapped: in the first wave a new special gem appears on one of them. When combo is true
        /// the swap joined two special gems: both are used up and the first wave also clears the row and column
        /// through swapSecond, the cell the player moved to. forcedCells (the hammer) are cleared in the first wave
        /// even though they form no match; special gems among them fire. The limit stops a pathological refill from
        /// looping forever.
        /// </summary>
        public TurnResult Resolve(
            BoardModel board,
            IRandom random,
            int colorCount,
            List<BoardStep> steps,
            GridPosition? swapFirst = null,
            GridPosition? swapSecond = null,
            bool combo = false,
            IReadOnlyList<GridPosition> forcedCells = null)
        {
            var cascades = 0;
            var cleared = 0;
            var created = 0;
            var fired = 0;

            while (true)
            {
                MatchFinder.Find(board, _matches);

                // Only the first wave has a player move; later waves are cascades and use a fixed fallback cell.
                var first = cascades == 0 ? swapFirst : null;
                var second = cascades == 0 ? swapSecond : null;
                var isComboWave = combo && first.HasValue && second.HasValue;

                var forced = cascades == 0 && forcedCells != null && forcedCells.Count > 0;

                if (_matches.Count == 0 && !isComboWave && !forced)
                    return new TurnResult(cascades, cleared, false, created, fired);

                if (cascades >= _maxCascades)
                    return new TurnResult(cascades, cleared, true, created, fired);

                PlanCreations(board, first, second);
                CollectMatchedCells();
                if (forced)
                    AddForcedCells(board, forcedCells);

                fired += FireSpecials(board, isComboWave ? first : null, isComboWave ? second : null);
                cleared += ClearCells(board, steps);
                created += ApplyCreations(board, steps);

                BoardGravity.Apply(board, steps);
                BoardRefill.Apply(board, random, colorCount, steps);
                cascades++;
            }
        }

        // Three kinds of new special gem, in priority order:
        // 1. A run of 5 or more makes a shockwave gem, even if it crosses another run.
        // 2. An L, T or + shape (a horizontal and a vertical run that cross, both shorter than 5) makes a diagonal gem.
        // 3. A run of exactly 4 that is not part of such a shape makes a line gem: a horizontal run clears its row
        //    later, a vertical run its column.
        // The diagonal pairs are looked at first below only because they must claim their runs before step 3 sees them.
        // Either appears where the player moved if that cell is in the shape, otherwise in a fixed fallback cell.
        private void PlanCreations(BoardModel board, GridPosition? swapFirst, GridPosition? swapSecond)
        {
            _creations.Clear();
            _protected.Clear();
            _mergeTargets.Clear();
            _consumed.Clear();
            for (var i = 0; i < _matches.Count; i++)
                _consumed.Add(false);

            for (var h = 0; h < _matches.Count; h++)
            {
                if (_matches[h].Direction != Direction.Right)
                    continue;

                for (var v = 0; v < _matches.Count && !_consumed[h]; v++)
                {
                    if (_matches[v].Direction != Direction.Up || _consumed[v])
                        continue;

                    // A run of 5 or more always makes a shockwave gem, even when it crosses another run.
                    if (_matches[h].Length >= 5 || _matches[v].Length >= 5)
                        continue;

                    if (!TryFindCrossing(_matches[h], _matches[v], out var crossing))
                        continue;

                    if (!TryChooseShapeCell(board, _matches[h], _matches[v], crossing, swapFirst, swapSecond, out var shapeCell))
                        continue;

                    _creations.Add(new Creation(shapeCell, _matches[h].Color, PieceKind.Diagonal));
                    _protected.Add(shapeCell);
                    AddMergeTargets(_matches[h], shapeCell);
                    AddMergeTargets(_matches[v], shapeCell);
                    _consumed[h] = true;
                    _consumed[v] = true;
                }
            }

            for (var i = 0; i < _matches.Count; i++)
            {
                var match = _matches[i];
                if (_consumed[i] || match.Length < 4)
                    continue;

                if (!TryChooseCreationCell(board, match, swapFirst, swapSecond, out var cell))
                    continue;

                PieceKind kind;
                if (match.Length >= 5)
                    kind = PieceKind.Shockwave;
                else
                    kind = match.Direction == Direction.Right ? PieceKind.LineHorizontal : PieceKind.LineVertical;

                _creations.Add(new Creation(cell, match.Color, kind));
                _protected.Add(cell);
                AddMergeTargets(match, cell);
            }
        }

        // The gems of a match that makes a special gem merge into it (the view flies them into its cell). A gem that
        // is in two such matches keeps the first one.
        private void AddMergeTargets(Match match, GridPosition specialCell)
        {
            for (var i = 0; i < match.Length; i++)
            {
                var cell = match.GetPosition(i);
                if (cell != specialCell && !_mergeTargets.ContainsKey(cell))
                    _mergeTargets.Add(cell, specialCell);
            }
        }

        // A horizontal and a vertical run cross when the vertical run's column falls inside the horizontal run and
        // the horizontal run's row falls inside the vertical run. The crossing cell is where they meet.
        private static bool TryFindCrossing(Match horizontal, Match vertical, out GridPosition crossing)
        {
            var columnInside = vertical.Start.X >= horizontal.Start.X && vertical.Start.X < horizontal.Start.X + horizontal.Length;
            var rowInside = horizontal.Start.Y >= vertical.Start.Y && horizontal.Start.Y < vertical.Start.Y + vertical.Length;

            crossing = new GridPosition(vertical.Start.X, horizontal.Start.Y);
            return columnInside && rowInside;
        }

        // Where the player moved if that cell is in the shape, else the crossing, else the first free cell of the shape.
        private bool TryChooseShapeCell(
            BoardModel board, Match horizontal, Match vertical, GridPosition crossing,
            GridPosition? swapFirst, GridPosition? swapSecond, out GridPosition cell)
        {
            if (swapFirst.HasValue && CanCreateInShape(board, horizontal, vertical, swapFirst.Value))
            {
                cell = swapFirst.Value;
                return true;
            }

            if (swapSecond.HasValue && CanCreateInShape(board, horizontal, vertical, swapSecond.Value))
            {
                cell = swapSecond.Value;
                return true;
            }

            if (CanCreateInShape(board, horizontal, vertical, crossing))
            {
                cell = crossing;
                return true;
            }

            for (var i = 0; i < horizontal.Length; i++)
            {
                if (CanCreateInShape(board, horizontal, vertical, horizontal.GetPosition(i)))
                {
                    cell = horizontal.GetPosition(i);
                    return true;
                }
            }

            for (var i = 0; i < vertical.Length; i++)
            {
                if (CanCreateInShape(board, horizontal, vertical, vertical.GetPosition(i)))
                {
                    cell = vertical.GetPosition(i);
                    return true;
                }
            }

            cell = default;
            return false;
        }

        private bool CanCreateInShape(BoardModel board, Match horizontal, Match vertical, GridPosition cell)
        {
            if (board.GetKind(cell) != PieceKind.Normal || _protected.Contains(cell))
                return false;

            return RunContains(horizontal, cell) || RunContains(vertical, cell);
        }

        private static bool RunContains(Match match, GridPosition cell)
        {
            for (var i = 0; i < match.Length; i++)
            {
                if (match.GetPosition(i) == cell)
                    return true;
            }

            return false;
        }

        // The new gem must be a normal gem that is not already claimed, so an existing special still fires.
        private bool TryChooseCreationCell(BoardModel board, Match match, GridPosition? swapFirst, GridPosition? swapSecond, out GridPosition cell)
        {
            if (swapFirst.HasValue && CanCreateAt(board, match, swapFirst.Value))
            {
                cell = swapFirst.Value;
                return true;
            }

            if (swapSecond.HasValue && CanCreateAt(board, match, swapSecond.Value))
            {
                cell = swapSecond.Value;
                return true;
            }

            for (var i = 0; i < match.Length; i++)
            {
                var candidate = match.GetPosition(i);
                if (board.GetKind(candidate) == PieceKind.Normal && !_protected.Contains(candidate))
                {
                    cell = candidate;
                    return true;
                }
            }

            cell = default;
            return false;
        }

        private bool CanCreateAt(BoardModel board, Match match, GridPosition cell)
        {
            if (board.GetKind(cell) != PieceKind.Normal || _protected.Contains(cell))
                return false;

            for (var i = 0; i < match.Length; i++)
            {
                if (match.GetPosition(i) == cell)
                    return true;
            }

            return false;
        }

        // A gem in an L or T belongs to two runs, so collect the distinct cells first and clear each one once.
        private void CollectMatchedCells()
        {
            _cells.Clear();
            foreach (var match in _matches)
            {
                for (var i = 0; i < match.Length; i++)
                {
                    var cell = match.GetPosition(i);
                    if (!_protected.Contains(cell))
                        _cells.Add(cell);
                }
            }
        }

        private void AddForcedCells(BoardModel board, IReadOnlyList<GridPosition> forcedCells)
        {
            for (var i = 0; i < forcedCells.Count; i++)
            {
                var cell = forcedCells[i];
                if (cell.IsInside(board.Width, board.Height) && board.GetPiece(cell) != PieceColor.None)
                    _cells.Add(cell);
            }
        }

        // Every special gem among the cleared cells fires, clearing its row or column. That can reach more special
        // gems, which fire in turn (a chain reaction), until nothing new is added.
        private int FireSpecials(BoardModel board, GridPosition? comboFirst, GridPosition? comboSecond)
        {
            _queue.Clear();
            _fired.Clear();
            _fireSteps.Clear();
            _causes.Clear();
            _firing = -1;

            var fired = 0;

            if (comboFirst.HasValue && comboSecond.HasValue)
            {
                // A combo uses both gems up: they clear but do not fire their own effects. What it clears depends on
                // the pair, always centred on the cell the player moved to (the second one):
                //   line + line         the row and the column
                //   line + diagonal     the row, the column and both diagonals (a star)
                //   diagonal + diagonal both diagonals through each of the two swapped cells
                //   shockwave + shockwave the whole board
                //   shockwave + line    the row and column through the moved cell, each 3 wide
                //   shockwave + diagonal both diagonals through the moved cell, each 3 wide
                var first = comboFirst.Value;
                var center = comboSecond.Value;
                _fired.Add(first);
                _fired.Add(center);
                _cells.Add(first);
                _cells.Add(center);

                var firstKind = board.GetKind(first);
                var secondKind = board.GetKind(center);
                var firstIsDiagonal = firstKind == PieceKind.Diagonal;
                var secondIsDiagonal = secondKind == PieceKind.Diagonal;

                if (firstKind == PieceKind.Shockwave && secondKind == PieceKind.Shockwave)
                {
                    // One black hole, where the player moved to, big enough for the whole board. The other gem is pulled in too.
                    _firing = _fireSteps.Count;
                    _fireSteps.Add(BoardStep.Fire(board.GetPiece(center), PieceKind.Shockwave, center));
                    AddWholeBoard(board);
                    _causes[first] = _firing;
                    _firing = -1;
                }
                else if (firstKind == PieceKind.Shockwave || secondKind == PieceKind.Shockwave)
                {
                    var otherIsDiagonal = firstKind == PieceKind.Shockwave ? secondIsDiagonal : firstIsDiagonal;
                    if (otherIsDiagonal)
                    {
                        AddBolts(board, center, ThickHalfWidth);
                    }
                    else
                    {
                        AddBeams(board, center, ThickHalfWidth);
                    }
                }
                else if (firstIsDiagonal && secondIsDiagonal)
                {
                    AddBolts(board, first, 0);
                    AddBolts(board, center, 0);
                }
                else
                {
                    AddBeams(board, center, 0);

                    if (firstIsDiagonal || secondIsDiagonal)
                        AddBolts(board, center, 0);
                }

                fired++;
            }

            foreach (var cell in _cells)
            {
                if (board.GetKind(cell) != PieceKind.Normal)
                    _queue.Add(cell);
            }

            for (var i = 0; i < _queue.Count; i++)
            {
                var cell = _queue[i];
                if (!_fired.Add(cell))
                    continue;

                fired++;
                var kind = board.GetKind(cell);
                var cause = _causes.TryGetValue(cell, out var setOffBy) ? setOffBy : -1;
                _firing = _fireSteps.Count;
                _fireSteps.Add(BoardStep.Fire(board.GetPiece(cell), kind, cell, cause));

                if (kind == PieceKind.LineHorizontal)
                    AddRow(board, cell.Y);
                else if (kind == PieceKind.LineVertical)
                    AddColumn(board, cell.X);
                else if (kind == PieceKind.Diagonal)
                    AddDiagonals(board, cell);
                else if (kind == PieceKind.Shockwave)
                    AddSquare(board, cell);
            }

            return fired;
        }

        // A square around the gem. Near an edge the square slides inward instead of being cut off, so the gem always
        // clears a full (2 * radius + 1) square (the board is assumed to be at least that big).
        private void AddSquare(BoardModel board, GridPosition center)
        {
            var cx = ClampCenter(center.X, board.Width);
            var cy = ClampCenter(center.Y, board.Height);

            for (var y = cy - _shockwaveRadius; y <= cy + _shockwaveRadius; y++)
            {
                for (var x = cx - _shockwaveRadius; x <= cx + _shockwaveRadius; x++)
                {
                    var cell = new GridPosition(x, y);
                    if (cell.IsInside(board.Width, board.Height))
                        AddToClear(board, cell);
                }
            }
        }

        // Keeps the square's centre far enough from both edges for the whole square to fit.
        private int ClampCenter(int value, int size)
        {
            var low = _shockwaveRadius;
            var high = size - 1 - _shockwaveRadius;
            if (high < low)
                return size / 2;

            return Math.Min(Math.Max(value, low), high);
        }

        private void AddWholeBoard(BoardModel board)
        {
            for (var y = 0; y < board.Height; y++)
                AddRow(board, y);
        }

        // The row and column a combo with a line gem clears, each as a laser beam of its own so the view can draw it.
        // halfWidth 1 means the row itself plus the rows just above and below (and the same for columns): 3 beams each way.
        private void AddBeams(BoardModel board, GridPosition center, int halfWidth)
        {
            for (var row = center.Y - halfWidth; row <= center.Y + halfWidth; row++)
            {
                if (row < 0 || row >= board.Height)
                    continue;

                BeginBeam(board, PieceKind.LineHorizontal, new GridPosition(center.X, row), center);
                AddRow(board, row);
            }

            for (var column = center.X - halfWidth; column <= center.X + halfWidth; column++)
            {
                if (column < 0 || column >= board.Width)
                    continue;

                BeginBeam(board, PieceKind.LineVertical, new GridPosition(column, center.Y), center);
                AddColumn(board, column);
            }

            _firing = -1;
        }

        // Only a beam from the swapped gem itself belongs to a gem; the outer beams of a wide combo have no colour.
        private void BeginBeam(BoardModel board, PieceKind kind, GridPosition origin, GridPosition center)
        {
            var color = origin == center ? board.GetPiece(center) : PieceColor.None;
            _firing = _fireSteps.Count;
            _fireSteps.Add(BoardStep.Fire(color, kind, origin));
        }

        // The diagonals a combo with an X gem clears, each X as a fire of its own so the view can draw its bolts.
        // halfWidth 1 is three X shapes side by side (3 wide). The outer two belong to no gem and have no colour, and
        // next to the board's edge their centre can be just off the board.
        private void AddBolts(BoardModel board, GridPosition center, int halfWidth)
        {
            for (var k = -halfWidth; k <= halfWidth; k++)
            {
                var origin = new GridPosition(center.X + k, center.Y);
                var color = k == 0 ? board.GetPiece(center) : PieceColor.None;
                _firing = _fireSteps.Count;
                _fireSteps.Add(BoardStep.Fire(color, PieceKind.Diagonal, origin));
                AddDiagonals(board, origin);
            }

            _firing = -1;
        }

        private void AddRow(BoardModel board, int y)
        {
            for (var x = 0; x < board.Width; x++)
                AddToClear(board, new GridPosition(x, y));
        }

        private void AddColumn(BoardModel board, int x)
        {
            for (var y = 0; y < board.Height; y++)
                AddToClear(board, new GridPosition(x, y));
        }

        // Both diagonals through a cell: walk outward in each of the four diagonal directions, staying on the board.
        private void AddDiagonals(BoardModel board, GridPosition center)
        {
            var reach = Math.Max(board.Width, board.Height);
            for (var d = -reach; d <= reach; d++)
            {
                var up = new GridPosition(center.X + d, center.Y + d);
                if (up.IsInside(board.Width, board.Height))
                    AddToClear(board, up);

                var down = new GridPosition(center.X + d, center.Y - d);
                if (down.IsInside(board.Width, board.Height))
                    AddToClear(board, down);
            }
        }

        private void AddToClear(BoardModel board, GridPosition cell)
        {
            if (board.GetPiece(cell) == PieceColor.None || _protected.Contains(cell))
                return;

            if (!_cells.Add(cell))
                return;

            if (_firing >= 0)
                _causes[cell] = _firing;

            if (board.GetKind(cell) != PieceKind.Normal)
                _queue.Add(cell);
        }

        private int ClearCells(BoardModel board, List<BoardStep> steps)
        {
            steps.AddRange(_fireSteps);

            foreach (var cell in _cells)
            {
                var cause = _causes.TryGetValue(cell, out var brokenBy) ? brokenBy : -1;
                steps.Add(_mergeTargets.TryGetValue(cell, out var specialCell)
                    ? BoardStep.ClearInto(board.GetPiece(cell), cell, specialCell)
                    : BoardStep.Clear(board.GetPiece(cell), cell, cause));
                board.SetPiece(cell, PieceColor.None);
            }

            return _cells.Count;
        }

        private int ApplyCreations(BoardModel board, List<BoardStep> steps)
        {
            foreach (var creation in _creations)
            {
                board.SetPiece(creation.Cell, creation.Color, creation.Kind);
                steps.Add(BoardStep.Create(creation.Color, creation.Kind, creation.Cell));
            }

            return _creations.Count;
        }
    }
}

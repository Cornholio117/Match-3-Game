namespace Game.Core.Board
{
    public enum BoardStepKind
    {
        Clear,
        Fall,
        Spawn,
        Create,

        /// <summary>A special gem fires. Recorded before the Clear steps of its wave; it changes nothing on the board itself.</summary>
        Fire
    }

    /// <summary>One thing that happened to the board during a turn, so a view can play it back as an animation.</summary>
    public readonly struct BoardStep
    {
        public BoardStepKind Kind { get; }
        public PieceColor Color { get; }

        /// <summary>For a Create step, the special kind the gem became; for a Fire step, the kind that fired; Normal otherwise.</summary>
        public PieceKind SpecialKind { get; }

        /// <summary>The cell involved; for a fall, the cell the gem left.</summary>
        public GridPosition From { get; }

        /// <summary>
        /// Where the gem ended up: for a fall, its new cell; for a clear that merges into a new special gem, the cell
        /// of that special gem; the same as From otherwise.
        /// </summary>
        public GridPosition To { get; }

        // Stored plus one, so that a default struct reads as "no cause".
        private readonly int _causePlusOne;

        /// <summary>
        /// Which special gem did this, as the position of its Fire step among the wave's Fire steps (0 is the first):
        /// for a Clear, the special that broke the gem; for a Fire, the special that set this one off. -1 when none did.
        /// </summary>
        public int Cause => _causePlusOne - 1;

        private BoardStep(BoardStepKind kind, PieceColor color, PieceKind specialKind, GridPosition from, GridPosition to, int cause = -1)
        {
            _causePlusOne = cause + 1;
            Kind = kind;
            Color = color;
            SpecialKind = specialKind;
            From = from;
            To = to;
        }

        public static BoardStep Clear(PieceColor color, GridPosition position, int cause = -1)
        {
            return new BoardStep(BoardStepKind.Clear, color, PieceKind.Normal, position, position, cause);
        }

        /// <summary>The special gem at position fires. cause is the Fire that set it off, or -1 if it was matched.</summary>
        public static BoardStep Fire(PieceColor color, PieceKind specialKind, GridPosition position, int cause = -1)
        {
            return new BoardStep(BoardStepKind.Fire, color, specialKind, position, position, cause);
        }

        /// <summary>A gem cleared as part of a match that makes a special gem: it merges into the special gem's cell.</summary>
        public static BoardStep ClearInto(PieceColor color, GridPosition position, GridPosition specialCell)
        {
            return new BoardStep(BoardStepKind.Clear, color, PieceKind.Normal, position, specialCell);
        }

        /// <summary>True for a clear that merges into a new special gem instead of vanishing where it is.</summary>
        public bool MergesIntoSpecial => Kind == BoardStepKind.Clear && To != From;

        public static BoardStep Fall(PieceColor color, GridPosition from, GridPosition to)
        {
            return new BoardStep(BoardStepKind.Fall, color, PieceKind.Normal, from, to);
        }

        public static BoardStep Spawn(PieceColor color, GridPosition position)
        {
            return new BoardStep(BoardStepKind.Spawn, color, PieceKind.Normal, position, position);
        }

        /// <summary>A normal gem on the board turns into a special gem, staying in its cell.</summary>
        public static BoardStep Create(PieceColor color, PieceKind specialKind, GridPosition position)
        {
            return new BoardStep(BoardStepKind.Create, color, specialKind, position, position);
        }
    }
}

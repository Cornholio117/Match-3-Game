namespace Game.Core.Board
{
    /// <summary>What a tap on the board did to the selection.</summary>
    public enum TapResultKind
    {
        /// <summary>The tapped gem is now the selected one.</summary>
        Selected = 0,

        /// <summary>The selected gem was tapped again, so nothing is selected now.</summary>
        Deselected = 1,

        /// <summary>A neighbour of the selected gem was tapped: the two should swap. Nothing is selected now.</summary>
        Swap = 2
    }

    /// <summary>The result of one tap: what happened and, for a swap, which two cells.</summary>
    public readonly struct TapResult
    {
        public TapResultKind Kind { get; }
        public GridPosition First { get; }
        public GridPosition Second { get; }

        public TapResult(TapResultKind kind, GridPosition first, GridPosition second)
        {
            Kind = kind;
            First = first;
            Second = second;
        }
    }

    /// <summary>
    /// The tap-tap way to move: tap a gem to select it, tap a neighbour to swap them, tap the same gem again to let it
    /// go, or tap any other gem to select that one instead. Plain rules, no engine, so they are tested on their own.
    /// </summary>
    public sealed class TapSelection
    {
        public bool HasSelection { get; private set; }

        /// <summary>The selected cell; only meaningful while HasSelection is true.</summary>
        public GridPosition Selected { get; private set; }

        public TapResult Tap(GridPosition cell)
        {
            if (HasSelection && cell == Selected)
            {
                Clear();
                return new TapResult(TapResultKind.Deselected, cell, cell);
            }

            if (HasSelection && AreNeighbours(Selected, cell))
            {
                var first = Selected;
                Clear();
                return new TapResult(TapResultKind.Swap, first, cell);
            }

            HasSelection = true;
            Selected = cell;
            return new TapResult(TapResultKind.Selected, cell, cell);
        }

        public void Clear()
        {
            HasSelection = false;
        }

        // Side by side or one above the other; diagonal cells are not neighbours.
        private static bool AreNeighbours(GridPosition a, GridPosition b)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return dx * dx + dy * dy == 1;
        }
    }
}

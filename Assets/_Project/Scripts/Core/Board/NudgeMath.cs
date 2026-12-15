using System;

namespace Game.Core.Board
{
    /// <summary>
    /// The maths of a small shove: when something hits a gem, the gems around it are pushed away from it for a moment.
    /// Which gems are pushed, and in which direction, is decided here so it can be tested; the view only moves them.
    /// </summary>
    public static class NudgeMath
    {
        /// <summary>True for a gem within radius cells of the centre (a square around it), not counting the centre itself.</summary>
        public static bool InRange(GridPosition cell, GridPosition center, int radius)
        {
            if (cell.Equals(center))
                return false;

            return Math.Abs(cell.X - center.X) <= radius && Math.Abs(cell.Y - center.Y) <= radius;
        }

        /// <summary>
        /// How far a gem is pushed (x right, y up, in cell units): straight away from the centre by distance. A diagonal
        /// gem is pushed the same distance as a straight one, not 1.4 times as far. The centre itself does not move.
        /// </summary>
        public static void Offset(GridPosition cell, GridPosition center, float distance, out float x, out float y)
        {
            var dx = cell.X - center.X;
            var dy = cell.Y - center.Y;
            if (dx == 0 && dy == 0)
            {
                x = 0f;
                y = 0f;
                return;
            }

            var length = (float)Math.Sqrt(dx * dx + dy * dy);
            x = dx / length * distance;
            y = dy / length * distance;
        }
    }
}

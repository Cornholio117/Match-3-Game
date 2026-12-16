using System;
using System.Collections.Generic;

namespace Game.Core.Board
{
    /// <summary>
    /// One wave of a turn, as a range of the turn's recorded steps: its Fire steps (if any), its Clear steps and the Create steps
    /// that follow (its falls and spawns are not part of it). Number counts waves from 1 within the turn, which is the
    /// cascade multiplier ScoreRules uses. A small struct over the shared step list, so passing it creates no garbage.
    /// </summary>
    public readonly struct BoardWave
    {
        public List<BoardStep> Steps { get; }

        /// <summary>Index of the first step of the wave.</summary>
        public int Start { get; }

        /// <summary>Index just after the last step of the wave.</summary>
        public int End { get; }

        /// <summary>1 for the first wave of the turn, 2 for the next, and so on.</summary>
        public int Number { get; }

        public BoardWave(List<BoardStep> steps, int start, int end, int number)
        {
            Steps = steps ?? throw new ArgumentNullException(nameof(steps));
            if (start < 0 || end < start || end > steps.Count)
                throw new ArgumentOutOfRangeException(nameof(start));
            if (number < 1)
                throw new ArgumentOutOfRangeException(nameof(number));

            Start = start;
            End = end;
            Number = number;
        }

        /// <summary>
        /// Reads the wave that begins at start: any Fire steps, the Clear steps, and the Create steps right after them.
        /// Returns false when no wave begins there.
        /// </summary>
        public static bool TryRead(List<BoardStep> steps, int start, int number, out BoardWave wave)
        {
            wave = default;
            if (steps == null || start < 0 || start >= steps.Count)
                return false;

            // A wave that fires special gems records its Fire steps first, then its clears.
            var end = start;
            while (end < steps.Count && steps[end].Kind == BoardStepKind.Fire)
                end++;
            if (end >= steps.Count || steps[end].Kind != BoardStepKind.Clear)
                return false;

            while (end < steps.Count && steps[end].Kind == BoardStepKind.Clear)
                end++;
            while (end < steps.Count && steps[end].Kind == BoardStepKind.Create)
                end++;

            wave = new BoardWave(steps, start, end, number);
            return true;
        }

        /// <summary>How many gems of this colour the wave clears.</summary>
        public int CountCleared(PieceColor color)
        {
            var count = 0;
            for (var i = Start; i < End; i++)
            {
                if (Steps[i].Kind == BoardStepKind.Clear && Steps[i].Color == color)
                    count++;
            }

            return count;
        }

        /// <summary>The middle of the cleared cells, in cell units (x across, y up). Where the wave's points are shown.</summary>
        public void GetCenter(out float x, out float y)
        {
            var sumX = 0f;
            var sumY = 0f;
            var count = 0;
            for (var i = Start; i < End; i++)
            {
                if (Steps[i].Kind != BoardStepKind.Clear)
                    continue;

                sumX += Steps[i].From.X;
                sumY += Steps[i].From.Y;
                count++;
            }

            x = count == 0 ? 0f : sumX / count;
            y = count == 0 ? 0f : sumY / count;
        }
    }
}

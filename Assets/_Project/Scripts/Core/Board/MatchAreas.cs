using System;
using System.Collections.Generic;

namespace Game.Core.Board
{
    /// <summary>One block of touching cleared cells in a wave: its bounds in cells, how many gems, and its commonest colour.</summary>
    public readonly struct MatchArea
    {
        public int MinX { get; }
        public int MinY { get; }
        public int MaxX { get; }
        public int MaxY { get; }
        public int CellCount { get; }
        public PieceColor MainColor { get; }

        public int Width => MaxX - MinX + 1;
        public int Height => MaxY - MinY + 1;

        /// <summary>The middle of the area in cell units (cell (0,0) is centred on 0,0).</summary>
        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterY => (MinY + MaxY) * 0.5f;

        public MatchArea(int minX, int minY, int maxX, int maxY, int cellCount, PieceColor mainColor)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
            CellCount = cellCount;
            MainColor = mainColor;
        }
    }

    /// <summary>
    /// Groups the gems a wave clears into areas of touching cells (side by side, not diagonal), so an effect can cover
    /// each match once: a row of three is one long area, an L is one area, two matches apart are two areas. Its buffers
    /// are reused, so after the first wave on a board, finding areas creates no garbage.
    /// </summary>
    public sealed class MatchAreas
    {
        private static readonly int ColorCount = Enum.GetValues(typeof(PieceColor)).Length;

        // Cells the current wave clears and not yet put in an area, and their colours; indexed y * _width + x.
        private bool[] _marked = new bool[0];
        private PieceColor[] _colors = new PieceColor[0];
        private int[] _stack = new int[0];
        private readonly int[] _colorCounts = new int[ColorCount];
        private int _width;

        /// <summary>Fills results with the wave's areas (clearing it first) and returns how many there are.</summary>
        public int Find(BoardWave wave, List<MatchArea> results)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            results.Clear();
            var steps = wave.Steps;
            if (steps == null)
                return 0;

            EnsureSize(steps, wave.Start, wave.End);
            Mark(steps, wave.Start, wave.End);

            // Each cleared cell still marked starts a new area; filling it unmarks every cell it reaches.
            for (var i = wave.Start; i < wave.End; i++)
            {
                if (!BreaksNow(steps[i]))
                    continue;

                var start = Index(steps[i].From.X, steps[i].From.Y);
                if (_marked[start])
                    results.Add(Fill(start));
            }

            return results.Count;
        }

        private MatchArea Fill(int start)
        {
            Array.Clear(_colorCounts, 0, _colorCounts.Length);
            var height = _marked.Length / _width;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue, count = 0;

            var top = 0;
            Take(start, ref top);

            while (top > 0)
            {
                var index = _stack[--top];
                var x = index % _width;
                var y = index / _width;
                count++;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;

                if (x > 0 && _marked[index - 1]) Take(index - 1, ref top);
                if (x < _width - 1 && _marked[index + 1]) Take(index + 1, ref top);
                if (y > 0 && _marked[index - _width]) Take(index - _width, ref top);
                if (y < height - 1 && _marked[index + _width]) Take(index + _width, ref top);
            }

            return new MatchArea(minX, minY, maxX, maxY, count, CommonestColor());
        }

        // Unmarks a cell as it joins the area, so each cell enters the stack once and the stack never outgrows the grid.
        private void Take(int index, ref int top)
        {
            _marked[index] = false;
            _colorCounts[(int)_colors[index]]++;
            _stack[top++] = index;
        }

        private PieceColor CommonestColor()
        {
            var best = 0;
            for (var c = 1; c < _colorCounts.Length; c++)
            {
                if (_colorCounts[c] > _colorCounts[best])
                    best = c;
            }

            return (PieceColor)best;
        }

        private void Mark(List<BoardStep> steps, int start, int end)
        {
            for (var i = start; i < end; i++)
            {
                if (!BreaksNow(steps[i]))
                    continue;

                var index = Index(steps[i].From.X, steps[i].From.Y);
                _marked[index] = true;
                _colors[index] = steps[i].Color;
            }
        }

        // The grid only grows (first wave, or a bigger board): one allocation then, none per wave after that.
        private void EnsureSize(List<BoardStep> steps, int start, int end)
        {
            int maxX = 0, maxY = 0;
            for (var i = start; i < end; i++)
            {
                if (!BreaksNow(steps[i])) continue;
                if (steps[i].From.X > maxX) maxX = steps[i].From.X;
                if (steps[i].From.Y > maxY) maxY = steps[i].From.Y;
            }

            var height = _width == 0 ? 0 : _marked.Length / _width;
            if (maxX < _width && maxY < height)
                return;

            var newWidth = Math.Max(_width, maxX + 1);
            var newHeight = Math.Max(height, maxY + 1);
            _width = newWidth;
            _marked = new bool[newWidth * newHeight];
            _colors = new PieceColor[newWidth * newHeight];
            _stack = new int[newWidth * newHeight];
        }

        // Gems a special gem breaks go later, one by one as its effect reaches them, so they are not part of an area.
        private static bool BreaksNow(BoardStep step) => step.Kind == BoardStepKind.Clear && step.Cause < 0;

        private int Index(int x, int y) => y * _width + x;
    }
}

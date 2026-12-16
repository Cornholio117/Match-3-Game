using System;

namespace Game.Core.Board
{
    /// <summary>
    /// The maths behind how gems move on screen, kept free of the engine so it can be tested: how long a fall takes,
    /// and how a gem grows, shrinks and squashes over time. Every curve takes t from 0 (start) to 1 (end).
    /// </summary>
    public static class BoardMotion
    {
        /// <summary>
        /// Where a gem being pulled into a black hole is at time t (0 to 1), relative to the hole's centre. It starts at
        /// (startX, startY), turns clockwise (y pointing up) by up to the given number of turns and speeds up as it closes in.
        /// </summary>
        public static void SpiralIn(float t, float startX, float startY, float turns, out float x, out float y)
        {
            var pull = EaseInQuad(t);
            var angle = -turns * 2.0 * Math.PI * pull;
            var cos = (float)Math.Cos(angle);
            var sin = (float)Math.Sin(angle);
            var left = 1f - pull;
            x = (startX * cos - startY * sin) * left;
            y = (startX * sin + startY * cos) * left;
        }

        /// <summary>Starts fast and settles softly: for gems that slide to a place (a swap).</summary>
        public static float EaseOutQuad(float t)
        {
            t = Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>Starts slowly and speeds up: what a falling object does, so the position is t squared.</summary>
        public static float EaseInQuad(float t)
        {
            t = Clamp01(t);
            return t * t;
        }

        /// <summary>
        /// Seconds to fall this many cells from rest under constant gravity (cells per second squared). A longer fall
        /// takes longer, but not in proportion: distance = gravity * seconds^2 / 2.
        /// </summary>
        public static float FallSeconds(float cells, float gravity)
        {
            if (cells <= 0f)
                return 0f;

            if (gravity <= 0f)
                throw new ArgumentOutOfRangeException(nameof(gravity));

            return (float)Math.Sqrt(2f * cells / gravity);
        }

        /// <summary>
        /// The size of a cleared gem: it first grows to anticipationPeak (during the first anticipationShare of the
        /// time), then shrinks to nothing. Starting a shrink with a small grow makes it read as a "pop".
        /// </summary>
        public static float ClearScale(float t, float anticipationPeak, float anticipationShare)
        {
            t = Clamp01(t);
            if (anticipationShare <= 0f || anticipationShare >= 1f)
                return 1f - EaseInQuad(t);

            if (t < anticipationShare)
                return 1f + (anticipationPeak - 1f) * EaseOutQuad(t / anticipationShare);

            return anticipationPeak * (1f - EaseInQuad((t - anticipationShare) / (1f - anticipationShare)));
        }

        /// <summary>Starts gently, moves, and arrives gently: for a swap that is refused, which should feel unhurried.</summary>
        public static float EaseInOutSine(float t)
        {
            t = Clamp01(t);
            return (float)(0.5 - 0.5 * Math.Cos(t * Math.PI));
        }

        /// <summary>How far a shoved gem has moved, from 0 (at rest) to 1 (furthest, in the middle) and back to 0: a half sine.</summary>
        public static float NudgeAmount(float t)
        {
            return (float)Math.Sin(Clamp01(t) * Math.PI);
        }

        /// <summary>A half sine: 1 grows to peak in the middle and settles back, for the pop of a new special gem.</summary>
        public static float PopScale(float t, float peak)
        {
            return 1f + (peak - 1f) * (float)Math.Sin(Clamp01(t) * Math.PI);
        }

        /// <summary>0 at the start, 1 in the middle, 0 at the end: how deep a landing squash is at time t.</summary>
        public static float SquashAmount(float t)
        {
            return (float)Math.Sin(Clamp01(t) * Math.PI);
        }

        /// <summary>The start delay of a column, so a wave of motion sweeps from the left edge to the right.</summary>
        public static float ColumnDelay(int column, float secondsPerColumn)
        {
            return Math.Max(0, column) * secondsPerColumn;
        }

        private static float Clamp01(float t)
        {
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }
    }
}

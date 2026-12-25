using System;
using System.Collections.Generic;

namespace Game.Core.Haptics
{
    /// <summary>A buzz made of segments played back to back, each with its own length and strength.</summary>
    public sealed class HapticPattern
    {
        /// <summary>The strongest amplitude Android accepts.</summary>
        public const int MaxAmplitude = 255;

        /// <summary>Length of each segment in milliseconds. Do not change the contents.</summary>
        public long[] Milliseconds { get; }

        /// <summary>Strength of each segment, 0 (a silent gap) to 255. Do not change the contents.</summary>
        public int[] Amplitudes { get; }

        public HapticPattern(long[] milliseconds, int[] amplitudes)
        {
            if (milliseconds == null)
                throw new ArgumentNullException(nameof(milliseconds));
            if (amplitudes == null)
                throw new ArgumentNullException(nameof(amplitudes));
            if (milliseconds.Length == 0 || milliseconds.Length != amplitudes.Length)
                throw new ArgumentException("Each segment needs one length and one strength.");

            for (var i = 0; i < milliseconds.Length; i++)
            {
                if (milliseconds[i] < 1)
                    throw new ArgumentOutOfRangeException(nameof(milliseconds));
                if (amplitudes[i] < 0 || amplitudes[i] > MaxAmplitude)
                    throw new ArgumentOutOfRangeException(nameof(amplitudes));
            }

            Milliseconds = milliseconds;
            Amplitudes = amplitudes;
        }

        /// <summary>
        /// The same buzz for phones that cannot vary strength: alternating lengths of off and on, starting with off.
        /// </summary>
        public long[] ToOffOnTimings()
        {
            var timings = new List<long> { 0 };
            for (var i = 0; i < Milliseconds.Length; i++)
            {
                // Even positions are off, odd ones on; a segment of the same sort as the last one extends it.
                var on = Amplitudes[i] > 0;
                if (on == (timings.Count % 2 == 0))
                    timings[timings.Count - 1] += Milliseconds[i];
                else
                    timings.Add(Milliseconds[i]);
            }

            return timings.ToArray();
        }

        public long TotalMilliseconds
        {
            get
            {
                long total = 0;
                for (var i = 0; i < Milliseconds.Length; i++)
                    total += Milliseconds[i];
                return total;
            }
        }
    }
}

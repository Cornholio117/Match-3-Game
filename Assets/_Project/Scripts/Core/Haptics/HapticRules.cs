using System;
using System.Collections.Generic;
using Game.Core.Board;

namespace Game.Core.Haptics
{
    /// <summary>
    /// What vibrates: special gems going off and the pickaxe. Nothing else does. Each is a short tap at the moment of
    /// impact, a little longer and stronger the rarer the gem, so a chain reaction is felt one gem at a time.
    /// </summary>
    public static class HapticRules
    {
        // The shockwave's tap dies away in this many steps.
        private const int FadeSteps = 3;

        /// <summary>The pickaxe hitting a gem.</summary>
        public static HapticPattern Pickaxe(HapticTuning tuning) =>
            new HapticPattern(new long[] { tuning.Pickaxe.Milliseconds }, new[] { tuning.Pickaxe.Amplitude });

        /// <summary>
        /// One buzz holding every hit's tap at its own time, with silence between them. Where taps overlap the stronger
        /// one is felt. With pickaxe, its hit is added at the start. Null when there is nothing to play.
        /// </summary>
        public static HapticPattern Chain(List<HapticHit> hits, bool pickaxe, HapticTuning tuning)
        {
            if (hits == null)
                throw new ArgumentNullException(nameof(hits));

            var pieces = new List<Piece>();
            if (pickaxe)
                pieces.Add(new Piece(0, tuning.Pickaxe.Milliseconds, tuning.Pickaxe.Amplitude));

            for (var i = 0; i < hits.Count; i++)
                AddTap(pieces, hits[i], tuning);

            return pieces.Count == 0 ? null : Flatten(pieces);
        }

        private static void AddTap(List<Piece> pieces, HapticHit hit, HapticTuning tuning)
        {
            HapticTap tap;
            var steps = 1;
            switch (hit.Kind)
            {
                case PieceKind.LineHorizontal:
                case PieceKind.LineVertical:
                    tap = tuning.Line;
                    break;
                case PieceKind.Diagonal:
                    tap = tuning.Diagonal;
                    break;
                case PieceKind.Shockwave:
                    tap = tuning.Shockwave;
                    steps = FadeSteps;
                    break;
                default:
                    return;
            }

            var start = Math.Max(0L, (long)Math.Round(hit.Seconds * 1000f));
            for (var i = 0; i < steps; i++)
            {
                // The last step takes what the division leaves over, so the steps add up to the tap's length.
                var length = i == steps - 1 ? tap.Milliseconds - tap.Milliseconds / steps * i : tap.Milliseconds / steps;
                pieces.Add(new Piece(start, start + length, tap.Amplitude * (steps - i) / steps));
                start += length;
            }
        }

        // Cuts time at every start and end, gives each slice the strongest tap covering it, and joins equal neighbours.
        private static HapticPattern Flatten(List<Piece> pieces)
        {
            var edges = new List<long> { 0 };
            foreach (var piece in pieces)
            {
                edges.Add(piece.Start);
                edges.Add(piece.End);
            }

            edges.Sort();

            var milliseconds = new List<long>();
            var amplitudes = new List<int>();
            for (var i = 1; i < edges.Count; i++)
            {
                var from = edges[i - 1];
                var length = edges[i] - from;
                if (length == 0)
                    continue;

                var amplitude = 0;
                foreach (var piece in pieces)
                {
                    if (piece.Start <= from && from < piece.End)
                        amplitude = Math.Max(amplitude, piece.Amplitude);
                }

                var last = amplitudes.Count - 1;
                if (last >= 0 && amplitudes[last] == amplitude)
                {
                    milliseconds[last] += length;
                }
                else
                {
                    milliseconds.Add(length);
                    amplitudes.Add(amplitude);
                }
            }

            return new HapticPattern(milliseconds.ToArray(), amplitudes.ToArray());
        }

        private readonly struct Piece
        {
            public readonly long Start;
            public readonly long End;
            public readonly int Amplitude;

            public Piece(long start, long end, int amplitude)
            {
                Start = start;
                End = end;
                Amplitude = amplitude;
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Core.Board
{
    /// <summary>How one kind of special gem's effect is timed, in seconds. All zero means it has no effect to wait for.</summary>
    public readonly struct FireTiming
    {
        /// <summary>From ignition until the effect starts to travel.</summary>
        public float Windup { get; }

        /// <summary>How long the effect takes to cross one cell.</summary>
        public float SecondsPerCell { get; }

        /// <summary>From ignition until the firing gem itself breaks.</summary>
        public float Hold { get; }

        /// <summary>From ignition until the effect has completely finished.</summary>
        public float Length { get; }

        public FireTiming(float windup, float secondsPerCell, float hold, float length)
        {
            Windup = windup;
            SecondsPerCell = secondsPerCell;
            Hold = hold;
            Length = length;
        }
    }

    /// <summary>The timing of every kind of special gem, and the pause before a gem hit by another one ignites.</summary>
    public readonly struct FireTimings
    {
        public FireTiming Line { get; }
        public FireTiming Diagonal { get; }
        public FireTiming Shockwave { get; }
        public float ChainDelay { get; }

        public FireTimings(FireTiming line, FireTiming diagonal, FireTiming shockwave, float chainDelay)
        {
            Line = line;
            Diagonal = diagonal;
            Shockwave = shockwave;
            ChainDelay = chainDelay;
        }

        public FireTiming For(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.LineHorizontal:
                case PieceKind.LineVertical:
                    return Line;
                case PieceKind.Diagonal:
                    return Diagonal;
                case PieceKind.Shockwave:
                    return Shockwave;
                default:
                    return default;
            }
        }
    }

    /// <summary>
    /// Works out when things happen in one wave that fires special gems: when each special ignites, and when each
    /// cleared gem breaks (at once if it was matched, or as the effect that breaks it reaches it). The model has already
    /// decided what breaks; this only spreads it over time for the view. Its buffers are reused between waves.
    /// </summary>
    public sealed class FireTimeline
    {
        private float[] _fireTimes = new float[8];
        private float[] _breakTimes = new float[64];
        private List<BoardStep> _steps;
        private int _firstFire;
        private FireTimings _timings;

        /// <summary>How many special gems fire in the wave.</summary>
        public int FireCount { get; private set; }

        /// <summary>How many gems the wave clears.</summary>
        public int ClearCount { get; private set; }

        /// <summary>Seconds from the start of the wave until the last effect has finished. 0 when nothing fires.</summary>
        public float Duration { get; private set; }

        /// <summary>Seconds from the start of the wave until the i-th special gem ignites.</summary>
        public float GetFireTime(int i) => _fireTimes[i];

        /// <summary>Seconds from the start of the wave until the i-th cleared gem breaks.</summary>
        public float GetBreakTime(int i) => _breakTimes[i];

        /// <summary>Reads the wave in steps[start, end): its Fire steps first, then its Clear steps.</summary>
        public void Build(List<BoardStep> steps, int start, int end, FireTimings timings)
        {
            _steps = steps ?? throw new ArgumentNullException(nameof(steps));
            _firstFire = start;
            _timings = timings;
            Duration = 0f;

            var index = start;
            FireCount = 0;
            while (index < end && steps[index].Kind == BoardStepKind.Fire)
            {
                if (FireCount == _fireTimes.Length)
                    Array.Resize(ref _fireTimes, _fireTimes.Length * 2);

                // A special can only be set off by one that fired before it, so its cause already has a time.
                var fire = steps[index];
                var time = fire.Cause < 0 ? 0f : HitTime(fire.Cause, fire.From) + timings.ChainDelay;
                _fireTimes[FireCount++] = time;

                var length = timings.For(fire.SpecialKind).Length;
                if (length > 0f)
                    Duration = Math.Max(Duration, time + length);

                index++;
            }

            ClearCount = 0;
            while (index < end && steps[index].Kind == BoardStepKind.Clear)
            {
                if (ClearCount == _breakTimes.Length)
                    Array.Resize(ref _breakTimes, _breakTimes.Length * 2);

                _breakTimes[ClearCount++] = BreakTime(steps[index]);
                index++;
            }
        }

        private float BreakTime(BoardStep clear)
        {
            // A gem that fires breaks when it has finished firing, whoever set it off. A beam with no colour belongs to
            // no gem (the outer beams of a wide combo), so the ordinary gem it starts on does not wait for it.
            for (var f = 0; f < FireCount; f++)
            {
                var fire = _steps[_firstFire + f];
                if (fire.Color != PieceColor.None && fire.From == clear.From)
                    return _fireTimes[f] + _timings.For(fire.SpecialKind).Hold;
            }

            return clear.Cause < 0 ? 0f : HitTime(clear.Cause, clear.From);
        }

        private float HitTime(int fireIndex, GridPosition cell)
        {
            var fire = _steps[_firstFire + fireIndex];
            var timing = _timings.For(fire.SpecialKind);
            var distance = Math.Max(Math.Abs(cell.X - fire.From.X), Math.Abs(cell.Y - fire.From.Y));
            return _fireTimes[fireIndex] + timing.Windup + distance * timing.SecondsPerCell;
        }
    }
}

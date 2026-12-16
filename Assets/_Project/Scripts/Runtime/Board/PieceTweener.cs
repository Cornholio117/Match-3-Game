using Game.Core.Board;
using UnityEngine;

namespace Game.Runtime.Board
{
    /// <summary>What a gem animation does. Fall moves the gem; the others change its size.</summary>
    public enum PieceMotion
    {
        /// <summary>Drops from one place to another, speeding up like a falling object.</summary>
        Fall = 0,

        /// <summary>Grows a little, shrinks to nothing, then returns the gem to the pool.</summary>
        Clear = 1,

        /// <summary>Grows to a peak and settles back (a new special gem).</summary>
        Pop = 2,

        /// <summary>A short squash when a gem lands.</summary>
        Squash = 3,

        /// <summary>Flies into a new special gem's cell while shrinking, then returns the gem to the pool.</summary>
        Merge = 4,

        /// <summary>A quick shove away from an impact and back to where it was (gems next to a hit).</summary>
        Nudge = 5,

        /// <summary>Spirals clockwise into a black hole while shrinking, then returns the gem to the pool.</summary>
        Suck = 6
    }

    /// <summary>
    /// Runs many short gem animations at the same time, each with its own start time and length, so the board can play
    /// one wave of motion flowing into the next instead of one block after another. It is driven by Tick, holds no
    /// game rules, and creates no garbage while running.
    /// </summary>
    public sealed class PieceTweener
    {
        private struct Tween
        {
            public PieceView Piece;
            public PieceMotion Motion;
            public Vector3 From;
            public Vector3 To;
            public float Start;
            public float Duration;
            public bool HiddenUntilStart;
            public bool Started;
            public bool SetsKind;
            public PieceKind Kind;
            public Sprite Overlay;
        }

        private readonly PiecePool _pool;
        private Tween[] _tweens = new Tween[256];
        private int _count;

        /// <summary>How big a clearing gem grows before it shrinks, relative to normal size.</summary>
        public float ClearPeak { get; set; } = 1.15f;

        /// <summary>The share (0 to 1) of the clear time spent growing before the shrink.</summary>
        public float ClearGrowShare { get; set; } = 0.3f;

        /// <summary>How big a new special gem grows at the peak of its pop.</summary>
        public float PopPeak { get; set; } = 1.35f;

        /// <summary>How much a landing gem is squashed at its deepest (0.1 is 10% shorter and a little wider).</summary>
        public float SquashDepth { get; set; } = 0.12f;

        /// <summary>How much a merging gem has shrunk when it reaches the special gem (0.6 = 40% of its size left).</summary>
        public float MergeShrink { get; set; } = 0.6f;

        /// <summary>How far round a black hole a gem travels on its way in, in turns.</summary>
        public float SuckTurns { get; set; } = 0.75f;

        /// <summary>True while any animation has not finished.</summary>
        public bool HasActive => _count > 0;

        public PieceTweener(PiecePool pool)
        {
            _pool = pool;
        }

        /// <summary>
        /// Schedules an animation that starts at the given time (Time.time) and lasts this long. A new Fall for a gem
        /// replaces its unfinished Fall and continues from where the gem is. hiddenUntilStart keeps the gem invisible
        /// until its start time, so gems waiting above the board are not seen.
        /// </summary>
        public void Add(PieceView piece, PieceMotion motion, Vector3 from, Vector3 to, float start, float duration, bool hiddenUntilStart = false)
        {
            if (motion == PieceMotion.Fall)
                CancelFall(piece);

            if (_count == _tweens.Length)
                System.Array.Resize(ref _tweens, _tweens.Length * 2);

            if (hiddenUntilStart)
                piece.transform.localScale = Vector3.zero;

            _tweens[_count++] = new Tween
            {
                Piece = piece,
                Motion = motion,
                From = from,
                To = to,
                Start = start,
                Duration = Mathf.Max(duration, 0.0001f),
                HiddenUntilStart = hiddenUntilStart
            };
        }

        /// <summary>
        /// Schedules the pop of a new special gem. The gem gets its special kind and mark when the pop starts, so it
        /// changes at the moment the merging gems arrive, not before.
        /// </summary>
        public void AddPop(PieceView piece, float start, float duration, PieceKind kind, Sprite overlay)
        {
            var position = piece.transform.position;
            Add(piece, PieceMotion.Pop, position, position, start, duration);
            ref var tween = ref _tweens[_count - 1];
            tween.SetsKind = true;
            tween.Kind = kind;
            tween.Overlay = overlay;
        }

        /// <summary>Forgets every animation without finishing it (gems that were clearing go back to the pool). Use when the board is rebuilt.</summary>
        public void CancelAll()
        {
            for (var i = 0; i < _count; i++)
            {
                if (_tweens[i].Motion == PieceMotion.Clear || _tweens[i].Motion == PieceMotion.Merge || _tweens[i].Motion == PieceMotion.Suck)
                    _pool.Release(_tweens[i].Piece);
            }

            _count = 0;
        }

        /// <summary>Moves every animation to the state it has at this time and drops the ones that have finished.</summary>
        public void Tick(float now)
        {
            for (var i = 0; i < _count; i++)
            {
                if (!Apply(ref _tweens[i], now))
                    continue;

                // Finished: remove it but keep the order, so a later animation of the same gem still wins over an earlier one.
                for (var j = i; j < _count - 1; j++)
                    _tweens[j] = _tweens[j + 1];

                _count--;
                i--;
            }
        }

        // Returns true when the animation has finished.
        private bool Apply(ref Tween tween, float now)
        {
            var elapsed = now - tween.Start;
            if (elapsed < 0f)
                return false;

            var piece = tween.Piece;
            if (!tween.Started)
            {
                tween.Started = true;
                if (tween.HiddenUntilStart)
                    piece.transform.localScale = Vector3.one;
                if (tween.SetsKind)
                    piece.SetKind(tween.Kind, tween.Overlay);
            }

            var t = elapsed / tween.Duration;
            switch (tween.Motion)
            {
                case PieceMotion.Fall:
                    piece.transform.position = Vector3.Lerp(tween.From, tween.To, BoardMotion.EaseInQuad(t));
                    if (t < 1f)
                        return false;

                    piece.transform.position = tween.To;
                    return true;

                case PieceMotion.Clear:
                    if (t >= 1f)
                    {
                        _pool.Release(piece);
                        return true;
                    }

                    var clearScale = BoardMotion.ClearScale(t, ClearPeak, ClearGrowShare);
                    piece.transform.localScale = new Vector3(clearScale, clearScale, 1f);
                    return false;

                case PieceMotion.Merge:
                    if (t >= 1f)
                    {
                        _pool.Release(piece);
                        return true;
                    }

                    // Speeds up into the special gem (like being pulled in) and shrinks on the way.
                    var pull = BoardMotion.EaseInQuad(t);
                    piece.transform.position = Vector3.Lerp(tween.From, tween.To, pull);
                    var mergeScale = 1f - MergeShrink * pull;
                    piece.transform.localScale = new Vector3(mergeScale, mergeScale, 1f);
                    return false;

                case PieceMotion.Suck:
                    if (t >= 1f)
                    {
                        _pool.Release(piece);
                        return true;
                    }

                    BoardMotion.SpiralIn(t, tween.From.x - tween.To.x, tween.From.y - tween.To.y, SuckTurns, out var spiralX, out var spiralY);
                    piece.transform.position = new Vector3(tween.To.x + spiralX, tween.To.y + spiralY, tween.From.z);
                    var suckScale = 1f - BoardMotion.EaseInQuad(t);
                    piece.transform.localScale = new Vector3(suckScale, suckScale, 1f);
                    return false;

                case PieceMotion.Nudge:
                    if (t >= 1f)
                    {
                        piece.transform.position = tween.From;
                        return true;
                    }

                    piece.transform.position = Vector3.Lerp(tween.From, tween.To, BoardMotion.NudgeAmount(t));
                    return false;

                case PieceMotion.Pop:
                    if (t >= 1f)
                    {
                        piece.transform.localScale = Vector3.one;
                        return true;
                    }

                    var popScale = BoardMotion.PopScale(t, PopPeak);
                    piece.transform.localScale = new Vector3(popScale, popScale, 1f);
                    return false;

                default:
                    if (t >= 1f)
                    {
                        piece.transform.localScale = Vector3.one;
                        return true;
                    }

                    // Shorter and a little wider at the deepest point, around the gem's centre.
                    var squash = BoardMotion.SquashAmount(t) * SquashDepth;
                    piece.transform.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f);
                    return false;
            }
        }

        private void CancelFall(PieceView piece)
        {
            for (var i = 0; i < _count; i++)
            {
                if (_tweens[i].Piece != piece || _tweens[i].Motion != PieceMotion.Fall)
                    continue;

                for (var j = i; j < _count - 1; j++)
                    _tweens[j] = _tweens[j + 1];

                _count--;
                i--;
            }
        }
    }
}

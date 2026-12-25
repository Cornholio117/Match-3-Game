using Game.Core.Board;

namespace Game.Core.Haptics
{
    /// <summary>One thing that will be felt: a gem of this kind blasting, this long from now.</summary>
    public readonly struct HapticHit
    {
        public PieceKind Kind { get; }
        public float Seconds { get; }

        public HapticHit(PieceKind kind, float seconds)
        {
            Kind = kind;
            Seconds = seconds;
        }
    }
}

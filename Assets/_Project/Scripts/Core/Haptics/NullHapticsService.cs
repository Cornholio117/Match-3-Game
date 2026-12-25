namespace Game.Core.Haptics
{
    /// <summary>Stand-in for the Editor, other platforms and tests. Nothing vibrates.</summary>
    public sealed class NullHapticsService : IHapticsService
    {
        public void Play(HapticPattern pattern)
        {
        }
    }
}

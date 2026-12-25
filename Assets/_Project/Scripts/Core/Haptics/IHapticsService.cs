namespace Game.Core.Haptics
{
    /// <summary>Vibrates the device, so game code never touches the platform API.</summary>
    public interface IHapticsService
    {
        /// <summary>Plays a buzz. A new one replaces any that is still running.</summary>
        void Play(HapticPattern pattern);
    }
}

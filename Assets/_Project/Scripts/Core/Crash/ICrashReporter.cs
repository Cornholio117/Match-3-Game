namespace Game.Core.Crash
{
    /// <summary>
    /// Gives a crash report its story. When the game crashes, the notes written here travel with the report, so the crash can be
    /// found and reproduced.
    /// </summary>
    public interface ICrashReporter
    {
        /// <summary>A short note ("level 4 started"). The latest notes are kept with a crash report.</summary>
        void Log(string breadcrumb);

        /// <summary>A named fact about the player's session that is attached to a crash report ("level" = "4").</summary>
        void SetKey(string key, string value);
    }
}

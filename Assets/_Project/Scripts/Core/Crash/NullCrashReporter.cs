namespace Game.Core.Crash
{
    /// <summary>Stand-in for the Editor and tests. Records nothing.</summary>
    public sealed class NullCrashReporter : ICrashReporter
    {
        public void Log(string breadcrumb)
        {
        }

        public void SetKey(string key, string value)
        {
        }
    }
}

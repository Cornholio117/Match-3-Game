namespace Game.Core.Services
{
    /// <summary>Stand-in used in the Editor, so playing while developing does not fill the dashboard. Records nothing.</summary>
    public sealed class NullAnalyticsService : IAnalyticsService
    {
        public void LogEvent(string name, params AnalyticsParameter[] parameters)
        {
            // Intentionally empty: nothing is sent.
        }
    }
}

namespace Game.Core.Services
{
    /// <summary>One detail sent with an analytics event: a name and either a whole number or a text.</summary>
    public readonly struct AnalyticsParameter
    {
        public string Name { get; }

        /// <summary>The text value; null when the parameter is a number.</summary>
        public string Text { get; }

        public long Number { get; }

        public AnalyticsParameter(string name, long number)
        {
            Name = name;
            Text = null;
            Number = number;
        }

        public AnalyticsParameter(string name, string text)
        {
            Name = name;
            Text = text;
            Number = 0;
        }
    }

    /// <summary>Records game events (level started, level won) for analytics.</summary>
    public interface IAnalyticsService
    {
        void LogEvent(string name, params AnalyticsParameter[] parameters);
    }
}

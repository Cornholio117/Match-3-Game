namespace Game.Core.Services
{
    /// <summary>One detail sent with an analytics event: a name and either a whole number or a text.</summary>
    public readonly struct AnalyticsParameter
    {
        public string Name { get; }

        /// <summary>The text value; null when the parameter is a number.</summary>
        public string Text { get; }

        public long Number { get; }

        /// <summary>The decimal value (for money); 0 when the parameter is a whole number or a text.</summary>
        public double Decimal { get; }

        /// <summary>True when the parameter is a decimal number.</summary>
        public bool IsDecimal { get; }

        public AnalyticsParameter(string name, long number)
        {
            Name = name;
            Text = null;
            Number = number;
            Decimal = 0;
            IsDecimal = false;
        }

        public AnalyticsParameter(string name, string text)
        {
            Name = name;
            Text = text;
            Number = 0;
            Decimal = 0;
            IsDecimal = false;
        }

        public AnalyticsParameter(string name, double value)
        {
            Name = name;
            Text = null;
            Number = 0;
            Decimal = value;
            IsDecimal = true;
        }
    }

    /// <summary>Records game events (level started, level won) for analytics.</summary>
    public interface IAnalyticsService
    {
        void LogEvent(string name, params AnalyticsParameter[] parameters);
    }
}

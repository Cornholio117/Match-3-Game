using System.Collections.Generic;
using System.Linq;
using Game.Core.Services;

namespace Game.Tests.EditMode.Analytics
{
    /// <summary>Remembers every event instead of sending it, so a test can look at what would have been sent.</summary>
    public sealed class FakeAnalyticsService : IAnalyticsService
    {
        private readonly List<(string Name, AnalyticsParameter[] Parameters)> _events = new List<(string, AnalyticsParameter[])>();

        public List<string> Names => _events.Select(e => e.Name).ToList();

        public void LogEvent(string name, params AnalyticsParameter[] parameters)
        {
            _events.Add((name, parameters));
        }

        public long Number(int eventIndex, string parameter) => Find(eventIndex, parameter).Number;

        public string Text(int eventIndex, string parameter) => Find(eventIndex, parameter).Text;

        public double Decimal(int eventIndex, string parameter) => Find(eventIndex, parameter).Decimal;

        private AnalyticsParameter Find(int eventIndex, string parameter)
        {
            return _events[eventIndex].Parameters.Single(p => p.Name == parameter);
        }
    }
}

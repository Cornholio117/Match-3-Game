using System.Collections.Generic;
using Game.Core.Crash;

namespace Game.Tests.EditMode.Remote
{
    /// <summary>Remembers the notes and keys instead of sending them.</summary>
    public sealed class FakeCrashReporter : ICrashReporter
    {
        public readonly List<string> Breadcrumbs = new List<string>();
        public readonly Dictionary<string, string> Keys = new Dictionary<string, string>();

        public void Log(string breadcrumb) => Breadcrumbs.Add(breadcrumb);

        public void SetKey(string key, string value) => Keys[key] = value;
    }
}

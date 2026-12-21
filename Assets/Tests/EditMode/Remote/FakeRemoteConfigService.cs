using System;
using System.Collections.Generic;
using Game.Core.Remote;

namespace Game.Tests.EditMode.Remote
{
    /// <summary>A remote config a test controls: the test decides which values the "server" has.</summary>
    public sealed class FakeRemoteConfigService : IRemoteConfigService
    {
        private readonly Dictionary<string, int> _values = new Dictionary<string, int>();

        public int Fetches { get; private set; }

        public event Action ValuesChanged;

        public void Set(string key, int value)
        {
            _values[key] = value;
            ValuesChanged?.Invoke();
        }

        public void Fetch() => Fetches++;

        public bool TryGetInt(string key, out int value) => _values.TryGetValue(key, out value);
    }
}

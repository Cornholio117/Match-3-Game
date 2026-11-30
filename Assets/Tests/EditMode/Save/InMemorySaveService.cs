using System.Collections.Generic;
using Game.Core.Services;

namespace Game.Tests.EditMode.Save
{
    /// <summary>A save service that keeps everything in a dictionary, so tests need no files.</summary>
    public sealed class InMemorySaveService : ISaveService
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        public int SaveCalls { get; private set; }

        public void Save(string key, string json)
        {
            SaveCalls++;
            _values[key] = json;
        }

        public bool TryLoad(string key, out string json)
        {
            return _values.TryGetValue(key, out json);
        }

        public void Delete(string key)
        {
            _values.Remove(key);
        }

        public bool Has(string key)
        {
            return _values.ContainsKey(key);
        }

        public string Get(string key)
        {
            return _values[key];
        }
    }
}

using System;

namespace Game.Core.Remote
{
    /// <summary>Stand-in for the Editor and tests: it has no server values, so the game always uses its built-in ones.</summary>
    public sealed class NullRemoteConfigService : IRemoteConfigService
    {
        public event Action ValuesChanged
        {
            add { }
            remove { }
        }

        public void Fetch()
        {
        }

        public bool TryGetInt(string key, out int value)
        {
            value = 0;
            return false;
        }
    }
}

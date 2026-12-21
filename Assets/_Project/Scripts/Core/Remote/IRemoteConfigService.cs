using System;

namespace Game.Core.Remote
{
    /// <summary>
    /// Settings that live on a server, so a number can be changed without a new version of the game. The game always has a
    /// built-in value to fall back on: the server may be unreachable, empty, or wrong.
    /// </summary>
    public interface IRemoteConfigService
    {
        /// <summary>Raised when new values have been downloaded and are ready to read.</summary>
        event Action ValuesChanged;

        /// <summary>Starts downloading the latest values. The game does not wait for it.</summary>
        void Fetch();

        /// <summary>Reads a whole number. False when the server has no value for the key, or none has been downloaded yet.</summary>
        bool TryGetInt(string key, out int value);
    }
}

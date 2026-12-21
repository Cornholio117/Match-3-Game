using System;

namespace Game.Core.Remote
{
    /// <summary>
    /// Picks the number of moves for a level: the server's value if it is sane, otherwise the one built into the game. The
    /// server can be unreachable, silent or simply wrong (a typo of 0 or 5000), and the players must never pay for that.
    /// </summary>
    public sealed class RemoteTuning
    {
        public const int DefaultMinMoves = 1;
        public const int DefaultMaxMoves = 99;

        private readonly IRemoteConfigService _remote;
        private readonly int _minMoves;
        private readonly int _maxMoves;

        public RemoteTuning(IRemoteConfigService remote, int minMoves = DefaultMinMoves, int maxMoves = DefaultMaxMoves)
        {
            if (minMoves < 1 || maxMoves < minMoves)
                throw new ArgumentOutOfRangeException(nameof(maxMoves), "The range of allowed moves must start at 1 or more and not be empty.");

            _remote = remote ?? throw new ArgumentNullException(nameof(remote));
            _minMoves = minMoves;
            _maxMoves = maxMoves;
        }

        /// <summary>The key of a level's moves on the server. Levels are counted from 1 there, as the player sees them.</summary>
        public static string MovesKey(int levelIndex) => "moves_level_" + (levelIndex + 1);

        /// <summary>
        /// The moves for a level. Read it when a level starts and keep the answer for that attempt: a value that arrives
        /// from the server later must not change a level that is already being played.
        /// </summary>
        public int MovesFor(int levelIndex, int builtInMoves)
        {
            if (_remote.TryGetInt(MovesKey(levelIndex), out var fromServer) && fromServer >= _minMoves && fromServer <= _maxMoves)
                return fromServer;

            return builtInMoves;
        }
    }
}

using System;

namespace Game.Core.Save
{
    /// <summary>
    /// What is written to disk, as plain data: the format version and the best stars per level. It carries a version
    /// so an older save can be upgraded when the format changes instead of being thrown away.
    /// </summary>
    public sealed class SaveSnapshot
    {
        public int Version { get; }

        /// <summary>The best stars (0 to 3) of each level, in level order. Treat it as read-only.</summary>
        public int[] LevelStars { get; }

        public SaveSnapshot(int version, int[] levelStars)
        {
            Version = version;
            LevelStars = levelStars ?? throw new ArgumentNullException(nameof(levelStars));
        }
    }
}

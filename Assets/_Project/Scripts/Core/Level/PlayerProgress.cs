using System;

namespace Game.Core.Level
{
    /// <summary>
    /// What the player has achieved: the best stars on each level, and so which levels are unlocked. Level 1 is always
    /// open; a level opens when the one before it has at least one star. ProgressStore saves and restores it.
    /// </summary>
    public sealed class PlayerProgress
    {
        private readonly int[] _stars;

        /// <summary>Raised with the level index when its best stars went up.</summary>
        public event Action<int> LevelStarsChanged;

        public int LevelCount => _stars.Length;

        public int TotalStars
        {
            get
            {
                var total = 0;
                for (var i = 0; i < _stars.Length; i++)
                    total += _stars[i];

                return total;
            }
        }

        /// <summary>
        /// The next level to beat: the first unlocked level with no stars yet. -1 when every level has stars, so the
        /// map marks no level as current once the game is finished.
        /// </summary>
        public int CurrentLevelIndex
        {
            get
            {
                for (var i = 0; i < _stars.Length; i++)
                {
                    if (_stars[i] == 0 && IsUnlocked(i))
                        return i;
                }

                return -1;
            }
        }

        public PlayerProgress(int levelCount)
        {
            if (levelCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(levelCount));

            _stars = new int[levelCount];
        }

        public int GetStars(int levelIndex)
        {
            CheckIndex(levelIndex);
            return _stars[levelIndex];
        }

        public bool IsUnlocked(int levelIndex)
        {
            CheckIndex(levelIndex);
            return levelIndex == 0 || _stars[levelIndex - 1] >= 1;
        }

        public bool HasNextLevel(int levelIndex)
        {
            CheckIndex(levelIndex);
            return levelIndex + 1 < _stars.Length;
        }

        /// <summary>A copy of the best stars of every level, in level order (for saving).</summary>
        public int[] ToArray()
        {
            var copy = new int[_stars.Length];
            Array.Copy(_stars, copy, _stars.Length);
            return copy;
        }

        /// <summary>
        /// Applies saved stars. Values are clamped to 0..3, levels the game does not have are ignored, and stars
        /// already earned are never lowered. LevelStarsChanged is raised for each level that went up, so screens refresh.
        /// </summary>
        public void Restore(int[] savedStars)
        {
            if (savedStars == null)
                throw new ArgumentNullException(nameof(savedStars));

            var count = Math.Min(savedStars.Length, _stars.Length);
            for (var i = 0; i < count; i++)
            {
                var stars = Math.Max(0, Math.Min(StarRating.MaxStars, savedStars[i]));
                RecordResult(i, stars);
            }
        }

        /// <summary>Keeps the best result. Returns true when the stars on that level went up.</summary>
        public bool RecordResult(int levelIndex, int stars)
        {
            CheckIndex(levelIndex);
            if (stars < 0 || stars > StarRating.MaxStars)
                throw new ArgumentOutOfRangeException(nameof(stars));

            if (stars <= _stars[levelIndex])
                return false;

            _stars[levelIndex] = stars;
            LevelStarsChanged?.Invoke(levelIndex);
            return true;
        }

        private void CheckIndex(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= _stars.Length)
                throw new ArgumentOutOfRangeException(nameof(levelIndex));
        }
    }
}

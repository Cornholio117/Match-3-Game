using System;

namespace Game.Core.Save
{
    /// <summary>The outcome of trying to bring a loaded save up to the current format.</summary>
    public enum MigrationResult
    {
        Ok = 0,

        /// <summary>The save was written by a newer version of the game than this one.</summary>
        TooNew = 1,

        /// <summary>The save has a version that can never be valid (below 1).</summary>
        Invalid = 2
    }

    /// <summary>
    /// Upgrades old saves to the current format, one version at a time. Each step turns version N into version N + 1;
    /// the first step upgrades version 1. With no steps, version 1 is the current version. A step must return a
    /// snapshot whose version is exactly one higher, so a forgotten version bump fails loudly instead of corrupting data.
    /// </summary>
    public sealed class SaveMigrator
    {
        private readonly Func<SaveSnapshot, SaveSnapshot>[] _steps;

        /// <summary>The version this game writes and understands.</summary>
        public int CurrentVersion => _steps.Length + 1;

        public SaveMigrator(params Func<SaveSnapshot, SaveSnapshot>[] stepsFromVersionOne)
        {
            _steps = stepsFromVersionOne ?? new Func<SaveSnapshot, SaveSnapshot>[0];
            for (var i = 0; i < _steps.Length; i++)
            {
                if (_steps[i] == null)
                    throw new ArgumentNullException(nameof(stepsFromVersionOne), "A migration step is null.");
            }
        }

        /// <summary>output is null unless the result is Ok.</summary>
        public MigrationResult TryMigrate(SaveSnapshot input, out SaveSnapshot output)
        {
            output = null;

            if (input.Version < 1)
                return MigrationResult.Invalid;

            if (input.Version > CurrentVersion)
                return MigrationResult.TooNew;

            var snapshot = input;
            for (var version = input.Version; version < CurrentVersion; version++)
            {
                snapshot = _steps[version - 1](snapshot);
                if (snapshot == null || snapshot.Version != version + 1)
                    throw new InvalidOperationException($"The migration step from version {version} must return version {version + 1}.");
            }

            output = snapshot;
            return MigrationResult.Ok;
        }
    }
}

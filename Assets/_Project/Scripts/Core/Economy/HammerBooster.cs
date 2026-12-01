using System;
using Game.Core.Level;

namespace Game.Core.Economy
{
    /// <summary>
    /// The hammer during one level: whether it is armed (waiting for the player to tap a gem), how many uses are left
    /// in this level, and whether it can be armed now. Arming costs nothing; the hammer is spent when it is used. It
    /// disarms itself when the level ends or the player runs out of hammers. One instance per level.
    /// </summary>
    public sealed class HammerBooster
    {
        private readonly BoosterInventory _inventory;
        private readonly LevelProgress _progress;
        private bool _enabled;

        /// <summary>Raised whenever the armed state or the uses left change.</summary>
        public event Action Changed;

        public bool Armed { get; private set; }

        /// <summary>How many more hammers may be used in this level.</summary>
        public int UsesLeft { get; private set; }

        /// <summary>True when the player owns a hammer, has uses left, the level is running and it is not armed yet.</summary>
        public bool CanArm => !Armed && UsesLeft > 0 && _inventory.Hammers > 0 && _progress.State == LevelState.InProgress;

        public HammerBooster(BoosterInventory inventory, LevelProgress progress, int usesPerLevel)
        {
            if (usesPerLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(usesPerLevel));

            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            UsesLeft = usesPerLevel;
        }

        public void Enable()
        {
            if (_enabled)
                return;

            _enabled = true;
            _progress.StateChanged += HandleStateChanged;
            _inventory.HammersChanged += HandleHammersChanged;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _progress.StateChanged -= HandleStateChanged;
            _inventory.HammersChanged -= HandleHammersChanged;
            Disarm();
        }

        /// <summary>Arms the hammer if allowed. Returns true when it is armed afterwards.</summary>
        public bool TryArm()
        {
            if (!CanArm)
                return Armed;

            Armed = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Cancels an armed hammer. Nothing is spent.</summary>
        public void Disarm()
        {
            if (!Armed)
                return;

            Armed = false;
            Changed?.Invoke();
        }

        /// <summary>
        /// Spends the hammer after the player tapped a gem: one hammer leaves the inventory and one use is counted.
        /// Returns false, spending nothing, when the hammer was not armed or none is left.
        /// </summary>
        public bool TryUse()
        {
            if (!Armed || UsesLeft <= 0)
                return false;

            if (!_inventory.TryUseHammer())
            {
                Disarm();
                return false;
            }

            UsesLeft--;
            Armed = false;
            Changed?.Invoke();
            return true;
        }

        private void HandleStateChanged(LevelState state)
        {
            if (state != LevelState.InProgress)
                Disarm();
        }

        private void HandleHammersChanged(int hammers)
        {
            if (hammers == 0)
                Disarm();
        }
    }
}

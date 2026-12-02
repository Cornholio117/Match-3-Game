using System;
using System.Threading.Tasks;

namespace Game.Core.Content
{
    /// <summary>
    /// Holds at most one loaded asset, for something like "the background of the level being played". It releases what
    /// it replaces, and a load that finishes after it is no longer wanted is released at once instead of being kept, so
    /// nothing loaded through it can be left in memory.
    /// </summary>
    public sealed class AssetSlot<T> where T : class
    {
        private readonly IAssetLoader<T> _loader;
        private string _wantedAddress;
        private int _latestRequest;

        /// <summary>Raised with the new asset, or null when the slot becomes empty, before the old one is released.</summary>
        public event Action<T> Changed;

        /// <summary>The asset held now; null when the slot is empty or the first load has not finished.</summary>
        public T Current { get; private set; }

        public AssetSlot(IAssetLoader<T> loader)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        }

        /// <summary>
        /// Puts the asset at this address in the slot. The old asset stays until the new one has arrived. Asking for
        /// the address already held or loading does nothing; an empty address empties the slot.
        /// </summary>
        public async Task ShowAsync(string address)
        {
            if (string.IsNullOrEmpty(address))
            {
                Clear();
                return;
            }

            if (address == _wantedAddress)
                return;

            _wantedAddress = address;
            var request = ++_latestRequest;
            var asset = await _loader.LoadAsync(address);

            // Something else was asked for, or the slot was cleared, while this was loading.
            if (request != _latestRequest)
            {
                if (asset != null)
                    _loader.Release(asset);

                return;
            }

            // A failed load: forget the address so it can be tried again, and do not keep showing the wrong picture.
            if (asset == null)
                _wantedAddress = null;

            Replace(asset);
        }

        /// <summary>Empties the slot and releases what it held. A load still running will be released when it arrives.</summary>
        public void Clear()
        {
            _latestRequest++;
            _wantedAddress = null;
            Replace(null);
        }

        private void Replace(T next)
        {
            var old = Current;
            if (old == null && next == null)
                return;

            Current = next;
            Changed?.Invoke(next);

            if (old != null)
                _loader.Release(old);
        }
    }
}

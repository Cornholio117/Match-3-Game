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
        private Task<T> _pending;

        /// <summary>Raised with the new asset, or null when the slot becomes empty, before the old one is released.</summary>
        public event Action<T> Changed;

        /// <summary>The asset held now; null when the slot is empty or the first load has not finished.</summary>
        public T Current { get; private set; }

        public AssetSlot(IAssetLoader<T> loader)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        }

        /// <summary>
        /// Puts the asset at this address in the slot and returns it once it is there. The old asset stays until the
        /// new one has arrived. Asking for the address already held returns it at once; asking for the one still
        /// loading waits for that same load. Returns null when the load failed, or when something else was asked for
        /// (or the slot was cleared) before it arrived. An empty address empties the slot.
        /// </summary>
        public Task<T> ShowAsync(string address)
        {
            if (string.IsNullOrEmpty(address))
            {
                Clear();
                return Task.FromResult<T>(null);
            }

            if (address == _wantedAddress)
                return _pending ?? Task.FromResult(Current);

            _wantedAddress = address;
            var task = LoadAsync(address, ++_latestRequest);

            // A load that finished at once (already in memory) has nothing left to wait for.
            _pending = task.IsCompleted ? null : task;
            return task;
        }

        /// <summary>Empties the slot and releases what it held. A load still running will be released when it arrives.</summary>
        public void Clear()
        {
            _latestRequest++;
            _wantedAddress = null;
            _pending = null;
            Replace(null);
        }

        private async Task<T> LoadAsync(string address, int request)
        {
            var asset = await _loader.LoadAsync(address);

            // Something else was asked for, or the slot was cleared, while this was loading.
            if (request != _latestRequest)
            {
                if (asset != null)
                    _loader.Release(asset);

                return null;
            }

            _pending = null;

            // A failed load: forget the address so it can be tried again, and do not keep showing the wrong asset.
            if (asset == null)
                _wantedAddress = null;

            Replace(asset);
            return asset;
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

using System.Threading.Tasks;

namespace Game.Core.Content
{
    /// <summary>
    /// Loads assets by address and gives them back. Every asset returned by LoadAsync must be passed to Release exactly
    /// once, or it stays in memory.
    /// </summary>
    public interface IAssetLoader<T> where T : class
    {
        /// <summary>Loads the asset at this address. Returns null (and holds nothing) when it cannot be loaded.</summary>
        Task<T> LoadAsync(string address);

        /// <summary>Gives back one asset that LoadAsync returned.</summary>
        void Release(T asset);
    }
}

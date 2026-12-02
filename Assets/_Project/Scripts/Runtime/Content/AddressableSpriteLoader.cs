using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Core.Content;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Runtime.Content
{
    /// <summary>
    /// Loads sprites through Addressables. This is the only class that calls the Addressables API; the rest of the game
    /// sees IAssetLoader. Addressables counts references per load, so each load's handle is kept and released once.
    /// </summary>
    public sealed class AddressableSpriteLoader : IAssetLoader<Sprite>
    {
        private readonly Dictionary<Sprite, Stack<AsyncOperationHandle<Sprite>>> _handles =
            new Dictionary<Sprite, Stack<AsyncOperationHandle<Sprite>>>();

        /// <summary>How many loads have not been released yet. For debugging leaks.</summary>
        public int HeldCount { get; private set; }

        public async Task<Sprite> LoadAsync(string address)
        {
            var handle = Addressables.LoadAssetAsync<Sprite>(address);
            await handle.Task;

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                GameLog.Error(nameof(AddressableSpriteLoader), $"Could not load a sprite at '{address}'");
                if (handle.IsValid())
                    Addressables.Release(handle);

                return null;
            }

            var sprite = handle.Result;
            if (!_handles.TryGetValue(sprite, out var stack))
            {
                stack = new Stack<AsyncOperationHandle<Sprite>>();
                _handles.Add(sprite, stack);
            }

            stack.Push(handle);
            HeldCount++;
            return sprite;
        }

        public void Release(Sprite asset)
        {
            if (asset == null || !_handles.TryGetValue(asset, out var stack) || stack.Count == 0)
            {
                GameLog.Warn(nameof(AddressableSpriteLoader), "Release of a sprite that is not held");
                return;
            }

            Addressables.Release(stack.Pop());
            HeldCount--;

            if (stack.Count == 0)
                _handles.Remove(asset);
        }
    }
}

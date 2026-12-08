using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Core.Content;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Runtime.Content
{
    /// <summary>
    /// Loads assets of one type (sprites, level configs) through Addressables. This is the only class that calls the
    /// Addressables API; the rest of the game sees IAssetLoader. Addressables counts references per load, so each
    /// load's handle is kept and released once.
    /// </summary>
    public sealed class AddressableAssetLoader<T> : IAssetLoader<T> where T : Object
    {
        private readonly Dictionary<T, Stack<AsyncOperationHandle<T>>> _handles =
            new Dictionary<T, Stack<AsyncOperationHandle<T>>>();

        /// <summary>How many loads have not been released yet. For debugging leaks.</summary>
        public int HeldCount { get; private set; }

        public async Task<T> LoadAsync(string address)
        {
            var handle = Addressables.LoadAssetAsync<T>(address);
            await handle.Task;

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                GameLog.Error("AddressableAssetLoader", $"Could not load a {typeof(T).Name} at '{address}'");
                if (handle.IsValid())
                    Addressables.Release(handle);

                return null;
            }

            var asset = handle.Result;
            if (!_handles.TryGetValue(asset, out var stack))
            {
                stack = new Stack<AsyncOperationHandle<T>>();
                _handles.Add(asset, stack);
            }

            stack.Push(handle);
            HeldCount++;
            return asset;
        }

        public void Release(T asset)
        {
            if (asset == null || !_handles.TryGetValue(asset, out var stack) || stack.Count == 0)
            {
                GameLog.Warn("AddressableAssetLoader", $"Release of a {typeof(T).Name} that is not held");
                return;
            }

            Addressables.Release(stack.Pop());
            HeldCount--;

            if (stack.Count == 0)
                _handles.Remove(asset);
        }
    }
}

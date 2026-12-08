using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Core.Content;
using NUnit.Framework;

namespace Game.Tests.EditMode.Content
{
    public sealed class AssetSlotTests
    {
        private sealed class Asset
        {
            public readonly string Address;

            public Asset(string address)
            {
                Address = address;
            }
        }

        // Loads finish only when the test says so, so the tests can force any order. It counts what is still held.
        private sealed class FakeLoader : IAssetLoader<Asset>
        {
            private readonly Dictionary<string, TaskCompletionSource<Asset>> _pending = new Dictionary<string, TaskCompletionSource<Asset>>();
            public readonly List<string> Loads = new List<string>();
            public readonly List<string> Releases = new List<string>();

            public int Held { get; private set; }

            public Task<Asset> LoadAsync(string address)
            {
                Loads.Add(address);
                var source = new TaskCompletionSource<Asset>();
                _pending[address] = source;
                return source.Task;
            }

            public void Release(Asset asset)
            {
                Releases.Add(asset.Address);
                Held--;
            }

            public void Finish(string address)
            {
                Held++;
                _pending[address].SetResult(new Asset(address));
            }

            public void Fail(string address)
            {
                _pending[address].SetResult(null);
            }
        }

        [Test]
        public void ShowAsync_LoadFinishes_HoldsTheAssetAndRaisesChanged()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            Asset raised = null;
            slot.Changed += asset => raised = asset;

            _ = slot.ShowAsync("one");
            loader.Finish("one");

            Assert.That(slot.Current.Address, Is.EqualTo("one"));
            Assert.That(raised, Is.SameAs(slot.Current));
            Assert.That(loader.Releases, Is.Empty);
        }

        [Test]
        public void ShowAsync_SecondAddress_ReleasesTheFirstOnlyAfterTheSecondArrives()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            loader.Finish("one");

            _ = slot.ShowAsync("two");
            Assert.That(slot.Current.Address, Is.EqualTo("one"), "the old picture stays while the new one loads");
            Assert.That(loader.Releases, Is.Empty);

            loader.Finish("two");

            Assert.That(slot.Current.Address, Is.EqualTo("two"));
            Assert.That(loader.Releases, Is.EqualTo(new[] { "one" }));
            Assert.That(loader.Held, Is.EqualTo(1));
        }

        [Test]
        public void ShowAsync_OlderLoadArrivesLast_IsReleasedAndNotShown()
        {
            // Level 1 is still loading when the player starts level 2, and level 1 arrives second.
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            _ = slot.ShowAsync("two");

            loader.Finish("two");
            loader.Finish("one");

            Assert.That(slot.Current.Address, Is.EqualTo("two"));
            Assert.That(loader.Releases, Is.EqualTo(new[] { "one" }));
            Assert.That(loader.Held, Is.EqualTo(1));
        }

        [Test]
        public void Clear_WhileLoading_TheLateArrivalIsReleased()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");

            slot.Clear();
            loader.Finish("one");

            Assert.That(slot.Current, Is.Null);
            Assert.That(loader.Held, Is.EqualTo(0), "nothing may stay loaded after leaving");
        }

        [Test]
        public void Clear_HoldingAnAsset_ReleasesItOnceAndRaisesNull()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            loader.Finish("one");
            var changes = new List<Asset>();
            slot.Changed += changes.Add;

            slot.Clear();
            slot.Clear();

            Assert.That(loader.Releases, Is.EqualTo(new[] { "one" }), "a second Clear must not release again");
            Assert.That(changes, Is.EqualTo(new Asset[] { null }));
        }

        [Test]
        public void ShowAsync_SameAddressAgain_DoesNotLoadAgain()
        {
            // Restarting a level must not load its background a second time.
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            _ = slot.ShowAsync("one");
            loader.Finish("one");
            _ = slot.ShowAsync("one");

            Assert.That(loader.Loads, Is.EqualTo(new[] { "one" }));
            Assert.That(loader.Releases, Is.Empty);
        }

        [Test]
        public void ShowAsync_AfterClear_LoadsTheSameAddressAgain()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            loader.Finish("one");
            slot.Clear();

            _ = slot.ShowAsync("one");
            loader.Finish("one");

            Assert.That(loader.Loads.Count, Is.EqualTo(2));
            Assert.That(slot.Current.Address, Is.EqualTo("one"));
            Assert.That(loader.Held, Is.EqualTo(1));
        }

        [Test]
        public void ShowAsync_LoadFails_EmptiesTheSlotAndCanBeRetried()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            loader.Finish("one");

            _ = slot.ShowAsync("missing");
            loader.Fail("missing");

            Assert.That(slot.Current, Is.Null);
            Assert.That(loader.Releases, Is.EqualTo(new[] { "one" }));

            _ = slot.ShowAsync("missing");
            Assert.That(loader.Loads.Count, Is.EqualTo(3), "a failed address is not remembered as shown");
        }

        [Test]
        public void ShowAsync_EmptyAddress_ClearsTheSlot()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            loader.Finish("one");

            _ = slot.ShowAsync("");

            Assert.That(slot.Current, Is.Null);
            Assert.That(loader.Held, Is.EqualTo(0));
        }

        [Test]
        public void ShowAsync_LoadFinishes_ReturnsTheAsset()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);

            var task = slot.ShowAsync("one");
            loader.Finish("one");

            Assert.That(task.IsCompleted, Is.True);
            Assert.That(task.Result, Is.SameAs(slot.Current));
        }

        [Test]
        public void ShowAsync_SameAddressWhileLoading_WaitsForTheSameLoad()
        {
            // Pressing Play twice quickly must not start a second load, and both callers get the level.
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);

            var first = slot.ShowAsync("one");
            var second = slot.ShowAsync("one");
            Assert.That(second.IsCompleted, Is.False, "the second caller waits instead of getting nothing");

            loader.Finish("one");

            Assert.That(loader.Loads, Is.EqualTo(new[] { "one" }));
            Assert.That(first.Result.Address, Is.EqualTo("one"));
            Assert.That(second.Result, Is.SameAs(first.Result));
        }

        [Test]
        public void ShowAsync_SameAddressWhenHeld_ReturnsItAtOnce()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            _ = slot.ShowAsync("one");
            loader.Finish("one");

            var again = slot.ShowAsync("one");

            Assert.That(again.IsCompleted, Is.True);
            Assert.That(again.Result, Is.SameAs(slot.Current));
        }

        [Test]
        public void ShowAsync_OvertakenByAnotherAddress_ReturnsNull()
        {
            var loader = new FakeLoader();
            var slot = new AssetSlot<Asset>(loader);
            var first = slot.ShowAsync("one");
            _ = slot.ShowAsync("two");

            loader.Finish("two");
            loader.Finish("one");

            Assert.That(first.Result, Is.Null, "the caller learns its load is no longer wanted");
        }

        [Test]
        public void ShowAsync_LoaderFinishesAtOnce_HoldsTheAssetAndCanBeAskedAgain()
        {
            var loader = new InstantLoader();
            var slot = new AssetSlot<Asset>(loader);

            var task = slot.ShowAsync("one");
            var again = slot.ShowAsync("one");

            Assert.That(task.Result.Address, Is.EqualTo("one"));
            Assert.That(again.Result, Is.SameAs(task.Result));
            Assert.That(loader.Loads, Is.EqualTo(1));
        }

        private sealed class InstantLoader : IAssetLoader<Asset>
        {
            public int Loads;

            public Task<Asset> LoadAsync(string address)
            {
                Loads++;
                return Task.FromResult(new Asset(address));
            }

            public void Release(Asset asset)
            {
            }
        }

        [Test]
        public void Constructor_NullLoader_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new AssetSlot<Asset>(null));
        }
    }
}

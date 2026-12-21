using Game.Core.Remote;
using NUnit.Framework;

namespace Game.Tests.EditMode.Remote
{
    public sealed class RemoteTuningTests
    {
        private FakeRemoteConfigService _remote;
        private RemoteTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _remote = new FakeRemoteConfigService();
            _tuning = new RemoteTuning(_remote);
        }

        [Test]
        public void MovesKey_UsesTheNumberThePlayerSees()
        {
            Assert.That(RemoteTuning.MovesKey(0), Is.EqualTo("moves_level_1"));
            Assert.That(RemoteTuning.MovesKey(2), Is.EqualTo("moves_level_3"));
        }

        [Test]
        public void MovesFor_ServerHasNoValue_UsesTheBuiltInMoves()
        {
            Assert.That(_tuning.MovesFor(2, 12), Is.EqualTo(12));
        }

        [Test]
        public void MovesFor_ServerHasAValue_UsesIt()
        {
            _remote.Set("moves_level_3", 17);

            Assert.That(_tuning.MovesFor(2, 12), Is.EqualTo(17));
        }

        [Test]
        public void MovesFor_AValueForAnotherLevel_IsNotUsed()
        {
            _remote.Set("moves_level_4", 30);

            Assert.That(_tuning.MovesFor(2, 12), Is.EqualTo(12));
        }

        [TestCase(0)]
        [TestCase(-5)]
        [TestCase(100)]
        [TestCase(5000)]
        public void MovesFor_ServerValueOutOfRange_UsesTheBuiltInMoves(int bad)
        {
            _remote.Set("moves_level_3", bad);

            Assert.That(_tuning.MovesFor(2, 12), Is.EqualTo(12));
        }

        [TestCase(1)]
        [TestCase(99)]
        public void MovesFor_ServerValueAtTheEdgeOfTheRange_IsAccepted(int edge)
        {
            _remote.Set("moves_level_3", edge);

            Assert.That(_tuning.MovesFor(2, 12), Is.EqualTo(edge));
        }

        [Test]
        public void MovesFor_CustomRange_IsRespected()
        {
            var tuning = new RemoteTuning(_remote, 5, 30);
            _remote.Set("moves_level_3", 4);

            Assert.That(tuning.MovesFor(2, 12), Is.EqualTo(12));
        }
    }
}

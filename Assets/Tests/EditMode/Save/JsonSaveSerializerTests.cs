using Game.Core.Save;
using Game.Runtime.Save;
using NUnit.Framework;

namespace Game.Tests.EditMode.Save
{
    public sealed class JsonSaveSerializerTests
    {
        [Test]
        public void ToJson_WritesTheVersionAndTheStars()
        {
            var json = new JsonSaveSerializer().ToJson(new SaveSnapshot(1, new[] { 3, 1, 0 }));

            Assert.That(json, Is.EqualTo("{\"_version\":1,\"_levelStars\":[3,1,0]}"));
        }

        [Test]
        public void ToJsonThenTryFromJson_RoundTrip_GivesTheSameData()
        {
            var serializer = new JsonSaveSerializer();

            var ok = serializer.TryFromJson(serializer.ToJson(new SaveSnapshot(2, new[] { 0, 2, 3 })), out var snapshot);

            Assert.That(ok, Is.True);
            Assert.That(snapshot.Version, Is.EqualTo(2));
            Assert.That(snapshot.LevelStars, Is.EqualTo(new[] { 0, 2, 3 }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("hello")]
        [TestCase("{not json")]
        [TestCase("[1,2,3]")]
        [TestCase("{}")]
        [TestCase("{\"_version\":1}")]
        public void TryFromJson_UnreadableText_ReturnsFalseWithoutThrowing(string text)
        {
            var serializer = new JsonSaveSerializer();
            var ok = true;
            SaveSnapshot snapshot = null;

            Assert.DoesNotThrow(() => ok = serializer.TryFromJson(text, out snapshot));

            Assert.That(ok, Is.False);
            Assert.That(snapshot, Is.Null);
        }

        [Test]
        public void TryFromJson_UnknownExtraFields_AreIgnored()
        {
            // A save written by a newer game may have fields this version does not know; reading must still work.
            var ok = new JsonSaveSerializer().TryFromJson("{\"_version\":1,\"_levelStars\":[1],\"_coins\":50}", out var snapshot);

            Assert.That(ok, Is.True);
            Assert.That(snapshot.LevelStars, Is.EqualTo(new[] { 1 }));
        }
    }
}

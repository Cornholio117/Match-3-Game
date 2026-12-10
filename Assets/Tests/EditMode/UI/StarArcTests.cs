using System;
using Game.Core.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    public sealed class StarArcTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void GetPosition_ThreeStars_MiddleIsStraightDownAtTheRadius()
        {
            StarArc.GetPosition(1, 3, 80f, 90f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(y, Is.EqualTo(-80f).Within(Tolerance));
        }

        [Test]
        public void GetPosition_ThreeStars_SidesAreLevelMirroredAndHigherThanTheMiddle()
        {
            StarArc.GetPosition(0, 3, 80f, 90f, out var leftX, out var leftY);
            StarArc.GetPosition(1, 3, 80f, 90f, out _, out var middleY);
            StarArc.GetPosition(2, 3, 80f, 90f, out var rightX, out var rightY);

            Assert.That(leftX, Is.LessThan(0f), "star 0 is on the left");
            Assert.That(rightX, Is.EqualTo(-leftX).Within(Tolerance));
            Assert.That(rightY, Is.EqualTo(leftY).Within(Tolerance));
            Assert.That(leftY, Is.GreaterThan(middleY));
        }

        [Test]
        public void GetPosition_NinetyDegreeSpread_SidesAreAt45DegreesFromTheBottom()
        {
            StarArc.GetPosition(2, 3, 100f, 90f, out var x, out var y);

            var expected = 100f * (float)Math.Sqrt(0.5);
            Assert.That(x, Is.EqualTo(expected).Within(Tolerance));
            Assert.That(y, Is.EqualTo(-expected).Within(Tolerance));
        }

        [Test]
        public void GetPosition_ZeroSpread_AllStarsStraightDown()
        {
            for (var i = 0; i < 3; i++)
            {
                StarArc.GetPosition(i, 3, 50f, 0f, out var x, out var y);
                Assert.That(x, Is.EqualTo(0f).Within(Tolerance));
                Assert.That(y, Is.EqualTo(-50f).Within(Tolerance));
            }
        }

        [Test]
        public void GetPosition_OneStar_IsStraightDown()
        {
            StarArc.GetPosition(0, 1, 60f, 90f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(y, Is.EqualTo(-60f).Within(Tolerance));
        }

        [TestCase(0, 0)]
        [TestCase(-1, 3)]
        [TestCase(3, 3)]
        public void GetPosition_InvalidIndexOrCount_Throws(int index, int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StarArc.GetPosition(index, count, 50f, 90f, out _, out _));
        }
    }
}

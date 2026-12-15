using System;
using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class NudgeMathTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Offset_GemRightOfTheCentre_IsPushedRight()
        {
            NudgeMath.Offset(new GridPosition(4, 3), new GridPosition(3, 3), 0.07f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0.07f).Within(Tolerance));
            Assert.That(y, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Offset_GemBelowTheCentre_IsPushedDown()
        {
            NudgeMath.Offset(new GridPosition(3, 1), new GridPosition(3, 3), 0.07f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(y, Is.EqualTo(-0.07f).Within(Tolerance));
        }

        [Test]
        public void Offset_DiagonalGem_IsPushedTheSameDistanceAsAStraightOne()
        {
            NudgeMath.Offset(new GridPosition(4, 4), new GridPosition(3, 3), 0.07f, out var x, out var y);

            Assert.That(Math.Sqrt(x * x + y * y), Is.EqualTo(0.07).Within(Tolerance), "a diagonal push must not be longer");
            Assert.That(x, Is.EqualTo(y).Within(Tolerance));
            Assert.That(x, Is.GreaterThan(0f));
        }

        [Test]
        public void Offset_TheCentreItself_DoesNotMove()
        {
            NudgeMath.Offset(new GridPosition(3, 3), new GridPosition(3, 3), 0.07f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f));
            Assert.That(y, Is.EqualTo(0f));
        }

        [TestCase(3, 3, false, TestName = "InRange_TheCentre_IsNot")]
        [TestCase(4, 3, true, TestName = "InRange_NextToTheCentre_Is")]
        [TestCase(5, 5, true, TestName = "InRange_TwoAwayOnTheDiagonal_Is")]
        [TestCase(6, 3, false, TestName = "InRange_ThreeAway_IsNot")]
        [TestCase(1, 1, true, TestName = "InRange_TwoAwayTheOtherWay_Is")]
        public void InRange_RadiusTwoAroundTheCentre(int x, int y, bool expected)
        {
            Assert.That(NudgeMath.InRange(new GridPosition(x, y), new GridPosition(3, 3), 2), Is.EqualTo(expected));
        }
    }
}

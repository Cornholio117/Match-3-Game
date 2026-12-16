using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class DebrisMotionTests
    {
        private const float Spread = 35f;

        private static void Aim(BreakHit hit, float offsetX, float offsetY, float random, out float x, out float y)
        {
            DebrisMotion.Aim(hit, offsetX, offsetY, -0.8f, 0.6f, Spread, random, out x, out y);
        }

        [TestCase(-1f)]
        [TestCase(0f)]
        [TestCase(1f)]
        public void Aim_HorizontalLaserPieceAboveTheBeam_GoesUp(float random)
        {
            Aim(BreakHit.LaserHorizontal, 0.3f, 0.1f, random, out _, out var y);

            Assert.That(y, Is.GreaterThan(0.7f));
        }

        [TestCase(-1f)]
        [TestCase(0f)]
        [TestCase(1f)]
        public void Aim_HorizontalLaserPieceBelowTheBeam_GoesDown(float random)
        {
            Aim(BreakHit.LaserHorizontal, -0.3f, -0.1f, random, out _, out var y);

            Assert.That(y, Is.LessThan(-0.7f));
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Aim_VerticalLaserPieceRightOfTheBeam_GoesRight(float random)
        {
            Aim(BreakHit.LaserVertical, 0.1f, -0.3f, random, out var x, out _);

            Assert.That(x, Is.GreaterThan(0.7f));
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Aim_VerticalLaserPieceLeftOfTheBeam_GoesLeft(float random)
        {
            Aim(BreakHit.LaserVertical, -0.1f, 0.3f, random, out var x, out _);

            Assert.That(x, Is.LessThan(-0.7f));
        }

        [TestCase(0.3f, 0.3f)]
        [TestCase(-0.3f, -0.3f)]
        [TestCase(0.3f, -0.3f)]
        public void Aim_Pickaxe_EveryPieceGoesTheWayTheStrikePushes(float offsetX, float offsetY)
        {
            Aim(BreakHit.Pickaxe, offsetX, offsetY, 0f, out var x, out var y);

            Assert.That(x, Is.EqualTo(-0.8f).Within(0.001f));
            Assert.That(y, Is.EqualTo(0.6f).Within(0.001f));
        }

        [TestCase(BreakHit.Match)]
        [TestCase(BreakHit.Lightning)]
        [TestCase(BreakHit.Other)]
        public void Aim_NoParticularDirection_GoesOutwardFromTheGemsCentre(BreakHit hit)
        {
            Aim(hit, 0f, -0.25f, 0f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(y, Is.EqualTo(-1f).Within(0.001f));
        }

        [TestCase(BreakHit.Match)]
        [TestCase(BreakHit.LaserHorizontal)]
        [TestCase(BreakHit.LaserVertical)]
        [TestCase(BreakHit.Lightning)]
        [TestCase(BreakHit.Pickaxe)]
        public void Aim_AnyHit_ReturnsADirectionOfLengthOne(BreakHit hit)
        {
            Aim(hit, 0.2f, -0.15f, 0.6f, out var x, out var y);

            Assert.That(x * x + y * y, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void Aim_PieceExactlyInTheMiddle_StillHasADirection()
        {
            Aim(BreakHit.Match, 0f, 0f, 0f, out var x, out var y);

            Assert.That(x * x + y * y, Is.EqualTo(1f).Within(0.001f));
        }
    }
}

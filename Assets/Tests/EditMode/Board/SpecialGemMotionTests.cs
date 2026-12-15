using System;
using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class SpecialGemMotionTests
    {
        // 6 frames at 10 per second: the pulse goes 0 1 2 3 4 5 4 3 2 1, then starts again at 0. The times sit in the
        // middle of each frame, because a time exactly on a boundary can fall on either side in floating point.
        [TestCase(0.02f, 0)]
        [TestCase(0.07f, 0)]
        [TestCase(0.15f, 1)]
        [TestCase(0.55f, 5)]
        [TestCase(0.65f, 4)]
        [TestCase(0.95f, 1)]
        [TestCase(1.05f, 0)]
        [TestCase(1.15f, 1)]
        public void PingPongFrame_SixFramesAtTenPerSecond_GoesUpAndBackDown(float time, int expected)
        {
            Assert.That(SpecialGemMotion.PingPongFrame(time, 10f, 6), Is.EqualTo(expected));
        }

        [Test]
        public void PingPongFrame_NeverLeavesTheFrameRange()
        {
            for (var step = 0; step < 500; step++)
            {
                var frame = SpecialGemMotion.PingPongFrame(step * 0.037f, 8f, 6);
                Assert.That(frame, Is.InRange(0, 5), "at step " + step);
            }
        }

        [Test]
        public void PingPongFrame_NegativeTime_StillInRange()
        {
            var frame = SpecialGemMotion.PingPongFrame(-0.35f, 10f, 6);

            Assert.That(frame, Is.InRange(0, 5));
        }

        [TestCase(1)]
        [TestCase(0)]
        public void PingPongFrame_OneFrameOrFewer_IsAlwaysTheFirst(int count)
        {
            if (count < 1)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => SpecialGemMotion.PingPongFrame(1f, 10f, count));
                return;
            }

            Assert.That(SpecialGemMotion.PingPongFrame(3.3f, 10f, count), Is.EqualTo(0));
        }

        [Test]
        public void PingPongFrame_NoSpeed_StaysOnTheFirstFrame()
        {
            Assert.That(SpecialGemMotion.PingPongFrame(5f, 0f, 6), Is.EqualTo(0));
        }

        [TestCase(0f, 90f, 0f)]
        [TestCase(0.25f, 90f, -22.5f)]
        [TestCase(1f, 90f, -90f)]
        [TestCase(4f, 90f, 0f)]
        [TestCase(5f, 90f, -90f)]
        public void ClockwiseAngle_TurnsClockwise_ThatIsNegativeAroundZ(float time, float degreesPerSecond, float expected)
        {
            Assert.That(SpecialGemMotion.ClockwiseAngle(time, degreesPerSecond), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void ClockwiseAngle_StaysWithinOneTurn()
        {
            for (var i = 0; i < 300; i++)
            {
                var angle = SpecialGemMotion.ClockwiseAngle(i * 0.173f, 137f);
                Assert.That(angle, Is.GreaterThan(-360f).And.LessThanOrEqualTo(0f), "at " + i);
            }
        }

        // An orbit of radius 0.13: from the right, a clockwise quarter turn is straight down, then left, then up.
        [TestCase(0f, 0.13f, 0f)]
        [TestCase(1f, 0f, -0.13f)]
        [TestCase(2f, -0.13f, 0f)]
        [TestCase(3f, 0f, 0.13f)]
        [TestCase(4f, 0.13f, 0f)]
        public void OrbitOffset_NinetyDegreesPerSecond_GoesClockwiseAroundTheCentre(float time, float expectedX, float expectedY)
        {
            SpecialGemMotion.OrbitOffset(time, 90f, 0.13f, out var x, out var y);

            Assert.That(x, Is.EqualTo(expectedX).Within(0.0001f));
            Assert.That(y, Is.EqualTo(expectedY).Within(0.0001f));
        }

        [Test]
        public void OrbitOffset_AlwaysStaysTheSameDistanceFromTheCentre()
        {
            for (var i = 0; i < 200; i++)
            {
                SpecialGemMotion.OrbitOffset(i * 0.137f, 120f, 0.13f, out var x, out var y);
                Assert.That(Math.Sqrt(x * x + y * y), Is.EqualTo(0.13).Within(0.0001), "at " + i);
            }
        }

        [Test]
        public void OrbitOffset_ZeroRadius_StaysAtTheCentre()
        {
            SpecialGemMotion.OrbitOffset(1.7f, 90f, 0f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f));
            Assert.That(y, Is.EqualTo(0f));
        }

        [Test]
        public void OrganicOrbitOffset_NoWobble_IsThePlainOrbit()
        {
            for (var i = 0; i < 50; i++)
            {
                var time = i * 0.21f;
                SpecialGemMotion.OrbitOffset(time, 720f, 0.13f, out var px, out var py);
                SpecialGemMotion.OrganicOrbitOffset(time, 720f, 0.13f, 0f, 3, out var ox, out var oy);

                Assert.That(ox, Is.EqualTo(px).Within(0.0001f), "x at " + i);
                Assert.That(oy, Is.EqualTo(py).Within(0.0001f), "y at " + i);
            }
        }

        [Test]
        public void OrganicOrbitOffset_Wobble_StaysWithinTheWobbleBandAroundTheRadius()
        {
            const float radius = 0.13f;
            const float wobble = 0.35f;
            for (var i = 0; i < 400; i++)
            {
                SpecialGemMotion.OrganicOrbitOffset(i * 0.0173f, 720f, radius, wobble, 3, out var x, out var y);
                var distance = (float)Math.Sqrt(x * x + y * y);

                Assert.That(distance, Is.InRange(radius * (1f - wobble) - 0.0001f, radius * (1f + wobble) + 0.0001f), "at " + i);
            }
        }

        [Test]
        public void OrganicOrbitOffset_Wobble_ActuallyChangesTheDistanceAroundTheLap()
        {
            var smallest = float.MaxValue;
            var largest = float.MinValue;
            for (var i = 0; i < 400; i++)
            {
                SpecialGemMotion.OrganicOrbitOffset(i * 0.0173f, 720f, 0.13f, 0.35f, 3, out var x, out var y);
                var distance = (float)Math.Sqrt(x * x + y * y);
                smallest = Math.Min(smallest, distance);
                largest = Math.Max(largest, distance);
            }

            Assert.That(largest - smallest, Is.GreaterThan(0.05f), "a wobble of 35% on 0.13 should move the core by about 0.09");
        }

        [Test]
        public void OrganicOrbitOffset_EveryLapIsExactlyTheSame()
        {
            // 720 degrees per second: a lap takes half a second. The wobble is tied to the angle, so lap after lap the
            // core must be in the same place at the same point of the lap.
            const float lap = 0.5f;
            for (var i = 0; i < 60; i++)
            {
                var time = i * 0.0371f;
                SpecialGemMotion.OrganicOrbitOffset(time, 720f, 0.13f, 0.35f, 3, out var x1, out var y1);
                SpecialGemMotion.OrganicOrbitOffset(time + lap, 720f, 0.13f, 0.35f, 3, out var x2, out var y2);
                SpecialGemMotion.OrganicOrbitOffset(time + 7f * lap, 720f, 0.13f, 0.35f, 3, out var x3, out var y3);

                Assert.That(x2, Is.EqualTo(x1).Within(0.0005f), "x after one lap, step " + i);
                Assert.That(y2, Is.EqualTo(y1).Within(0.0005f), "y after one lap, step " + i);
                Assert.That(x3, Is.EqualTo(x1).Within(0.0005f), "x after seven laps, step " + i);
                Assert.That(y3, Is.EqualTo(y1).Within(0.0005f), "y after seven laps, step " + i);
            }
        }

        [Test]
        public void OrganicOrbitOffset_TheAngleAdvancesAtAConstantSpeed()
        {
            // No visual speed changes: the direction from the centre to the core turns by the same amount in the same
            // time, wherever in the lap and however far into the animation.
            const float step = 0.01f; // 7.2 degrees at 720 degrees per second
            foreach (var start in new[] { 0f, 0.037f, 0.21f, 1.33f, 5.9f, 12.34f })
            {
                SpecialGemMotion.OrganicOrbitOffset(start, 720f, 0.13f, 0.35f, 3, out var x1, out var y1);
                SpecialGemMotion.OrganicOrbitOffset(start + step, 720f, 0.13f, 0.35f, 3, out var x2, out var y2);

                var turned = (Math.Atan2(y2, x2) - Math.Atan2(y1, x1)) * 180.0 / Math.PI;
                while (turned > 0) turned -= 360.0; // clockwise is negative
                while (turned <= -360.0) turned += 360.0;

                Assert.That(turned, Is.EqualTo(-7.2).Within(0.01), "from " + start);
            }
        }

        [Test]
        public void OrganicOrbitOffset_ThreeBumpsPerLap_RepeatEveryHundredAndTwentyDegrees()
        {
            // 360 degrees per second: 120 degrees is a third of a second, so a three-lobed wobble looks the same then.
            SpecialGemMotion.OrganicOrbitOffset(0.2f, 360f, 0.13f, 0.35f, 3, out var x1, out var y1);
            SpecialGemMotion.OrganicOrbitOffset(0.2f + 1f / 3f, 360f, 0.13f, 0.35f, 3, out var x2, out var y2);

            var d1 = Math.Sqrt(x1 * x1 + y1 * y1);
            var d2 = Math.Sqrt(x2 * x2 + y2 * y2);
            Assert.That(d2, Is.EqualTo(d1).Within(0.0005));
        }

        [Test]
        public void OrganicOrbitOffset_NoLobes_StaysAPerfectCircle()
        {
            for (var i = 0; i < 100; i++)
            {
                SpecialGemMotion.OrganicOrbitOffset(i * 0.0291f, 720f, 0.13f, 0.35f, 0, out var x, out var y);
                Assert.That(Math.Sqrt(x * x + y * y), Is.EqualTo(0.13).Within(0.0001), "at " + i);
            }
        }
    }
}

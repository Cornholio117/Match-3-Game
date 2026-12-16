using System;
using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class BoardMotionTests
    {
        [TestCase(0f, 0f)]
        [TestCase(1f, 1f)]
        [TestCase(0.5f, 0.75f)]
        public void EaseOutQuad_Time_StartsFastAndEndsSoftly(float t, float expected)
        {
            Assert.That(BoardMotion.EaseOutQuad(t), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0f, 0f)]
        [TestCase(1f, 1f)]
        [TestCase(0.5f, 0.25f)]
        public void EaseInQuad_Time_StartsSlowlyAndSpeedsUp(float t, float expected)
        {
            Assert.That(BoardMotion.EaseInQuad(t), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void Easing_OutsideZeroToOne_IsClamped()
        {
            Assert.That(BoardMotion.EaseOutQuad(-1f), Is.EqualTo(0f));
            Assert.That(BoardMotion.EaseOutQuad(2f), Is.EqualTo(1f));
            Assert.That(BoardMotion.EaseInQuad(-1f), Is.EqualTo(0f));
            Assert.That(BoardMotion.EaseInQuad(2f), Is.EqualTo(1f));
        }

        [Test]
        public void FallSeconds_FallingGem_SpeedsUpSoLongerFallsAreFasterPerCell()
        {
            const float gravity = 50f;

            var one = BoardMotion.FallSeconds(1f, gravity);
            var four = BoardMotion.FallSeconds(4f, gravity);

            Assert.That(four, Is.GreaterThan(one), "a longer fall still takes longer");
            Assert.That(four, Is.LessThan(one * 4f), "but not four times longer: the gem is going faster by then");
            Assert.That(four, Is.EqualTo(one * 2f).Within(0.0001f), "distance grows with the square of time, so 4x the distance is 2x the time");
        }

        [Test]
        public void FallSeconds_KnownValue_MatchesTheFormula()
        {
            // 2 cells at 50 cells/s^2: sqrt(2 * 2 / 50) = sqrt(0.08)
            Assert.That(BoardMotion.FallSeconds(2f, 50f), Is.EqualTo(0.2828f).Within(0.001f));
        }

        [Test]
        public void FallSeconds_NoDistance_IsZero()
        {
            Assert.That(BoardMotion.FallSeconds(0f, 50f), Is.EqualTo(0f));
        }

        [Test]
        public void FallSeconds_NoGravity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardMotion.FallSeconds(1f, 0f));
        }

        [Test]
        public void ClearScale_Start_IsNormalSize()
        {
            Assert.That(BoardMotion.ClearScale(0f, 1.2f, 0.3f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void ClearScale_EndOfAnticipation_IsThePeak()
        {
            Assert.That(BoardMotion.ClearScale(0.3f, 1.2f, 0.3f), Is.EqualTo(1.2f).Within(0.0001f));
        }

        [Test]
        public void ClearScale_End_IsNothing()
        {
            Assert.That(BoardMotion.ClearScale(1f, 1.2f, 0.3f), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void ClearScale_DuringAnticipation_GrowsBeforeItShrinks()
        {
            var early = BoardMotion.ClearScale(0.1f, 1.2f, 0.3f);
            var late = BoardMotion.ClearScale(0.8f, 1.2f, 0.3f);

            Assert.That(early, Is.GreaterThan(1f), "the gem is bigger than normal at first");
            Assert.That(late, Is.LessThan(1f), "and smaller than normal later");
        }

        [Test]
        public void ClearScale_NoAnticipation_JustShrinks()
        {
            Assert.That(BoardMotion.ClearScale(0f, 1.2f, 0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(BoardMotion.ClearScale(0.5f, 1.2f, 0f), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(BoardMotion.ClearScale(1f, 1.2f, 0f), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void ClearScale_NeverJumps_ContinuousAtTheTurningPoint()
        {
            var before = BoardMotion.ClearScale(0.2999f, 1.2f, 0.3f);
            var after = BoardMotion.ClearScale(0.3001f, 1.2f, 0.3f);

            Assert.That(Math.Abs(before - after), Is.LessThan(0.01f));
        }

        [TestCase(0f, 1f)]
        [TestCase(0.5f, 1.35f)]
        [TestCase(1f, 1f)]
        public void PopScale_Time_GrowsToThePeakInTheMiddleAndSettles(float t, float expected)
        {
            Assert.That(BoardMotion.PopScale(t, 1.35f), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.5f, 1f)]
        [TestCase(1f, 0f)]
        public void SquashAmount_Time_IsDeepestInTheMiddle(float t, float expected)
        {
            Assert.That(BoardMotion.SquashAmount(t), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void ColumnDelay_Columns_SweepFromLeftToRight()
        {
            Assert.That(BoardMotion.ColumnDelay(0, 0.03f), Is.EqualTo(0f));
            Assert.That(BoardMotion.ColumnDelay(3, 0.03f), Is.EqualTo(0.09f).Within(0.0001f));
            Assert.That(BoardMotion.ColumnDelay(7, 0.03f), Is.GreaterThan(BoardMotion.ColumnDelay(6, 0.03f)));
        }

        [Test]
        public void ColumnDelay_NegativeColumn_IsZero()
        {
            Assert.That(BoardMotion.ColumnDelay(-2, 0.03f), Is.EqualTo(0f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.5f, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(2f, 0f)]
        public void NudgeAmount_Time_GoesOutAndBackToRest(float t, float expected)
        {
            Assert.That(BoardMotion.NudgeAmount(t), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.25f, 0.146447f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.75f, 0.853553f)]
        [TestCase(1f, 1f)]
        [TestCase(-1f, 0f)]
        [TestCase(2f, 1f)]
        public void EaseInOutSine_Time_StartsGentlyAndEndsGently(float t, float expected)
        {
            Assert.That(BoardMotion.EaseInOutSine(t), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void SpiralIn_AtTheStart_IsWhereTheGemWas()
        {
            BoardMotion.SpiralIn(0f, 2f, -1f, 0.75f, out var x, out var y);

            Assert.That(x, Is.EqualTo(2f).Within(0.0001f));
            Assert.That(y, Is.EqualTo(-1f).Within(0.0001f));
        }

        [Test]
        public void SpiralIn_AtTheEnd_IsInTheCentre()
        {
            BoardMotion.SpiralIn(1f, 2f, -1f, 0.75f, out var x, out var y);

            Assert.That(x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(y, Is.EqualTo(0f).Within(0.0001f));
        }

        // With y pointing up, clockwise from the right goes down, from the top goes right, and so on.
        [TestCase(1f, 0f, 0f, -1f)]
        [TestCase(0f, 1f, 1f, 0f)]
        [TestCase(-1f, 0f, 0f, 1f)]
        [TestCase(0f, -1f, -1f, 0f)]
        public void SpiralIn_FromAnySide_TurnsClockwise(float startX, float startY, float towardX, float towardY)
        {
            BoardMotion.SpiralIn(0.3f, startX, startY, 0.75f, out var x, out var y);

            Assert.That(x * towardX + y * towardY, Is.GreaterThan(0.05f));
        }

        [Test]
        public void SpiralIn_AsTimePasses_OnlyGetsCloserToTheCentre()
        {
            var previous = float.MaxValue;
            for (var i = 0; i <= 20; i++)
            {
                BoardMotion.SpiralIn(i / 20f, 2f, 1f, 0.75f, out var x, out var y);
                var distance = x * x + y * y;

                Assert.That(distance, Is.LessThanOrEqualTo(previous + 0.0001f));
                previous = distance;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Core.Board;
using NUnit.Framework;

namespace Game.Tests.EditMode.Board
{
    public sealed class FireTimelineTests
    {
        private const float Tolerance = 0.0001f;

        // A laser: 0.2 s to open, then 0.05 s per cell; its own gem stays for 0.6 s and the effect lasts 0.8 s.
        // The other kinds have no effect yet, so they are instant.
        private static readonly FireTimings Timings = new FireTimings(
            new FireTiming(0.2f, 0.05f, 0.6f, 0.8f), default, default, 0.25f);

        private readonly FireTimeline _timeline = new FireTimeline();

        private static BoardStep Fire(PieceKind kind, int x, int y, int cause = -1) =>
            BoardStep.Fire(PieceColor.Green, kind, new GridPosition(x, y), cause);

        private static BoardStep Clear(int x, int y, int cause = -1) =>
            BoardStep.Clear(PieceColor.Green, new GridPosition(x, y), cause);

        private void Build(params BoardStep[] steps)
        {
            _timeline.Build(new List<BoardStep>(steps), 0, steps.Length, Timings);
        }

        [Test]
        public void Build_NoFires_EveryGemBreaksAtOnce()
        {
            Build(Clear(0, 0), Clear(1, 0), Clear(2, 0));

            Assert.That(_timeline.FireCount, Is.EqualTo(0));
            Assert.That(_timeline.ClearCount, Is.EqualTo(3));
            for (var i = 0; i < 3; i++)
                Assert.That(_timeline.GetBreakTime(i), Is.EqualTo(0f));
            Assert.That(_timeline.Duration, Is.EqualTo(0f));
        }

        [TestCase(4, 0.25f)]
        [TestCase(6, 0.35f)]
        [TestCase(0, 0.35f)]
        public void Build_Laser_AGemBreaksWhenTheBeamReachesIt(int x, float expected)
        {
            Build(Fire(PieceKind.LineHorizontal, 3, 2), Clear(x, 2, 0));

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void Build_Laser_AVerticalBeamTravelsTheSameWay()
        {
            Build(Fire(PieceKind.LineVertical, 3, 2), Clear(3, 7, 0));

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0.2f + 5 * 0.05f).Within(Tolerance));
        }

        [Test]
        public void Build_Laser_TheFiringGemItselfStaysUntilTheBeamIsOut()
        {
            Build(Fire(PieceKind.LineHorizontal, 3, 2), Clear(3, 2));

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0.6f).Within(Tolerance));
        }

        [Test]
        public void Build_MatchedGemsNextToAFiringGem_StillBreakAtOnce()
        {
            Build(Fire(PieceKind.LineHorizontal, 3, 2), Clear(3, 2), Clear(3, 3), Clear(3, 4));

            Assert.That(_timeline.GetBreakTime(1), Is.EqualTo(0f));
            Assert.That(_timeline.GetBreakTime(2), Is.EqualTo(0f));
        }

        [Test]
        public void Build_Chain_TheSecondLaserIgnitesAMomentAfterItIsHit()
        {
            Build(Fire(PieceKind.LineVertical, 3, 1), Fire(PieceKind.LineHorizontal, 3, 5, 0));

            Assert.That(_timeline.GetFireTime(0), Is.EqualTo(0f));
            // Hit at 0.2 + 4 cells * 0.05 = 0.4, then the chain delay of 0.25.
            Assert.That(_timeline.GetFireTime(1), Is.EqualTo(0.65f).Within(Tolerance));
        }

        [Test]
        public void Build_Chain_GemsBrokenByTheSecondLaserWaitForIt()
        {
            Build(
                Fire(PieceKind.LineVertical, 3, 1), Fire(PieceKind.LineHorizontal, 3, 5, 0),
                Clear(3, 5, 0), Clear(5, 5, 1));

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0.65f + 0.6f).Within(Tolerance), "the second laser's own gem stays while it fires");
            Assert.That(_timeline.GetBreakTime(1), Is.EqualTo(0.65f + 0.2f + 2 * 0.05f).Within(Tolerance));
        }

        [Test]
        public void Build_Duration_LastsUntilTheLastEffectHasFinished()
        {
            Build(Fire(PieceKind.LineVertical, 3, 1), Fire(PieceKind.LineHorizontal, 3, 5, 0));

            Assert.That(_timeline.Duration, Is.EqualTo(0.65f + 0.8f).Within(Tolerance));
        }

        [Test]
        public void Build_AKindWithoutAnEffect_BehavesAsBefore()
        {
            Build(Fire(PieceKind.Diagonal, 3, 3), Clear(3, 3), Clear(5, 5, 0));

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0f));
            Assert.That(_timeline.GetBreakTime(1), Is.EqualTo(0f));
            Assert.That(_timeline.Duration, Is.EqualTo(0f));
        }

        [Test]
        public void Build_ReadsOnlyTheWaveItIsGiven()
        {
            var steps = new List<BoardStep>
            {
                Clear(0, 0), BoardStep.Spawn(PieceColor.Red, new GridPosition(0, 0)),
                Fire(PieceKind.LineHorizontal, 3, 2), Clear(4, 2, 0)
            };

            _timeline.Build(steps, 2, 4, Timings);

            Assert.That(_timeline.FireCount, Is.EqualTo(1));
            Assert.That(_timeline.ClearCount, Is.EqualTo(1));
            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0.25f).Within(Tolerance));
        }

        [Test]
        public void Build_SameSizedWaveAgain_AllocatesNothing()
        {
            var steps = new List<BoardStep> { Fire(PieceKind.LineHorizontal, 3, 2), Clear(3, 2), Clear(4, 2, 0), Clear(5, 2, 0) };
            _timeline.Build(steps, 0, 4, Timings);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++)
                _timeline.Build(steps, 0, 4, Timings);

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }

        [Test]
        public void Build_ABeamThatBelongsToNoGem_DoesNotHoldTheGemItStartsOn()
        {
            // The outer beams of a wide combo start on ordinary gems; those break as the beam starts, they do not wait.
            Build(
                BoardStep.Fire(PieceColor.None, PieceKind.LineHorizontal, new GridPosition(3, 4)),
                Clear(3, 4, 0));

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0.2f).Within(Tolerance));
        }

        [Test]
        public void Build_DiagonalGem_GemsBreakByTheirDistanceAlongTheDiagonal()
        {
            var timings = new FireTimings(default, new FireTiming(0.3f, 0.07f, 0.75f, 1f), default, 0.2f);
            var steps = new List<BoardStep> { Fire(PieceKind.Diagonal, 3, 3), Clear(3, 3), Clear(4, 4, 0), Clear(0, 6, 0) };

            _timeline.Build(steps, 0, steps.Count, timings);

            Assert.That(_timeline.GetBreakTime(0), Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(_timeline.GetBreakTime(1), Is.EqualTo(0.37f).Within(Tolerance));
            Assert.That(_timeline.GetBreakTime(2), Is.EqualTo(0.51f).Within(Tolerance));
        }
    }
}

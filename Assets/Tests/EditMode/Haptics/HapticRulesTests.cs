using System;
using System.Collections.Generic;
using Game.Core.Board;
using Game.Core.Haptics;
using NUnit.Framework;

namespace Game.Tests.EditMode.Haptics
{
    public sealed class HapticRulesTests
    {
        private static readonly HapticTuning Tuning = new HapticTuning(
            new HapticTap(80, 80), new HapticTap(130, 95), new HapticTap(250, 110), new HapticTap(80, 110));

        private static HapticPattern Chain(params HapticHit[] hits) => HapticRules.Chain(new List<HapticHit>(hits), false, Tuning);

        [TestCase(PieceKind.LineHorizontal)]
        [TestCase(PieceKind.LineVertical)]
        public void Chain_OneLine_IsSilentThenTapsAsItBlasts(PieceKind kind)
        {
            var pattern = Chain(new HapticHit(kind, 0.18f));

            Assert.That(pattern.Milliseconds, Is.EqualTo(new long[] { 180, 80 }));
            Assert.That(pattern.Amplitudes, Is.EqualTo(new[] { 0, 80 }));
        }

        [Test]
        public void Chain_TwoGemsInTurn_TapsEachAtItsOwnTime()
        {
            var pattern = Chain(new HapticHit(PieceKind.LineHorizontal, 0.18f), new HapticHit(PieceKind.Diagonal, 0.8f));

            Assert.That(pattern.Milliseconds, Is.EqualTo(new long[] { 180, 80, 540, 130 }));
            Assert.That(pattern.Amplitudes, Is.EqualTo(new[] { 0, 80, 0, 95 }));
        }

        [Test]
        public void Chain_HitsOutOfOrder_AreSortedByTime()
        {
            var pattern = Chain(new HapticHit(PieceKind.Diagonal, 0.8f), new HapticHit(PieceKind.LineHorizontal, 0.18f));

            Assert.That(pattern.Amplitudes, Is.EqualTo(new[] { 0, 80, 0, 95 }));
        }

        [Test]
        public void Chain_AtTheSameMoment_FeelsTheStrongerOne()
        {
            var pattern = Chain(new HapticHit(PieceKind.LineHorizontal, 0.3f), new HapticHit(PieceKind.Diagonal, 0.3f));

            Assert.That(pattern.Milliseconds, Is.EqualTo(new long[] { 300, 130 }));
            Assert.That(pattern.Amplitudes, Is.EqualTo(new[] { 0, 95 }));
        }

        [Test]
        public void Chain_Shockwave_FadesOutOverItsLength()
        {
            var pattern = Chain(new HapticHit(PieceKind.Shockwave, 0.35f));

            Assert.That(pattern.Milliseconds, Is.EqualTo(new long[] { 350, 83, 83, 84 }));
            Assert.That(pattern.Amplitudes, Is.EqualTo(new[] { 0, 110, 73, 36 }));
        }

        [Test]
        public void Chain_WithPickaxe_HitsFirstThenKeepsTheGemInStep()
        {
            var hits = new List<HapticHit> { new HapticHit(PieceKind.LineHorizontal, 0.18f) };

            var pattern = HapticRules.Chain(hits, true, Tuning);

            Assert.That(pattern.Milliseconds, Is.EqualTo(new long[] { 80, 100, 80 }));
            Assert.That(pattern.Amplitudes, Is.EqualTo(new[] { 110, 0, 80 }));
        }

        [Test]
        public void Chain_NothingToFeel_ReturnsNull()
        {
            Assert.That(Chain(), Is.Null);
            Assert.That(Chain(new HapticHit(PieceKind.Normal, 0.2f)), Is.Null);
        }

        [Test]
        public void ToOffOnTimings_StartsWithOff_AndJoinsNeighbouringSegments()
        {
            var pattern = new HapticPattern(new long[] { 180, 40, 40 }, new[] { 0, 110, 50 });

            Assert.That(pattern.ToOffOnTimings(), Is.EqualTo(new long[] { 180, 80 }));
        }

        [Test]
        public void ToOffOnTimings_BuzzAtOnce_HasAnEmptyFirstPause()
        {
            var pattern = new HapticPattern(new long[] { 80, 100, 80 }, new[] { 110, 0, 80 });

            Assert.That(pattern.ToOffOnTimings(), Is.EqualTo(new long[] { 0, 80, 100, 80 }));
        }

        [Test]
        public void HapticPattern_MismatchedSegments_Throws()
        {
            Assert.That(() => new HapticPattern(new long[] { 10, 20 }, new[] { 100 }), Throws.TypeOf<ArgumentException>());
        }
    }
}

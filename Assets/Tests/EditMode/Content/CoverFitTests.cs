using System;
using Game.Core.Content;
using NUnit.Framework;

namespace Game.Tests.EditMode.Content
{
    public sealed class CoverFitTests
    {
        // The picture is 10 x 20 units.
        [TestCase(10f, 20f, 1f)]     // same size
        [TestCase(20f, 20f, 2f)]     // wider view: the width decides, top and bottom are cropped
        [TestCase(10f, 40f, 2f)]     // taller view: the height decides, the sides are cropped
        [TestCase(5f, 5f, 0.5f)]     // smaller view: shrinks, still covering it
        public void Scale_View_CoversItWithoutStretching(float viewWidth, float viewHeight, float expected)
        {
            Assert.That(CoverFit.Scale(10f, 20f, viewWidth, viewHeight), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0f, 20f, 10f, 20f)]
        [TestCase(10f, 0f, 10f, 20f)]
        [TestCase(10f, 20f, 0f, 20f)]
        [TestCase(10f, 20f, 10f, -1f)]
        public void Scale_NoSize_Throws(float pictureWidth, float pictureHeight, float viewWidth, float viewHeight)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CoverFit.Scale(pictureWidth, pictureHeight, viewWidth, viewHeight));
        }
    }
}

using System;

namespace Game.Core.Content
{
    /// <summary>The maths of making a picture fill a view.</summary>
    public static class CoverFit
    {
        /// <summary>
        /// The one scale (for both axes, so the picture is not stretched) at which a picture covers the whole view. The
        /// side that does not match is cropped rather than leaving a gap.
        /// </summary>
        public static float Scale(float pictureWidth, float pictureHeight, float viewWidth, float viewHeight)
        {
            if (pictureWidth <= 0f || pictureHeight <= 0f)
                throw new ArgumentOutOfRangeException(nameof(pictureWidth), "The picture must have a positive size.");
            if (viewWidth <= 0f || viewHeight <= 0f)
                throw new ArgumentOutOfRangeException(nameof(viewWidth), "The view must have a positive size.");

            return Math.Max(viewWidth / pictureWidth, viewHeight / pictureHeight);
        }
    }
}

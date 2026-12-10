using System;

namespace Game.Core.UI
{
    /// <summary>
    /// Places stars on an arc under a circle, so they hug its lower edge: the middle star is lowest and the stars on
    /// either side rise evenly. Positions are relative to the circle's centre (x right, y up).
    /// </summary>
    public static class StarArc
    {
        /// <summary>
        /// The position of star <paramref name="index"/> (0 = leftmost) of <paramref name="count"/>. radius is the
        /// distance from the circle's centre; spreadDegrees is the angle between the first and the last star.
        /// </summary>
        public static void GetPosition(int index, int count, float radius, float spreadDegrees, out float x, out float y)
        {
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (index < 0 || index >= count)
                throw new ArgumentOutOfRangeException(nameof(index));

            // Straight down is -90 degrees; the stars share the spread evenly around it, left to right.
            var share = count == 1 ? 0.5f : (float)index / (count - 1);
            var degrees = -90f + spreadDegrees * (share - 0.5f);
            var radians = degrees * (Math.PI / 180.0);

            x = (float)(Math.Cos(radians) * radius);
            y = (float)(Math.Sin(radians) * radius);
        }
    }
}

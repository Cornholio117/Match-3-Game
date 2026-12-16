using System;

namespace Game.Core.Board
{
    /// <summary>What broke a gem, as far as the pieces it throws are concerned.</summary>
    public enum BreakHit
    {
        Match = 0,
        LaserHorizontal = 1,
        LaserVertical = 2,
        Lightning = 3,
        Pickaxe = 4,
        Other = 5
    }

    /// <summary>Which way the pieces of a breaking gem fly.</summary>
    public static class DebrisMotion
    {
        /// <summary>
        /// The direction (length 1, y up) a piece leaves in. offset is where the piece sat in the gem, push is the way a
        /// pickaxe strike drives pieces, and random (-1 to 1) places the piece within spreadDegrees either side.
        /// </summary>
        public static void Aim(BreakHit hit, float offsetX, float offsetY, float pushX, float pushY, float spreadDegrees, float random, out float x, out float y)
        {
            double baseX, baseY;
            switch (hit)
            {
                // A beam splits a gem: each piece leaves on the side of the beam it was already on.
                case BreakHit.LaserHorizontal:
                    baseX = 0.0;
                    baseY = offsetY < 0f ? -1.0 : 1.0;
                    break;
                case BreakHit.LaserVertical:
                    baseX = offsetX < 0f ? -1.0 : 1.0;
                    baseY = 0.0;
                    break;
                case BreakHit.Pickaxe:
                    baseX = pushX;
                    baseY = pushY;
                    break;
                default:
                    baseX = offsetX;
                    baseY = offsetY;
                    break;
            }

            if (baseX * baseX + baseY * baseY < 1e-8)
            {
                baseX = 0.0;
                baseY = 1.0;
            }

            var angle = Math.Atan2(baseY, baseX) + random * spreadDegrees * Math.PI / 180.0;
            x = (float)Math.Cos(angle);
            y = (float)Math.Sin(angle);
        }
    }
}

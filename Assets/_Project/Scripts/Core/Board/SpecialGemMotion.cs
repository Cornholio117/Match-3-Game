using System;

namespace Game.Core.Board
{
    /// <summary>
    /// The maths behind how special gems idle: which frame of a pulse to show, and how far a spinning part has turned.
    /// Kept free of the engine so it can be tested; the view only applies the results.
    /// </summary>
    public static class SpecialGemMotion
    {
        /// <summary>
        /// A pulse that plays its frames forwards and then backwards: for 6 frames 0 1 2 3 4 5 4 3 2 1 0 1 ... so it fades
        /// up and down without a jump. A speed of 0 stays on the first frame.
        /// </summary>
        public static int PingPongFrame(float time, float framesPerSecond, int frameCount)
        {
            if (frameCount < 1)
                throw new ArgumentOutOfRangeException(nameof(frameCount));

            if (frameCount == 1 || framesPerSecond <= 0f)
                return 0;

            var cycle = 2 * (frameCount - 1);
            var step = (int)Math.Floor(time * framesPerSecond) % cycle;
            if (step < 0)
                step += cycle;

            return step < frameCount ? step : cycle - step;
        }

        /// <summary>
        /// The angle, in degrees around Z, of something turning clockwise at degreesPerSecond: Unity's positive Z angles
        /// turn counter-clockwise, so the result runs from 0 down to just above -360 and then wraps.
        /// </summary>
        public static float ClockwiseAngle(float time, float degreesPerSecond)
        {
            var turned = time * degreesPerSecond % 360f;
            return turned == 0f ? 0f : -turned;
        }

        /// <summary>
        /// Where something orbiting the centre is, as an offset from it (x right, y up): it starts at the right and travels
        /// clockwise in a circle of this radius at degreesPerSecond, like a planet around a star. It does not turn on itself.
        /// </summary>
        public static void OrbitOffset(float time, float degreesPerSecond, float radius, out float x, out float y)
        {
            var radians = ClockwiseAngle(time, degreesPerSecond) * (Math.PI / 180.0);
            x = (float)(Math.Cos(radians) * radius);
            y = (float)(Math.Sin(radians) * radius);
        }

        /// <summary>
        /// An orbit with a wobble that is locked to the lap: the distance from the centre swells and shrinks lobes times
        /// per lap (3 gives a slightly three-cornered circle), by up to wobble of the radius (0.35 = 35%). The core always
        /// moves at the same angular speed and every lap is exactly the same, so there are no visual speed changes; 0
        /// lobes or 0 wobble give the plain circle. It only depends on its inputs, so a ghost behind the core is the same
        /// call with an earlier time.
        /// </summary>
        public static void OrganicOrbitOffset(float time, float degreesPerSecond, float radius, float wobble, int lobes, out float x, out float y)
        {
            var degrees = ClockwiseAngle(time, degreesPerSecond);
            var radians = degrees * (Math.PI / 180.0);
            var distance = radius * (1.0 + wobble * Math.Sin(lobes * radians));
            x = (float)(Math.Cos(radians) * distance);
            y = (float)(Math.Sin(radians) * distance);
        }
    }
}

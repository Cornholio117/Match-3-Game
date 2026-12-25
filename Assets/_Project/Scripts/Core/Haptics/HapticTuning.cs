namespace Game.Core.Haptics
{
    /// <summary>One kind of tap: how long and how hard.</summary>
    public readonly struct HapticTap
    {
        public int Milliseconds { get; }

        /// <summary>1 (faintest) to 255 (strongest).</summary>
        public int Amplitude { get; }

        public HapticTap(int milliseconds, int amplitude)
        {
            Milliseconds = milliseconds;
            Amplitude = amplitude;
        }
    }

    /// <summary>The numbers behind the buzzes. Set in the Inspector, read by HapticRules.</summary>
    public readonly struct HapticTuning
    {
        public HapticTap Line { get; }
        public HapticTap Diagonal { get; }
        public HapticTap Shockwave { get; }
        public HapticTap Pickaxe { get; }

        public HapticTuning(HapticTap line, HapticTap diagonal, HapticTap shockwave, HapticTap pickaxe)
        {
            Line = line;
            Diagonal = diagonal;
            Shockwave = shockwave;
            Pickaxe = pickaxe;
        }
    }
}

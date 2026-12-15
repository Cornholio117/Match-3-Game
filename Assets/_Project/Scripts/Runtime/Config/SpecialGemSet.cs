using Game.Core.Board;
using UnityEngine;

namespace Game.Runtime.Config
{
    /// <summary>
    /// The art and idle timings of the special gems: the laser capsule (line gems), the tesla-coil X (diagonal gem) and the
    /// black hole (shockwave gem). Each is drawn on top of the gem's own coloured sprite. Read-only at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Match3/Special Gem Set", fileName = "SO_SpecialGemSet")]
    public sealed class SpecialGemSet : ScriptableObject
    {
        [Header("Laser (line gems)")]
        [Tooltip("The pulse of a horizontal laser capsule, bright to dim. It plays forwards and then backwards.")]
        [SerializeField] private Sprite[] _laserHorizontal = new Sprite[0];

        [Tooltip("The same pulse for a vertical laser capsule.")]
        [SerializeField] private Sprite[] _laserVertical = new Sprite[0];

        [Tooltip("How fast the laser pulses, in frames per second.")]
        [SerializeField, Min(0f)] private float _pulseFramesPerSecond = 8f;

        [Header("X gem (diagonal gem)")]
        [Tooltip("The four tesla coils.")]
        [SerializeField] private Sprite _xGem;

        [Tooltip("How big the X gem is drawn, relative to the art (1 = as drawn). The bolts grow with it.")]
        [SerializeField, Range(0.8f, 1.6f)] private float _xGemScale = 1.25f;

        [Tooltip("Short bolts that flicker between two neighbouring coil tips.")]
        [SerializeField] private Sprite[] _xBolts = new Sprite[0];

        [Tooltip("Shortest and longest wait, in seconds, before a side shows its next bolt.")]
        [SerializeField] private Vector2 _boltGap = new Vector2(0.2f, 0.9f);

        [Tooltip("How long one bolt is shown, in seconds.")]
        [SerializeField, Min(0.01f)] private float _boltSeconds = 0.09f;

        [Header("Black hole (shockwave gem)")]
        [Tooltip("The metal ring.")]
        [SerializeField] private Sprite _blackHoleRing;

        [Tooltip("The glowing core that spins inside the ring.")]
        [SerializeField] private Sprite _core;

        [Tooltip("How fast the core orbits the ring's centre, clockwise, in degrees per second (720 = two laps a second).")]
        [SerializeField] private float _coreDegreesPerSecond = 720f;

        [Tooltip("How far from the ring's centre the core travels, in gem units. The ring's inside is about 0.3 and the core about 0.11 wide.")]
        [SerializeField, Range(0f, 0.2f)] private float _coreOrbitRadius = 0.13f;

        [Tooltip("How wobbly the orbit is: 0 is a perfect circle, 0.14 lets the distance from the centre swell and shrink by 14%. The wobble is locked to the lap, so every lap is identical and the speed never changes.")]
        [SerializeField, Range(0f, 0.6f)] private float _coreWobble = 0.14f;

        [Tooltip("How many bumps the wobble has per lap (2 gives a gently oval circle, 3 a rounded triangle). 0 turns the wobble off.")]
        [SerializeField, Range(0, 8)] private int _coreWobbleLobes = 2;

        [Tooltip("Shortest and longest wait, in seconds, between surges: moments when the core lurches wider and the lightning fires together.")]
        [SerializeField] private Vector2 _coreSurgeGap = new Vector2(2.5f, 6f);

        [Tooltip("How long one surge lasts, in seconds.")]
        [SerializeField, Min(0.05f)] private float _coreSurgeSeconds = 0.35f;

        [Tooltip("How much the wobble grows at the peak of a surge (1.5 = two and a half times the normal wobble). 0 turns the random surges off.")]
        [SerializeField, Range(0f, 3f)] private float _coreSurgeStrength = 0f;

        [Tooltip("Seconds between the core and each fading afterimage behind it.")]
        [SerializeField, Range(0.01f, 0.15f)] private float _coreGhostLag = 0.02f;

        [Tooltip("Brightness of the nearest afterimage (the next one is dimmer).")]
        [SerializeField, Range(0f, 1f)] private float _coreGhostAlpha = 0.5f;

        [Tooltip("Purple bolts that flash inside the ring now and then.")]
        [SerializeField] private Sprite[] _lightning = new Sprite[0];

        [Tooltip("Shortest and longest wait, in seconds, before the next flash.")]
        [SerializeField] private Vector2 _lightningGap = new Vector2(0.3f, 1.1f);

        [Tooltip("How long one flash is shown, in seconds.")]
        [SerializeField, Min(0.01f)] private float _lightningSeconds = 0.12f;

        public Sprite[] LaserHorizontal => _laserHorizontal;
        public Sprite[] LaserVertical => _laserVertical;
        public float PulseFramesPerSecond => _pulseFramesPerSecond;
        public float XGemScale => _xGemScale;
        public Sprite[] XBolts => _xBolts;
        public Vector2 BoltGap => _boltGap;
        public float BoltSeconds => _boltSeconds;
        public Sprite Core => _core;
        public float CoreDegreesPerSecond => _coreDegreesPerSecond;
        public float CoreOrbitRadius => _coreOrbitRadius;
        public float CoreWobble => _coreWobble;
        public int CoreWobbleLobes => _coreWobbleLobes;
        public Vector2 CoreSurgeGap => _coreSurgeGap;
        public float CoreSurgeSeconds => _coreSurgeSeconds;
        public float CoreSurgeStrength => _coreSurgeStrength;
        public float CoreGhostLag => _coreGhostLag;
        public float CoreGhostAlpha => _coreGhostAlpha;
        public Sprite[] Lightning => _lightning;
        public Vector2 LightningGap => _lightningGap;
        public float LightningSeconds => _lightningSeconds;

        /// <summary>The sprite drawn on a special gem of this kind (the first frame for a laser), or null for a normal gem.</summary>
        public Sprite GetOverlay(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.LineHorizontal:
                    return _laserHorizontal.Length > 0 ? _laserHorizontal[0] : null;
                case PieceKind.LineVertical:
                    return _laserVertical.Length > 0 ? _laserVertical[0] : null;
                case PieceKind.Diagonal:
                    return _xGem;
                case PieceKind.Shockwave:
                    return _blackHoleRing;
                default:
                    return null;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Keep the wait ranges sensible: the longest is never shorter than the shortest.
            _boltGap.y = Mathf.Max(_boltGap.x, _boltGap.y);
            _lightningGap.y = Mathf.Max(_lightningGap.x, _lightningGap.y);
            _coreSurgeGap.y = Mathf.Max(_coreSurgeGap.x, _coreSurgeGap.y);
        }
#endif
    }
}

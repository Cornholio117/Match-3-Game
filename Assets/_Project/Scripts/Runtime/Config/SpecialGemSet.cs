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

        [Header("Laser firing")]
        [Tooltip("The empty capsule shown while a horizontal laser fires (the beam has left it).")]
        [SerializeField] private Sprite _laserHorizontalOpen;

        [Tooltip("The empty capsule shown while a vertical laser fires.")]
        [SerializeField] private Sprite _laserVerticalOpen;

        [Tooltip("The long beam, a sprite with its glowing ends as 9-slice borders so it can stretch to any length.")]
        [SerializeField] private Sprite _laserBeam;

        [Tooltip("Seconds from ignition until the beam starts to shoot out.")]
        [SerializeField, Min(0f)] private float _laserWindup = 0.18f;

        [Tooltip("Seconds the beam takes to cross one cell. Gems break as it reaches them.")]
        [SerializeField, Min(0f)] private float _laserSecondsPerCell = 0.055f;

        [Tooltip("Seconds from ignition until the empty capsule itself breaks.")]
        [SerializeField, Min(0f)] private float _laserHold = 0.66f;

        [Tooltip("Seconds from ignition until the beam has completely faded. Gems above wait this long before they fall.")]
        [SerializeField, Min(0.05f)] private float _laserLength = 0.85f;

        [Tooltip("Seconds at the end over which the beam thins and fades out.")]
        [SerializeField, Min(0.01f)] private float _laserFadeSeconds = 0.25f;

        [Tooltip("Height of the beam including its glow, in cells.")]
        [SerializeField, Min(0.05f)] private float _laserThickness = 0.5f;

        [Header("Chain reactions")]
        [Tooltip("Seconds between a special gem being hit by another one and igniting itself, so the chain can be followed.")]
        [SerializeField, Min(0f)] private float _chainDelay = 0.2f;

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

        [Header("X gem firing")]
        [Tooltip("The long chaotic bolts, each drawn pointing right with its root on the left edge. They swap while a bolt shows.")]
        [SerializeField] private Sprite[] _xStrikes = new Sprite[0];

        [Tooltip("Seconds from ignition until the bolts leap out. The coils charge up during this time.")]
        [SerializeField, Min(0f)] private float _xWindup = 0.3f;

        [Tooltip("Seconds a bolt takes to reach the next gem along its diagonal. Gems break as it reaches them.")]
        [SerializeField, Min(0f)] private float _xSecondsPerCell = 0.07f;

        [Tooltip("Seconds from ignition until the X gem itself breaks.")]
        [SerializeField, Min(0f)] private float _xHold = 0.85f;

        [Tooltip("Seconds from ignition until the bolts have completely faded. Gems above wait this long before they fall.")]
        [SerializeField, Min(0.05f)] private float _xLength = 1.1f;

        [Tooltip("Seconds at the end over which the bolts fade out.")]
        [SerializeField, Min(0.01f)] private float _xFadeSeconds = 0.28f;

        [Tooltip("Seconds one bolt drawing stays before it flickers to another.")]
        [SerializeField, Min(0.02f)] private float _xFlickerSeconds = 0.07f;

        [Tooltip("How wide the bolts and their branches are drawn (1 = as drawn for a bolt one cell long).")]
        [SerializeField, Min(0.1f)] private float _xStrikeWidth = 1.1f;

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

        [Header("Black hole firing")]
        [Tooltip("The swirl under the hole, a seamless loop. The frames are mirrored from the source art so it spins clockwise.")]
        [SerializeField] private Sprite[] _swirlFrames = new Sprite[0];

        [Tooltip("The dark disc on top of the swirl.")]
        [SerializeField] private Sprite _holeSprite;

        [Tooltip("The ring that flashes out as the hole closes.")]
        [SerializeField] private Sprite _holeFlash;

        [SerializeField] private Color _holeFlashColor = new Color(0.78f, 0.55f, 1f, 1f);

        [SerializeField, Min(1f)] private float _swirlFramesPerSecond = 20f;

        [Tooltip("Width of the hole and its swirl, in cells.")]
        [SerializeField, Min(1f)] private float _holeWidth = 5.5f;

        [Tooltip("Width in cells when two black holes are combined and take the whole board.")]
        [SerializeField, Min(1f)] private float _holeBoardWidth = 10f;

        [Tooltip("Seconds the hole takes to open, including its small overshoot.")]
        [SerializeField, Min(0.05f)] private float _holeOpenSeconds = 0.35f;

        [Tooltip("Seconds the hole takes to shrink shut.")]
        [SerializeField, Min(0.05f)] private float _holeCloseSeconds = 0.35f;

        [Tooltip("Seconds the closing flash lasts. It ends together with the effect.")]
        [SerializeField, Min(0.05f)] private float _holeFlashSeconds = 0.35f;

        [Tooltip("Seconds from ignition until the hole starts pulling the gems next to it.")]
        [SerializeField, Min(0f)] private float _holeWindup = 0.35f;

        [Tooltip("Seconds later each ring of gems further out starts to be pulled.")]
        [SerializeField, Min(0f)] private float _holeSecondsPerCell = 0.07f;

        [Tooltip("Seconds the black hole gem itself takes to shrink into its hole.")]
        [SerializeField, Min(0.05f)] private float _holeSelfSeconds = 0.35f;

        [Tooltip("Seconds from ignition until the hole has closed and its flash is over. Gems above wait this long before they fall.")]
        [SerializeField, Min(0.5f)] private float _holeLength = 1.85f;

        [Tooltip("Seconds one gem takes to spiral from its cell into the hole.")]
        [SerializeField, Min(0.05f)] private float _suckSeconds = 0.6f;

        [Tooltip("How far round the hole a gem travels on its way in, in turns (1 = a full circle). Always clockwise.")]
        [SerializeField, Range(0f, 2f)] private float _suckTurns = 0.75f;

        public Sprite[] SwirlFrames => _swirlFrames;
        public Sprite HoleSprite => _holeSprite;
        public Sprite HoleFlash => _holeFlash;
        public Color HoleFlashColor => _holeFlashColor;
        public float SwirlFramesPerSecond => _swirlFramesPerSecond;
        public float HoleWidth => _holeWidth;
        public float HoleBoardWidth => _holeBoardWidth;
        public float HoleOpenSeconds => _holeOpenSeconds;
        public float HoleCloseSeconds => _holeCloseSeconds;
        public float HoleFlashSeconds => _holeFlashSeconds;
        public float SuckSeconds => _suckSeconds;
        public float SuckTurns => _suckTurns;
        public FireTiming ShockwaveTiming => new FireTiming(_holeWindup, _holeSecondsPerCell, _holeSelfSeconds, _holeLength);

        public Sprite[] LaserHorizontal => _laserHorizontal;
        public Sprite[] LaserVertical => _laserVertical;
        public float PulseFramesPerSecond => _pulseFramesPerSecond;
        public Sprite LaserBeam => _laserBeam;
        public float LaserFadeSeconds => _laserFadeSeconds;
        public float LaserThickness => _laserThickness;
        public FireTiming LaserTiming => new FireTiming(_laserWindup, _laserSecondsPerCell, _laserHold, _laserLength);

        public Sprite[] XStrikes => _xStrikes;
        public float XFadeSeconds => _xFadeSeconds;
        public float XFlickerSeconds => _xFlickerSeconds;
        public float XStrikeWidth => _xStrikeWidth;
        public FireTiming XTiming => new FireTiming(_xWindup, _xSecondsPerCell, _xHold, _xLength);

        public FireTimings FireTimings => new FireTimings(LaserTiming, XTiming, ShockwaveTiming, _chainDelay);

        /// <summary>The sprite a special gem shows while it fires.</summary>
        public Sprite GetFiringOverlay(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.LineHorizontal:
                    return _laserHorizontalOpen;
                case PieceKind.LineVertical:
                    return _laserVerticalOpen;
                default:
                    return GetOverlay(kind);
            }
        }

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

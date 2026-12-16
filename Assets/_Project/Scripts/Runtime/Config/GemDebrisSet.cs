using System;
using Game.Core.Board;
using UnityEngine;

namespace Game.Runtime.Config
{
    /// <summary>The pieces each gem breaks into and how they fly. Read-only at runtime. A colour with no entry breaks without pieces.</summary>
    [CreateAssetMenu(menuName = "Match3/Gem Debris Set", fileName = "SO_GemDebrisSet")]
    public sealed class GemDebrisSet : ScriptableObject
    {
        [Serializable]
        public struct Shard
        {
            public Sprite Sprite;

            [Tooltip("Where the shard's middle sits inside the whole gem, in cells from the gem's centre.")]
            public Vector2 Offset;
        }

        /// <summary>One kind of flying piece: which sprites, how many, and how they fly.</summary>
        [Serializable]
        public sealed class Layer
        {
            [SerializeField] private Shard[] _pieces = new Shard[0];

            [Tooltip("Pieces thrown when the gem is part of a normal match.")]
            [SerializeField, Min(0)] private int _onMatch = 3;

            [Tooltip("Pieces thrown when a special gem's effect breaks the gem.")]
            [SerializeField, Min(0)] private int _onHit = 6;

            [Tooltip("Size of a piece relative to its size inside the whole gem.")]
            [SerializeField, Range(0.1f, 2f)] private float _size = 1f;

            [Tooltip("Slowest and fastest a piece leaves the gem, in cells per second.")]
            [SerializeField] private Vector2 _speed = new Vector2(2.2f, 4.5f);

            [Tooltip("Extra upward speed at the start, in cells per second, so pieces hop before they fall.")]
            [SerializeField] private float _lift = 1.6f;

            [Tooltip("Downward pull, in cells per second squared. Negative makes pieces drift up, like embers.")]
            [SerializeField] private float _gravity = 14f;

            [Tooltip("Slowest and fastest a piece spins, in degrees per second. The direction is random.")]
            [SerializeField] private Vector2 _spin = new Vector2(240f, 720f);

            [Tooltip("Shortest and longest a piece lives, in seconds. It shrinks and fades over the last part.")]
            [SerializeField] private Vector2 _life = new Vector2(0.4f, 0.65f);

            [Tooltip("Seconds after the gem breaks before these pieces appear.")]
            [SerializeField, Min(0f)] private float _delay;

            [SerializeField] private UnityEngine.Color _tint = UnityEngine.Color.white;

            [Tooltip("Draw the pieces as light (additive), for sparks and embers.")]
            [SerializeField] private bool _glow;

            public Shard[] Pieces => _pieces;
            public int OnMatch => _onMatch;
            public int OnHit => _onHit;
            public float Size => _size;
            public Vector2 Speed => _speed;
            public float Lift => _lift;
            public float Gravity => _gravity;
            public Vector2 Spin => _spin;
            public Vector2 Life => _life;
            public float Delay => _delay;
            public UnityEngine.Color Tint => _tint;
            public bool Glow => _glow;
        }

        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private PieceColor _color;

            [Tooltip("The big pieces of the gem.")]
            [SerializeField] private Layer _shards = new Layer();

            [Tooltip("A second kind of piece: loose crystals, splinters, embers. Leave empty for none.")]
            [SerializeField] private Layer _bits = new Layer();

            [Header("Glints")]
            [SerializeField] private Sprite _glint;

            [SerializeField] private UnityEngine.Color _glintColor = UnityEngine.Color.white;

            [SerializeField, Min(0)] private int _glintsOnMatch = 1;

            [SerializeField, Min(0)] private int _glintsOnHit = 2;

            [Tooltip("Width of a glint at its biggest, in cells.")]
            [SerializeField, Min(0f)] private float _glintSize = 0.55f;

            [Tooltip("How long a glint takes to flash up and out, in seconds.")]
            [SerializeField, Min(0.05f)] private float _glintSeconds = 0.32f;

            public PieceColor Color => _color;
            public Layer Shards => _shards;
            public Layer Bits => _bits;
            public Sprite Glint => _glint;
            public UnityEngine.Color GlintColor => _glintColor;
            public int GlintsOnMatch => _glintsOnMatch;
            public int GlintsOnHit => _glintsOnHit;
            public float GlintSize => _glintSize;
            public float GlintSeconds => _glintSeconds;
        }

        [SerializeField] private Entry[] _entries = new Entry[0];

        [Header("Direction by hit")]
        [Tooltip("How far pieces can stray either side of their direction when nothing in particular aims them, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _outwardSpread = 27f;

        [Tooltip("How far pieces can stray either side of straight away from a laser beam, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _laserSpread = 35f;

        [Tooltip("How far pieces can stray either side of the pickaxe's push, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _pickaxeSpread = 55f;

        [Tooltip("The way a pickaxe strike drives the pieces (x right, y up). The pickaxe is held to the right, so up and to the left.")]
        [SerializeField] private Vector2 _pickaxePush = new Vector2(-0.83f, 0.55f);

        [Header("Lightning")]
        [Tooltip("How much faster pieces fly when lightning breaks the gem.")]
        [SerializeField, Min(0.1f)] private float _lightningSpeed = 1.45f;

        [Tooltip("The white-hot flash on a gem that lightning breaks.")]
        [SerializeField] private Sprite _lightningFlash;

        [SerializeField] private UnityEngine.Color _lightningFlashColor = new UnityEngine.Color(1f, 0.93f, 0.8f, 1f);

        [Tooltip("Width of the flash at its biggest, in cells.")]
        [SerializeField, Min(0f)] private float _lightningFlashSize = 1.5f;

        [SerializeField, Min(0.05f)] private float _lightningFlashSeconds = 0.22f;

        public float LightningSpeed => _lightningSpeed;
        public Sprite LightningFlash => _lightningFlash;
        public UnityEngine.Color LightningFlashColor => _lightningFlashColor;
        public float LightningFlashSize => _lightningFlashSize;
        public float LightningFlashSeconds => _lightningFlashSeconds;
        public Vector2 PickaxePush => _pickaxePush;

        /// <summary>How far pieces can stray either side of their direction for this kind of hit, in degrees.</summary>
        public float GetSpread(BreakHit hit)
        {
            switch (hit)
            {
                case BreakHit.LaserHorizontal:
                case BreakHit.LaserVertical:
                    return _laserSpread;
                case BreakHit.Pickaxe:
                    return _pickaxeSpread;
                default:
                    return _outwardSpread;
            }
        }

        /// <summary>The debris of a gem colour, or null if that gem has none.</summary>
        public Entry Find(PieceColor color)
        {
            for (var i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Color == color)
                    return _entries[i];
            }

            return null;
        }
    }
}

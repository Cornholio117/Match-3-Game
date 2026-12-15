using Game.Core.Board;
using Game.Runtime.Config;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// The extra parts a special gem carries while it idles: four short bolts for the X gem, and a spinning core with
    /// flashing lightning for the black hole. One pooled object holds all of them; the parts that a kind does not use stay
    /// hidden. The animator calls Tick for every special gem; this object holds no per-frame code of its own.
    /// </summary>
    public sealed class SpecialGemFx : MonoBehaviour
    {
        [Header("X gem")]
        [Tooltip("Top, right, bottom and left, each between two neighbouring coil tips.")]
        [SerializeField] private SpriteRenderer[] _bolts = new SpriteRenderer[0];

        [Header("Black hole")]
        [SerializeField] private SpriteRenderer _core;

        [Tooltip("Fading afterimages that trail behind the core along its path (the nearest first).")]
        [SerializeField] private SpriteRenderer[] _coreGhosts = new SpriteRenderer[0];

        [Tooltip("Flashes shown inside the ring (more than one can show at a time).")]
        [SerializeField] private SpriteRenderer[] _lightning = new SpriteRenderer[0];

        [Tooltip("How far from the centre a flash can appear, in gem units. The ring's inside is about 0.3.")]
        [SerializeField, Min(0f)] private float _lightningRadius = 0.16f;

        private float[] _boltNext = new float[0];
        private float[] _lightningNext = new float[0];
        private float _surgeNext;
        private float _surgeStart = -100f;

        private void Awake()
        {
            EnsureTimers();
        }

        private void EnsureTimers()
        {
            if (_boltNext.Length != _bolts.Length)
                _boltNext = new float[_bolts.Length];
            if (_lightningNext.Length != _lightning.Length)
                _lightningNext = new float[_lightning.Length];
        }

        /// <summary>Shows the parts this kind uses and hides the rest. Flashes start at staggered random times.</summary>
        public void Begin(PieceKind kind, SpecialGemSet set, float now)
        {
            EnsureTimers();
            var xGem = kind == PieceKind.Diagonal;
            var blackHole = kind == PieceKind.Shockwave;

            for (var i = 0; i < _bolts.Length; i++)
            {
                _bolts[i].enabled = false;
                _boltNext[i] = now + Random.Range(0f, set.BoltGap.y);
            }

            for (var i = 0; i < _lightning.Length; i++)
            {
                _lightning[i].enabled = false;
                _lightningNext[i] = now + Random.Range(0f, set.LightningGap.y);
            }

            _surgeNext = now + Random.Range(set.CoreSurgeGap.x, set.CoreSurgeGap.y);
            _surgeStart = -100f;
            for (var i = 0; i < _coreGhosts.Length; i++)
            {
                _coreGhosts[i].enabled = blackHole;
                _coreGhosts[i].sprite = set.Core;
            }

            if (_core != null)
            {
                _core.enabled = blackHole;
                _core.sprite = set.Core;
                _core.transform.localRotation = Quaternion.identity;
                _core.transform.localPosition = Vector3.zero;
            }

            gameObject.SetActive(xGem || blackHole);
        }

        /// <summary>Hides everything (called when the gem stops being special and the object returns to the pool).</summary>
        public void End()
        {
            for (var i = 0; i < _bolts.Length; i++)
                _bolts[i].enabled = false;
            for (var i = 0; i < _lightning.Length; i++)
                _lightning[i].enabled = false;
            for (var i = 0; i < _coreGhosts.Length; i++)
                _coreGhosts[i].enabled = false;
            if (_core != null)
                _core.enabled = false;
        }

        /// <summary>The X gem: each side shows a random bolt for a moment, then waits a random time.</summary>
        public void TickXGem(SpecialGemSet set, float now)
        {
            var bolts = set.XBolts;
            if (bolts.Length == 0)
                return;

            for (var i = 0; i < _bolts.Length; i++)
            {
                if (now < _boltNext[i])
                    continue;

                var renderer = _bolts[i];
                if (renderer.enabled)
                {
                    renderer.enabled = false;
                    _boltNext[i] = now + Random.Range(set.BoltGap.x, set.BoltGap.y);
                }
                else
                {
                    renderer.sprite = bolts[Random.Range(0, bolts.Length)];
                    renderer.flipX = Random.value < 0.5f;
                    renderer.enabled = true;
                    _boltNext[i] = now + set.BoltSeconds;
                }
            }
        }

        /// <summary>The black hole: the core orbits the ring's centre clockwise, and purple flashes appear at random spots inside the ring.</summary>
        public void TickBlackHole(SpecialGemSet set, float now, float orbitTime)
        {
            // Every few seconds the black hole surges: the wobble swells, the core lurches wider and the lightning fires
            // together, then it settles again. Most of the time it looks steady.
            if (set.CoreSurgeStrength > 0f && now >= _surgeNext)
            {
                _surgeStart = now;
                _surgeNext = now + Random.Range(set.CoreSurgeGap.x, set.CoreSurgeGap.y);
                for (var i = 0; i < _lightning.Length; i++)
                {
                    if (!_lightning[i].enabled)
                        _lightningNext[i] = now;
                }
            }

            var surgeProgress = (now - _surgeStart) / set.CoreSurgeSeconds;
            var surge = surgeProgress >= 0f && surgeProgress < 1f ? Mathf.Sin(surgeProgress * Mathf.PI) : 0f;
            var wobble = set.CoreWobble * (1f + set.CoreSurgeStrength * surge);

            if (_core != null)
            {
                // The core travels round the ring's centre like a planet; it does not turn on itself.
                SpecialGemMotion.OrganicOrbitOffset(orbitTime, set.CoreDegreesPerSecond, set.CoreOrbitRadius, wobble, set.CoreWobbleLobes, out var x, out var y);
                _core.transform.localPosition = new Vector3(x, y, 0f);
            }

            // Afterimages: the same path a moment earlier, smaller and dimmer, so the core seems to leave a trail.
            for (var i = 0; i < _coreGhosts.Length; i++)
            {
                var lag = (i + 1) * set.CoreGhostLag;
                SpecialGemMotion.OrganicOrbitOffset(orbitTime - lag, set.CoreDegreesPerSecond, set.CoreOrbitRadius, wobble, set.CoreWobbleLobes, out var gx, out var gy);
                var ghost = _coreGhosts[i];
                ghost.transform.localPosition = new Vector3(gx, gy, 0f);
                var shrink = 1f - 0.12f * (i + 1);
                ghost.transform.localScale = new Vector3(shrink, shrink, 1f);
                ghost.color = new Color(1f, 1f, 1f, set.CoreGhostAlpha * (1f - (float)i / _coreGhosts.Length));
            }

            var flashes = set.Lightning;
            if (flashes.Length == 0)
                return;

            for (var i = 0; i < _lightning.Length; i++)
            {
                if (now < _lightningNext[i])
                    continue;

                var renderer = _lightning[i];
                if (renderer.enabled)
                {
                    renderer.enabled = false;
                    _lightningNext[i] = now + Random.Range(set.LightningGap.x, set.LightningGap.y);
                }
                else
                {
                    var spot = Random.insideUnitCircle * _lightningRadius;
                    renderer.sprite = flashes[Random.Range(0, flashes.Length)];
                    renderer.transform.localPosition = new Vector3(spot.x, spot.y, 0f);
                    renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                    renderer.enabled = true;
                    _lightningNext[i] = now + set.LightningSeconds;
                }
            }
        }
    }
}

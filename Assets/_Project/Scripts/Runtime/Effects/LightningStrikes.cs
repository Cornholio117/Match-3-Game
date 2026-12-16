using Game.Core.Board;
using Game.Runtime.Config;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// Draws the lightning of X gems that fire. From its ignition time the coils glow brighter and brighter, then a long
    /// bolt leaps out along each diagonal at the speed the timeline breaks gems, flickers between the bolt drawings and
    /// fades. Bolts and glows are pooled sprites; with none showing this component is switched off.
    /// </summary>
    public sealed class LightningStrikes : MonoBehaviour
    {
        private struct Bolt
        {
            public SpriteRenderer Renderer;
            public Vector3 Origin;
            public float Reach;
            public float Start;
            public float NextFlicker;
            public int Frame;
            public bool Active;
        }

        private struct Glow
        {
            public SpriteRenderer Renderer;
            public float Start;
            public bool Active;
        }

        private const float Diagonal = 1.41421356f;

        [Header("References")]
        [SerializeField] private SpecialGemSet _set;

        [Tooltip("Additive material, so the lightning adds light to the board.")]
        [SerializeField] private Material _material;

        [Header("Drawing")]
        [Tooltip("Above the gems and the dust, below the floating points.")]
        [SerializeField] private int _sortingOrder = 22;

        [Tooltip("X gems whose effect can show at the same time (four bolts each). A longer chain reaction reuses the oldest.")]
        [SerializeField, Min(1)] private int _poolSize = 12;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private Bolt[] _bolts;
        private Glow[] _glows;
        private int _nextBolt;
        private int _nextGlow;

        private void Awake()
        {
            if (_set == null || _material == null || _set.XStrikes.Length == 0)
            {
                GameLog.Error(nameof(LightningStrikes), $"Missing special gem set, strike sprites or material on {name}");
                enabled = false;
                return;
            }

            _bolts = new Bolt[_poolSize * 4];
            for (var i = 0; i < _bolts.Length; i++)
                _bolts[i].Renderer = CreateRenderer("Bolt", _sortingOrder);

            _glows = new Glow[_poolSize];
            for (var i = 0; i < _glows.Length; i++)
            {
                _glows[i].Renderer = CreateRenderer("Glow", _sortingOrder);
                _glows[i].Renderer.sprite = _set.GetOverlay(PieceKind.Diagonal);
            }

            enabled = false;
        }

        private SpriteRenderer CreateRenderer(string childName, int sortingOrder)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var created = child.AddComponent<SpriteRenderer>();
            created.sharedMaterial = _material;
            created.sortingOrder = sortingOrder;
            created.enabled = false;
            return created;
        }

        /// <summary>
        /// Schedules the lightning of an X centred on a cell, igniting at startTime (Time.time). The centre may be just
        /// off the board (the outer X shapes of a wide combo). hasGem is false for those, which have no coils to light up.
        /// </summary>
        public void Play(GridPosition cell, int width, int height, Vector3 center, bool hasGem, float startTime)
        {
            if (_bolts == null)
                return;

            PlayArm(cell, width, height, center, 1, 1, startTime);
            PlayArm(cell, width, height, center, -1, 1, startTime);
            PlayArm(cell, width, height, center, -1, -1, startTime);
            PlayArm(cell, width, height, center, 1, -1, startTime);

            if (hasGem)
            {
                ref var glow = ref _glows[_nextGlow];
                _nextGlow = (_nextGlow + 1) % _glows.Length;
                glow.Start = startTime;
                glow.Active = true;
                glow.Renderer.enabled = false;
                glow.Renderer.transform.position = center;
            }

            enabled = true;

            if (_debugMode)
                GameLog.Info(nameof(LightningStrikes), $"X at {cell} ignites in {startTime - Time.time:F2}s");
        }

        private void PlayArm(GridPosition cell, int width, int height, Vector3 center, int dx, int dy, float startTime)
        {
            // How many steps this way still land on the board.
            var reach = 0;
            var longest = Mathf.Max(width, height) + 1;
            for (var d = 1; d <= longest; d++)
            {
                if (new GridPosition(cell.X + dx * d, cell.Y + dy * d).IsInside(width, height))
                    reach = d;
            }

            if (reach == 0)
                return;

            ref var bolt = ref _bolts[_nextBolt];
            _nextBolt = (_nextBolt + 1) % _bolts.Length;
            bolt.Origin = center;
            bolt.Reach = reach;
            bolt.Start = startTime;
            bolt.NextFlicker = 0f;
            bolt.Frame = Random.Range(0, _set.XStrikes.Length);
            bolt.Active = true;
            bolt.Renderer.enabled = false;
            bolt.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
        }

        /// <summary>Drops every bolt and glow at once (the board is being rebuilt).</summary>
        public void CancelAll()
        {
            if (_bolts == null)
                return;

            for (var i = 0; i < _bolts.Length; i++)
            {
                _bolts[i].Active = false;
                _bolts[i].Renderer.enabled = false;
            }

            for (var i = 0; i < _glows.Length; i++)
            {
                _glows[i].Active = false;
                _glows[i].Renderer.enabled = false;
            }

            enabled = false;
        }

        private void Update()
        {
            var now = Time.time;
            var timing = _set.XTiming;
            var any = false;

            for (var i = 0; i < _glows.Length; i++)
            {
                ref var glow = ref _glows[i];
                if (!glow.Active)
                    continue;

                var t = now - glow.Start;
                if (t >= timing.Hold)
                {
                    glow.Active = false;
                    glow.Renderer.enabled = false;
                    continue;
                }

                any = true;
                if (t < 0f)
                    continue;

                // Builds up through the windup with a quickening flicker, then stays lit until the gem breaks.
                var charge = timing.Windup > 0f ? Mathf.Clamp01(t / timing.Windup) : 1f;
                var flicker = 0.75f + 0.25f * Mathf.Sin(t * Mathf.Lerp(25f, 60f, charge));
                var renderer = glow.Renderer;
                renderer.enabled = true;
                renderer.color = new Color(1f, 1f, 1f, charge * charge * flicker);
                renderer.transform.localScale = Vector3.one * (_set.XGemScale * Mathf.Lerp(1f, 1.15f, charge));
            }

            for (var i = 0; i < _bolts.Length; i++)
            {
                ref var bolt = ref _bolts[i];
                if (!bolt.Active)
                    continue;

                var t = now - bolt.Start;
                if (t >= timing.Length)
                {
                    bolt.Active = false;
                    bolt.Renderer.enabled = false;
                    continue;
                }

                any = true;
                if (t < timing.Windup)
                    continue;

                var renderer = bolt.Renderer;
                if (t >= bolt.NextFlicker)
                {
                    // A different drawing, never the same one twice in a row, sometimes mirrored.
                    var frames = _set.XStrikes;
                    if (frames.Length > 1)
                        bolt.Frame = (bolt.Frame + Random.Range(1, frames.Length)) % frames.Length;
                    renderer.sprite = frames[bolt.Frame];
                    renderer.flipY = Random.value < 0.5f;
                    bolt.NextFlicker = t + _set.XFlickerSeconds;
                }

                // The tip is where the timeline says a gem breaks: one diagonal cell further every SecondsPerCell.
                var reached = timing.SecondsPerCell > 0f ? (t - timing.Windup) / timing.SecondsPerCell : float.MaxValue;
                var length = Mathf.Min(bolt.Reach + 0.5f, reached + 0.5f) * Diagonal;
                var fade = Mathf.Clamp01((timing.Length - t) / _set.XFadeSeconds);

                // The drawing is one unit long with its root at the pivot. Its height grows more slowly than its
                // length, so a bolt across the whole board does not become enormously wide.
                renderer.enabled = true;
                renderer.transform.position = bolt.Origin;
                renderer.transform.localScale = new Vector3(length, _set.XStrikeWidth * Mathf.Sqrt(length), 1f);
                renderer.color = new Color(1f, 1f, 1f, fade);
            }

            if (!any)
                enabled = false;
        }
    }
}

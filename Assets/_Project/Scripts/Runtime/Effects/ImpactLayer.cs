using System;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// One transparent layer of an impact effect (a flash, a ring, shards...). Over its own lifetime it has a size and a
    /// brightness, both as curves from time 0 (the layer starts) to 1 (it ends), so an artist can edit them as curves.
    /// </summary>
    [Serializable]
    public sealed class ImpactLayer
    {
        [SerializeField] private string _name;
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("Seconds after the hit before this layer starts.")]
        [SerializeField, Min(0f)] private float _delay;

        [Tooltip("How long the layer lasts, in seconds.")]
        [SerializeField, Min(0.01f)] private float _duration = 1f;

        [Tooltip("Size over the layer's life (1 = the sprite's own size). Time runs from 0 to 1.")]
        [SerializeField] private AnimationCurve _scale = AnimationCurve.Linear(0f, 1f, 1f, 1f);

        [Tooltip("Opacity over the layer's life. With additive blending, opacity is how much light the layer adds.")]
        [SerializeField] private AnimationCurve _alpha = AnimationCurve.Linear(0f, 1f, 1f, 0f);

        public string Name => _name;
        public SpriteRenderer Renderer => _renderer;
        public float Delay => _delay;
        public float Duration => _duration;
        public float End => _delay + _duration;

        public float EvaluateScale(float t) => _scale.Evaluate(t);
        public float EvaluateAlpha(float t) => _alpha.Evaluate(t);

        /// <summary>Sets the timing and curves (used by the Reset context menu and by editor setup).</summary>
        public void Configure(string name, SpriteRenderer renderer, float delay, float duration, AnimationCurve scale, AnimationCurve alpha)
        {
            _name = name;
            _renderer = renderer;
            _delay = delay;
            _duration = duration;
            _scale = scale;
            _alpha = alpha;
        }
    }
}

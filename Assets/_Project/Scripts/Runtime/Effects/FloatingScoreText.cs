using Game.Runtime.Board;
using TMPro;
using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>One "+N" over the board: it pops in, rises and fades. Pooled; the pool drives it each frame.</summary>
    public sealed class FloatingScoreText : MonoBehaviour, IPoolable
    {
        [Header("References")]
        [SerializeField] private TMP_Text _label;

        private Vector3 _start;
        private float _age;

        private void Awake()
        {
            if (_label == null)
            {
                GameLog.Error(nameof(FloatingScoreText), $"Missing label on {name}");
                enabled = false;
            }
        }

        // SetText with a number argument writes into the text buffer without creating a string (R5.1).
        public void Begin(int points, Vector3 position)
        {
            _label.SetText("+{0}", points);
            _start = position;
            _age = 0f;
            transform.position = position;
        }

        /// <summary>Moves the text on by deltaTime. Returns true when it has finished and can go back to the pool.</summary>
        public bool Advance(float deltaTime, float lifetime, float rise, float popSeconds, float popScale)
        {
            _age += deltaTime;
            var t = Mathf.Clamp01(_age / lifetime);

            // Pops from popScale down to normal size, then rises with a soft stop and fades over its second half.
            var pop = popSeconds > 0f ? Mathf.Clamp01(_age / popSeconds) : 1f;
            var scale = Mathf.Lerp(popScale, 1f, pop);
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.position = _start + Vector3.up * (rise * (1f - (1f - t) * (1f - t)));
            _label.alpha = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;

            return t >= 1f;
        }

        public void OnSpawned()
        {
            transform.localScale = Vector3.one;
            _label.alpha = 1f;
        }

        public void OnDespawned()
        {
            _age = 0f;
            transform.localScale = Vector3.one;
            _label.alpha = 1f;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_label == null)
                _label = GetComponent<TMP_Text>();
        }
#endif
    }
}

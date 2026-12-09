using TMPro;
using UnityEngine;

namespace Game.Runtime.Diagnostics
{
    /// <summary>
    /// A small frame-rate readout for development builds and the Editor: frames per second and the slowest frame, over
    /// the last second. In a release build it removes itself, so it costs nothing there.
    /// </summary>
    public sealed class FpsMeter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMP_Text _label;

        // Only read in development builds; release builds remove the whole component.
#pragma warning disable CS0414
        [Header("Settings")]
        [Tooltip("Seconds over which frames are counted before the label updates.")]
        [SerializeField, Min(0.25f)] private float _windowSeconds = 1f;
#pragma warning restore CS0414

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private float _elapsed;
        private float _worst;
        private int _frames;

        private void Awake()
        {
            if (_label == null)
            {
                GameLog.Error(nameof(FpsMeter), $"Missing label on {name}");
                enabled = false;
            }
        }

        // Unscaled time, so the reading does not change if the game's time scale is changed.
        private void Update()
        {
            var delta = Time.unscaledDeltaTime;
            _elapsed += delta;
            _frames++;
            if (delta > _worst)
                _worst = delta;

            if (_elapsed < _windowSeconds)
                return;

            // SetText with number arguments writes into the text buffer without creating a string (R5.1).
            _label.SetText("{0:0} fps   worst {1:0} ms", _frames / _elapsed, _worst * 1000f);
            _elapsed = 0f;
            _worst = 0f;
            _frames = 0;
        }
#else
        private void Awake()
        {
            Destroy(gameObject);
        }
#endif
    }
}

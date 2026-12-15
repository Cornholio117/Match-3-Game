using UnityEngine;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// A very small screen shake for impacts: the camera jitters around where it was and settles back. It is switched
    /// on only while shaking, so it costs nothing the rest of the time, and it creates no garbage.
    /// </summary>
    public sealed class CameraShaker : MonoBehaviour
    {
        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private Vector3 _restPosition;
        private float _amplitude;
        private float _seconds;
        private float _startTime;

        private void Awake()
        {
            enabled = false;
        }

        /// <summary>Shakes for this many seconds by up to amplitude world units, fading out linearly.</summary>
        public void Shake(float amplitude, float seconds)
        {
            if (amplitude <= 0f || seconds <= 0f)
                return;

            // A shake that starts during another one keeps the real resting spot, not the jittered one.
            if (!enabled)
                _restPosition = transform.localPosition;

            _amplitude = amplitude;
            _seconds = seconds;
            _startTime = Time.time;
            enabled = true;

            if (_debugMode)
                GameLog.Info(nameof(CameraShaker), $"shake {amplitude} for {seconds}s");
        }

        private void Update()
        {
            var progress = (Time.time - _startTime) / _seconds;
            if (progress >= 1f)
            {
                transform.localPosition = _restPosition;
                enabled = false;
                return;
            }

            var offset = Random.insideUnitCircle * (_amplitude * (1f - progress));
            transform.localPosition = _restPosition + new Vector3(offset.x, offset.y, 0f);
        }

        private void OnDisable()
        {
            // Never leave the camera off its mark if the object is switched off mid-shake.
            if (_seconds > 0f && Time.time - _startTime < _seconds)
                transform.localPosition = _restPosition;
        }
    }
}

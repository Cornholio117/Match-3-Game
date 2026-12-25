using System;
using Game.Core.Haptics;
using UnityEngine;

namespace Game.Runtime.Haptics
{
    /// <summary>Vibrates an Android phone through its Java Vibrator. Needs the VIBRATE permission (Haptics.androidlib).</summary>
    public sealed class AndroidHapticsService : IHapticsService, IDisposable
    {
        // VibrationEffect (buzzes with a chosen strength) arrived in Android 8.0; the game still supports 7.1.
        private const int FirstSdkWithEffects = 26;

        // The "repeat from" index of a vibration pattern; -1 plays it once.
        private const int PlayOnce = -1;

        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _effectClass;

        public AndroidHapticsService()
        {
            // Java names are only checked while running, so a mistake here must cost the buzz and nothing else.
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

                if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                {
                    vibrator?.Dispose();
                    return;
                }

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                if (version.GetStatic<int>("SDK_INT") >= FirstSdkWithEffects)
                    _effectClass = new AndroidJavaClass("android.os.VibrationEffect");

                _vibrator = vibrator;
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(AndroidHapticsService), $"No vibration: {exception}");
            }
        }

        // Allocates a little, which is fine: it runs when a special gem goes off, not every frame.
        public void Play(HapticPattern pattern)
        {
            if (_vibrator == null || pattern == null)
                return;

            try
            {
                if (_effectClass == null)
                {
                    _vibrator.Call("vibrate", pattern.ToOffOnTimings(), PlayOnce);
                    return;
                }

                using var effect = _effectClass.CallStatic<AndroidJavaObject>("createWaveform", pattern.Milliseconds, pattern.Amplitudes, PlayOnce);
                _vibrator.Call("vibrate", effect);
            }
            catch (Exception exception)
            {
                GameLog.Error(nameof(AndroidHapticsService), $"Vibration failed and is now off: {exception}");
                Dispose();
            }
        }

        public void Dispose()
        {
            _effectClass?.Dispose();
            _effectClass = null;
            _vibrator?.Dispose();
            _vibrator = null;
        }
    }
}

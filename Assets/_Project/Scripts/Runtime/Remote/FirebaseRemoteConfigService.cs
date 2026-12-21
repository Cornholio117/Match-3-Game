using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using Game.Runtime.FirebaseSupport;
using Game.Core.Remote;

namespace Game.Runtime.Remote
{
    /// <summary>
    /// Reads settings from Firebase Remote Config. This is the only class in the game that knows Firebase Remote Config exists.
    /// It first loads the values saved by the last successful download, so the game uses the newest values it has ever seen
    /// even when the player is offline, then asks the server for fresh ones without making anyone wait.
    /// </summary>
    public sealed class FirebaseRemoteConfigService : IRemoteConfigService
    {
        private readonly ulong _minimumFetchMilliseconds;
        private bool _started;
        private bool _ready;

        public event Action ValuesChanged;

        /// <summary>minimumFetchSeconds is how long a download is reused before the server is asked again.</summary>
        public FirebaseRemoteConfigService(int minimumFetchSeconds)
        {
            _minimumFetchMilliseconds = (ulong)Math.Max(0, minimumFetchSeconds) * 1000UL;
        }

        public void Fetch()
        {
            if (_started)
                return;

            _started = true;

            // The continuations run on the main thread, so the fields below are only touched from there.
            FirebaseGate.CheckAsync().ContinueWithOnMainThread(check =>
            {
                if (check.IsFaulted || check.IsCanceled || check.Result != DependencyStatus.Available)
                {
                    GameLog.Warn(nameof(FirebaseRemoteConfigService), "Firebase did not start; the built-in values are used.");
                    return;
                }

                var remote = FirebaseRemoteConfig.DefaultInstance;
                remote.SetConfigSettingsAsync(new ConfigSettings { MinimumFetchIntervalInMilliseconds = _minimumFetchMilliseconds })
                    .ContinueWithOnMainThread(_ => remote.EnsureInitializedAsync())
                    .Unwrap()
                    .ContinueWithOnMainThread(init =>
                    {
                        // The values from the last download are readable from here on, even offline.
                        _ready = !init.IsFaulted && !init.IsCanceled;
                        if (_ready)
                            ValuesChanged?.Invoke();

                        return remote.FetchAndActivateAsync();
                    })
                    .Unwrap()
                    .ContinueWithOnMainThread(fetch =>
                    {
                        if (fetch.IsFaulted || fetch.IsCanceled)
                        {
                            GameLog.Warn(nameof(FirebaseRemoteConfigService), "Remote values could not be downloaded; the saved or built-in ones are used.");
                            return;
                        }

                        GameLog.Info(nameof(FirebaseRemoteConfigService), "remote values downloaded");
                        ValuesChanged?.Invoke();
                    });
            });
        }

        public bool TryGetInt(string key, out int value)
        {
            value = 0;
            if (!_ready)
                return false;

            var configValue = FirebaseRemoteConfig.DefaultInstance.GetValue(key);

            // A key the server does not have answers with a made-up 0 from the SDK, which must not be mistaken for a setting.
            if (configValue.Source != ValueSource.RemoteValue)
                return false;

            var number = configValue.LongValue;
            if (number < int.MinValue || number > int.MaxValue)
                return false;

            value = (int)number;
            return true;
        }
    }
}

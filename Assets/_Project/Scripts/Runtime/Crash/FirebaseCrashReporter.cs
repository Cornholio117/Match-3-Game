using System.Collections.Generic;
using Firebase;
using Firebase.Crashlytics;
using Firebase.Extensions;
using Game.Runtime.FirebaseSupport;
using Game.Core.Crash;

namespace Game.Runtime.Crash
{
    /// <summary>
    /// Sends crash reports to Firebase Crashlytics, with the notes and keys the game writes along the way. This is the only
    /// class in the game that knows Crashlytics exists. Notes written before Firebase has started wait in a short queue.
    /// </summary>
    public sealed class FirebaseCrashReporter : ICrashReporter
    {
        private const int MaxWaiting = 50;

        private readonly List<string> _waitingLogs = new List<string>();
        private readonly Dictionary<string, string> _waitingKeys = new Dictionary<string, string>();
        private bool _ready;
        private bool _unavailable;

        public FirebaseCrashReporter()
        {
            try
            {
                StartWhenFirebaseIsReady();
            }
            catch (System.Exception exception)
            {
                // A crash reporter must never be the reason a level cannot start.
                _unavailable = true;
                GameLog.Error(nameof(FirebaseCrashReporter), exception.ToString());
            }
        }

        private void StartWhenFirebaseIsReady()
        {
            FirebaseGate.CheckAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
                {
                    // A crash reporter must never cause a problem of its own: drop the notes and carry on.
                    _unavailable = true;
                    _waitingLogs.Clear();
                    _waitingKeys.Clear();
                    return;
                }

                _ready = true;
                foreach (var pair in _waitingKeys)
                    Crashlytics.SetCustomKey(pair.Key, pair.Value);
                foreach (var note in _waitingLogs)
                    Crashlytics.Log(note);

                _waitingKeys.Clear();
                _waitingLogs.Clear();
            });
        }

        public void Log(string breadcrumb)
        {
            if (_ready)
                Guard(() => Crashlytics.Log(breadcrumb));
            else if (!_unavailable && _waitingLogs.Count < MaxWaiting)
                _waitingLogs.Add(breadcrumb);
        }

        public void SetKey(string key, string value)
        {
            if (_ready)
                Guard(() => Crashlytics.SetCustomKey(key, value));
            else if (!_unavailable)
                _waitingKeys[key] = value;
        }

        // The calls are rare (a few per level), so the small closure above costs nothing that matters.
        private static void Guard(System.Action call)
        {
            try
            {
                call();
            }
            catch (System.Exception exception)
            {
                GameLog.Error(nameof(FirebaseCrashReporter), exception.ToString());
            }
        }
    }
}

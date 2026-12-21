using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using Game.Runtime.FirebaseSupport;
using Game.Core.Services;

namespace Game.Runtime.Analytics
{
    /// <summary>
    /// Sends events to Firebase. This is the only class in the game that knows Firebase exists. Firebase needs a moment
    /// to start, so events logged before it is ready wait in a queue and are sent once it is.
    /// </summary>
    public sealed class FirebaseAnalyticsService : IAnalyticsService
    {
        private enum State
        {
            Starting,
            Ready,
            Unavailable
        }

        private readonly List<(string Name, AnalyticsParameter[] Parameters)> _waiting = new List<(string, AnalyticsParameter[])>();
        private State _state = State.Starting;

        public FirebaseAnalyticsService()
        {
            // The continuation runs on the main thread, so _state and _waiting are only ever touched from there.
            FirebaseGate.CheckAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
                {
                    // Analytics is never worth breaking the game for: report it once and drop the events.
                    GameLog.Error(nameof(FirebaseAnalyticsService), $"Firebase did not start: {(task.IsFaulted ? task.Exception?.ToString() : task.IsCanceled ? "cancelled" : task.Result.ToString())}");
                    _state = State.Unavailable;
                    _waiting.Clear();
                    return;
                }

                _state = State.Ready;
                foreach (var waiting in _waiting)
                    Send(waiting.Name, waiting.Parameters);
                _waiting.Clear();
                GameLog.Info(nameof(FirebaseAnalyticsService), "ready");
            });
        }

        public void LogEvent(string name, params AnalyticsParameter[] parameters)
        {
            switch (_state)
            {
                case State.Starting:
                    _waiting.Add((name, parameters));
                    break;
                case State.Ready:
                    Send(name, parameters);
                    break;
            }
        }

        private static void Send(string name, AnalyticsParameter[] parameters)
        {
            var converted = new Parameter[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                var p = parameters[i];
                if (p.Text != null)
                    converted[i] = new Parameter(p.Name, p.Text);
                else if (p.IsDecimal)
                    converted[i] = new Parameter(p.Name, p.Decimal);
                else
                    converted[i] = new Parameter(p.Name, p.Number);
            }

            FirebaseAnalytics.LogEvent(name, converted);
        }
    }
}

using System.Threading.Tasks;
using Firebase;
using UnityEngine;

namespace Game.Runtime.FirebaseSupport
{
    /// <summary>
    /// The one place that asks Firebase whether it is ready. Firebase throws if a second check starts while the first is
    /// still running, and the analytics, crash reporting and remote config services all need to wait for it: they all wait
    /// on this single check instead of starting their own.
    /// </summary>
    public static class FirebaseGate
    {
        private static Task<DependencyStatus> _check;

        // Cleared at every start so a second play session in the Editor (without a domain reload) does not reuse an old answer.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _check = null;
        }

        /// <summary>The shared check. Every caller gets the same task.</summary>
        public static Task<DependencyStatus> CheckAsync()
        {
            return _check ??= FirebaseApp.CheckAndFixDependenciesAsync();
        }
    }
}

using Game.Core.Services;
using Game.Runtime.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Composition root: the one place that creates the services and hands them to the rest of the game.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        [Header("Services")]
        [Tooltip("On: progress is saved to a file in the app's private folder. Off: nothing is saved (a fresh start every run).")]
        [SerializeField] private bool _useFileSave = true;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        public ISaveService Save { get; private set; }
        public IAudioService Audio { get; private set; }
        public IAnalyticsService Analytics { get; private set; }

        // Awake is the right place: services must exist before any other script reads them in Start.
        private void Awake()
        {
            Save = _useFileSave ? (ISaveService)new FileSaveService(Application.persistentDataPath) : new NullSaveService();
            Audio = new NullAudioService();
            Analytics = new NullAnalyticsService();

            if (_debugMode)
                GameLog.Info(nameof(Bootstrap), $"Services created (save: {(_useFileSave ? Application.persistentDataPath : "off")}).");
        }
    }
}

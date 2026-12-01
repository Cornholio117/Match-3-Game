using Game.Core.Economy;
using Game.Core.Services;
using Game.Runtime.Economy;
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

        [Header("Economy")]
        [Tooltip("Reward and price numbers (SO_EconomyConfig).")]
        [SerializeField] private EconomyConfig _economyConfig;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        public ISaveService Save { get; private set; }
        public IAudioService Audio { get; private set; }
        public IAnalyticsService Analytics { get; private set; }

        /// <summary>The reward and price numbers, taken from the economy config.</summary>
        public EconomyRules Economy { get; private set; }

        /// <summary>The player's coins. One instance for the whole run; ProgressSaver loads and saves it.</summary>
        public Wallet Wallet { get; private set; }

        /// <summary>The player's hammers.</summary>
        public BoosterInventory Boosters { get; private set; }

        // Awake is the right place: services must exist before any other script reads them in Start.
        private void Awake()
        {
            if (_economyConfig == null)
            {
                GameLog.Error(nameof(Bootstrap), $"Missing economy config on {name}");
                enabled = false;
                return;
            }

            Save = _useFileSave ? (ISaveService)new FileSaveService(Application.persistentDataPath) : new NullSaveService();
            Audio = new NullAudioService();
            Analytics = new NullAnalyticsService();
            Economy = _economyConfig.ToRules();
            Wallet = new Wallet();
            Boosters = new BoosterInventory();

            if (_debugMode)
                GameLog.Info(nameof(Bootstrap), $"Services created (save: {(_useFileSave ? Application.persistentDataPath : "off")}).");
        }
    }
}

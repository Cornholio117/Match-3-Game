using System;
using Game.Core.Content;
using Game.Core.Economy;
using Game.Core.Services;
using Game.Core.Ads;
using Game.Runtime.Ads;
using Game.Runtime.Analytics;
using Game.Runtime.Config;
using Game.Runtime.Content;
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

        [Header("Performance")]
        [Tooltip("Frames per second the game aims for. On Android Unity defaults to 30 when this is not set, which looks choppy on a 60 or 120 Hz screen.")]
        [SerializeField, Range(30, 120)] private int _targetFrameRate = 60;

        [Header("Economy")]
        [Tooltip("Reward and price numbers (SO_EconomyConfig).")]
        [SerializeField] private EconomyConfig _economyConfig;

        [Header("Ads")]
        [Tooltip("The LevelPlay codes and the value of a watched ad (SO_AdsConfig).")]
        [SerializeField] private AdsConfig _adsConfig;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        [Tooltip("Opens LevelPlay's Test Suite on start (a screen that checks every ad network). Development builds only; leave off for normal play.")]
        [SerializeField] private bool _launchAdsTestSuite;

        public ISaveService Save { get; private set; }
        public IAudioService Audio { get; private set; }

        /// <summary>Firebase on a device. Nothing in the Editor, so test play does not show up as player behaviour.</summary>
        public IAnalyticsService Analytics => _analytics ??= Application.isEditor ? new NullAnalyticsService() : new FirebaseAnalyticsService();

        private IAnalyticsService _analytics;
        private IAdsService _ads;

        /// <summary>Rewarded ads through LevelPlay on Android; no ads anywhere else yet.</summary>
        public IAdsService Ads => _ads ??= CreateAds();

        /// <summary>Moves a player gets for watching a rewarded ad to the end.</summary>
        public int ExtraMovesFromAd => _adsConfig.ExtraMoves;

        private IAssetLoader<Sprite> _spriteLoader;
        private IAssetLoader<LevelConfig> _levelLoader;
        private EconomyRules _economy;
        private Wallet _wallet;
        private BoosterInventory _boosters;

        // The three economy objects are created on first use, like LevelSession.Player, so other objects can ask for
        // them in their own Awake without depending on which object Unity wakes first.

        /// <summary>Loads sprites by address (Addressables behind an interface).</summary>
        public IAssetLoader<Sprite> SpriteLoader => _spriteLoader ??= new AddressableAssetLoader<Sprite>();

        /// <summary>Loads level data by address, so levels can be updated from the content server.</summary>
        public IAssetLoader<LevelConfig> LevelLoader => _levelLoader ??= new AddressableAssetLoader<LevelConfig>();

        /// <summary>The reward and price numbers, taken from the economy config.</summary>
        public EconomyRules Economy => _economy ??= _economyConfig.ToRules();

        /// <summary>The player's coins. One instance for the whole run; ProgressSaver loads and saves it.</summary>
        public Wallet Wallet => _wallet ??= new Wallet();

        /// <summary>The player's hammers.</summary>
        public BoosterInventory Boosters => _boosters ??= new BoosterInventory();

        private IAdsService CreateAds()
        {
#if UNITY_ANDROID
            if (_adsConfig == null || string.IsNullOrEmpty(_adsConfig.AndroidAppKey) || string.IsNullOrEmpty(_adsConfig.AndroidRewardedAdUnitId))
            {
                GameLog.Error(nameof(Bootstrap), $"Ads config or its LevelPlay codes are missing on {name}; no ads will be offered.");
                return new NullAdsService();
            }

            return new LevelPlayAdsService(_adsConfig.AndroidAppKey, _adsConfig.AndroidRewardedAdUnitId, _adsConfig.LoadRetrySeconds, _adsConfig.RewardWaitSeconds, _launchAdsTestSuite);
#else
            return new NullAdsService();
#endif
        }

        private void OnDestroy()
        {
            if (_ads is IDisposable disposable)
                disposable.Dispose();
        }

        // Awake is the right place: services must exist before any other script reads them in Start.
        private void Awake()
        {
            if (_economyConfig == null || _adsConfig == null)
            {
                GameLog.Error(nameof(Bootstrap), $"Missing economy or ads config on {name}");
                enabled = false;
                return;
            }

            Application.targetFrameRate = _targetFrameRate;

            Save = _useFileSave ? (ISaveService)new FileSaveService(Application.persistentDataPath) : new NullSaveService();
            Audio = new NullAudioService();
            _ = Analytics; // created now, so Firebase is starting up while the menu shows
            _ = Ads; // same for the ad SDK: the first ad should be loaded before the player first loses

            if (_debugMode)
                GameLog.Info(nameof(Bootstrap), $"Services created (save: {(_useFileSave ? Application.persistentDataPath : "off")}).");
        }
    }
}

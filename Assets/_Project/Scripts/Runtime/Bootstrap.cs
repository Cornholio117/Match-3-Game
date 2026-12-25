using System;
using Game.Core.Content;
using Game.Core.Economy;
using Game.Core.Haptics;
using Game.Runtime.Haptics;
using Game.Core.Services;
using Game.Core.Ads;
using Game.Core.Crash;
using Game.Core.Remote;
using Game.Core.Store;
using Game.Runtime.Ads;
using Game.Runtime.Analytics;
using Game.Runtime.Config;
using Game.Runtime.Crash;
using Game.Runtime.Remote;
using Game.Runtime.Content;
using Game.Runtime.Economy;
using Game.Runtime.Save;
using Game.Runtime.Store;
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

        [Header("Store")]
        [Tooltip("What the shop sells for real money (SO_StoreConfig).")]
        [SerializeField] private StoreConfig _storeConfig;

        [Header("Remote config")]
        [Tooltip("Seconds a downloaded set of server values is reused before the server is asked again. Use 0 while testing so a change shows at once; about 3600 for players.")]
        [SerializeField, Min(0)] private int _remoteFetchSeconds = 3600;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        [Tooltip("Development builds only: crashes the game on purpose about 15 seconds after it starts, to see a report arrive in Crashlytics. Leave off.")]
        [SerializeField] private bool _forceTestCrash;

        [Tooltip("Opens LevelPlay's Test Suite on start (a screen that checks every ad network). Development builds only; leave off for normal play.")]
        [SerializeField] private bool _launchAdsTestSuite;

        public ISaveService Save { get; private set; }
        public IAudioService Audio { get; private set; }

        /// <summary>Firebase on a device. Nothing in the Editor, so test play does not show up as player behaviour.</summary>
        public IAnalyticsService Analytics => _analytics ??= Application.isEditor ? new NullAnalyticsService() : new FirebaseAnalyticsService();

        private IAnalyticsService _analytics;
        private IAdsService _ads;
        private IStoreService _store;
        private IRemoteConfigService _remoteConfig;
        private RemoteTuning _tuning;
        private ICrashReporter _crashReporter;
        private IHapticsService _haptics;
        private PurchaseLedger _purchasedTransactions;

        /// <summary>Rewarded ads through LevelPlay on Android; no ads anywhere else yet.</summary>
        public IAdsService Ads => _ads ??= CreateAds();

        /// <summary>Sells things for real money: Unity IAP on Android (its fake store in the Editor), nothing elsewhere yet. Not connected until Connect is called.</summary>
        public IStoreService Store => _store ??= CreateStore();

        /// <summary>Settings downloaded from a server. Nothing in the Editor, so test play always uses the built-in values.</summary>
        public IRemoteConfigService RemoteConfig => _remoteConfig ??= Application.isEditor ? new NullRemoteConfigService() : new FirebaseRemoteConfigService(_remoteFetchSeconds);

        /// <summary>Chooses between the built-in numbers and the server's.</summary>
        public RemoteTuning Tuning => _tuning ??= new RemoteTuning(RemoteConfig);

        /// <summary>Gives crash reports their story. Nothing in the Editor.</summary>
        public ICrashReporter CrashReporter => _crashReporter ??= Application.isEditor ? new NullCrashReporter() : new FirebaseCrashReporter();

        /// <summary>Vibration on an Android phone; nothing in the Editor or elsewhere.</summary>
        public IHapticsService Haptics => _haptics ??= CreateHaptics();

        /// <summary>The store purchases already delivered. One instance for the whole run; ProgressSaver loads and saves it.</summary>
        public PurchaseLedger PurchasedTransactions => _purchasedTransactions ??= new PurchaseLedger();

        /// <summary>The coin pack the shop sells.</summary>
        public CoinPack CoinPack => new CoinPack(_storeConfig.CoinPackProductId, _storeConfig.CoinPackCoins);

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

        // Development builds only, and off unless switched on in the Inspector: a way to prove a crash report really arrives.
        private void Start()
        {
            if (_forceTestCrash && Debug.isDebugBuild && !Application.isEditor)
                _ = CrashOnPurposeAsync();
        }

        private async Awaitable CrashOnPurposeAsync()
        {
            await Awaitable.WaitForSecondsAsync(15f, destroyCancellationToken);
            CrashReporter.Log("about to crash on purpose (test)");
            UnityEngine.Diagnostics.Utils.ForceCrash(UnityEngine.Diagnostics.ForcedCrashCategory.AccessViolation);
        }

        private IHapticsService CreateHaptics()
        {
#if UNITY_ANDROID
            if (!Application.isEditor)
                return new AndroidHapticsService();
#endif
            return new NullHapticsService();
        }

        private IStoreService CreateStore()
        {
#if UNITY_ANDROID
            return new UnityIapStoreService(new[] { _storeConfig.CoinPackProductId });
#else
            return new NullStoreService();
#endif
        }

        private void OnDestroy()
        {
            if (_ads is IDisposable disposableAds)
                disposableAds.Dispose();

            if (_store is IDisposable disposableStore)
                disposableStore.Dispose();

            if (_haptics is IDisposable disposableHaptics)
                disposableHaptics.Dispose();
        }

        // Awake is the right place: services must exist before any other script reads them in Start.
        private void Awake()
        {
            if (_economyConfig == null || _adsConfig == null || _storeConfig == null)
            {
                GameLog.Error(nameof(Bootstrap), $"Missing economy, ads or store config on {name}");
                enabled = false;
                return;
            }

            Application.targetFrameRate = _targetFrameRate;

            Save = _useFileSave ? (ISaveService)new FileSaveService(Application.persistentDataPath) : new NullSaveService();
            Audio = new NullAudioService();
            _ = Analytics; // created now, so Firebase is starting up while the menu shows
            _ = CrashReporter; // first, so what happens after it is covered
            RemoteConfig.Fetch(); // downloads in the background; the game never waits for it
            _ = Ads; // same for the ad SDK: the first ad should be loaded before the player first loses

            if (_debugMode)
                GameLog.Info(nameof(Bootstrap), $"Services created (save: {(_useFileSave ? Application.persistentDataPath : "off")}).");
        }
    }
}

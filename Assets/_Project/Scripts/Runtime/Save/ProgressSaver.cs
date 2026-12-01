using Game.Core.Economy;
using Game.Core.Level;
using Game.Core.Save;
using Game.Runtime.Level;
using UnityEngine;

namespace Game.Runtime.Save
{
    /// <summary>
    /// Keeps the player's stars across app restarts: it loads the saved progress at start-up and saves again whenever
    /// stars, coins or hammers change, when the app goes to the background, and when it quits. It is a composition point and holds no
    /// rules; the rules live in ProgressStore.
    /// </summary>
    public sealed class ProgressSaver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Bootstrap _bootstrap;
        [SerializeField] private LevelSession _session;

        [Header("Settings")]
        [Tooltip("The name of the save file (without .json).")]
        [SerializeField] private string _saveKey = "progress";

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private ProgressStore _store;
        private PlayerProgress _player;
        private Wallet _wallet;
        private BoosterInventory _boosters;

        private void Awake()
        {
            if (_bootstrap == null || _session == null || string.IsNullOrEmpty(_saveKey))
            {
                GameLog.Error(nameof(ProgressSaver), $"Missing bootstrap, session or save key on {name}");
                enabled = false;
            }
        }

        // Start, not Awake: Bootstrap creates the save service in its own Awake, so it exists by now.
        private void Start()
        {
            _store = new ProgressStore(_bootstrap.Save, new JsonSaveSerializer(), SaveMigrations.Create(), _saveKey);
            _player = _session.Player;
            _wallet = _bootstrap.Wallet;
            _boosters = _bootstrap.Boosters;

            var result = _store.Load(_player, _wallet, _boosters);
            if (result == LoadResult.Corrupt || result == LoadResult.NewerVersion)
                GameLog.Error(nameof(ProgressSaver), $"Saved progress could not be used ({result}); a copy was kept and the game starts fresh.");
            else if (_debugMode)
                GameLog.Info(nameof(ProgressSaver), $"load result: {result}, stars {_player.TotalStars}");

            // Subscribed after loading, so restoring the saved stars does not trigger a save of its own.
            _player.LevelStarsChanged += HandleStarsChanged;
            _wallet.CoinsChanged += HandleCoinsChanged;
            _boosters.HammersChanged += HandleHammersChanged;
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.LevelStarsChanged -= HandleStarsChanged;
            if (_wallet != null)
                _wallet.CoinsChanged -= HandleCoinsChanged;
            if (_boosters != null)
                _boosters.HammersChanged -= HandleHammersChanged;
        }

        // On Android the app is often ended from the task switcher without OnApplicationQuit, so going to the
        // background is the moment that must save.
        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private void HandleStarsChanged(int levelIndex)
        {
            SaveNow();
        }

        private void HandleCoinsChanged(int coins)
        {
            SaveNow();
        }

        private void HandleHammersChanged(int hammers)
        {
            SaveNow();
        }

        private void SaveNow()
        {
            if (_store == null)
                return;

            _store.Save(_player, _wallet, _boosters);

            if (_debugMode)
                GameLog.Info(nameof(ProgressSaver), $"saved, stars {_player.TotalStars}, coins {_wallet.Coins}, hammers {_boosters.Hammers}");
        }

        [ContextMenu("Debug/Delete saved progress")]
        private void DeleteSavedProgress()
        {
            _bootstrap.Save.Delete(_saveKey);
            GameLog.Info(nameof(ProgressSaver), "saved progress deleted");
        }
    }
}

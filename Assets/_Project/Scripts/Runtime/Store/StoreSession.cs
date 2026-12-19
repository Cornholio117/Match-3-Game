using Game.Core.Analytics;
using Game.Core.Store;
using Game.Core.UI;
using Game.Runtime.Save;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Store
{
    /// <summary>
    /// Puts the store together: it delivers paid coin packs, reports them to analytics, runs the shop's coin pack button,
    /// and connects to the store. It connects only after the saved progress has loaded, because the store reports open purchases
    /// as soon as it connects and delivering one needs the list of purchases delivered before. It holds no rules of its own.
    /// </summary>
    public sealed class StoreSession : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Bootstrap _bootstrap;
        [SerializeField] private ProgressSaver _saver;

        [Tooltip("The shop screen, which shows the coin pack button.")]
        [SerializeField] private ShopView _shopView;

        [Header("Debug")]
        [SerializeField] private bool _debugMode;

        private CoinPackDelivery _delivery;
        private PurchaseAnalytics _analytics;
        private CoinPackPresenter _presenter;
        private bool _connected;

        private void Awake()
        {
            if (_bootstrap == null || _saver == null || _shopView == null)
            {
                GameLog.Error(nameof(StoreSession), $"Missing bootstrap, saver or shop view on {name}");
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // Delivery persists through the saver, which throws before the progress has loaded: nothing can arrive earlier, because the store is not connected yet.
            var pack = _bootstrap.CoinPack;
            _delivery = new CoinPackDelivery(_bootstrap.Store, _bootstrap.Wallet, _bootstrap.PurchasedTransactions, pack, _saver.SaveNow);
            _analytics = new PurchaseAnalytics(_bootstrap.Analytics, _delivery);
            _presenter = new CoinPackPresenter(_bootstrap.Store, _delivery, pack, _shopView);

            _delivery.Enable();
            _analytics.Enable();
            _presenter.Enable();

            if (_saver.IsLoaded)
                ConnectToStore();
            else
                _saver.Loaded += ConnectToStore;
        }

        private void OnDisable()
        {
            _saver.Loaded -= ConnectToStore;
            _presenter.Disable();
            _analytics.Disable();
            _delivery.Disable();
        }

        private void ConnectToStore()
        {
            if (_connected)
                return;

            _connected = true;
            _bootstrap.Store.Connect();

            if (_debugMode)
                GameLog.Info(nameof(StoreSession), "progress loaded, connecting to the store");
        }
    }
}

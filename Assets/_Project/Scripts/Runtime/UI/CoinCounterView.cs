using Game.Core.UI;
using TMPro;
using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>A coin label on screen. It only shows the number it is given.</summary>
    public sealed class CoinCounterView : MonoBehaviour, ICoinCounterView
    {
        [Header("References")]
        [SerializeField] private TMP_Text _label;

        private void Awake()
        {
            if (_label == null)
            {
                GameLog.Error(nameof(CoinCounterView), $"Missing label on {name}");
                enabled = false;
            }
        }

        // SetText with a number argument writes into the text buffer without creating a string (R5.1).
        public void ShowCoins(int coins)
        {
            if (_label != null)
                _label.SetText("Coins: {0}", coins);
        }
    }
}

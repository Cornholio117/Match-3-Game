using UnityEngine;

namespace Game.Runtime.Config
{
    /// <summary>The ad settings: the codes from the LevelPlay dashboard and what a watched ad is worth. Read-only at runtime.</summary>
    [CreateAssetMenu(menuName = "Match3/Ads Config", fileName = "SO_AdsConfig")]
    public sealed class AdsConfig : ScriptableObject
    {
        [Header("LevelPlay (Android)")]
        [Tooltip("The app's key from the LevelPlay dashboard (Apps). It ships inside every copy of the game, so it is not a secret. iOS will need its own key.")]
        [SerializeField] private string _androidAppKey = "";

        [Tooltip("The rewarded ad unit's ID from the LevelPlay dashboard (Ad units).")]
        [SerializeField] private string _androidRewardedAdUnitId = "";

        [Header("Extra moves")]
        [Tooltip("Moves a player gets for watching a rewarded ad to the end after losing a level.")]
        [SerializeField, Min(1)] private int _extraMoves = 5;

        [Tooltip("Seconds to wait for the reward after an ad closes. Some ad networks send the reward just after the close, and an ad closed without it must not be counted as watched.")]
        [SerializeField, Min(0f)] private float _rewardWaitSeconds = 1.5f;

        [Header("Loading")]
        [Tooltip("Seconds to wait before trying again when no ad could be loaded.")]
        [SerializeField, Min(5f)] private float _loadRetrySeconds = 30f;

        public string AndroidAppKey => _androidAppKey;
        public string AndroidRewardedAdUnitId => _androidRewardedAdUnitId;
        public int ExtraMoves => _extraMoves;
        public float LoadRetrySeconds => _loadRetrySeconds;
        public float RewardWaitSeconds => _rewardWaitSeconds;
    }
}

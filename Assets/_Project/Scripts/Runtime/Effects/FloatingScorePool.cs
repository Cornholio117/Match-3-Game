using System.Collections.Generic;
using Game.Core.UI;
using Game.Runtime.Board;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Runtime.Effects
{
    /// <summary>
    /// Shows a wave's points as a rising "+N" over the board. The texts are pooled and this component moves the ones
    /// showing; it switches its own Update off when none is showing, so it costs nothing between turns.
    /// </summary>
    public sealed class FloatingScorePool : MonoBehaviour, IFloatingScoreView
    {
        [Header("References")]
        [SerializeField] private FloatingScoreText _prefab;
        [SerializeField] private BoardView _board;

        [Header("Pool")]
        [Tooltip("Texts made at load. A long cascade shows one per wave, and they overlap for under a second, so 8 is plenty.")]
        [SerializeField, Min(1)] private int _prewarmCount = 8;

        [Header("Motion")]
        [Tooltip("Seconds a text stays on screen.")]
        [SerializeField, Min(0.1f)] private float _lifetime = 0.9f;

        [Tooltip("How far a text rises, in cells.")]
        [SerializeField, Min(0f)] private float _rise = 0.9f;

        [Tooltip("Seconds of the pop when a text appears.")]
        [SerializeField, Min(0f)] private float _popSeconds = 0.12f;

        [Tooltip("How big a text starts before settling to normal size.")]
        [SerializeField, Min(1f)] private float _popScale = 1.3f;

        [Tooltip("Lifts the text in front of the gems (towards the camera).")]
        [SerializeField] private float _depthOffset = -0.5f;

        private readonly List<FloatingScoreText> _active = new List<FloatingScoreText>(16);
        private ObjectPool<FloatingScoreText> _pool;

        private void Awake()
        {
            if (_prefab == null || _board == null)
            {
                GameLog.Error(nameof(FloatingScorePool), $"Missing prefab or board view on {name}");
                enabled = false;
                return;
            }

            _pool = new ObjectPool<FloatingScoreText>(
                createFunc: () => Instantiate(_prefab, transform),
                actionOnGet: text => { text.gameObject.SetActive(true); text.OnSpawned(); },
                actionOnRelease: text => { text.OnDespawned(); text.gameObject.SetActive(false); },
                actionOnDestroy: text => Destroy(text.gameObject),
                collectionCheck: Application.isEditor,
                defaultCapacity: _prewarmCount,
                maxSize: _prewarmCount * 4);

            var temp = new FloatingScoreText[_prewarmCount]; // one-time allocation at load, not per frame
            for (var i = 0; i < temp.Length; i++) temp[i] = _pool.Get();
            for (var i = 0; i < temp.Length; i++) _pool.Release(temp[i]);

            enabled = false;
        }

        public void Show(int points, float cellX, float cellY)
        {
            if (_pool == null)
                return;

            var text = _pool.Get();
            text.Begin(points, _board.CellToWorld(cellX, cellY) + new Vector3(0f, 0f, _depthOffset));
            _active.Add(text);
            enabled = true;
        }

        // Runs only while texts are showing (R5.4): Show turns it on, the last finished text turns it off.
        private void Update()
        {
            var deltaTime = Time.deltaTime;
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                if (!_active[i].Advance(deltaTime, _lifetime, _rise, _popSeconds, _popScale))
                    continue;

                _pool.Release(_active[i]);
                _active.RemoveAt(i);
            }

            if (_active.Count == 0)
                enabled = false;
        }
    }
}

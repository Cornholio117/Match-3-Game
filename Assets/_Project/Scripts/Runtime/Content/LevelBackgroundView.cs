using Game.Core.Content;
using UnityEngine;

namespace Game.Runtime.Content
{
    /// <summary>
    /// Draws the level's background behind the board, scaled to fill whatever the camera sees. It only shows the sprite
    /// it is given; loading and releasing happen elsewhere.
    /// </summary>
    public sealed class LevelBackgroundView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("The orthographic camera that looks at the board.")]
        [SerializeField] private Camera _camera;

        private float _fittedSize;
        private float _fittedAspect;
        private Vector3 _fittedPosition;

        private void Awake()
        {
            if (_renderer == null || _camera == null)
            {
                GameLog.Error(nameof(LevelBackgroundView), $"Missing sprite renderer or camera on {name}");
                enabled = false;
            }
        }

        /// <summary>Shows this sprite, or nothing when it is null.</summary>
        public void SetSprite(Sprite sprite)
        {
            if (_renderer == null)
                return;

            _renderer.sprite = sprite;
            Fit();
        }

        // The camera is moved and resized when the screen shape changes (BoardCameraFitter). These are three cheap
        // comparisons per frame and allocate nothing.
        private void LateUpdate()
        {
            if (_camera.orthographicSize != _fittedSize || _camera.aspect != _fittedAspect
                || _camera.transform.position != _fittedPosition)
                Fit();
        }

        private void Fit()
        {
            if (_camera == null || _renderer.sprite == null)
                return;

            _fittedSize = _camera.orthographicSize;
            _fittedAspect = _camera.aspect;
            _fittedPosition = _camera.transform.position;

            var viewHeight = 2f * _fittedSize;
            var picture = _renderer.sprite.bounds.size;
            var scale = CoverFit.Scale(picture.x, picture.y, viewHeight * _fittedAspect, viewHeight);

            var view = transform;
            view.localScale = new Vector3(scale, scale, 1f);
            view.position = new Vector3(_fittedPosition.x, _fittedPosition.y, 0f);
        }
    }
}

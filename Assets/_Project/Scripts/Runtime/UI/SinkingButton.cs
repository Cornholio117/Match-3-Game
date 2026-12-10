using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// A Button whose live content (text that is not painted into the art, like a price) sinks with the art: when the
    /// pressed or disabled sprite shows the button pushed down, the content moves down by the same amount.
    /// </summary>
    public sealed class SinkingButton : Button
    {
        [Tooltip("The content that moves with the art, for example the price label.")]
        [SerializeField] private RectTransform _content;

        [Tooltip("How far the content moves while pressed or disabled, in UI units. Measure it on the art: the distance the painted face drops.")]
        [SerializeField] private Vector2 _sinkOffset = new Vector2(0f, -8f);

        private Vector2 _restPosition;
        private bool _hasRestPosition;

        // Unity calls this on every state change (normal, pressed, disabled...), so no Update is needed.
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (_content == null)
                return;

            if (!_hasRestPosition)
            {
                _restPosition = _content.anchoredPosition;
                _hasRestPosition = true;
            }

            var sunk = state == SelectionState.Pressed || state == SelectionState.Disabled;
            _content.anchoredPosition = sunk ? _restPosition + _sinkOffset : _restPosition;
        }
    }
}

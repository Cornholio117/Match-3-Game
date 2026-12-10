using Game.Runtime.UI;
using UnityEditor;
using UnityEditor.UI;

namespace Game.Editor.UI
{
    /// <summary>Unity's Button Inspector hides fields added by a subclass; this draws them under the usual Button settings.</summary>
    [CustomEditor(typeof(SinkingButton), true)]
    [CanEditMultipleObjects]
    public sealed class SinkingButtonEditor : ButtonEditor
    {
        private SerializedProperty _content;
        private SerializedProperty _sinkOffset;

        protected override void OnEnable()
        {
            base.OnEnable();
            _content = serializedObject.FindProperty("_content");
            _sinkOffset = serializedObject.FindProperty("_sinkOffset");
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            serializedObject.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sinking content", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_content);
            EditorGUILayout.PropertyField(_sinkOffset);
            serializedObject.ApplyModifiedProperties();
        }
    }
}

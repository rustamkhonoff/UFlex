using UnityEditor;
using UnityEngine;

namespace UFlex.Editor
{
    [CustomEditor(typeof(FlexElement), true), CanEditMultipleObjects]
    internal sealed class FlexElementEditor : UnityEditor.Editor
    {
        private static readonly string[] Container =
        {
            nameof(FlexStyle.flexDirection), nameof(FlexStyle.flexWrap), nameof(FlexStyle.justifyContent), nameof(FlexStyle.alignItems),
            nameof(FlexStyle.alignContent), nameof(FlexStyle.columnGap), nameof(FlexStyle.rowGap), nameof(FlexStyle.padding)
        };

        private static readonly string[] Item =
        {
            nameof(FlexStyle.flexGrow), nameof(FlexStyle.flexShrink), nameof(FlexStyle.flexBasis), nameof(FlexStyle.alignSelf),
            nameof(FlexStyle.order), nameof(FlexStyle.margin), nameof(FlexStyle.positionType), nameof(FlexStyle.inset)
        };

        private static readonly string[] Size =
        {
            nameof(FlexStyle.width), nameof(FlexStyle.height), nameof(FlexStyle.minWidth), nameof(FlexStyle.minHeight),
            nameof(FlexStyle.maxWidth), nameof(FlexStyle.maxHeight), nameof(FlexStyle.aspectRatio)
        };

        private static readonly string[] Other =
        {
            nameof(FlexStyle.display), nameof(FlexStyle.direction), nameof(FlexStyle.overflow), nameof(FlexStyle.boxSizing), nameof(FlexStyle.border)
        };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "style");
            SerializedProperty style = serializedObject.FindProperty("style");
            Group(style, "Container", Container, true);
            if (target is not FlexRoot) Group(style, "Item", Item, true);
            Group(style, "Size", Size, true);
            Group(style, "Other", Other, false);
            serializedObject.ApplyModifiedProperties();
        }

        private static void Group(SerializedProperty style, string title, string[] fields, bool openByDefault)
        {
            string key = "UFlex.Foldout." + title;
            bool open = SessionState.GetBool(key, openByDefault);
            bool now = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
            if (now != open) SessionState.SetBool(key, now);
            if (!now) return;
            EditorGUI.indentLevel++;
            foreach (string field in fields) EditorGUILayout.PropertyField(style.FindPropertyRelative(field), true);
            EditorGUI.indentLevel--;
        }
    }
}

using System;
using UnityEditor;
using UnityEngine;

namespace UFlex.Editor
{
    [CustomPropertyDrawer(typeof(Length))]
    internal sealed class LengthDrawer : PropertyDrawer
    {
        private static readonly Unit[] Spacing = { Unit.Undefined, Unit.Point, Unit.Percent };
        private static readonly Unit[] Offset = { Unit.Undefined, Unit.Point, Unit.Percent, Unit.Auto };
        private static readonly Unit[] Limit = { Unit.Undefined, Unit.Point, Unit.Percent, Unit.MaxContent, Unit.FitContent, Unit.Stretch };
        private static readonly Unit[] Size = { Unit.Auto, Unit.Point, Unit.Percent, Unit.MaxContent, Unit.FitContent, Unit.Stretch };

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            label = EditorGUI.BeginProperty(position, label, property);
            SerializedProperty value = property.FindPropertyRelative(nameof(Length.value));
            SerializedProperty unit = property.FindPropertyRelative(nameof(Length.unit));
            Unit[] units = UnitsFor(property.propertyPath);
            Rect field = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            var current = (Unit)unit.intValue;
            bool numeric = unit.hasMultipleDifferentValues || current == Unit.Point || current == Unit.Percent;
            float unitWidth = numeric ? Mathf.Min(90, field.width * 0.5f) : field.width;
            if (numeric)
            {
                var number = new Rect(field.x, field.y, field.width - unitWidth - 4, field.height);
                EditorGUI.PropertyField(number, value, GUIContent.none);
            }

            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = unit.hasMultipleDifferentValues;
            int picked = EditorGUI.Popup(new Rect(field.xMax - unitWidth, field.y, unitWidth, field.height),
                Mathf.Max(0, Array.IndexOf(units, current)), Array.ConvertAll(units, NameOf));
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck())
            {
                unit.intValue = (int)units[picked];
                if (units[picked] != Unit.Point && units[picked] != Unit.Percent) value.floatValue = 0;
            }

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }

        private static Unit[] UnitsFor(string path)
        {
            if (path.Contains(nameof(FlexStyle.padding)) || path.EndsWith("Gap")) return Spacing;
            if (path.Contains(nameof(FlexStyle.margin)) || path.Contains(nameof(FlexStyle.inset))) return Offset;
            return path.Contains(".min") || path.Contains(".max") ? Limit : Size;
        }

        private static string NameOf(Unit unit) => unit switch
        {
            Unit.Undefined => "None",
            Unit.Point => "Points",
            Unit.Percent => "%",
            Unit.MaxContent => "Max Content",
            Unit.FitContent => "Fit Content",
            _ => unit.ToString()
        };
    }
}

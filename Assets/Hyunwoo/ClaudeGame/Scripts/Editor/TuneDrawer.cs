using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // [Tune("이름")]이 붙은 칸을 한글 이름으로 그린다. 묶음(클래스) 칸은 접었다 펼 수 있게 그대로 둔다.
    [CustomPropertyDrawer(typeof(TuneAttribute))]
    internal sealed class TuneDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUI.GetPropertyHeight(property, label, true);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var tune = (TuneAttribute)attribute;
            var content = new GUIContent(tune.Text, label.tooltip);
            if (tune.HasRange && property.propertyType == SerializedPropertyType.Float)
                EditorGUI.Slider(position, property, tune.Min, tune.Max, content);
            else
                EditorGUI.PropertyField(position, property, content, true);
        }
    }
}

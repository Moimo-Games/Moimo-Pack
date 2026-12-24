#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

namespace Moimo.Attribute
{
    public class PickFromSceneAttributeDrawerVector3 : PickFromSceneAttributeDrawer<Vector3>
    {
        protected override void DrawInspector(GUIContent content)
        {
            GUILayout.BeginHorizontal();

            bool mixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = HasMixedValues();

            var before = ValueEntry.SmartValue;
            EditorGUI.BeginChangeCheck();
            var value = EditorGUILayout.Vector3Field(content ?? GUIContent.none, before);
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUI.showMixedValue = mixed;

            if (changed)
                SetValues(current => Merge(current, before, value), false);

            DrawButtons();

            GUILayout.EndHorizontal();
        }

        protected override void DrawHandles(SceneView sceneView, Vector3 value)
        {
            EditorGUI.BeginChangeCheck();
            var position = Handles.PositionHandle(value, Quaternion.identity);

            if (EditorGUI.EndChangeCheck() && !position.Equals(value))
            {
                var delta = position - value;
                SetValues(current => current + delta, true);
            }

            DrawLabel(sceneView, position);
        }

        protected override Vector3 GetPosition(Vector3 value)
        {
            return value;
        }

        protected override Vector3 GetCameraValue(Vector3 value, Transform camera)
        {
            return camera.position;
        }
    }
}

#endif

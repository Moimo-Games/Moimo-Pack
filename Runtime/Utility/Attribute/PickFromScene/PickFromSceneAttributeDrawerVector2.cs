#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

namespace Moimo.Attribute
{
    public class PickFromSceneAttributeDrawerVector2 : PickFromSceneAttributeDrawer<Vector2>
    {
        protected override void DrawInspector(GUIContent content)
        {
            GUILayout.BeginHorizontal();

            bool mixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = HasMixedValues();

            var before = ValueEntry.SmartValue;
            EditorGUI.BeginChangeCheck();
            var value = EditorGUILayout.Vector2Field(content ?? GUIContent.none, before);
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUI.showMixedValue = mixed;

            if (changed)
                SetValues(current => (Vector2)Merge(current, before, value), false);

            DrawButtons();

            GUILayout.EndHorizontal();
        }

        protected override void DrawHandles(SceneView sceneView, Vector2 value)
        {
            Vector3 position = value;
            float size = HandleUtility.GetHandleSize(position);

            EditorGUI.BeginChangeCheck();

            using (new Handles.DrawingScope(Color.red))
                position = Handles.Slider(position, Vector3.right, size, Handles.ArrowHandleCap, EditorSnapSettings.move.x);

            using (new Handles.DrawingScope(Color.green))
                position = Handles.Slider(position, Vector3.up, size, Handles.ArrowHandleCap, EditorSnapSettings.move.y);

            position = Handles.Slider2D(position, Vector3.forward, Vector3.right, Vector3.up,
                size * 0.12f, Handles.RectangleHandleCap, new Vector2(EditorSnapSettings.move.x, EditorSnapSettings.move.y));

            if (EditorGUI.EndChangeCheck() && !((Vector2)position).Equals(value))
            {
                var delta = (Vector2)position - value;
                SetValues(current => current + delta, true);
            }

            DrawLabel(sceneView, position);
        }

        protected override Vector3 GetPosition(Vector2 value)
        {
            return value;
        }

        protected override Vector2 GetCameraValue(Vector2 value, Transform camera)
        {
            return camera.position;
        }
    }
}

#endif

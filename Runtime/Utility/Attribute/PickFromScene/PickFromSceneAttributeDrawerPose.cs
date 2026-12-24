#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;
using Pose = Moimo.Field.Pose;

namespace Moimo.Attribute
{
    public class PickFromSceneAttributeDrawerPose : PickFromSceneAttributeDrawer<Pose>
    {
        protected override void DrawInspector(GUIContent content)
        {
            var pose = ValueEntry.SmartValue;

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();

            if (content != null && !string.IsNullOrEmpty(content.text))
                EditorGUILayout.LabelField(content);

            bool mixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = HasMixedValues();

            var beforePosition = pose.position;
            var beforeEuler = pose.eulerAngles;

            EditorGUI.BeginChangeCheck();
            var position = EditorGUILayout.Vector3Field("Position", beforePosition);
            bool positionChanged = EditorGUI.EndChangeCheck();

            EditorGUI.BeginChangeCheck();
            var euler = EditorGUILayout.Vector3Field("Rotation", beforeEuler);
            bool rotationChanged = EditorGUI.EndChangeCheck();

            EditorGUI.showMixedValue = mixed;

            if (positionChanged || rotationChanged)
            {
                SetValues(current =>
                {
                    if (positionChanged)
                        current.position = Merge(current.position, beforePosition, position);

                    if (rotationChanged)
                        current.eulerAngles = Merge(current.eulerAngles, beforeEuler, euler);

                    return current;
                }, false);
            }

            GUILayout.EndVertical();

            GUILayout.BeginVertical(GUILayout.Width(24));
            GUILayout.Space(2);

            DrawButtons();

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        protected override void DrawHandles(SceneView sceneView, Pose pose)
        {
            var beforePosition = pose.position;
            var beforeRotation = pose.rotation;

            EditorGUI.BeginChangeCheck();
            var position = Handles.PositionHandle(beforePosition, beforeRotation);
            var rotation = Handles.RotationHandle(beforeRotation, position);

            if (EditorGUI.EndChangeCheck() && (!position.Equals(beforePosition) || !rotation.Equals(beforeRotation)))
            {
                var delta = position - beforePosition;
                var deltaRotation = rotation * Quaternion.Inverse(beforeRotation);

                SetValues(current =>
                {
                    if (!position.Equals(beforePosition))
                        current.position += delta;

                    if (!rotation.Equals(beforeRotation))
                        current.rotation = deltaRotation * current.rotation;

                    return current;
                }, true);
            }

            if (Event.current.type == EventType.Repaint)
            {
                var size = HandleUtility.GetHandleSize(position) * 0.8f;
                Handles.ArrowHandleCap(0, position, rotation, size, EventType.Repaint);
            }

            DrawLabel(sceneView, position);
        }

        protected override Vector3 GetPosition(Pose value)
        {
            return value.position;
        }

        protected override Pose GetCameraValue(Pose value, Transform camera)
        {
            value.position = camera.position;
            value.rotation = camera.rotation;
            return value;
        }
    }
}

#endif

#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace Moimo.Attribute
{
    public abstract class PickFromSceneAttributeDrawer<T> : OdinAttributeDrawer<PickFromSceneAttribute, T>, IPickFromSceneDrawer, IDisposable
    {
        private bool showHandles;
        private volatile bool disposed;
        private bool guiEnabled;
        private Color handleColor = Color.white;
        private int drawnForUpdateId = -1;
        private double lastDrawTime;
        private EditorWindow window;

        protected GUIStyle buttonStyle;

        PropertyTree IPickFromSceneDrawer.Tree => Property?.Tree;
        InspectorProperty IPickFromSceneDrawer.SceneProperty => Property;
        EditorWindow IPickFromSceneDrawer.Window => window;

        protected override void Initialize()
        {
            showHandles = Attribute.DefaultShowHandles;
            handleColor = ParseColor(Attribute.HandleColor);
        }

        protected sealed override void DrawPropertyLayout(GUIContent content)
        {
            if (disposed) return;

            if (buttonStyle == null)
                buttonStyle = new GUIStyle(GUI.skin.button);

            drawnForUpdateId = Property.Tree.UpdateID;
            lastDrawTime = EditorApplication.timeSinceStartup;
            window = GUIHelper.CurrentWindow;
            guiEnabled = GUI.enabled && ValueEntry.IsEditable;

            var label = string.IsNullOrEmpty(Attribute.Label) ? content : new GUIContent(Attribute.Label);
            if (ReferenceEquals(ValueEntry.SmartValue, null))
            {
                PickFromSceneRegistry.Unregister(this);
                CallNextDrawer(label);
                return;
            }

            using (new EditorGUI.DisabledScope(!guiEnabled))
                DrawInspector(label);

            if (showHandles && guiEnabled)
                PickFromSceneRegistry.Register(this);
            else
                PickFromSceneRegistry.Unregister(this);
        }

        protected abstract void DrawInspector(GUIContent content);
        protected abstract void DrawHandles(SceneView sceneView, T value);
        protected abstract Vector3 GetPosition(T value);
        protected abstract T GetCameraValue(T value, Transform camera);

        protected void DrawButtons()
        {
            var sceneView = SceneView.lastActiveSceneView;

            using (new EditorGUI.DisabledScope(sceneView == null || sceneView.camera == null))
            {
                if (SirenixEditorGUI.IconButton(EditorIcons.Flag, buttonStyle))
                {
                    var camera = sceneView.camera.transform;
                    SetValues(value => GetCameraValue(value, camera), false);
                }
            }

            using (new EditorGUI.DisabledScope(sceneView == null))
            {
                if (SirenixEditorGUI.IconButton(EditorIcons.MagnifyingGlass, buttonStyle))
                    sceneView.Frame(new Bounds(GetPosition(ValueEntry.SmartValue), Vector3.one * 10), false);
            }

            if (Attribute.ShowToggle && SirenixEditorGUI.IconButton(showHandles ? EditorIcons.Checkmark : EditorIcons.X, buttonStyle))
            {
                showHandles = !showHandles;
                SceneView.RepaintAll();
            }
        }

        protected bool HasMixedValues()
        {
            for (int i = 1; i < ValueEntry.ValueCount; i++)
            {
                if (!EqualityComparer<T>.Default.Equals(ValueEntry.Values[0], ValueEntry.Values[i]))
                    return true;
            }

            return false;
        }

        protected void SetValues(Func<T, T> update, bool fromScene)
        {
            if (!guiEnabled || !ValueEntry.IsEditable || !PickFromSceneContext.IsActive(Property.Tree)) return;

            PickFromSceneContext.RecordUndo(Property, fromScene);

            for (int i = 0; i < ValueEntry.ValueCount; i++)
            {
                var value = ValueEntry.Values[i];
                if (ReferenceEquals(value, null)) continue;

                ValueEntry.Values[i] = update(value);
            }

            Property.Tree.ApplyChanges();
            Property.MarkSerializationRootDirty();
            PickFromSceneContext.NotifyChanged(Property.Tree);

            if (!fromScene) GUI.changed = true;

            if (window != null) window.Repaint();
            SceneView.RepaintAll();
        }

        bool IPickFromSceneDrawer.IsActive()
        {
            if (disposed || !showHandles || !guiEnabled) return false;
            if (EditorApplication.timeSinceStartup - lastDrawTime > 2.0) return false;
            if (!ReferenceEquals(window, null) && window == null) return false;

            try
            {
                if (Property == null || Property.Tree == null || ValueEntry == null) return false;
                if (drawnForUpdateId != Property.Tree.UpdateID) return false;
                if (!PickFromSceneContext.IsActive(Property.Tree)) return false;
                if (!Property.IsReachableFromRoot() || !ValueEntry.IsEditable) return false;
                if (ReferenceEquals(ValueEntry.SmartValue, null)) return false;

                foreach (var target in Property.Tree.WeakTargets)
                {
                    if (target is UnityEngine.Object obj && obj == null) return false;
                }

                for (var p = Property; p != null; p = p.Parent)
                {
                    if (p.State == null) continue;
                    if (!p.State.Visible || !p.State.Enabled) return false;
                    if (ReferenceEquals(p, Property)) continue;

                    bool isFoldout = p.GetAttribute<FoldoutGroupAttribute>() != null;
                    bool isCollection = p.ChildResolver is ICollectionResolver;
                    if ((isFoldout || isCollection) && !p.State.Expanded)
                        return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        void IPickFromSceneDrawer.DrawSceneHandles(SceneView sceneView)
        {
            Property.Update(true);
            if (!((IPickFromSceneDrawer)this).IsActive()) return;

            using (new Handles.DrawingScope(handleColor, Matrix4x4.identity))
                DrawHandles(sceneView, ValueEntry.SmartValue);
        }

        protected void DrawLabel(SceneView sceneView, Vector3 position)
        {
            if (Event.current.type != EventType.Repaint || sceneView.camera == null) return;

            var label = Attribute.Label;
            if (string.IsNullOrEmpty(label))
            {
                var path = ShortPath(Property.Path);
                var prefix = PickFromSceneContext.GetLabel(Property.Tree);
                label = string.IsNullOrEmpty(prefix) ? path : $"{prefix} / {path}";
            }

            var offset = -sceneView.camera.transform.up * HandleUtility.GetHandleSize(position) * 0.2f;
            Handles.Label(position + offset, label, buttonStyle);
        }

        protected static Vector3 Merge(Vector3 value, Vector3 before, Vector3 after)
        {
            if (before.x != after.x) value.x = after.x;
            if (before.y != after.y) value.y = after.y;
            if (before.z != after.z) value.z = after.z;
            return value;
        }

        private static string ShortPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;

            var parts = path.Split('.');
            var filtered = parts
                .Where(p => !string.IsNullOrEmpty(p) && !p.StartsWith("#") && !p.StartsWith("{"))
                .Select(p => p.StartsWith("$") ? $"[{p.Substring(1)}]" : p)
                .ToList();

            if (filtered.Count > 4)
                filtered = filtered.Skip(filtered.Count - 4).ToList();

            return string.Join(".", filtered);
        }

        private static Color ParseColor(string colorStr)
        {
            if (string.IsNullOrEmpty(colorStr)) return Color.white;

            colorStr = colorStr.Trim();

            if (!colorStr.StartsWith("#") && (colorStr.Length == 6 || colorStr.Length == 8))
            {
                if (ColorUtility.TryParseHtmlString("#" + colorStr, out var hexNoHash))
                    return hexNoHash;
            }

            if (ColorUtility.TryParseHtmlString(colorStr, out var hex))
                return hex;

            switch (colorStr.ToLowerInvariant())
            {
                case "red": return Color.red;
                case "green": return Color.green;
                case "blue": return Color.blue;
                case "yellow": return Color.yellow;
                case "cyan": return Color.cyan;
                case "magenta": return Color.magenta;
                case "white": return Color.white;
                case "black": return Color.black;
                case "gray":
                case "grey": return Color.gray;
                case "orange": return new Color(1f, 0.5f, 0f);
                case "purple": return new Color(0.5f, 0f, 0.5f);
                case "clear":
                case "transparent": return Color.clear;
                default: return Color.white;
            }
        }

        public void Dispose()
        {
            if (disposed) return;

            disposed = true;
            window = null;
        }
    }
}

#endif
